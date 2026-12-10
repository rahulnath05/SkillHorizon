CREATE UNIQUE INDEX IF NOT EXISTS person_competency_one_employee_idx
    ON workforce.person_competency (employee_id);

CREATE TABLE workforce.person_supplemental_skill (
    employee_id text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    skill_id uuid NOT NULL REFERENCES taxonomy.skill (skill_id) ON DELETE CASCADE,
    skill_code text NOT NULL,
    note text,
    recorded_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (employee_id, skill_id)
);

CREATE INDEX person_supplemental_skill_employee_idx
    ON workforce.person_supplemental_skill (employee_id);