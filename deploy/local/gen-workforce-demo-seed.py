# Generates seed-workforce-demo.sql — run manually if competencies change.
from pathlib import Path

employee_designations = [
    "associate",
    "associate",
    "associate",
    "associate",
    "senior-associate",
    "senior-associate",
    "senior-associate",
    "senior-associate",
    "manager",
    "manager",
    "manager",
    "manager",
    "senior-manager",
    "senior-manager",
    "senior-manager",
    "senior-manager",
    "director",
    "director",
    "director",
    "director",
]


def profile_id(code: str, designation_code: str) -> str:
    return (
        f"(SELECT profile_id FROM job_architecture.job_profile "
        f"WHERE code = '{code}-{designation_code}')"
    )


competencies = [
    ("c1111111-1111-1111-1111-111111111101", "data-analytics", "Data & Analytics", "da"),
    ("c1111111-1111-1111-1111-111111111102", "apptech", "Apptech", "at"),
    ("c1111111-1111-1111-1111-111111111103", "microsoft", "Microsoft", "ms"),
    ("c1111111-1111-1111-1111-111111111104", "emerging-tech", "Emerging Tech", "et"),
]

lines = [
    "-- Demo workforce: 4 competencies x 20 employees, 4 leads, 5 L&D operators",
    "",
    "INSERT INTO taxonomy.practice (practice_id, code, display_name)",
    "SELECT 'a0000000-0000-0000-0000-000000000001'::uuid, 'organization', 'Organization'",
    "WHERE NOT EXISTS (SELECT 1 FROM taxonomy.practice WHERE code = 'organization');",
    "",
    "DO $$",
    "DECLARE org_practice uuid;",
    "BEGIN",
    "  SELECT practice_id INTO org_practice FROM taxonomy.practice WHERE code = 'organization' LIMIT 1;",
]

for cid, code, name, _prefix in competencies:
    esc = name.replace("'", "''")
    lines.append(
        f"  INSERT INTO taxonomy.competency (competency_id, practice_id, code, display_name) "
        f"VALUES ('{cid}'::uuid, org_practice, '{code}', '{esc}') "
        f"ON CONFLICT (code) DO UPDATE SET display_name = EXCLUDED.display_name;"
    )

lines.append("END $$;")
lines.append("")

for cid, code, name, _prefix in competencies:
    esc = name.replace("'", "''")
    eid = f"lead-{code}"
    email = f"{eid}@local"
    dname = f"{esc} Lead"
    lines.extend(
        [
            f"INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)",
            f"VALUES ('{eid}', 'LE-LOCAL', 'IN', NULL, 'active', false, '{dname}', now(), '{email}')",
            "ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, personal_learning_assigned = false, manager_employee_id = NULL;",
            f"UPDATE workforce.person SET designation_code = 'partner', job_profile_id = {profile_id(code, 'partner')} WHERE employee_id = '{eid}';",
            f"INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('{eid}', (SELECT competency_id FROM taxonomy.competency WHERE code = '{code}')) ON CONFLICT DO NOTHING;",
            f"INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), '{eid}', 'competency_lead', now()) ON CONFLICT (subject_id, workspace) DO NOTHING;",
            f"INSERT INTO access.practice_scope (subject_id, practice_code, granted_at) VALUES ('{eid}', '{code}', now()) ON CONFLICT DO NOTHING;",
            "",
        ]
    )

for cid, code, name, _prefix in competencies:
    esc = name.replace("'", "''")
    eid = f"mgr-{code}"
    email = f"{eid}@local"
    dname = f"{esc} People manager"
    lines.extend(
        [
            f"INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)",
            f"VALUES ('{eid}', 'LE-LOCAL', 'IN', NULL, 'active', true, '{dname}', now(), '{email}')",
            "ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, personal_learning_assigned = true;",
            f"UPDATE workforce.person SET designation_code = 'manager', job_profile_id = {profile_id(code, 'manager')} WHERE employee_id = '{eid}';",
            f"INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('{eid}', (SELECT competency_id FROM taxonomy.competency WHERE code = '{code}')) ON CONFLICT DO NOTHING;",
            "",
        ]
    )

