-- Adaptive skill assessment runtime (sittings, per-employee progress). Bank content is 0027.

CREATE TABLE skill_bank.assessment_session (
    id                      bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    employee_id             text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    skill_id                varchar(16) NOT NULL REFERENCES skill_language.skill (public_code) ON DELETE RESTRICT,
    assignment_id           uuid REFERENCES job_roles.employee_role_assignment (assignment_id) ON DELETE SET NULL,
    kind                    text NOT NULL DEFAULT 'initial',
    start_level             smallint NOT NULL,
    learning_path_step_id   uuid,
    started_at              timestamptz NOT NULL DEFAULT now(),
    ended_at                timestamptz,
    time_limit_seconds      integer,
    level_tests_count       smallint NOT NULL DEFAULT 0,
    verified_level          smallint,
    status                  text NOT NULL DEFAULT 'in_progress',
    limited_pool            boolean NOT NULL DEFAULT false,
    CONSTRAINT ck_session_kind CHECK (kind IN ('initial', 'retake')),
    CONSTRAINT ck_session_start_level CHECK (start_level BETWEEN 1 AND 5),
    CONSTRAINT ck_session_verified CHECK (verified_level IS NULL OR verified_level BETWEEN 0 AND 5),
    CONSTRAINT ck_session_status CHECK (status IN ('in_progress', 'completed', 'abandoned')),
    CONSTRAINT ck_session_level_tests CHECK (level_tests_count BETWEEN 0 AND 3)
);
CREATE INDEX ix_session_employee_skill ON skill_bank.assessment_session (employee_id, skill_id, started_at DESC);
CREATE INDEX ix_session_open ON skill_bank.assessment_session (employee_id, skill_id) WHERE status = 'in_progress';
COMMENT ON TABLE skill_bank.assessment_session IS 'One adaptive sitting for one employee and skill (up to three level tests).';

ALTER TABLE skill_bank.assessment_attempt
    ADD COLUMN session_id bigint REFERENCES skill_bank.assessment_session (id) ON DELETE SET NULL;
CREATE INDEX ix_attempt_session ON skill_bank.assessment_attempt (session_id) WHERE session_id IS NOT NULL;

CREATE TABLE skill_bank.employee_skill_progress (
    employee_id             text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    skill_id                varchar(16) NOT NULL REFERENCES skill_language.skill (public_code) ON DELETE RESTRICT,
    assignment_id           uuid REFERENCES job_roles.employee_role_assignment (assignment_id) ON DELETE SET NULL,
    target_level            smallint NOT NULL,
    verified_level          smallint NOT NULL DEFAULT 0,
    gap                     smallint NOT NULL DEFAULT 0,
    is_core                 boolean NOT NULL DEFAULT true,
    choice_group_label      text,
    status                  text NOT NULL DEFAULT 'not_tested',
    missed_sub_topic_ids    text[] NOT NULL DEFAULT '{}',
    last_session_id         bigint REFERENCES skill_bank.assessment_session (id) ON DELETE SET NULL,
    last_assessed_at        timestamptz,
    cooldown_until          timestamptz,
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_employee_skill_progress PRIMARY KEY (employee_id, skill_id),
    CONSTRAINT ck_progress_target CHECK (target_level BETWEEN 1 AND 5),
    CONSTRAINT ck_progress_verified CHECK (verified_level BETWEEN 0 AND 5),
    CONSTRAINT ck_progress_gap CHECK (gap >= 0),
    CONSTRAINT ck_progress_status CHECK (status IN ('not_tested', 'at_target', 'gap', 'not_assessable'))
);
CREATE INDEX ix_progress_employee ON skill_bank.employee_skill_progress (employee_id);
CREATE INDEX ix_progress_cooldown ON skill_bank.employee_skill_progress (employee_id, skill_id) WHERE cooldown_until IS NOT NULL;
COMMENT ON TABLE skill_bank.employee_skill_progress IS 'Latest assessment state per employee and skill (not per assignment).';

ALTER TABLE skill_bank.question_exposure
    ADD COLUMN grading_status text NOT NULL DEFAULT 'not_applicable';
ALTER TABLE skill_bank.question_exposure
    ADD CONSTRAINT ck_exposure_grading_status CHECK (grading_status IN ('not_applicable', 'pending', 'scored'));
COMMENT ON COLUMN skill_bank.question_exposure.grading_status IS 'L5 justifications: pending until IL5JustificationGrader runs; choice-only items stay not_applicable.';