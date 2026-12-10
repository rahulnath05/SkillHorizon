-- Line managers in the demo hold both employee and people_manager (ADR-011 entry screen).
UPDATE workforce.person
SET personal_learning_assigned = true
WHERE employee_id LIKE 'mgr-%';

DELETE FROM workforce.management_relationship;
INSERT INTO workforce.management_relationship (manager_employee_id, report_employee_id)
SELECT manager_employee_id, employee_id FROM workforce.person
WHERE manager_employee_id IS NOT NULL AND btrim(manager_employee_id) <> '' AND manager_employee_id <> employee_id;

INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)
SELECT gen_random_uuid(), person.employee_id, 'employee', now()
FROM workforce.person AS person
WHERE person.employment_status = 'active' AND person.personal_learning_assigned AND person.employee_id <> 'admin'
ON CONFLICT (subject_id, workspace) DO NOTHING;

DELETE FROM access.workspace_grant AS grant_row
WHERE grant_row.workspace = 'people_manager'
  AND EXISTS (
    SELECT 1 FROM access.workspace_grant AS lead_grant
    WHERE lead_grant.subject_id = grant_row.subject_id
      AND lead_grant.workspace = 'competency_lead');

INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)
SELECT gen_random_uuid(), manager.employee_id, 'people_manager', now()
FROM workforce.person AS manager
WHERE manager.employment_status = 'active'
  AND NOT EXISTS (
    SELECT 1 FROM access.workspace_grant AS lead_grant
    WHERE lead_grant.subject_id = manager.employee_id
      AND lead_grant.workspace = 'competency_lead')
  AND EXISTS (
    SELECT 1 FROM workforce.management_relationship AS link
    JOIN workforce.person AS report ON report.employee_id = link.report_employee_id
    WHERE link.manager_employee_id = manager.employee_id AND report.employment_status = 'active')
ON CONFLICT (subject_id, workspace) DO NOTHING;