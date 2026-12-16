DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM skill_language.skill WHERE public_code = 'PRG-015') THEN
        INSERT INTO skill_bank.ai_skill_version (id, ai_skill_code, version, name, purpose, skill_md_path, released_on, is_current)
        VALUES (
            'lesson-checker@1.0.0',
            'lesson-checker',
            '1.0.0',
            'Lesson checker',
            'Checks learning-path lesson JSON before employees see it.',
            'ai_skills/learning-path/learning-path-lesson-checker.md',
            '2026-12-16',
            true)
        ON CONFLICT (id) DO NOTHING;
    END IF;
END $$;