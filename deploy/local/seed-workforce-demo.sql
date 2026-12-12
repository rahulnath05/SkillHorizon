-- Demo workforce: 4 competencies x 20 employees, 4 leads, 5 L&D operators

INSERT INTO taxonomy.practice (practice_id, code, display_name)
SELECT 'a0000000-0000-0000-0000-000000000001'::uuid, 'organization', 'Organization'
WHERE NOT EXISTS (SELECT 1 FROM taxonomy.practice WHERE code = 'organization');

DO $$
DECLARE org_practice uuid;
BEGIN
  SELECT practice_id INTO org_practice FROM taxonomy.practice WHERE code = 'organization' LIMIT 1;
  INSERT INTO taxonomy.competency (competency_id, practice_id, code, display_name) VALUES ('c1111111-1111-1111-1111-111111111101'::uuid, org_practice, 'data-analytics', 'Data & Analytics') ON CONFLICT (code) DO UPDATE SET display_name = EXCLUDED.display_name;
  INSERT INTO taxonomy.competency (competency_id, practice_id, code, display_name) VALUES ('c1111111-1111-1111-1111-111111111102'::uuid, org_practice, 'apptech', 'Apptech') ON CONFLICT (code) DO UPDATE SET display_name = EXCLUDED.display_name;
  INSERT INTO taxonomy.competency (competency_id, practice_id, code, display_name) VALUES ('c1111111-1111-1111-1111-111111111103'::uuid, org_practice, 'microsoft', 'Microsoft') ON CONFLICT (code) DO UPDATE SET display_name = EXCLUDED.display_name;
  INSERT INTO taxonomy.competency (competency_id, practice_id, code, display_name) VALUES ('c1111111-1111-1111-1111-111111111104'::uuid, org_practice, 'emerging-tech', 'Emerging Tech') ON CONFLICT (code) DO UPDATE SET display_name = EXCLUDED.display_name;
