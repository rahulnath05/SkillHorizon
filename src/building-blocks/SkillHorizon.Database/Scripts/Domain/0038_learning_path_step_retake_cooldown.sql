ALTER TABLE skill_bank.learning_path_step
    ADD COLUMN IF NOT EXISTS retake_cooldown_until timestamptz;
COMMENT ON COLUMN skill_bank.learning_path_step.retake_cooldown_until IS 'When a retake request was blocked by assessment cool-down, the earliest allowed retake time.';