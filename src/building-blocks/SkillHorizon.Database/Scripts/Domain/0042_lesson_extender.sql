-- Lesson extender: shared extras, per-employee questions, UI preferences, where-next on lesson.

ALTER TABLE skill_bank.lesson
    ADD COLUMN IF NOT EXISTS where_next_json jsonb,
    ADD COLUMN IF NOT EXISTS where_next_status text,
    ADD CONSTRAINT ck_lesson_where_next_status
        CHECK (where_next_status IS NULL OR where_next_status IN ('live', 'failed'));

COMMENT ON COLUMN skill_bank.lesson.where_next_json IS 'Cached where_next payload (lesson-where-next-1.0); shared per skill and level.';
COMMENT ON COLUMN skill_bank.lesson.where_next_status IS 'null = not requested; live = cached; failed = last shape check failed.';

CREATE TABLE skill_bank.lesson_extra (
    id                          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    skill_id                    varchar(16) NOT NULL REFERENCES skill_language.skill (public_code) ON DELETE RESTRICT,
    level                       smallint NOT NULL,
    section_id                  text NOT NULL,
    extra_type                  text NOT NULL,
    content_json                jsonb NOT NULL,
    status                      text NOT NULL DEFAULT 'generating',
    generation_attempts         smallint NOT NULL DEFAULT 0,
    check_result                text NOT NULL DEFAULT 'pending',
    extender_ai_skill_version_id varchar(64) REFERENCES skill_bank.ai_skill_version (id),
    created_at                  timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_lesson_extra_level CHECK (level BETWEEN 1 AND 5),
    CONSTRAINT ck_lesson_extra_type CHECK (extra_type IN (
        'more_examples', 'explain_simpler', 'go_deeper', 'extra_exercise')),
    CONSTRAINT ck_lesson_extra_status CHECK (status IN ('generating', 'live', 'failed')),
    CONSTRAINT ck_lesson_extra_check CHECK (check_result IN ('pending', 'passed', 'failed')),
    CONSTRAINT ck_lesson_extra_generation_attempts CHECK (generation_attempts >= 0),
    CONSTRAINT uq_lesson_extra_key UNIQUE (skill_id, level, section_id, extra_type)
);
CREATE INDEX ix_lesson_extra_skill_level ON skill_bank.lesson_extra (skill_id, level);
COMMENT ON TABLE skill_bank.lesson_extra IS 'Cached Learn more extras; one live row per skill, level, section and type.';

CREATE TABLE skill_bank.lesson_question (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    employee_id     text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    skill_id        varchar(16) NOT NULL REFERENCES skill_language.skill (public_code) ON DELETE RESTRICT,
    level           smallint NOT NULL,
    section_id      text NOT NULL,
    question        text NOT NULL,
    answer_json     jsonb NOT NULL,
    created_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_lesson_question_level CHECK (level BETWEEN 1 AND 5)
);
CREATE INDEX ix_lesson_question_employee_day ON skill_bank.lesson_question (employee_id, created_at DESC);
COMMENT ON TABLE skill_bank.lesson_question IS 'Per-employee Ask about this section; not shared.';

CREATE TABLE skill_bank.employee_learning_preference (
    employee_id                         text PRIMARY KEY REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    lesson_reference_note_dismissed     boolean NOT NULL DEFAULT false,
    updated_at                          timestamptz NOT NULL DEFAULT now()
);
COMMENT ON TABLE skill_bank.employee_learning_preference IS 'Per-employee learning path UI prefs; does not affect progress or assessment.';

ALTER TABLE skill_bank.ai_skill_version DROP CONSTRAINT IF EXISTS ck_ai_skill_code;
ALTER TABLE skill_bank.ai_skill_version ADD CONSTRAINT ck_ai_skill_code CHECK (
    ai_skill_code IN (
        'level-description-writer',
        'question-writer',
        'level-checker',
        'grader',
        'lesson-writer',
        'lesson-checker',
        'lesson-extender',
        'result-explainer'));