END $$;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('lead-data-analytics', 'LE-LOCAL', 'IN', NULL, 'active', false, 'Data & Analytics Lead', now(), 'lead-data-analytics@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, personal_learning_assigned = false, manager_employee_id = NULL;
UPDATE workforce.person SET designation_code = 'partner', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-partner') WHERE employee_id = 'lead-data-analytics';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('lead-data-analytics', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;
INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), 'lead-data-analytics', 'competency_lead', now()) ON CONFLICT (subject_id, workspace) DO NOTHING;
INSERT INTO access.practice_scope (subject_id, practice_code, granted_at) VALUES ('lead-data-analytics', 'data-analytics', now()) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('lead-apptech', 'LE-LOCAL', 'IN', NULL, 'active', false, 'Apptech Lead', now(), 'lead-apptech@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, personal_learning_assigned = false, manager_employee_id = NULL;
UPDATE workforce.person SET designation_code = 'partner', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-partner') WHERE employee_id = 'lead-apptech';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('lead-apptech', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;
INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), 'lead-apptech', 'competency_lead', now()) ON CONFLICT (subject_id, workspace) DO NOTHING;
INSERT INTO access.practice_scope (subject_id, practice_code, granted_at) VALUES ('lead-apptech', 'apptech', now()) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('lead-microsoft', 'LE-LOCAL', 'IN', NULL, 'active', false, 'Microsoft Lead', now(), 'lead-microsoft@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, personal_learning_assigned = false, manager_employee_id = NULL;
UPDATE workforce.person SET designation_code = 'partner', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-partner') WHERE employee_id = 'lead-microsoft';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('lead-microsoft', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;
INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), 'lead-microsoft', 'competency_lead', now()) ON CONFLICT (subject_id, workspace) DO NOTHING;
INSERT INTO access.practice_scope (subject_id, practice_code, granted_at) VALUES ('lead-microsoft', 'microsoft', now()) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('lead-emerging-tech', 'LE-LOCAL', 'IN', NULL, 'active', false, 'Emerging Tech Lead', now(), 'lead-emerging-tech@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, personal_learning_assigned = false, manager_employee_id = NULL;
UPDATE workforce.person SET designation_code = 'partner', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-partner') WHERE employee_id = 'lead-emerging-tech';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('lead-emerging-tech', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;
INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), 'lead-emerging-tech', 'competency_lead', now()) ON CONFLICT (subject_id, workspace) DO NOTHING;
INSERT INTO access.practice_scope (subject_id, practice_code, granted_at) VALUES ('lead-emerging-tech', 'emerging-tech', now()) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('mgr-data-analytics', 'LE-LOCAL', 'IN', NULL, 'active', true, 'Data & Analytics People manager', now(), 'mgr-data-analytics@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-manager') WHERE employee_id = 'mgr-data-analytics';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('mgr-data-analytics', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('mgr-apptech', 'LE-LOCAL', 'IN', NULL, 'active', true, 'Apptech People manager', now(), 'mgr-apptech@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-manager') WHERE employee_id = 'mgr-apptech';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('mgr-apptech', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('mgr-microsoft', 'LE-LOCAL', 'IN', NULL, 'active', true, 'Microsoft People manager', now(), 'mgr-microsoft@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-manager') WHERE employee_id = 'mgr-microsoft';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('mgr-microsoft', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('mgr-emerging-tech', 'LE-LOCAL', 'IN', NULL, 'active', true, 'Emerging Tech People manager', now(), 'mgr-emerging-tech@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-manager') WHERE employee_id = 'mgr-emerging-tech';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('mgr-emerging-tech', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ld-1', 'LE-LOCAL', 'IN', NULL, 'active', false, 'L&D Operator 1', now(), 'ld-1@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, personal_learning_assigned = false;
INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), 'ld-1', 'learning_and_development', now()) ON CONFLICT (subject_id, workspace) DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ld-2', 'LE-LOCAL', 'IN', NULL, 'active', false, 'L&D Operator 2', now(), 'ld-2@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, personal_learning_assigned = false;
INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), 'ld-2', 'learning_and_development', now()) ON CONFLICT (subject_id, workspace) DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ld-3', 'LE-LOCAL', 'IN', NULL, 'active', false, 'L&D Operator 3', now(), 'ld-3@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, personal_learning_assigned = false;
INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), 'ld-3', 'learning_and_development', now()) ON CONFLICT (subject_id, workspace) DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ld-4', 'LE-LOCAL', 'IN', NULL, 'active', false, 'L&D Operator 4', now(), 'ld-4@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, personal_learning_assigned = false;
INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), 'ld-4', 'learning_and_development', now()) ON CONFLICT (subject_id, workspace) DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ld-5', 'LE-LOCAL', 'IN', NULL, 'active', false, 'L&D Operator 5', now(), 'ld-5@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, personal_learning_assigned = false;
INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), 'ld-5', 'learning_and_development', now()) ON CONFLICT (subject_id, workspace) DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-01', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 01', now(), 'da-01@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-associate') WHERE employee_id = 'da-01';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-01', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-02', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 02', now(), 'da-02@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-associate') WHERE employee_id = 'da-02';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-02', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-03', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 03', now(), 'da-03@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-associate') WHERE employee_id = 'da-03';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-03', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-04', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 04', now(), 'da-04@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-associate') WHERE employee_id = 'da-04';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-04', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-05', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 05', now(), 'da-05@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-senior-associate') WHERE employee_id = 'da-05';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-05', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-06', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 06', now(), 'da-06@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-senior-associate') WHERE employee_id = 'da-06';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-06', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-07', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 07', now(), 'da-07@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-senior-associate') WHERE employee_id = 'da-07';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-07', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-08', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 08', now(), 'da-08@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-senior-associate') WHERE employee_id = 'da-08';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-08', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-09', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 09', now(), 'da-09@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-manager') WHERE employee_id = 'da-09';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-09', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-10', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 10', now(), 'da-10@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-manager') WHERE employee_id = 'da-10';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-10', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-11', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 11', now(), 'da-11@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-manager') WHERE employee_id = 'da-11';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-11', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-12', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 12', now(), 'da-12@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-manager') WHERE employee_id = 'da-12';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-12', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-13', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 13', now(), 'da-13@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-senior-manager') WHERE employee_id = 'da-13';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-13', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-14', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 14', now(), 'da-14@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-senior-manager') WHERE employee_id = 'da-14';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-14', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-15', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 15', now(), 'da-15@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-senior-manager') WHERE employee_id = 'da-15';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-15', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-16', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 16', now(), 'da-16@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-senior-manager') WHERE employee_id = 'da-16';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-16', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-17', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 17', now(), 'da-17@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'director', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-director') WHERE employee_id = 'da-17';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-17', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-18', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 18', now(), 'da-18@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'director', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-director') WHERE employee_id = 'da-18';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-18', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-19', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 19', now(), 'da-19@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'director', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-director') WHERE employee_id = 'da-19';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-19', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('da-20', 'LE-LOCAL', 'IN', 'mgr-data-analytics', 'active', true, 'Data & Analytics 20', now(), 'da-20@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'director', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'data-analytics-director') WHERE employee_id = 'da-20';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('da-20', (SELECT competency_id FROM taxonomy.competency WHERE code = 'data-analytics')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-01', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 01', now(), 'at-01@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-associate') WHERE employee_id = 'at-01';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-01', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-02', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 02', now(), 'at-02@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-associate') WHERE employee_id = 'at-02';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-02', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-03', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 03', now(), 'at-03@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-associate') WHERE employee_id = 'at-03';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-03', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-04', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 04', now(), 'at-04@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-associate') WHERE employee_id = 'at-04';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-04', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-05', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 05', now(), 'at-05@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-senior-associate') WHERE employee_id = 'at-05';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-05', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-06', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 06', now(), 'at-06@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-senior-associate') WHERE employee_id = 'at-06';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-06', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-07', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 07', now(), 'at-07@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-senior-associate') WHERE employee_id = 'at-07';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-07', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-08', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 08', now(), 'at-08@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-senior-associate') WHERE employee_id = 'at-08';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-08', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-09', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 09', now(), 'at-09@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-manager') WHERE employee_id = 'at-09';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-09', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-10', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 10', now(), 'at-10@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-manager') WHERE employee_id = 'at-10';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-10', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-11', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 11', now(), 'at-11@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-manager') WHERE employee_id = 'at-11';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-11', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-12', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 12', now(), 'at-12@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-manager') WHERE employee_id = 'at-12';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-12', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-13', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 13', now(), 'at-13@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-senior-manager') WHERE employee_id = 'at-13';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-13', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-14', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 14', now(), 'at-14@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-senior-manager') WHERE employee_id = 'at-14';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-14', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-15', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 15', now(), 'at-15@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-senior-manager') WHERE employee_id = 'at-15';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-15', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-16', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 16', now(), 'at-16@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-senior-manager') WHERE employee_id = 'at-16';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-16', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-17', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 17', now(), 'at-17@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'director', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-director') WHERE employee_id = 'at-17';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-17', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-18', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 18', now(), 'at-18@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'director', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-director') WHERE employee_id = 'at-18';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-18', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-19', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 19', now(), 'at-19@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'director', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-director') WHERE employee_id = 'at-19';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-19', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('at-20', 'LE-LOCAL', 'IN', 'mgr-apptech', 'active', true, 'Apptech 20', now(), 'at-20@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'director', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'apptech-director') WHERE employee_id = 'at-20';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('at-20', (SELECT competency_id FROM taxonomy.competency WHERE code = 'apptech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-01', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 01', now(), 'ms-01@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-associate') WHERE employee_id = 'ms-01';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-01', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-02', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 02', now(), 'ms-02@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-associate') WHERE employee_id = 'ms-02';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-02', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-03', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 03', now(), 'ms-03@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-associate') WHERE employee_id = 'ms-03';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-03', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-04', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 04', now(), 'ms-04@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-associate') WHERE employee_id = 'ms-04';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-04', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-05', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 05', now(), 'ms-05@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-senior-associate') WHERE employee_id = 'ms-05';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-05', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-06', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 06', now(), 'ms-06@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-senior-associate') WHERE employee_id = 'ms-06';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-06', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-07', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 07', now(), 'ms-07@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-senior-associate') WHERE employee_id = 'ms-07';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-07', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-08', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 08', now(), 'ms-08@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-senior-associate') WHERE employee_id = 'ms-08';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-08', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-09', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 09', now(), 'ms-09@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-manager') WHERE employee_id = 'ms-09';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-09', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-10', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 10', now(), 'ms-10@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-manager') WHERE employee_id = 'ms-10';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-10', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-11', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 11', now(), 'ms-11@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-manager') WHERE employee_id = 'ms-11';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-11', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-12', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 12', now(), 'ms-12@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-manager') WHERE employee_id = 'ms-12';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-12', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-13', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 13', now(), 'ms-13@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-senior-manager') WHERE employee_id = 'ms-13';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-13', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-14', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 14', now(), 'ms-14@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-senior-manager') WHERE employee_id = 'ms-14';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-14', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-15', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 15', now(), 'ms-15@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-senior-manager') WHERE employee_id = 'ms-15';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-15', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-16', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 16', now(), 'ms-16@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-senior-manager') WHERE employee_id = 'ms-16';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-16', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-17', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 17', now(), 'ms-17@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'director', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-director') WHERE employee_id = 'ms-17';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-17', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-18', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 18', now(), 'ms-18@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'director', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-director') WHERE employee_id = 'ms-18';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-18', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-19', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 19', now(), 'ms-19@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'director', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-director') WHERE employee_id = 'ms-19';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-19', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('ms-20', 'LE-LOCAL', 'IN', 'mgr-microsoft', 'active', true, 'Microsoft 20', now(), 'ms-20@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'director', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'microsoft-director') WHERE employee_id = 'ms-20';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('ms-20', (SELECT competency_id FROM taxonomy.competency WHERE code = 'microsoft')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-01', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 01', now(), 'et-01@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-associate') WHERE employee_id = 'et-01';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-01', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-02', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 02', now(), 'et-02@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-associate') WHERE employee_id = 'et-02';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-02', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-03', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 03', now(), 'et-03@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-associate') WHERE employee_id = 'et-03';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-03', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-04', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 04', now(), 'et-04@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-associate') WHERE employee_id = 'et-04';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-04', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-05', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 05', now(), 'et-05@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-senior-associate') WHERE employee_id = 'et-05';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-05', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-06', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 06', now(), 'et-06@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-senior-associate') WHERE employee_id = 'et-06';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-06', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-07', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 07', now(), 'et-07@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-senior-associate') WHERE employee_id = 'et-07';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-07', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-08', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 08', now(), 'et-08@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-associate', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-senior-associate') WHERE employee_id = 'et-08';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-08', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-09', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 09', now(), 'et-09@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-manager') WHERE employee_id = 'et-09';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-09', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-10', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 10', now(), 'et-10@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-manager') WHERE employee_id = 'et-10';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-10', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-11', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 11', now(), 'et-11@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-manager') WHERE employee_id = 'et-11';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-11', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-12', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 12', now(), 'et-12@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-manager') WHERE employee_id = 'et-12';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-12', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-13', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 13', now(), 'et-13@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-senior-manager') WHERE employee_id = 'et-13';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-13', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-14', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 14', now(), 'et-14@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-senior-manager') WHERE employee_id = 'et-14';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-14', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-15', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 15', now(), 'et-15@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-senior-manager') WHERE employee_id = 'et-15';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-15', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-16', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 16', now(), 'et-16@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'senior-manager', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-senior-manager') WHERE employee_id = 'et-16';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-16', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-17', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 17', now(), 'et-17@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'director', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-director') WHERE employee_id = 'et-17';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-17', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-18', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 18', now(), 'et-18@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'director', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-director') WHERE employee_id = 'et-18';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-18', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-19', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 19', now(), 'et-19@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'director', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-director') WHERE employee_id = 'et-19';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-19', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)
VALUES ('et-20', 'LE-LOCAL', 'IN', 'mgr-emerging-tech', 'active', true, 'Emerging Tech 20', now(), 'et-20@local')
ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;
UPDATE workforce.person SET designation_code = 'director', job_profile_id = (SELECT profile_id FROM job_architecture.job_profile WHERE code = 'emerging-tech-director') WHERE employee_id = 'et-20';
INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('et-20', (SELECT competency_id FROM taxonomy.competency WHERE code = 'emerging-tech')) ON CONFLICT DO NOTHING;

-- Competency leads own taxonomy review, not line management.
UPDATE workforce.person AS report
SET manager_employee_id = NULL
WHERE report.manager_employee_id IN (
    SELECT grant_row.subject_id FROM access.workspace_grant AS grant_row
    WHERE grant_row.workspace = 'competency_lead');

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

-- Job profiles are assigned by people managers, not at seed time.
UPDATE workforce.person SET job_profile_id = NULL;
