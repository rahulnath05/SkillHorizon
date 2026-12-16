# SkillHorizon: Learning path module brief (for Cursor)

Draft for Rahul to review, 16 Dec 2026. Planning only: no UI and no code. Based on `adaptive-engine-plan.md`, and on the approved learning path in research section 5A. Skills stay competency-free; competencies attach only at job-role level, through competency variants.

This module turns the assessment module's gaps into a learning path with lessons, in a suggested order, and asks the assessment module for retakes.

---

## 1. Assumptions

1. The assessment module (`assessment_module_plan.md`) has already stored verified levels and gaps in `employee_skill_progress`.
2. The path is built at runtime from the gaps: gap = target level − verified level, for each role skill.
3. The path climbs one level at a time. Each step is one level jump, for example L2→L3.
4. There is **one lesson per gap level**: each step links one lesson for its target level, and that lesson covers all the sub-topics of that level.
5. Prerequisite order comes from a short hand-made list, for example SQL before DAX. It is a **suggested order only**.
6. Content is text, code and exercises only.
7. Role skills are suggested first. The employee can also pick other skills at any time (decided 16 Dec).
8. No appraisal date drives the path.
9. The employee decides when a step is complete. Unfinished lessons only trigger a warning.
10. The cool-down is enforced by the assessment module, and it is the only hard block.

### Flexibility (decided by Rahul, 16 Dec 2026)
1. Nothing in the path is locked. There is no "locked" step.
2. The gap order and the prerequisite order are suggestions only.
3. Employees can open any step or lesson, in any order, including a higher level before a lower one.
4. Employees can leave any lesson or step and come back later. Progress is saved.
5. Employees can mark any step done whenever they like. If lessons are unfinished, they get a gentle warning, but it never blocks.
6. Practice questions and weekly hours are optional extras and never block anything.
7. The only hard block is the assessment cool-down after a fail, and it only delays a retake.

---

## 2. Open decisions for Rahul

**Decided by Rahul (16 Dec 2026): flexibility.** Nothing in the path is locked. The gap order and prerequisite order are suggestions only. Employees can open any step or lesson in any order, leave and come back, and mark steps done whenever they like, with a gentle warning for unfinished lessons. Practice questions and weekly hours are optional extras that never block anything. The only hard block is the assessment cool-down after a fail.

**Still open:**

1. **Runtime vs pre-written lessons:**
   - Section 5A, which you approved, said lessons are written ahead of time by the lesson writer and reused.
   - This brief says lessons are generated at runtime.
   - **Recommended:** generate a lesson the first time it is needed for a skill and level, check it, save it, and reuse it for everyone after that. This keeps runtime generation but avoids paying for and re-checking the same lesson again and again.
   - The other option is a lesson made for each employee, using their missed sub-topics. That is more personal, but costs more and is harder to review.
2. **Decided (16 Dec): practice questions from 5A** are kept as an optional extra. They are 2 to 3 questions per lesson, written by the lesson writer and kept separate from the test bank, and they never block anything.
3. **Decided (16 Dec): weekly hours from 5A** are kept as an optional extra: a weekly plan with an expected finish date. They never block anything.
4. **Lesson retry limit:** if the level checker fails a lesson, regenerate it, up to 2 retries (3 tries in total). OK?
5. **Fallback when all tries fail:** show a simple lesson built straight from the level description and sub-topic text, with no AI. Mark it for later regeneration. OK?
6. **Level checker scope:** the level checker SKILL.md was written to check questions. It needs a lesson-checking section, or a small separate checker. Which do you prefer?
7. **Prerequisite list:** who writes and maintains the hand-made list? Recommended: L&D, starting with a few obvious pairs.
8. **Missed sub-topics:** if lessons are shared (decision 1), the missed sub-topics only change the order of sub-topics inside the lesson for that employee. OK?

---

## 3. Module boundaries

### 3.1 What this module owns
1. Reading gaps and building the path, with a suggested order.
2. Steps, one per level jump.
3. Lessons: generating, checking, caching and regenerating them.
4. Lesson and step progress.
5. The employee's "step done" action and its warning.
6. Sending retake requests and handling the results.
7. The path log.

