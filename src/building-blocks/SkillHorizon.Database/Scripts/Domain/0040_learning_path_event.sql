CREATE TABLE skill_bank.learning_path_event (
    id                      bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    employee_id             text REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    learning_path_id        uuid REFERENCES skill_bank.learning_path (id) ON DELETE CASCADE,
    learning_path_step_id   uuid REFERENCES skill_bank.learning_path_step (id) ON DELETE SET NULL,
    event_type              text NOT NULL,
    details                 jsonb NOT NULL DEFAULT '{}',
    created_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_learning_path_event_type CHECK (event_type IN (
        'created',
        'lesson_generated',
        'lesson_check_failed',
        'fallback_used',
        'step_done',
        'warning_shown',
        'retake_requested',
        'retake_blocked',
        'retake_passed',
        'retake_failed',
        'regenerated',
        'steps_synced',
        'benchmark_changed'))
);
CREATE INDEX ix_learning_path_event_path_created ON skill_bank.learning_path_event (learning_path_id, created_at DESC);
CREATE INDEX ix_learning_path_event_step_created ON skill_bank.learning_path_event (learning_path_step_id, created_at DESC)
    WHERE learning_path_step_id IS NOT NULL;
COMMENT ON TABLE skill_bank.learning_path_event IS 'Add-only audit log for learning path lifecycle changes.';