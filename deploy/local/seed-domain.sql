INSERT INTO workforce.person (
    employee_id, legal_entity_id, country_code, manager_employee_id, employment_status,
    personal_learning_assigned, display_name, projected_at, email)
VALUES
    ('person-multi', 'LE-LOCAL', 'ZZ', NULL, 'active', true, 'Multi workspace', now(), 'person-multi@local'),
    ('person-single', 'LE-LOCAL', 'ZZ', NULL, 'active', true, 'Priya Sharma', now(), 'person-single@local'),
    ('person-unmapped', 'LE-OTHER', 'ZZ', NULL, 'active', false, 'Unmapped grant', now(), 'person-unmapped@local'),
    ('person-nogrant', 'LE-LOCAL', 'ZZ', NULL, 'active', true, 'No grant', now(), 'person-nogrant@local'),
    ('person-ld', 'LE-LOCAL', 'ZZ', NULL, 'active', false, 'L&D operator', now(), 'person-ld@local'),
    ('person-lead', 'LE-LOCAL', 'ZZ', NULL, 'active', false, 'Competency lead', now(), 'person-lead@local'),
    ('person-admin', 'LE-LOCAL', 'ZZ', NULL, 'active', false, 'Platform admin (legacy)', now(), 'person-admin@local')
ON CONFLICT (employee_id) DO UPDATE
SET email = EXCLUDED.email,
    display_name = EXCLUDED.display_name,
    legal_entity_id = EXCLUDED.legal_entity_id,
    personal_learning_assigned = EXCLUDED.personal_learning_assigned;

INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)
VALUES
    ('11111111-1111-1111-1111-111111111111', 'person-multi', 'employee', now()),
    ('22222222-2222-2222-2222-222222222222', 'person-multi', 'people_manager', now()),
    ('33333333-3333-3333-3333-333333333333', 'person-single', 'employee', now()),
    ('44444444-4444-4444-4444-444444444444', 'person-ld', 'learning_and_development', now()),
    ('55555555-5555-5555-5555-555555555555', 'person-lead', 'competency_lead', now()),
    ('66666666-6666-6666-6666-666666666666', 'person-admin', 'platform_admin', now()),
    ('77777777-7777-7777-7777-777777777777', 'admin', 'platform_admin', now())
ON CONFLICT (subject_id, workspace) DO NOTHING;

INSERT INTO access.practice_scope (subject_id, practice_code, granted_at)
VALUES ('person-lead', 'data', now())
ON CONFLICT (subject_id, practice_code) DO NOTHING;
