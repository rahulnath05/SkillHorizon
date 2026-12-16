# Authoring guide: assessment content files

How to add a skill to the SkillHorizon starter question bank so any agent or person can continue the build.

## Workflow (one skill at a time, one technology area at a time)
1. Pick the next unwritten skill from **PROGRESS.md** (generated from skill_worklist.json). Area, group, aliases, definition and role max target are in skill_worklist.json.
2. Write content/<SKILL_ID>.py with the DSL (generator/dsl.py). Copy the shape of content/DBS-001.py or content/SEP-031.py.
3. Check answer-length balance and short explanations:
   python3 generator/cue_report.py -v <SKILL_ID>
   Aim for "correct longest" <= 40% and zero ">1.5x" items for each skill. Zero "explanations under 5 chars".
4. Build: python3 generator/build.py (it refuses to build if a structural rule fails and lists why).
5. After each skill or area: python3 validate.py (temporary PostgreSQL 17 on port 5544; it writes last_validation.json), then python3 generator/progress.py.

Postgres for validation, if not running:
/usr/lib/postgresql/17/bin/pg_ctl -D /tmp/sh_pg -o "-p 5544 -k /tmp" -l /tmp/sh_pg.log start

## Required shape per skill (all five levels, 10+ questions each)
| Level | Styles allowed | Usual mix |
|---|---|---|
| L1 | recall | 10 S |
| L2 | apply | 10 S |
| L3 | analyse_debug (use code= snippets where natural) | 10 S |
| L4 | tradeoff_scenario, spot_the_flaw, ranking (R), multi_select (M) | 3 tradeoff S, 2 spot S, 2 R, 3 M |
| L5 | case_study / tradeoff_scenario J items, strategy_standards S, M, R | 5 J, 3 S, 2 M |

- Each level: L(level, know=, do=, indep=, scope=, oos=, mistakes=[>=2], subs=[4-6 (name, description)]). Every sub-topic needs at least one question.
- S and J: exactly 4 options, the FIRST is correct (the build shuffles). M: 5-6 options, >=2 correct, >=1 wrong. R: 4-5 items in correct order.
- k= is the family idea; give each question its own k within a level (a blueprint draws at most one per family).
- fact=True for answers that depend on facts that can change: licensing/editions, prices, renamed or retired products, defaults, limits, error codes, version support dates, preview features.
- J needs rubric=[(criterion, points, full, partial, none) x3], strong= and weak= example answers.

## Quality rules that the checks enforce
- No "all/none/both of the above". No duplicate option text in a question. No stem may repeat anywhere in the bank (unique per skill, and do not reuse stems across skills).
- Every option has a why-explanation of at least 5 characters. Never write "No." as an explanation; say why the option is wrong.
- Answer-length cue: the correct option must not be more than 1.5x longer than every distractor, and should be the longest option in at most 40% of single-answer items. Keep correct options short and put detail in the explanation; write distractors as full, plausible statements.
- No external URLs, no real secrets (use obviously fake EXAMPLE values), no outside LLM APIs.
- Technology-specific content only: real commands, real error messages, real settings.

## Tooling pitfalls
- When writing a content file from a TypeScript String.raw template, do not put backticks in the Python content (they end the template). Avoid backtick-quoted identifiers or add them in a second step.
- Snippets go in code= as a Python string with \n for new lines.
