# SkillHorizon: Assessment module brief (for Cursor)

Draft for Rahul to review, 16 Dec 2026. Planning only: no UI and no code. Based on `adaptive-engine-plan.md`, which stays unchanged. Skills stay competency-free; competencies attach only at job-role level, through competency variants.

This module runs the skill tests, works out the verified level for each skill, and finds the gaps. It hands the gaps to the learning path module (`learning_path_module_plan.md`).

---

## 1. Assumptions

1. The question bank is the seeded 50-skill bank in PostgreSQL: 10 questions per skill per level, with the existing `test_blueprint` for each skill and level.
2. The blueprints are: L1 8 questions in 10 min, L2 8 in 12, L3 7 in 14, L4 6 in 15, L5 4 (2 written) in 20 min. The pass mark is 70%, with at most one question per family.
3. "Adaptive" means adaptive **between levels**, not question by question. Each level is one fixed blueprint test.
4. One skill is tested at a time, and each sitting has at most 3 level tests.
5. The time limit for a sitting is 15 minutes, or 20 minutes if an L5 test is part of it.
6. Levels come only from this AI assessment. There is no manual review in the MVP.
7. The cool-down after a fail is 14 days, and it is the only hard block.
8. The bank tables from `assessment_data/schema.sql` are already loaded (Step 01).
9. The role, target and level tables from `db_validation/ddl.sql` already exist.

---

## 2. Open decisions for Rahul

1. **Time limit:** 15 minutes per sitting, extended to 20 if L5 is reached. OK?
2. **L5 grading:** the only AI used while a test runs is the grader skill, which marks L5 written answers. Should it stay as the one exception? The alternative is to leave L5 written answers unscored until graded later, which delays the result.
3. **Grader disagreement:** if the two grader runs disagree, should the answer count as the choice score only, or should it wait for a re-grade?
4. **Skills outside the 50:** show them as "not assessable" and leave them out of the Benchmark achieved check. OK?
5. **Retake shape:** a retake from the learning path tests only the step's target level (one level test). Or should it run a full adaptive sitting? Recommended: one level test.
6. **Very short sittings:** if time runs out and fewer than half the questions were answered, no verified level is stored and the person can restart. OK?
7. **Linking level tests:** this brief uses a new sitting table, `assessment_session` (see section 7). OK?

---

## 3. Module boundaries

### 3.1 What this module owns
1. Creating and running sittings and level tests.
2. Drawing questions, and applying the family and exposure rules.
3. Scoring, including asking the grader skill to mark L5 written answers.
4. Working out the verified level, writing it to `person_skill_level`, and keeping `employee_skill_progress` up to date.
5. Gap analysis and the Benchmark achieved check.
6. The cool-down.

### 3.2 What the learning path module owns
Paths, steps, lessons, lesson checks, lesson progress and the path log. It never writes verified levels.

### 3.3 Contract: assessment → learning path
1. **Gap list**, read from `employee_skill_progress`, one row per person and skill:
   - person_id, skill_id, assignment_id
   - target_level, verified_level, gap
   - is_core, choice_group_label
   - status: not_tested, at_target, gap, not_assessable
   - missed_sub_topic_ids
   - cooldown_until
   - last_session_id, updated_at
2. **Result notice** after every finished sitting or retake: person_id, skill_id, session_id, verified_level, passed (for retakes), missed_sub_topic_ids.

### 3.4 Contract: learning path → assessment
1. **Retake request:** person_id, skill_id, learning_path_step_id, level_to_test, requested_at.
2. The assessment module answers in one of two ways:
   - **accepted:** returns a session_id
   - **blocked:** returns the reason (cool_down, with cooldown_until; not_assessable; or a sitting already open)
3. When the retake ends, the assessment module sends the result notice (3.3, item 2). The learning path module then marks the step passed or regenerates it.

### 3.5 Rules between the modules
1. Only the assessment module writes `employee_skill_progress`, `person_skill_level`, `assessment_session`, `assessment_attempt` and `question_exposure`.
2. The learning path module only reads `employee_skill_progress`.
3. The two modules talk through these records and requests only. Neither one reads the other's internal tables.

---

## 4. Runtime flow

1. **Pending:** when an employee's role is assigned, create one `employee_skill_progress` row per role skill, with status `not_tested`.
2. **Not assessable:** if the skill has no active questions in the bank, set status `not_assessable` and stop for that skill.
3. **Cool-down check:** if `cooldown_until` is in the future, refuse to start and return the date.
4. **Start a sitting:** create an `assessment_session`. Choose the starting level: the last verified level if there is one, otherwise the role target.
5. **Draw questions** for the current level (section 5), and create one `assessment_attempt` row for this level test, linked to the sitting.
6. **Save answers** as they are given, in `question_exposure`.
7. **Score the level test** when it is submitted or its time runs out. It passes at 70% or more.
8. **Move:**
   - On a pass, go up one level, unless L5 was just passed.
   - On a fail, go down one level, unless L1 was just failed.
9. **Stop** when one of these happens:
   - a level is passed and the level above it is failed (the boundary)
   - L1 is failed, or L5 is passed
   - 3 level tests are done
   - the sitting time runs out
10. **Verified level:** combine the level test results with the weighted estimate and damping from `adaptive-engine-plan.md` section 2. The result is rounded down, and the person must have passed that level. If no level was passed, the verified level is 0.
11. **Store:**
    - Close the sitting.
    - Write `person_skill_level` with `source = 'assessment'`.
    - Update `employee_skill_progress`: verified level, gap, status, missed sub-topics, and `cooldown_until` if the sitting ended with a fail at the target.
