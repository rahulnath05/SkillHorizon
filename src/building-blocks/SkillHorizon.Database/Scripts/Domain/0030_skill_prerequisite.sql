-- Suggested skill order for learning paths (not a hard lock).

CREATE TABLE IF NOT EXISTS skill_bank.skill_prerequisite (
    skill_id                varchar(16) NOT NULL REFERENCES skill_language.skill (public_code) ON DELETE RESTRICT,
    prerequisite_skill_id   varchar(16) NOT NULL REFERENCES skill_language.skill (public_code) ON DELETE RESTRICT,
    note                    text NOT NULL,
    CONSTRAINT pk_skill_prerequisite PRIMARY KEY (skill_id, prerequisite_skill_id),
    CONSTRAINT ck_skill_prerequisite_not_self CHECK (skill_id <> prerequisite_skill_id)
);
CREATE INDEX IF NOT EXISTS ix_skill_prerequisite_prereq ON skill_bank.skill_prerequisite (prerequisite_skill_id);
COMMENT ON TABLE skill_bank.skill_prerequisite IS 'Hand-maintained suggested prerequisites between skills (learning path ordering only).';