#!/usr/bin/env python3
"""Builds the assessment seed files from content/<SKILL_ID>.py.

Usage:  python3 generator/build.py            (all content files present)
Resumable: each skill lives in its own content file; re-running rebuilds every output from scratch.
Outputs: sql/seed_*.sql, csv/<table>.csv, json/<table>.json, json/skills/<SKILL_ID>.json
"""
import csv, glob, importlib.util, json, os, random, re, sys
sys.dont_write_bytecode = True

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)                      # assessment_data/
PROJ = os.path.dirname(ROOT)                      # skillhorizon/
sys.path.insert(0, HERE)

LEVEL_NAMES = {1: 'Awareness', 2: 'Working', 3: 'Practitioner', 4: 'Advanced', 5: 'Authority'}
STYLE_BY_LEVEL = {1: {'recall'}, 2: {'apply'}, 3: {'analyse_debug'},
                  4: {'tradeoff_scenario', 'spot_the_flaw', 'ranking', 'multi_select'},
                  5: {'case_study', 'tradeoff_scenario', 'strategy_standards', 'multi_select', 'ranking'}}
SCORING = {'single_choice': 'exact', 'multi_select': 'partial_credit', 'ranking': 'pairwise_order',
           'choice_with_justification': 'choice_plus_rubric'}
# blueprint per level: (scored questions, time limit minutes, pass mark %)
BLUEPRINT = {1: (8, 10, 70), 2: (8, 12, 70), 3: (7, 14, 70), 4: (6, 15, 70), 5: (4, 20, 70)}
L5_JUSTIFY_SLOTS = 2
# ---- easy-to-change policy values (documented in README) ----
QUESTION_STATUS = 'active'        # starter bank is scored from day one
QUESTION_IS_SCORED = True
PILOT_ITEMS_PER_TEST = 0          # trial slots only make sense once new questions are added later
JUSTIFY_CHOICE_WEIGHT = 0.40      # L5 written questions: 40% choice ...
JUSTIFY_RUBRIC_WEIGHT = 0.60      # ... 60% rubric-graded justification
BANNED = re.compile(r'\b(all|none|both) of the above\b', re.I)

AI_SKILLS = [
    ('level-description-writer', 'Level-description writer', 'Drafts the L1-L5 descriptor and sub-topics for a skill.'),
    ('question-writer', 'Question writer', 'Writes bank questions against one level descriptor, one section per question type.'),
    ('level-checker', 'Level checker', 'Blind-checks the level of a question and re-solves its answer key.'),
    ('grader', 'Grader', 'Marks L5 written justifications against the rubric (two runs must agree).'),
    ('lesson-writer', 'Lesson writer', 'Writes learning-path lessons, kept separate from the scored bank.'),
    ('result-explainer', 'Result explainer', 'Explains a test result to the employee in plain language.'),
]
AI_VERSION = '1.0.0'
AI_RELEASED = '2026-12-16'
DESC_AI = 'level-description-writer@' + AI_VERSION
Q_AI = 'question-writer@' + AI_VERSION


def load_meta():
    tax = {r['id']: r for r in csv.DictReader(open(os.path.join(PROJ, 'taxonomy_v5.csv'), encoding='utf-8-sig'))}
    role_skills = {r['skill_id'] for r in csv.DictReader(open(os.path.join(PROJ, 'job_roles_catalog.csv'), encoding='utf-8-sig')) if r.get('skill_id')}
    return tax, role_skills


def load_content(path):
    import dsl
    dsl.DESCRIPTORS.clear(); dsl.QUESTIONS.clear()
    spec = importlib.util.spec_from_file_location('c_' + os.path.basename(path)[:-3].replace('-', '_'), path)
    mod = importlib.util.module_from_spec(spec); spec.loader.exec_module(mod)
    return mod.SKILL, dict(dsl.DESCRIPTORS), list(dsl.QUESTIONS)


def slug(s):
    return re.sub(r'[^a-z0-9]+', '_', s.lower()).strip('_')


def norm(s):
    return re.sub(r'\s+', ' ', s.lower()).strip()


