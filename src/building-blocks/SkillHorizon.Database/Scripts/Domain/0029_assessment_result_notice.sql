-- Hand-off records for the learning path module after a sitting or retake completes.

CREATE TABLE skill_bank.assessment_result_notice (
    id                      bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    employee_id             text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    skill_id                varchar(16) NOT NULL REFERENCES skill_language.skill (public_code) ON DELETE RESTRICT,
    session_id              bigint NOT NULL REFERENCES skill_bank.assessment_session (id) ON DELETE CASCADE,
    learning_path_step_id   uuid,
    verified_level          smallint NOT NULL,
    passed                  boolean,
    missed_sub_topic_ids    text[] NOT NULL DEFAULT '{}',
    created_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_notice_verified CHECK (verified_level BETWEEN 0 AND 5),
    CONSTRAINT uq_notice_session UNIQUE (session_id)
);
CREATE INDEX ix_notice_employee_created ON skill_bank.assessment_result_notice (employee_id, created_at DESC);
COMMENT ON TABLE skill_bank.assessment_result_notice IS 'Result hand-off to learning path (one row per completed session).';
COMMENT ON COLUMN skill_bank.assessment_result_notice.passed IS 'Set for retake sessions: whether the single level test passed.';