12. **Gaps and benchmark:** gap = target − verified. Benchmark achieved turns on when every assessable Core skill is at or above target. "Pick any 1" groups count by their best option.
13. **Hand over:** the learning path module reads the gap rows.

**Retake flow:** a retake request arrives, the cool-down is checked, and one level test runs at the level asked for. A pass raises the verified level to that level. A fail sets `cooldown_until` to 14 days from now. Either way, a result notice goes back.

---

## 5. Question draw (random, no AI)

1. Use the active blueprint for the skill and level. Fill each slot from questions with the same skill, level and sub-topic, where `status = 'active'` and `is_scored = true`.
2. Pick at random among the questions that qualify.
3. **Family rule:** at most one question per `question_family_id` in a sitting. Today every question is its own family, so this only matters once the bank grows.
4. **Exposure rule:** avoid questions this person has seen before (`question_exposure`).
5. **Fact re-check:** prefer questions with `needs_fact_recheck = false`.
6. **Shared questions:** skip a question if the person saw a twin in another skill in the last 30 days. A twin means the same stem and the same code snippet.
7. **If the pool runs out:** use unseen questions first, then the ones seen longest ago, then questions from a neighbouring sub-topic at the same level. Never repeat a question inside one sitting. Mark the sitting "limited pool".
8. **No AI at runtime,** with one exception: the grader skill marks L5 written justifications (open decision 2).

---

## 6. Data flow

1. **Read:**
   - Roles: `employee_role_assignment`, `role_variant`, `role_skill`, `role_skill_target`, `variant_override`, `variant_extra_skill`.
   - Levels: `person_skill_level`.
   - Bank: `question`, `question_option`, `question_rubric`, `question_family`, `sub_topic`, `test_blueprint`, `test_blueprint_slot`, `ai_skill_version`.
2. **Write during a sitting:** `assessment_session`, `assessment_attempt`, `question_exposure`.
3. **Write at the end:** `person_skill_level` and `employee_skill_progress`.
4. **Shared out:** the learning path module reads `employee_skill_progress`.

---

## 7. AI responsibilities

| AI skill (SKILL.md) | Used here? | What it does |
|---|---|---|
| grader | Yes, the one runtime exception | Marks L5 written justifications against `question_rubric`. Two runs must agree. The score is 40% choice and 60% rubric. |
| result-explainer | Optional, after the result | Writes the plain-language explanation of a result. It never changes a score or level. |
| question-writer, level-checker, level-description-writer | No, at runtime | Used earlier to build the bank. |
| lesson-writer | No | Belongs to the learning path module. |

Everything else uses fixed rules and no AI: the draw, moving between levels, scoring choice questions, the verified level, gaps, the benchmark and the cool-down.

---

## 8. Database changes (only)

### 8.1 New table: `assessment_session` (attempt history, one row per sitting)
1. Key columns: id, person_id, skill_id, assignment_id.
2. kind: initial, retake.
3. start_level, learning_path_step_id (set for retakes).
4. started_at, ended_at, time_limit_seconds.
5. level_tests_count, estimate, verified_level.
6. status: in_progress, completed, abandoned.
7. limited_pool (true or false).

**How level tests are linked:** `assessment_attempt` already holds one level per attempt. Each level test stays one `assessment_attempt` row, and each row points to its sitting through a new nullable column, `assessment_attempt.session_id`. `question_exposure` stays as it is and links to the attempt.

### 8.2 New table: `employee_skill_progress` (one row per person and skill)
1. Key columns: person_id, skill_id (together the key), assignment_id.
2. target_level, verified_level, estimate, gap.
3. is_core.
4. status: not_tested, at_target, gap, not_assessable.
5. missed_sub_topic_ids.
6. last_session_id, last_assessed_at, cooldown_until, updated_at.

### 8.3 Changed table: `assessment_attempt`
1. Add `session_id` (nullable, links to `assessment_session`).
2. No other changes. Existing columns and outcomes stay as they are.

---

## 9. Build steps for Cursor (one at a time)

Each step: inspect the code first, share a short plan, wait for an OK, then check the result.

1. **Targets reader:** list one employee's role skills with target and Core/Secondary. Check: the values match the role catalog.
2. **Progress table:** add `employee_skill_progress` and fill one row per role skill, marking skills outside the 50 as `not_assessable`. Check: the row count equals the role skill count, and the flags are right.
3. **Session table:** add `assessment_session` and `assessment_attempt.session_id`. Check: a level test can be linked to a sitting.
4. **Question draw:** fill one blueprint with the family, exposure, fact-recheck and shared-question rules. Check: no repeats, and the right sub-topics.
5. **Level test scoring:** include partial credit and the L5 40/60 split with the grader. Check: known answers give the expected scores.
6. **Adaptive sitting:** starting level, pass goes up, fail goes down, and the stop rules. Check: scripted answer patterns follow the expected order of levels.
7. **Verified level:** the weighted estimate with damping. Check: both worked examples in `adaptive-engine-plan.md` section 2.4 come out as shown.
8. **Store results:** write `person_skill_level` and `employee_skill_progress`. Check: the rows are saved with source 'assessment'.
9. **Gaps and benchmark:** compute gaps and Benchmark achieved, leaving out `not_assessable` skills. Check: a sample employee gives the expected gap list.
10. **Cool-down:** block a new sitting or retake while `cooldown_until` is in the future. Check: a blocked request returns the date.
11. **Retake contract:** accept a retake request, run one level test, and send the result notice. Check: a pass and a fail each produce the right notice.
12. **Edge cases:** resume within 24 hours, abandon after 24 hours, pool fallback, and time-out. Check: one test case per edge case.