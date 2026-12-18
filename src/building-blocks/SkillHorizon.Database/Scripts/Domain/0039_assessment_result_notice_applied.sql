ALTER TABLE skill_bank.assessment_result_notice
    ADD COLUMN IF NOT EXISTS learning_path_applied_at timestamptz;
COMMENT ON COLUMN skill_bank.assessment_result_notice.learning_path_applied_at IS 'When the learning path module applied this notice to learning_path_step.';