def build_skill(sid, desc, qs, tax, errors):
    T = {k: [] for k in ['skill_level_descriptor', 'sub_topic', 'question_family', 'question',
                         'question_option', 'question_rubric', 'test_blueprint', 'test_blueprint_slot']}
    for lv in range(1, 6):
        if lv not in desc:
            errors.append(f'{sid}: missing descriptor L{lv}'); continue
        d = desc[lv]; did = f'{sid}-L{lv}'
        if not 4 <= len(d['subs']) <= 6: errors.append(f'{did}: needs 4-6 sub-topics, has {len(d["subs"])}')
        T['skill_level_descriptor'].append(dict(id=did, skill_id=sid, level=lv, level_name=LEVEL_NAMES[lv],
            what_they_know=d['know'], what_they_can_do=d['do'], independence=d['indep'], scope=d['scope'],
            out_of_scope=d['oos'], common_mistakes=d['mistakes'], version=1, status='draft',
            check_result='pending', ai_skill_version_id=DESC_AI))
        for i, (n, ds) in enumerate(d['subs'], 1):
            T['sub_topic'].append(dict(id=f'{did}-ST{i}', descriptor_id=did, skill_id=sid, level=lv,
                                       name=n, description=ds, sort_order=i))
    fam_ids = {}; counters = {lv: 0 for lv in range(1, 6)}
    for q in qs:
        lv = q['level']; counters[lv] += 1
        qid = f'{sid}-L{lv}-Q{counters[lv]:02d}'
        nsubs = len(desc.get(lv, {}).get('subs', []))
        if not 1 <= q['sub'] <= nsubs: errors.append(f'{qid}: bad sub-topic {q["sub"]}')
        stid = f'{sid}-L{lv}-ST{q["sub"]}'
        if q['style'] not in STYLE_BY_LEVEL[lv]: errors.append(f'{qid}: style {q["style"]} not allowed at L{lv}')
        fk = (lv, q['k'])
        if fk not in fam_ids:
            fid = f'{sid}-L{lv}-F{len([1 for x in fam_ids if x[0] == lv]) + 1:02d}'
            fam_ids[fk] = fid
            T['question_family'].append(dict(id=fid, skill_id=sid, level=lv, sub_topic_id=stid, idea=q['k']))
        fid = fam_ids[fk]
        opts = list(q['opts']); random.Random(qid).shuffle(opts)
        if q['fmt'] == 'ranking' and [o['rank'] for o in opts] == sorted(o['rank'] for o in opts):
            opts = opts[1:] + opts[:1]   # never display a ranking item already in the right order
        fmt = q['fmt']
        ncorrect = sum(o['correct'] for o in opts)
        if fmt in ('single_choice', 'choice_with_justification') and (ncorrect != 1 or len(opts) != 4):
            errors.append(f'{qid}: single choice needs 4 options with 1 correct')
        if fmt == 'multi_select' and not (ncorrect >= 2 and len(opts) - ncorrect >= 1 and 5 <= len(opts) <= 6):
            errors.append(f'{qid}: multi-select needs 5-6 options, 2+ correct, 1+ wrong')
        if fmt == 'ranking' and not 4 <= len(opts) <= 5: errors.append(f'{qid}: ranking needs 4-5 items')
        texts = [q['stem']] + [o['text'] for o in opts]
        if any(BANNED.search(t) for t in texts): errors.append(f'{qid}: uses "of the above"')
        if len({norm(o['text']) for o in opts}) != len(opts): errors.append(f'{qid}: duplicate option text')
        x = q['x'] or next((o['why'] for o in q['opts'] if o['correct']), q['opts'][0]['why'])
        T['question'].append(dict(id=qid, skill_id=sid, level=lv, sub_topic_id=stid, question_family_id=fid,
            question_style=q['style'], response_format=fmt, stem=q['stem'], code_snippet=q['code'],
            snippet_language=q['lang'], explanation=x, difficulty_estimate=round(float(q['d']), 2),
            estimated_seconds=int(q['s']), scoring_rule=SCORING[fmt], status=QUESTION_STATUS, is_scored=QUESTION_IS_SCORED, needs_fact_recheck=bool(q.get('fact')),
            source='ai_generated', ai_skill_version_id=Q_AI, blind_check_result='pending',
            answer_key_check_result='pending', version=1))
        for i, o in enumerate(opts):
            lab = 'ABCDEF'[i]
            T['question_option'].append(dict(id=f'{qid}-{lab}', question_id=qid, label=lab, option_text=o['text'],
                is_correct=o['correct'], correct_rank=o['rank'], explanation=o['why']))
        if fmt == 'choice_with_justification':
            rb = q.get('rubric') or []
            if len(rb) < 3: errors.append(f'{qid}: rubric needs 3+ criteria')
            for i, r in enumerate(rb, 1):
                T['question_rubric'].append(dict(id=f'{qid}-R{i}', question_id=qid, criterion_no=i,
                    criterion=r['criterion'], max_points=r['pts'], full_credit=r['full'], partial_credit=r['partial'],
                    no_credit=r['none'], example_strong=q.get('strong') if i == 1 else None,
                    example_weak=q.get('weak') if i == 1 else None))
    # blueprints
    for lv in range(1, 6):
        if lv not in desc: continue
        n, mins, pm = BLUEPRINT[lv]; bid = f'{sid}-L{lv}-BP1'
        lvq = [q for q in T['question'] if q['level'] == lv]
        if len(lvq) < n: errors.append(f'{sid}-L{lv}: only {len(lvq)} questions, blueprint needs {n}')
        fams = {}
        for q in lvq: fams.setdefault(q['sub_topic_id'], set()).add(q['question_family_id'])
        subs = [f'{sid}-L{lv}-ST{i}' for i in range(1, len(desc[lv]['subs']) + 1)]
        for s in subs:
            if s not in fams: errors.append(f'{s}: no questions for this sub-topic')
        alloc = {s: 0 for s in subs if s in fams}
        left = n
        while left > 0:
            cand = [s for s in alloc if alloc[s] < len(fams[s])]
            if not cand: errors.append(f'{bid}: not enough families to fill {n} slots'); break
            s = min(cand, key=lambda s: (alloc[s], -len(fams[s]), s)); alloc[s] += 1; left -= 1
        T['test_blueprint'].append(dict(id=bid, skill_id=sid, level=lv, version=1, question_count=n,
            time_limit_seconds=mins * 60, pass_mark_percent=pm, max_per_family=1, pilot_items_per_test=PILOT_ITEMS_PER_TEST,
            justify_choice_weight=JUSTIFY_CHOICE_WEIGHT, justify_rubric_weight=JUSTIFY_RUBRIC_WEIGHT,
            step_down_on_fail=(lv > 1), is_active=True))
        slot = 0; justify_left = L5_JUSTIFY_SLOTS if lv == 5 else 0
        for s in subs:
            for _ in range(alloc.get(s, 0)):
                slot += 1; fmt = None
                if justify_left and any(q['sub_topic_id'] == s and q['response_format'] == 'choice_with_justification' for q in lvq):
                    fmt = 'choice_with_justification'; justify_left -= 1
                T['test_blueprint_slot'].append(dict(blueprint_id=bid, slot_no=slot, sub_topic_id=s,
                                                     response_format=fmt, weight=1))
        if justify_left: errors.append(f'{bid}: could not place {justify_left} justification slots')
    for lv in range(1, 6):
        c = sum(1 for q in T['question'] if q['level'] == lv)
        if c < 10: errors.append(f'{sid}-L{lv}: {c} questions (<10)')
    return T