### 3.2 What the assessment module owns
Tests, scoring, verified levels, `employee_skill_progress`, gaps, Benchmark achieved and the cool-down.

### 3.3 Contract: assessment → learning path
1. **Gap list** from `employee_skill_progress`: person_id, skill_id, assignment_id, target_level, verified_level, gap, is_core, choice_group_label, status (not_tested, at_target, gap, not_assessable), missed_sub_topic_ids, cooldown_until, last_session_id, updated_at.
2. **Result notice** after a retake: person_id, skill_id, session_id, verified_level, passed, missed_sub_topic_ids.

### 3.4 Contract: learning path → assessment
1. **Retake request:** person_id, skill_id, learning_path_step_id, level_to_test, requested_at.
2. The assessment module replies **accepted** (with a session_id) or **blocked** (cool_down with cooldown_until, not_assessable, or sitting already open).
3. This module never writes verified levels. It only updates its own steps from the result notice.

### 3.5 Rules between the modules
1. This module only reads `employee_skill_progress`.
2. The modules talk through these records and requests only.

---

## 4. Runtime flow

1. **Read gaps:** take the rows with status `gap`. Skip `not_assessable` and `not_tested` rows.
2. **Suggest an order for the skills** (a suggestion only; the employee can pick any skill or step):
   1. Core before Secondary.
   2. Prerequisites before the skills that build on them, using the hand-made list.
   3. Bigger gaps first.
3. **Make steps:** split each gap into one step per level jump. Verified L1 and target L3 gives L1→L2, then L2→L3. Each step has one lesson for its target level.
4. **Get the lesson for a step:**
   1. If a checked lesson for this skill and level is cached, use it.
   2. Otherwise the lesson writer generates it (section 6).
   3. The level checker checks it. If it fails, regenerate, up to the retry limit. If every try fails, use the fallback.
   4. Save a passed lesson for reuse.
5. **Study:** the employee opens any step or lesson, in any order, and can leave and come back later. Each lesson has the intro, then each sub-topic with its explanation, example and exercise. Missed sub-topics are suggested first. Practice questions are optional.
6. **Step done:** the employee can mark any step done whenever they like. If lessons or exercises are unfinished, they get a gentle warning, but it never blocks.
7. **Retake request:** send a retake request for the step's target level.
   - If blocked by the cool-down, keep the step waiting and record the date.
8. **Result:**
   - **Pass:** mark the step passed. Other steps are already open, so nothing needs unlocking. If it was the last step for the skill, the skill is done.
   - **Fail:** reopen the step. Put the newly missed sub-topics first, and log "regenerated".
9. **Benchmark:** when the assessment module reports that every Core skill is at target, Benchmark achieved turns on. The employee can then add other skills.

---

## 5. Data flow

1. **Read:** `employee_skill_progress` (gaps), `skill_level_descriptor` and `sub_topic` (lesson input), `ai_skill_version` (which AI skill version was used), and the prerequisite list.
2. **Write:** `learning_path`, `learning_path_step`, `lesson`, `lesson_progress`, `learning_path_event`, plus the optional extras `practice_item`, `practice_item_option` and `weekly_plan`.
3. **Send:** retake requests to the assessment module.
4. **Receive:** result notices, which update the steps.

---

## 6. AI responsibilities

| AI skill (SKILL.md) | Used here? | What it does |
|---|---|---|
| lesson-writer (`lesson-writer@1.0.0`) | Yes | Turns the level description and sub-topics for one skill and level into a structured lesson: an intro, then each sub-topic with an explanation, an example and an exercise. It also writes the optional practice questions, separate from the test bank. |
| level-checker | Yes | Checks each lesson before it is shown: correct facts, right level, all sub-topics covered, and the structure complete. A failed lesson is regenerated. |
| grader | No | Used only by the assessment module, for L5 written answers. |
| result-explainer | No | Belongs to the assessment side. |

**Where the AI skill files live:** `ai_skills/learning-path/learning-path-lesson-writer.md` and `ai_skills/learning-path/learning-path-lesson-checker.md`, with a sample lesson in `ai_skills/learning-path/learning-path-lesson-example-sql-L3.json`. We write them ourselves; Cursor does not generate them. Cursor's code only loads them.

