#!/usr/bin/env python3
"""Loads the assessment bank into a FRESH PostgreSQL database and runs integrity checks.

Usage:
  python3 validate.py                 # uses PGHOST/PGPORT/PGUSER env vars (defaults: /tmp, 5544, postgres)
  python3 validate.py --keep          # keep the database afterwards for inspection
Steps: drop+create database 'sh_assess_check' -> db_validation/ddl.sql -> db_validation/load.sql (taxonomy + roles)
       -> schema.sql -> sql/seed_*.sql in name order -> checks. Exit code 0 only if every check passes.
"""
import glob, json, os, subprocess, sys

HERE = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.dirname(HERE)
DB = 'sh_assess_check'
ENV = dict(os.environ)
ENV.setdefault('PGHOST', '/tmp'); ENV.setdefault('PGPORT', '5544'); ENV.setdefault('PGUSER', 'postgres')


def psql(args, db=DB, quiet=True):
    cmd = ['psql', '-X', '-v', 'ON_ERROR_STOP=1', '-d', db] + (['-q'] if quiet else []) + args
    r = subprocess.run(cmd, env=ENV, capture_output=True, text=True)
    if r.returncode != 0:
        print('PSQL ERROR:', ' '.join(args)[:200]); print(r.stderr[-3000:]); sys.exit(2)
    return r.stdout


def q(sql):
    return psql(['-tA', '-F', '\t', '-c', sql]).strip()


