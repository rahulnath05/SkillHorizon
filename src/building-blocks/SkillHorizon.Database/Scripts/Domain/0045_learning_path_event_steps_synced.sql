ALTER TABLE skill_bank.learning_path_event DROP CONSTRAINT IF EXISTS ck_learning_path_event_type;
ALTER TABLE skill_bank.learning_path_event ADD CONSTRAINT ck_learning_path_event_type CHECK (event_type IN (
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
    'benchmark_changed'));