-- People manager team: membership history, skill profile, and assignment notes.
-- Tags, overdue, and readiness are derived from these rows.

CREATE TABLE workforce.person_team_membership (
    membership_id uuid PRIMARY KEY,
    employee_id text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    manager_employee_id text NOT NULL REFERENCES workforce.person (employee_id),
    from_date date NOT NULL,
    to_date date,
    CONSTRAINT team_membership_dates CHECK (to_date IS NULL OR to_date >= from_date)
);

CREATE UNIQUE INDEX team_membership_one_open
    ON workforce.person_team_membership (employee_id) WHERE to_date IS NULL;
CREATE INDEX team_membership_manager_idx
    ON workforce.person_team_membership (manager_employee_id, to_date);

INSERT INTO workforce.person_team_membership (membership_id, employee_id, manager_employee_id, from_date)
SELECT gen_random_uuid(), employee_id, manager_employee_id, COALESCE(projected_at::date, CURRENT_DATE)
FROM workforce.person
WHERE manager_employee_id IS NOT NULL
  AND btrim(manager_employee_id) <> ''
  AND manager_employee_id <> employee_id
  AND NOT EXISTS (
      SELECT 1 FROM workforce.person_team_membership AS membership
      WHERE membership.employee_id = person.employee_id AND membership.to_date IS NULL);

CREATE TABLE job_roles.skill_profile (
    employee_id text PRIMARY KEY REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    status text NOT NULL DEFAULT 'not_started',
    completed_at timestamptz,
    last_reminder_at timestamptz,
    CONSTRAINT skill_profile_status_known CHECK (status IN ('not_started', 'in_progress', 'done'))
);

CREATE TABLE job_roles.employee_skill (
    employee_id text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    skill_id uuid NOT NULL REFERENCES skill_language.skill (skill_id) ON DELETE RESTRICT,
    self_level smallint NOT NULL,
    manager_level smallint,
    status text NOT NULL DEFAULT 'pending',
    adjusted_reason text,
    reviewed_by text,
    reviewed_at timestamptz,
    PRIMARY KEY (employee_id, skill_id),
    CONSTRAINT employee_skill_levels CHECK (
        self_level BETWEEN 0 AND 5 AND (manager_level IS NULL OR manager_level BETWEEN 0 AND 5)),
    CONSTRAINT employee_skill_status_known CHECK (status IN ('pending', 'confirmed', 'adjusted')),
    CONSTRAINT employee_skill_review CHECK (
        status = 'pending' OR (manager_level IS NOT NULL AND reviewed_by IS NOT NULL)),
    CONSTRAINT employee_skill_reason CHECK (status <> 'adjusted' OR coalesce(btrim(adjusted_reason), '') <> '')
);

ALTER TABLE job_roles.employee_role_assignment
    ADD COLUMN is_provisional boolean NOT NULL DEFAULT false,
    ADD COLUMN change_reason text,
    ADD COLUMN end_reason text,
    ADD COLUMN seen_version_id uuid REFERENCES job_roles.variant_version (variant_version_id);

ALTER TABLE job_roles.employee_role_assignment
    ADD CONSTRAINT assignment_end_reason_known CHECK (
        end_reason IS NULL OR end_reason IN ('changed', 'moved_out', 'role_retired'));

UPDATE job_roles.employee_role_assignment AS assignment
SET seen_version_id = variant.active_version_id
FROM job_roles.role_variant AS variant
WHERE assignment.variant_id = variant.variant_id
  AND assignment.seen_version_id IS NULL
  AND variant.active_version_id IS NOT NULL
  AND assignment.effective_to IS NULL;

CREATE TABLE job_roles.missing_role_flag (
    flag_id uuid PRIMARY KEY,
    employee_id text REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    competency_id uuid NOT NULL REFERENCES skill_language.competency (competency_id),
    raised_by text NOT NULL REFERENCES workforce.person (employee_id),
    note text NOT NULL,
    status text NOT NULL DEFAULT 'open',
    created_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT missing_role_note CHECK (btrim(note) <> ''),
    CONSTRAINT missing_role_status_known CHECK (status IN ('open', 'acknowledged', 'closed'))
);

CREATE INDEX missing_role_flag_competency_idx ON job_roles.missing_role_flag (competency_id, created_at DESC);

CREATE TABLE job_roles.designation_level (
    designation_code text PRIMARY KEY REFERENCES workforce.designation (designation_code),
    level_code text NOT NULL,
    CONSTRAINT designation_level_known CHECK (level_code IN ('Junior', 'Mid', 'Senior', 'Lead', 'Principal'))
);

INSERT INTO job_roles.designation_level (designation_code, level_code) VALUES
    ('associate', 'Junior'),
    ('senior-associate', 'Mid'),
    ('manager', 'Senior'),
    ('senior-manager', 'Lead'),
    ('director', 'Principal'),
    ('partner', 'Principal')
ON CONFLICT (designation_code) DO NOTHING;