CHECKS = [
 ("every bank skill has descriptors for exactly L1-L5",
  "SELECT count(*) FROM (SELECT skill_id FROM skill_level_descriptor GROUP BY skill_id HAVING count(DISTINCT level) <> 5 OR min(level) <> 1 OR max(level) <> 5) x"),
 ("level_name matches level number",
  "SELECT count(*) FROM skill_level_descriptor WHERE level_name <> (ARRAY['Awareness','Working','Practitioner','Advanced','Authority'])[level]"),
 ("every level has 4-6 sub-topics",
  "SELECT count(*) FROM skill_level_descriptor d WHERE (SELECT count(*) FROM sub_topic s WHERE s.descriptor_id = d.id) NOT BETWEEN 4 AND 6"),
 ("sub-topic skill/level agree with its descriptor",
  "SELECT count(*) FROM sub_topic s JOIN skill_level_descriptor d ON d.id = s.descriptor_id WHERE s.skill_id <> d.skill_id OR s.level <> d.level"),
 ("every sub-topic has at least one question",
  "SELECT count(*) FROM sub_topic s WHERE NOT EXISTS (SELECT 1 FROM question q WHERE q.sub_topic_id = s.id)"),
 ("at least 10 questions per skill per level",
  "SELECT count(*) FROM skill_level_descriptor d WHERE (SELECT count(*) FROM question q WHERE q.skill_id = d.skill_id AND q.level = d.level) < 10"),
 ("question skill/level agree with its sub-topic and family",
  "SELECT count(*) FROM question q JOIN sub_topic s ON s.id = q.sub_topic_id JOIN question_family f ON f.id = q.question_family_id WHERE q.skill_id <> s.skill_id OR q.level <> s.level OR f.skill_id <> q.skill_id OR f.level <> q.level"),
 ("every family has at least one question",
  "SELECT count(*) FROM question_family f WHERE NOT EXISTS (SELECT 1 FROM question q WHERE q.question_family_id = f.id)"),
 ("question style allowed at its level",
  "SELECT count(*) FROM question WHERE NOT ((level = 1 AND question_style = 'recall') OR (level = 2 AND question_style = 'apply') OR (level = 3 AND question_style = 'analyse_debug') OR (level = 4 AND question_style IN ('tradeoff_scenario','spot_the_flaw','ranking','multi_select')) OR (level = 5 AND question_style IN ('case_study','tradeoff_scenario','strategy_standards','multi_select','ranking')))"),
 ("single choice / justification: exactly 4 options and exactly 1 correct",
  "SELECT count(*) FROM question q WHERE response_format IN ('single_choice','choice_with_justification') AND ((SELECT count(*) FROM question_option o WHERE o.question_id = q.id) <> 4 OR (SELECT count(*) FROM question_option o WHERE o.question_id = q.id AND o.is_correct) <> 1)"),
 ("multi-select: 5-6 options, 2+ correct and 1+ wrong",
  "SELECT count(*) FROM question q WHERE response_format = 'multi_select' AND NOT ((SELECT count(*) FROM question_option o WHERE o.question_id = q.id) BETWEEN 5 AND 6 AND (SELECT count(*) FROM question_option o WHERE o.question_id = q.id AND o.is_correct) >= 2 AND (SELECT count(*) FROM question_option o WHERE o.question_id = q.id AND NOT o.is_correct) >= 1)"),
 ("ranking: every option ranked 1..n exactly once, none flagged is_correct",
  "SELECT count(*) FROM question q WHERE response_format = 'ranking' AND NOT (SELECT count(*) = count(DISTINCT correct_rank) AND min(correct_rank) = 1 AND max(correct_rank) = count(*) AND bool_and(correct_rank IS NOT NULL) AND NOT bool_or(is_correct) FROM question_option o WHERE o.question_id = q.id)"),
 ("non-ranking options carry no rank",
  "SELECT count(*) FROM question_option o JOIN question q ON q.id = o.question_id WHERE q.response_format <> 'ranking' AND o.correct_rank IS NOT NULL"),
 ("scoring rule matches response format",
  "SELECT count(*) FROM question WHERE scoring_rule <> CASE response_format WHEN 'single_choice' THEN 'exact' WHEN 'multi_select' THEN 'partial_credit' WHEN 'ranking' THEN 'pairwise_order' ELSE 'choice_plus_rubric' END"),
 ("option labels are contiguous from A",
  "SELECT count(*) FROM question q WHERE (SELECT string_agg(label, '' ORDER BY label) FROM question_option o WHERE o.question_id = q.id) <> left('ABCDEF', (SELECT count(*)::int FROM question_option o WHERE o.question_id = q.id))"),
 ("no duplicate option texts within a question",
  "SELECT count(*) FROM (SELECT question_id, lower(option_text) FROM question_option GROUP BY 1, 2 HAVING count(*) > 1) x"),
 ("every option and question has an explanation",
  "SELECT (SELECT count(*) FROM question_option WHERE length(btrim(explanation)) < 5) + (SELECT count(*) FROM question WHERE length(btrim(explanation)) < 5)"),
 ("no duplicate stems (whole bank, case/space-insensitive)",
  "SELECT count(*) FROM (SELECT regexp_replace(lower(stem || coalesce(code_snippet, '')), '\\s+', ' ', 'g') FROM question GROUP BY 1 HAVING count(*) > 1) x"),
 ("no 'all/none/both of the above' options",
  "SELECT count(*) FROM question_option WHERE option_text ~* '(all|none|both) of the above'"),
 ("justification questions have 3+ rubric criteria; others have none",
  "SELECT count(*) FROM question q WHERE (response_format = 'choice_with_justification') <> ((SELECT count(*) FROM question_rubric r WHERE r.question_id = q.id) >= 3) OR (response_format <> 'choice_with_justification' AND EXISTS (SELECT 1 FROM question_rubric r WHERE r.question_id = q.id))"),
 ("justification only at L5",
  "SELECT count(*) FROM question WHERE response_format = 'choice_with_justification' AND level <> 5"),
 ("all starter questions are active, scored, ai_generated, with a registered question-writer version",
  "SELECT count(*) FROM question q LEFT JOIN ai_skill_version a ON a.id = q.ai_skill_version_id WHERE q.status <> 'active' OR NOT q.is_scored OR q.source <> 'ai_generated' OR a.ai_skill_code IS DISTINCT FROM 'question-writer'"),
 ("blueprints: no pilot slots yet, L5 written-answer weights 40/60",
  "SELECT count(*) FROM test_blueprint WHERE pilot_items_per_test <> 0 OR justify_choice_weight <> 0.40 OR justify_rubric_weight <> 0.60"),
 ("all descriptors written by a registered level-description-writer version",
  "SELECT count(*) FROM skill_level_descriptor d LEFT JOIN ai_skill_version a ON a.id = d.ai_skill_version_id WHERE a.ai_skill_code IS DISTINCT FROM 'level-description-writer'"),
 ("every bank skill is used by at least one role (role_skill)",
  "SELECT count(DISTINCT d.skill_id) FROM skill_level_descriptor d WHERE NOT EXISTS (SELECT 1 FROM role_skill rs WHERE rs.skill_id = d.skill_id)"),
 ("one active blueprint per skill per level",
  "SELECT count(*) FROM skill_level_descriptor d WHERE (SELECT count(*) FROM test_blueprint b WHERE b.skill_id = d.skill_id AND b.level = d.level AND b.is_active) <> 1"),
 ("blueprint slot count = question_count, slots on the blueprint's own skill-level",
  "SELECT count(*) FROM test_blueprint b WHERE question_count <> (SELECT count(*) FROM test_blueprint_slot s WHERE s.blueprint_id = b.id) OR EXISTS (SELECT 1 FROM test_blueprint_slot s JOIN sub_topic t ON t.id = s.sub_topic_id WHERE s.blueprint_id = b.id AND (t.skill_id <> b.skill_id OR t.level <> b.level))"),
 ("every blueprint can be filled with one question per family",
  "SELECT count(*) FROM (SELECT s.blueprint_id, s.sub_topic_id, count(*) AS slots, (SELECT count(DISTINCT q.question_family_id) FROM question q WHERE q.sub_topic_id = s.sub_topic_id) AS fams FROM test_blueprint_slot s GROUP BY 1, 2) x WHERE slots > fams"),
 ("format-specific slots have a matching question",
  "SELECT count(*) FROM test_blueprint_slot s WHERE response_format IS NOT NULL AND NOT EXISTS (SELECT 1 FROM question q WHERE q.sub_topic_id = s.sub_topic_id AND q.response_format = s.response_format)"),
 ("blueprint time fits the questions' estimated seconds (sum of the longest N per level)",
  "SELECT count(*) FROM test_blueprint b WHERE b.time_limit_seconds < (SELECT sum(es) FROM (SELECT estimated_seconds es FROM question q WHERE q.skill_id = b.skill_id AND q.level = b.level ORDER BY es DESC LIMIT b.question_count) z)"),
 ("answer-length cue: no correct option is over 1.5x longer than every distractor",
  "SELECT count(*) FROM question q WHERE response_format IN ('single_choice','choice_with_justification') AND (SELECT length(option_text) FROM question_option o WHERE o.question_id = q.id AND o.is_correct) > 1.5 * (SELECT max(length(option_text)) FROM question_option o WHERE o.question_id = q.id AND NOT o.is_correct)"),
 ("answer-length cue: correct option is the longest in at most 40% of single-answer items",
  "SELECT CASE WHEN avg(CASE WHEN c > d THEN 1.0 ELSE 0 END) <= 0.40 THEN 0 ELSE 1 END FROM (SELECT (SELECT length(option_text) FROM question_option o WHERE o.question_id = q.id AND o.is_correct) c, (SELECT max(length(option_text)) FROM question_option o WHERE o.question_id = q.id AND NOT o.is_correct) d FROM question q WHERE response_format IN ('single_choice','choice_with_justification')) x"),
 ("ranking items are never displayed already in the correct order",
  "SELECT count(*) FROM question q WHERE response_format = 'ranking' AND (SELECT string_agg(correct_rank::text, ',' ORDER BY label) FROM question_option o WHERE o.question_id = q.id) = (SELECT string_agg(correct_rank::text, ',' ORDER BY correct_rank) FROM question_option o WHERE o.question_id = q.id)"),
 ("no competency columns on assessment tables (skills stay competency-free)",
  "SELECT count(*) FROM information_schema.columns WHERE table_name IN ('skill_level_descriptor','sub_topic','question_family','question','question_option','question_rubric','test_blueprint','test_blueprint_slot','ai_skill_version','assessment_attempt','question_exposure') AND column_name ILIKE '%competenc%'"),
]