No AI is used for suggesting the order of gaps, applying prerequisites, making steps, tracking progress, the "step done" action, retake requests or the fallback lesson.

---

## 7. Database changes (only)

The 5A tables are reused, not duplicated. Changes are listed where the new lesson shape needs them.

1. **`learning_path`** (5A, reused): id, person_id, assignment_id, kind (role or own choice), status, started_at, benchmark_achieved_at.
2. **`learning_path_step`** (5A, reused): id, learning_path_id, skill_id, from_level, to_level, step_order, lesson_id, status (open, in progress, done by employee, retake requested, retake waiting for cool-down, passed), retake_session_id, focus_sub_topic_ids.
   - Change: add `lesson_id`, because there is one lesson per step.
   - Change: remove the "locked" status. No step is ever locked. `step_order` is the suggested order only.
   - Change: `retake_attempt_id` becomes `retake_session_id`, pointing to the assessment module's `assessment_session`.
3. **`lesson`** (5A, changed): id, skill_id, level, descriptor_id, intro_text, content (the sub-topic sections, each with an explanation, an example and an exercise), status (draft, live, fallback, retired), check_result, generation_attempts, ai_skill_version_id, checker_ai_skill_version_id, created_at.
   - Change: 5A had one lesson per sub-topic. Now there is one lesson per skill and level, so `sub_topic_id` moves inside `content`.
   - Add a unique rule: one live lesson per skill and level (unless lessons are personalised, open decision 1).
4. **`practice_item`** and **`practice_item_option`** (5A, optional extra): `practice_item` links to `lesson_id`.
5. **`lesson_progress`** (5A, reused): id, person_id, learning_path_step_id, lesson_id, status, sections_done, exercises_done, practice_score (optional), completed_at.
6. **`weekly_plan`** (5A, optional extra): Columns: id, learning_path_id, person_id, hours_per_week, week_start, planned_step_ids, expected_finish_date, updated_at.
7. **`learning_path_event`** (path log, add-only): id, person_id, learning_path_id, learning_path_step_id, event_type (created, lesson generated, lesson check failed, fallback used, step done, warning shown, retake requested, retake blocked, retake passed, retake failed, regenerated, benchmark changed), details, created_at.
8. **Prerequisite list:** a small new table, `skill_prerequisite`, with skill_id, prerequisite_skill_id and note. It could also be a config file; Cursor can propose which.

---

## 8. Build steps for Cursor (one at a time)

Each step: inspect the code first, share a short plan, wait for an OK, then check the result.

1. **Gap reader:** read the `gap` rows from `employee_skill_progress`. Check: a sample employee gives the expected gaps.
2. **Prerequisite list:** add `skill_prerequisite` with a few pairs. Check: the pairs load.
3. **Path tables:** add `learning_path` and `learning_path_step`. Check: the tables exist with the listed columns.
4. **Path generation:** suggest an order for the skills and split gaps into level steps. Check: a gap from L1 to L3 gives two steps, and every step is open.
5. **Lesson table:** add or change `lesson` for one lesson per skill and level. Check: only one live lesson per skill and level.
6. **Lesson generation:** the lesson writer makes a lesson from the descriptor and sub-topics. Check: it has an intro and every sub-topic with an explanation, example and exercise.
7. **Lesson check and retry:** the level checker checks the lesson, it is regenerated on a fail up to the limit, then the fallback is used. Check: a forced failure ends in the fallback and is logged.
8. **Lesson cache:** reuse a saved lesson for the next employee. Check: no second generation happens.
9. **Progress:** add `lesson_progress`. Check: finishing sections updates the step progress.
10. **Step done:** the employee's "step done" action, with a warning if lessons are unfinished. Check: the warning appears, and the step can still be marked done.
11. **Retake request:** send the request and handle accepted or blocked. Check: a cool-down block stores the date.
12. **Results:** handle pass and fail notices. Check: a pass marks the step passed, and a fail reopens the step with missed sub-topics first.
13. **Path log:** add `learning_path_event`. Check: each change writes one event.
14. **Optional extras:** practice questions and the weekly plan. Check: skipping them never blocks a step or a retake request.
