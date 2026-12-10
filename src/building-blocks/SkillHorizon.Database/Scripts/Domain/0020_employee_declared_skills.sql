ALTER TABLE workforce.person_supplemental_skill RENAME TO person_declared_skill;
ALTER INDEX workforce.person_supplemental_skill_employee_idx RENAME TO person_declared_skill_employee_idx;

ALTER TABLE workforce.person_declared_skill
    ADD COLUMN proficiency_rank smallint NOT NULL DEFAULT 1,
    ADD CONSTRAINT person_declared_skill_rank_known CHECK (proficiency_rank BETWEEN 1 AND 5);

ALTER TABLE workforce.person_declared_skill
    ALTER COLUMN proficiency_rank DROP DEFAULT;