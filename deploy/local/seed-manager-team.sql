-- A small team for the local people-manager sign-in, so the five screens have someone to show.
INSERT INTO workforce.person_competency (employee_id, competency_id)
SELECT 'person-multi', competency_id FROM taxonomy.competency WHERE code = 'data-analytics'
ON CONFLICT DO NOTHING;

INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email, designation_code)
VALUES
    ('pm-overdue', 'LE-LOCAL', 'IN', 'person-multi', 'active', true, 'Asha Menon', now(), 'pm-overdue@local', 'associate'),
    ('pm-pending', 'LE-LOCAL', 'IN', 'person-multi', 'active', true, 'Rohit Iyer', now(), 'pm-pending@local', 'associate'),
    ('pm-ready', 'LE-LOCAL', 'IN', 'person-multi', 'active', true, 'Meera Shah', now(), 'pm-ready@local', 'senior-associate'),
    ('pm-mapped', 'LE-LOCAL', 'IN', 'person-multi', 'active', true, 'Kabir Das', now(), 'pm-mapped@local', 'manager')
ON CONFLICT (employee_id) DO NOTHING;

INSERT INTO workforce.management_relationship (manager_employee_id, report_employee_id)
VALUES
    ('person-multi', 'pm-overdue'),
    ('person-multi', 'pm-pending'),
    ('person-multi', 'pm-ready'),
    ('person-multi', 'pm-mapped')
ON CONFLICT DO NOTHING;

INSERT INTO workforce.person_team_membership (membership_id, employee_id, manager_employee_id, from_date)
SELECT gen_random_uuid(), employee_id, 'person-multi', from_date
FROM (VALUES
    ('pm-overdue', CURRENT_DATE - 45),
    ('pm-pending', CURRENT_DATE - 6),
    ('pm-ready', CURRENT_DATE - 12),
    ('pm-mapped', CURRENT_DATE - 20)
) AS seed(employee_id, from_date)
WHERE NOT EXISTS (
    SELECT 1 FROM workforce.person_team_membership AS membership
    WHERE membership.employee_id = seed.employee_id AND membership.to_date IS NULL);

INSERT INTO job_roles.skill_profile (employee_id, status, completed_at, reminder_count, last_reminded_at)
VALUES
    ('pm-overdue', 'not_started', NULL, 0, NULL),
    ('pm-pending', 'in_progress', NULL, 1, now() - interval '3 hours'),
    ('pm-ready', 'done', now(), 0, NULL),
    ('pm-mapped', 'done', now(), 0, NULL)
ON CONFLICT (employee_id) DO UPDATE SET
    status = EXCLUDED.status,
    completed_at = EXCLUDED.completed_at,
    reminder_count = EXCLUDED.reminder_count,
    last_reminded_at = EXCLUDED.last_reminded_at;

INSERT INTO job_roles.employee_skill (employee_id, skill_id, self_level, status)
SELECT seed.employee_id, skill.skill_id, seed.self_level, 'pending'
FROM (VALUES ('pm-ready', 1), ('pm-mapped', 2)) AS seed(employee_id, self_level)
JOIN LATERAL (
    SELECT role_skill.skill_id
    FROM job_roles.role_variant AS variant
    JOIN skill_language.competency AS competency ON competency.competency_id = variant.competency_id
    JOIN job_roles.variant_version AS version ON version.variant_version_id = variant.active_version_id AND version.status = 'active'
    JOIN job_roles.role_skill AS role_skill ON role_skill.role_family_id = variant.role_family_id
    WHERE competency.display_name = 'Data & Analytics'
    ORDER BY role_skill.sort_order
    LIMIT 4
) AS skill ON true
ON CONFLICT DO NOTHING;

DELETE FROM job_roles.employee_role_assignment
WHERE employee_id = 'pm-mapped' AND assignment_type = 'primary';

INSERT INTO job_roles.employee_role_assignment (
    assignment_id, employee_id, variant_id, role_level_id, track_id, assignment_type, effective_from, assigned_by, is_provisional, seen_version_id,
    decision_status, proposed_at, decided_at)
SELECT gen_random_uuid(), 'pm-mapped', picked.variant_id, picked.role_level_id, picked.track_id, 'primary', CURRENT_DATE - 10, 'person-multi', false, picked.active_version_id,
       'approved', now() - interval '10 days', now() - interval '10 days'
FROM (
    SELECT v.variant_id, lv.role_level_id, tr.role_track_id AS track_id, v.active_version_id
    FROM job_roles.role_variant AS v
    JOIN skill_language.competency AS c ON c.competency_id = v.competency_id
    JOIN job_roles.role_level AS lv ON lv.role_family_id = v.role_family_id
    LEFT JOIN job_roles.variant_version AS vv ON vv.variant_version_id = v.active_version_id
    LEFT JOIN job_roles.variant_track AS vt ON vt.variant_id = v.variant_id AND vt.is_enabled
    LEFT JOIN job_roles.role_track AS tr ON tr.role_track_id = vt.track_id
    WHERE c.display_name = 'Data & Analytics'
      AND (v.status = 'Active' OR vv.status = 'active')
    ORDER BY lv.rank
    LIMIT 1
) AS picked;

INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)
SELECT gen_random_uuid(), 'pm-ready', 'employee', now()
WHERE NOT EXISTS (
    SELECT 1 FROM access.workspace_grant WHERE subject_id = 'pm-ready' AND workspace = 'employee');

DELETE FROM job_roles.employee_role_assignment
WHERE employee_id = 'pm-ready' AND assignment_type = 'primary';

INSERT INTO job_roles.employee_role_assignment (
    assignment_id, employee_id, variant_id, role_level_id, track_id, assignment_type, effective_from, assigned_by, is_provisional, seen_version_id,
    decision_status, manager_comment, proposed_at)
SELECT gen_random_uuid(), 'pm-ready', picked.variant_id, picked.role_level_id, picked.track_id, 'primary', CURRENT_DATE, 'person-multi', false, picked.active_version_id,
       'pending_employee', 'This Mid-level Data Engineer track fits your current project work—please confirm.', now() - interval '2 days'
FROM (
    SELECT v.variant_id, lv.role_level_id, tr.role_track_id AS track_id, v.active_version_id
    FROM job_roles.role_variant AS v
    JOIN skill_language.competency AS c ON c.competency_id = v.competency_id
    JOIN job_roles.role_family AS f ON f.role_family_id = v.role_family_id
    JOIN job_roles.role_level AS lv ON lv.role_family_id = v.role_family_id AND lv.level_code = 'Mid'
    LEFT JOIN job_roles.variant_version AS vv ON vv.variant_version_id = v.active_version_id
    LEFT JOIN job_roles.variant_track AS vt ON vt.variant_id = v.variant_id AND vt.is_enabled
    LEFT JOIN job_roles.role_track AS tr ON tr.role_track_id = vt.track_id
    WHERE c.display_name = 'Data & Analytics'
      AND f.code = 'RF-DE'
      AND (v.status = 'Active' OR vv.status = 'active')
    LIMIT 1
) AS picked;
