ALTER TABLE workforce.person
    ADD COLUMN email text;

CREATE UNIQUE INDEX workforce_person_email_lower_idx
    ON workforce.person (lower(btrim(email)))
    WHERE email IS NOT NULL;

CREATE TABLE workforce.person_competency (
    employee_id text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    competency_id uuid NOT NULL REFERENCES taxonomy.competency (competency_id) ON DELETE CASCADE,
    PRIMARY KEY (employee_id, competency_id)
);

INSERT INTO taxonomy.practice (practice_id, code, display_name)
SELECT gen_random_uuid(), 'organization', 'Organization'
WHERE NOT EXISTS (
    SELECT 1 FROM taxonomy.practice WHERE code = 'organization');

INSERT INTO workforce.person (
    employee_id, legal_entity_id, country_code, manager_employee_id, employment_status,
    personal_learning_assigned, display_name, projected_at, email)
SELECT
    'admin', 'LE-LOCAL', 'ZZ', NULL, 'active', false, 'Admin', now(), 'admin'
WHERE NOT EXISTS (
    SELECT 1 FROM workforce.person WHERE employee_id = 'admin');

INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)
SELECT gen_random_uuid(), 'admin', 'platform_admin', now()
WHERE EXISTS (SELECT 1 FROM workforce.person WHERE employee_id = 'admin')
  AND NOT EXISTS (
      SELECT 1 FROM access.workspace_grant
      WHERE subject_id = 'admin' AND workspace = 'platform_admin');