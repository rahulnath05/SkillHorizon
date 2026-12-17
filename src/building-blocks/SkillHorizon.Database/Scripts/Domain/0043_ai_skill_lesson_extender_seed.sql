DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM skill_language.skill WHERE public_code = 'PRG-015') THEN
        INSERT INTO skill_bank.ai_skill_version (id, ai_skill_code, version, name, purpose, skill_md_path, released_on, is_current)
        VALUES (
            'lesson-extender@1.0.0',
            'learning-path-lesson-extender',
            '1.0.0',
            'Lesson extender',
            'Optional lesson extras, section Q&A and where-to-learn-next for the learning path.',
            'docs/plans/learning-path/learning-path-lesson-extender.md',
            '2026-12-17',
            true)
        ON CONFLICT (id) DO NOTHING;
    END IF;
END $$;