SMOKE = """
BEGIN;
INSERT INTO person(employee_code, full_name) VALUES ('SMOKE-1', 'Smoke Test');
INSERT INTO assessment_attempt(person_id, skill_id, blueprint_id, level_tested)
  SELECT p.id, b.skill_id, b.id, b.level FROM person p, test_blueprint b WHERE p.employee_code = 'SMOKE-1' ORDER BY b.id LIMIT 1;
INSERT INTO question_exposure(attempt_id, person_id, question_id, slot_no, is_scored, selected_option_ids, score)
  SELECT a.id, a.person_id, q.id, 1, false, ARRAY[q.id || '-A'], 1
  FROM assessment_attempt a JOIN question q ON q.skill_id = a.skill_id AND q.level = a.level_tested
  ORDER BY q.id LIMIT 1;
SELECT count(*) FROM question_exposure;
ROLLBACK;
"""


def main():
    keep = '--keep' in sys.argv
    psql(['-c', f'DROP DATABASE IF EXISTS {DB}'], db='postgres')
    psql(['-c', f'CREATE DATABASE {DB}'], db='postgres')
    files = [os.path.join(PROJ, 'db_validation', 'ddl.sql'), os.path.join(PROJ, 'db_validation', 'load.sql'),
             os.path.join(HERE, 'schema.sql')] + sorted(glob.glob(os.path.join(HERE, 'sql', 'seed_*.sql')))
    for f in files:
        psql(['-f', f]); print('loaded', os.path.relpath(f, PROJ))
    print('\nRow counts:')
    counts = {}
    for t in ['ai_skill_version', 'skill_level_descriptor', 'sub_topic', 'question_family', 'question',
              'question_option', 'question_rubric', 'test_blueprint', 'test_blueprint_slot']:
        counts[t] = int(q(f'SELECT count(*) FROM {t}')); print(f'  {t:24s} {counts[t]}')
        jpath = os.path.join(HERE, 'json', t + '.json')
        if os.path.exists(jpath) and len(json.load(open(jpath))) != counts[t]:
            print(f'  !! JSON copy has a different row count for {t}')
    print('\nBy skill and level (questions):')
    print(q("SELECT skill_id, string_agg('L' || level || '=' || n, ' ' ORDER BY level) FROM (SELECT skill_id, level, count(*) n FROM question GROUP BY 1, 2) x GROUP BY 1 ORDER BY 1"))
    print('\nChecks:')
    failed = 0
    for name, sql in CHECKS:
        n = int(q(sql)); ok = n == 0; failed += (not ok)
        print(f'  [{"PASS" if ok else "FAIL"}] {name}' + ('' if ok else f'  ({n} problems)'))
    smoke = psql(['-tA', '-c', SMOKE]).split()
    ok = '1' in smoke; failed += (not ok)
    print(f'  [{"PASS" if ok else "FAIL"}] runtime tables accept a sample attempt + exposure (rolled back)')
    res = "ALL CHECKS PASSED" if failed == 0 else f"{failed} CHECK(S) FAILED"
    import datetime
    json.dump(dict(result=res, failed=failed, checks=len(CHECKS) + 1, counts=counts,
                   fact_recheck=int(q('SELECT count(*) FROM question WHERE needs_fact_recheck')),
                   at=datetime.datetime.now().strftime('%Y-%m-%d %H:%M')),
              open(os.path.join(HERE, 'last_validation.json'), 'w'), indent=1)
    if not keep:
        psql(['-c', f'DROP DATABASE {DB}'], db='postgres')
    print(f'\nRESULT: {res}')
    sys.exit(0 if failed == 0 else 1)


if __name__ == '__main__':
    main()
