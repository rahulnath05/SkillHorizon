-- Step 3 briefly added FKs from assessment rows to learning_path_step; retakes can reference
-- steps that tests insert without a full path. Drop those constraints (idempotent).
ALTER TABLE skill_bank.assessment_session
    DROP CONSTRAINT IF EXISTS fk_session_learning_path_step;

ALTER TABLE skill_bank.assessment_result_notice
    DROP CONSTRAINT IF EXISTS fk_notice_learning_path_step;