TABLE_ORDER = ['skill_level_descriptor', 'sub_topic', 'question_family', 'question', 'question_option',
               'question_rubric', 'test_blueprint', 'test_blueprint_slot']


def sql_val(v):
    if v is None: return 'NULL'
    if isinstance(v, bool): return 'true' if v else 'false'
    if isinstance(v, (int, float)): return repr(v)
    if isinstance(v, list): return 'ARRAY[' + ','.join(sql_val(x) for x in v) + ']::text[]'
    return "'" + str(v).replace("'", "''") + "'"


def inserts(table, rows, chunk=50):
    if not rows: return ''
    cols = list(rows[0].keys()); out = []
    for i in range(0, len(rows), chunk):
        vals = ',\n'.join('(' + ','.join(sql_val(r[c]) for c in cols) + ')' for r in rows[i:i + chunk])
        out.append(f'INSERT INTO {table} ({",".join(cols)}) VALUES\n{vals};\n')
    return ''.join(out)


def main():
    tax, role_skills = load_meta()
    files = sorted(glob.glob(os.path.join(ROOT, 'content', '*.py')))
    errors = []; all_t = {t: [] for t in TABLE_ORDER}; by_area = {}; per_skill = {}
    for f in files:
        sid, desc, qs = load_content(f)
        if sid not in tax: errors.append(f'{sid}: not in taxonomy_v5'); continue
        if sid not in role_skills: errors.append(f'{sid}: not one of the role skills')
        T = build_skill(sid, desc, qs, tax, errors)
        area = tax[sid]['area']; by_area.setdefault(area, {t: [] for t in TABLE_ORDER})
        for t in TABLE_ORDER:
            all_t[t] += T[t]; by_area[area][t] += T[t]
        per_skill[sid] = dict(skill_id=sid, skill=tax[sid]['skill'], technology_area=area,
                              skill_group=tax[sid]['skill_group'], definition=tax[sid]['definition'], **T)
    # global duplicate-stem check
    seen = {}
    for q in all_t['question']:
        key = (q['skill_id'], norm(q['stem'] + (q['code_snippet'] or '')))
        if key in seen: errors.append(f'{q["id"]}: duplicate stem of {seen[key]}')
        seen[key] = q['id']
    if errors:
        print('BUILD FAILED:'); [print('  -', e) for e in errors]; sys.exit(1)

    for d in ('sql', 'csv', 'json', 'json/skills'): os.makedirs(os.path.join(ROOT, d), exist_ok=True)
    for old in glob.glob(os.path.join(ROOT, 'sql', 'seed_*.sql')): os.remove(old)
    ai_rows = [dict(id=f'{c}@{AI_VERSION}', ai_skill_code=c, version=AI_VERSION, name=n, purpose=p,
                    skill_md_path=f'ai_skills/{c}/SKILL.md', released_on=AI_RELEASED, is_current=True)
               for c, n, p in AI_SKILLS]
    hdr = '-- Generated by generator/build.py. Do not edit by hand; edit content/<SKILL_ID>.py and rebuild.\n'
    with open(os.path.join(ROOT, 'sql', 'seed_00_ai_skill_version.sql'), 'w') as fh:
        fh.write(hdr + 'BEGIN;\n' + inserts('ai_skill_version', ai_rows) + 'COMMIT;\n')
    manifest = []
    for i, area in enumerate(sorted(by_area), 1):
        name = f'seed_{i:02d}_{slug(area)}.sql'
        with open(os.path.join(ROOT, 'sql', name), 'w') as fh:
            fh.write(hdr + f'-- Technology area: {area}\nBEGIN;\n')
            for t in TABLE_ORDER: fh.write(inserts(t, by_area[area][t]))
            fh.write('COMMIT;\n')
        manifest.append(dict(file=name, area=area, **{t: len(by_area[area][t]) for t in TABLE_ORDER}))
    all_t = {'ai_skill_version': ai_rows, **all_t}
    for t, rows in all_t.items():
        with open(os.path.join(ROOT, 'csv', t + '.csv'), 'w', newline='') as fh:
            if rows:
                w = csv.DictWriter(fh, fieldnames=list(rows[0].keys())); w.writeheader()
                for r in rows:
                    w.writerow({k: ('{' + ','.join('"' + x.replace('"', '\\"') + '"' for x in v) + '}') if isinstance(v, list) else v for k, v in r.items()})
        json.dump(rows, open(os.path.join(ROOT, 'json', t + '.json'), 'w'), indent=1, ensure_ascii=False)
    for sid, data in per_skill.items():
        json.dump(data, open(os.path.join(ROOT, 'json', 'skills', sid + '.json'), 'w'), indent=1, ensure_ascii=False)
    json.dump(manifest, open(os.path.join(ROOT, 'sql', 'manifest.json'), 'w'), indent=1)
    print('BUILD OK:', len(per_skill), 'skills')
    for t, rows in all_t.items(): print(f'  {t}: {len(rows)}')
    # answer position balance
    from collections import Counter
    c = Counter(o['label'] for o in all_t['question_option'] if o['is_correct'])
    print('  correct-answer label spread:', dict(sorted(c.items())))
    ops = {}
    for o in all_t['question_option']: ops.setdefault(o['question_id'], []).append(o)
    single = [q for q in all_t['question'] if q['response_format'] in ('single_choice', 'choice_with_justification')]
    longest = sum(1 for q in single if len(next(o for o in ops[q['id']] if o['is_correct'])['option_text']) >
                  max(len(o['option_text']) for o in ops[q['id']] if not o['is_correct']))
    if single:
        print(f'  length cue: correct option is the longest in {longest}/{len(single)} single-answer items ({100 * longest // len(single)}%; target <= 40%)')


if __name__ == '__main__':
    main()