for i in range(1, 6):
    eid = f"ld-{i}"
    lines.extend(
        [
            f"INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)",
            f"VALUES ('{eid}', 'LE-LOCAL', 'IN', NULL, 'active', false, 'L&D Operator {i}', now(), '{eid}@local')",
            "ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, personal_learning_assigned = false;",
            f"INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at) VALUES (gen_random_uuid(), '{eid}', 'learning_and_development', now()) ON CONFLICT (subject_id, workspace) DO NOTHING;",
            "",
        ]
    )

for cid, code, name, prefix in competencies:
    esc = name.replace("'", "''")
    mgr_eid = f"mgr-{code}"
    for n in range(1, 21):
        eid = f"{prefix}-{n:02d}"
        dname = f"{esc} {n:02d}"
        des = employee_designations[n - 1]
        lines.extend(
            [
                f"INSERT INTO workforce.person (employee_id, legal_entity_id, country_code, manager_employee_id, employment_status, personal_learning_assigned, display_name, projected_at, email)",
                f"VALUES ('{eid}', 'LE-LOCAL', 'IN', '{mgr_eid}', 'active', true, '{dname}', now(), '{eid}@local')",
                "ON CONFLICT (employee_id) DO UPDATE SET display_name = EXCLUDED.display_name, email = EXCLUDED.email, manager_employee_id = EXCLUDED.manager_employee_id, personal_learning_assigned = true;",
                f"UPDATE workforce.person SET designation_code = '{des}', job_profile_id = {profile_id(code, des)} WHERE employee_id = '{eid}';",
                f"INSERT INTO workforce.person_competency (employee_id, competency_id) VALUES ('{eid}', (SELECT competency_id FROM taxonomy.competency WHERE code = '{code}')) ON CONFLICT DO NOTHING;",
                "",
            ]
        )

lines.extend(
    [
        "-- Competency leads own taxonomy review, not line management.",
        "UPDATE workforce.person AS report",
        "SET manager_employee_id = NULL",
        "WHERE report.manager_employee_id IN (",
        "    SELECT grant_row.subject_id FROM access.workspace_grant AS grant_row",
        "    WHERE grant_row.workspace = 'competency_lead');",
        "",
        "DELETE FROM workforce.management_relationship;",
        "INSERT INTO workforce.management_relationship (manager_employee_id, report_employee_id)",
        "SELECT manager_employee_id, employee_id FROM workforce.person",
        "WHERE manager_employee_id IS NOT NULL AND btrim(manager_employee_id) <> '' AND manager_employee_id <> employee_id;",
        "",
        "INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)",
        "SELECT gen_random_uuid(), person.employee_id, 'employee', now()",
        "FROM workforce.person AS person",
        "WHERE person.employment_status = 'active' AND person.personal_learning_assigned AND person.employee_id <> 'admin'",
        "ON CONFLICT (subject_id, workspace) DO NOTHING;",
        "",
        "DELETE FROM access.workspace_grant AS grant_row",
        "WHERE grant_row.workspace = 'people_manager'",
        "  AND EXISTS (",
        "    SELECT 1 FROM access.workspace_grant AS lead_grant",
        "    WHERE lead_grant.subject_id = grant_row.subject_id",
        "      AND lead_grant.workspace = 'competency_lead');",
        "",
        "INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)",
        "SELECT gen_random_uuid(), manager.employee_id, 'people_manager', now()",
        "FROM workforce.person AS manager",
        "WHERE manager.employment_status = 'active'",
        "  AND NOT EXISTS (",
        "    SELECT 1 FROM access.workspace_grant AS lead_grant",
        "    WHERE lead_grant.subject_id = manager.employee_id",
        "      AND lead_grant.workspace = 'competency_lead')",
        "  AND EXISTS (",
        "    SELECT 1 FROM workforce.management_relationship AS link",
        "    JOIN workforce.person AS report ON report.employee_id = link.report_employee_id",
        "    WHERE link.manager_employee_id = manager.employee_id AND report.employment_status = 'active')",
        "ON CONFLICT (subject_id, workspace) DO NOTHING;",
    ]
)

Path(__file__).with_name("seed-workforce-demo.sql").write_text("\n".join(lines) + "\n", encoding="utf-8")
print("Wrote seed-workforce-demo.sql")