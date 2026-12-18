-- One structured lesson per skill and target level (learning path content).

CREATE TABLE skill_bank.lesson (
    id                          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    skill_id                    varchar(16) NOT NULL REFERENCES skill_language.skill (public_code) ON DELETE RESTRICT,
    level                       smallint NOT NULL,
    descriptor_id               varchar(24) NOT NULL REFERENCES skill_bank.skill_level_descriptor (id) ON DELETE RESTRICT,
    intro_text                  text NOT NULL,
    content                     jsonb NOT NULL,
    status                      text NOT NULL DEFAULT 'draft',
    check_result                text NOT NULL DEFAULT 'pending',
    generation_attempts         smallint NOT NULL DEFAULT 0,
    ai_skill_version_id         varchar(64) REFERENCES skill_bank.ai_skill_version (id),
    checker_ai_skill_version_id varchar(64) REFERENCES skill_bank.ai_skill_version (id),
    created_at                  timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_lesson_level CHECK (level BETWEEN 1 AND 5),
    CONSTRAINT ck_lesson_status CHECK (status IN ('draft', 'live', 'fallback', 'retired')),
    CONSTRAINT ck_lesson_check CHECK (check_result IN ('pending', 'passed', 'failed')),
    CONSTRAINT ck_lesson_generation_attempts CHECK (generation_attempts >= 0)
);
CREATE INDEX ix_lesson_skill_level ON skill_bank.lesson (skill_id, level);
CREATE UNIQUE INDEX uq_lesson_one_live_per_skill_level
    ON skill_bank.lesson (skill_id, level)
    WHERE status = 'live';
COMMENT ON TABLE skill_bank.lesson IS 'Structured lesson for one skill level (intro + sub-topic sections in content JSON).';
COMMENT ON COLUMN skill_bank.lesson.content IS 'Sub-topic sections (explanation, example, exercise) per learning-path lesson writer schema.';

ALTER TABLE skill_bank.learning_path_step
    ADD CONSTRAINT fk_learning_path_step_lesson
    FOREIGN KEY (lesson_id) REFERENCES skill_bank.lesson (id) ON DELETE SET NULL;