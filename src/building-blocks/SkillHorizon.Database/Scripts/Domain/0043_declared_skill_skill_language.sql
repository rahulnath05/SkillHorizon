-- Declared employee skills reference the active skill-language catalogue (not legacy taxonomy.skill).
ALTER TABLE workforce.person_declared_skill
    DROP CONSTRAINT IF EXISTS person_supplemental_skill_skill_id_fkey;

ALTER TABLE workforce.person_declared_skill
    DROP CONSTRAINT IF EXISTS person_declared_skill_skill_id_fkey;

UPDATE workforce.person_declared_skill AS declared
SET skill_id = mapped.skill_id,
    skill_code = mapped.public_code
FROM skill_language.skill AS mapped
WHERE mapped.public_code = declared.skill_code
   OR mapped.skill_id = declared.skill_id;

DELETE FROM workforce.person_declared_skill AS declared
WHERE NOT EXISTS (SELECT 1 FROM skill_language.skill AS mapped WHERE mapped.skill_id = declared.skill_id);

ALTER TABLE workforce.person_declared_skill
    ADD CONSTRAINT person_declared_skill_skill_id_fkey
    FOREIGN KEY (skill_id) REFERENCES skill_language.skill (skill_id) ON DELETE CASCADE;