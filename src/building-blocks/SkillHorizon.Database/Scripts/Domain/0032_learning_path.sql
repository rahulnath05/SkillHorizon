-- Learning path header and steps (domain module; not progress.path benchmark dev paths).

CREATE TABLE skill_bank.learning_path (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    employee_id             text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    assignment_id           uuid REFERENCES job_roles.employee_role_assignment (assignment_id) ON DELETE SET NULL,
    kind                    text NOT NULL,
    status                  text NOT NULL DEFAULT 'active',
    started_at              timestamptz NOT NULL DEFAULT now(),
    benchmark_achieved_at   timestamptz,
    CONSTRAINT ck_learning_path_kind CHECK (kind IN ('role', 'own_choice')),
    CONSTRAINT ck_learning_path_status CHECK (status IN ('active', 'completed'))
);
CREATE INDEX ix_learning_path_employee ON skill_bank.learning_path (employee_id, started_at DESC);
COMMENT ON TABLE skill_bank.learning_path IS 'One employee learning path for a role assignment or self-chosen skills.';
COMMENT ON COLUMN skill_bank.learning_path.kind IS 'role = tied to employee_role_assignment; own_choice = employee-added skills.';

CREATE TABLE skill_bank.learning_path_step (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    learning_path_id        uuid NOT NULL REFERENCES skill_bank.learning_path (id) ON DELETE CASCADE,
    skill_id                varchar(16) NOT NULL REFERENCES skill_language.skill (public_code) ON DELETE RESTRICT,
    from_level              smallint NOT NULL,
    to_level                smallint NOT NULL,
    step_order              integer NOT NULL,
    lesson_id               uuid,
    status                  text NOT NULL DEFAULT 'open',
    retake_session_id       bigint REFERENCES skill_bank.assessment_session (id) ON DELETE SET NULL,
    focus_sub_topic_ids     text[] NOT NULL DEFAULT '{}',
    CONSTRAINT ck_learning_path_step_levels CHECK (
        from_level BETWEEN 0 AND 4 AND to_level BETWEEN 1 AND 5 AND to_level = from_level + 1),
    CONSTRAINT ck_learning_path_step_order CHECK (step_order > 0),
    CONSTRAINT ck_learning_path_step_status CHECK (status IN (
        'open',
        'in_progress',
        'done_by_employee',
        'retake_requested',
        'retake_waiting_cooldown',
        'passed'))
);
CREATE INDEX ix_learning_path_step_path_order ON skill_bank.learning_path_step (learning_path_id, step_order);
CREATE UNIQUE INDEX uq_learning_path_step_skill_jump ON skill_bank.learning_path_step (learning_path_id, skill_id, from_level, to_level);
COMMENT ON TABLE skill_bank.learning_path_step IS 'One level jump for one skill; steps are never locked, step_order is suggestive only.';
COMMENT ON COLUMN skill_bank.learning_path_step.lesson_id IS 'Lesson for to_level; FK added when lesson table exists.';

ALTER TABLE skill_bank.assessment_session
    ADD CONSTRAINT fk_session_learning_path_step
    FOREIGN KEY (learning_path_step_id) REFERENCES skill_bank.learning_path_step (id) ON DELETE SET NULL;

ALTER TABLE skill_bank.assessment_result_notice
    ADD CONSTRAINT fk_notice_learning_path_step
    FOREIGN KEY (learning_path_step_id) REFERENCES skill_bank.learning_path_step (id) ON DELETE SET NULL;