CREATE TABLE skill_bank.lesson_progress (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    employee_id             text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    learning_path_step_id   uuid NOT NULL REFERENCES skill_bank.learning_path_step (id) ON DELETE CASCADE,
    lesson_id               uuid NOT NULL REFERENCES skill_bank.lesson (id) ON DELETE RESTRICT,
    status                  text NOT NULL DEFAULT 'in_progress',
    sections_done           text[] NOT NULL DEFAULT '{}',
    exercises_done          text[] NOT NULL DEFAULT '{}',
    practice_score          smallint,
    completed_at            timestamptz,
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_lesson_progress_employee_step UNIQUE (employee_id, learning_path_step_id),
    CONSTRAINT ck_lesson_progress_status CHECK (status IN ('not_started', 'in_progress', 'completed'))
);
CREATE INDEX ix_lesson_progress_step ON skill_bank.lesson_progress (learning_path_step_id);
COMMENT ON TABLE skill_bank.lesson_progress IS 'Per-employee study progress on one path step''s lesson.';
COMMENT ON COLUMN skill_bank.lesson_progress.sections_done IS 'Sub-topic ids whose explanation/example section the employee finished.';
COMMENT ON COLUMN skill_bank.lesson_progress.exercises_done IS 'Sub-topic ids whose hands-on exercise the employee finished.';