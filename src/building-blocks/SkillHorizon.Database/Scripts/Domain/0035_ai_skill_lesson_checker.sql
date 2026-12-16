ALTER TABLE skill_bank.ai_skill_version DROP CONSTRAINT IF EXISTS ck_ai_skill_code;
ALTER TABLE skill_bank.ai_skill_version ADD CONSTRAINT ck_ai_skill_code CHECK (
    ai_skill_code IN (
        'level-description-writer',
        'question-writer',
        'level-checker',
        'grader',
        'lesson-writer',
        'lesson-checker',
        'result-explainer'));