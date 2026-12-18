# Generates seed-competency-job-roles.sql — skills, named roles, and published benchmarks.
from pathlib import Path

catalogue = {
    "apptech": {
        "name": "Apptech",
        "skills": [
            ("at-01", "Application architecture", "Engineering", "Shapes service boundaries teams can ship against."),
            ("at-02", "React / TypeScript", "Delivery", "Builds maintainable product UI and shared components."),
            ("at-03", "API & integration design", "Platform", "Defines contracts between systems and teams."),
            ("at-04", "CI/CD & DevOps", "Platform", "Keeps releases predictable and reversible."),
            ("at-05", "Application security", "Trust", "Bakes security into design, build, and release."),
        ],
        "roles": [
            ("apptech-associate", "Junior Application Developer", "Associate", "at-01:2|at-02:2|at-04:2"),
            ("apptech-senior-associate", "Application Developer", "Senior Associate", "at-01:3|at-02:3|at-03:3|at-04:2"),
            ("apptech-manager", "Application Delivery Manager", "Manager", "at-01:3|at-03:3|at-05:3"),
            ("apptech-senior-manager", "Senior Application Manager", "Senior Manager", "at-03:4|at-04:3|at-05:3"),
            ("apptech-director", "Director, Application Technology", "Director", "at-01:4|at-05:4"),
            ("apptech-partner", "Partner, Apptech", "Partner", "at-01:4|at-03:4|at-05:4"),
            ("apptech-mobile-lead", "Mobile Engineering Lead", "Senior Associate", "at-02:4|at-03:3"),
            ("apptech-integration-architect", "Integration Architect", "Director", "at-03:4|at-04:4"),
        ],
    },
    "microsoft": {
        "name": "Microsoft",
        "skills": [
            ("ms-01", "Microsoft 365", "Productivity", "Deploys and governs M365 workloads."),
            ("ms-02", "Power Platform", "Low-code", "Delivers apps, flows, and copilot extensions."),
            ("ms-03", "Azure infrastructure", "Cloud", "Designs resilient Azure foundations."),
            ("ms-04", "Identity & Entra ID", "Security", "Controls access across the Microsoft stack."),
            ("ms-05", "Dynamics 365", "Business apps", "Implements CRM/ERP solutions on D365."),
        ],
        "roles": [
            ("microsoft-associate", "M365 Support Analyst", "Associate", "ms-01:2|ms-04:2"),
            ("microsoft-senior-associate", "Power Platform Developer", "Senior Associate", "ms-02:3|ms-04:2|ms-03:2"),
            ("microsoft-manager", "Microsoft Practice Manager", "Manager", "ms-01:3|ms-02:3|ms-04:3"),
            ("microsoft-senior-manager", "Senior Microsoft Delivery Manager", "Senior Manager", "ms-03:3|ms-05:3|ms-04:3"),
            ("microsoft-director", "Director, Microsoft", "Director", "ms-03:4|ms-04:4"),
            ("microsoft-partner", "Partner, Microsoft", "Partner", "ms-03:4|ms-04:4|ms-05:3"),
            ("microsoft-azure-engineer", "Azure Cloud Engineer", "Senior Associate", "ms-03:3|ms-04:3"),
            ("microsoft-d365-consultant", "Dynamics 365 Consultant", "Manager", "ms-05:3|ms-02:2"),
        ],
    },
    "emerging-tech": {
        "name": "Emerging Tech",
        "skills": [
            ("et-01", "GenAI & LLM patterns", "AI", "Ships safe copilots and RAG solutions."),
            ("et-02", "ML model lifecycle", "AI", "Owns training, deployment, and monitoring."),
            ("et-03", "IoT & edge", "Edge", "Connects devices, telemetry, and control planes."),
            ("et-04", "Responsible innovation", "Governance", "Sets guardrails for emerging bets."),
            ("et-05", "Rapid prototyping", "Lab", "Turns ideas into testable pilots."),
        ],
        "roles": [
            ("emerging-tech-associate", "Emerging Tech Analyst", "Associate", "et-05:2|et-01:2"),
            ("emerging-tech-senior-associate", "ML Engineer", "Senior Associate", "et-02:3|et-01:3|et-05:3"),
            ("emerging-tech-manager", "Innovation Delivery Manager", "Manager", "et-04:3|et-05:3|et-02:2"),
            ("emerging-tech-senior-manager", "Senior Emerging Tech Manager", "Senior Manager", "et-04:3|et-02:3|et-03:3"),
            ("emerging-tech-director", "Director, Emerging Technology", "Director", "et-04:4|et-02:4"),
            ("emerging-tech-partner", "Partner, Emerging Tech", "Partner", "et-04:4|et-01:4|et-02:4"),
            ("emerging-tech-genai-engineer", "GenAI Engineer", "Senior Associate", "et-01:4|et-04:3"),
            ("emerging-tech-iot-architect", "IoT Solution Architect", "Director", "et-03:4|et-04:3"),
        ],
    },
    "data-analytics": {
        "name": "Data & Analytics",
        "skills": [],
        "roles": [
            ("data-analytics-associate", "Data Analyst", "Associate", "d-05:2|d-06:2|d-04:2"),
            ("data-analytics-senior-associate", "Senior Data Engineer", "Senior Associate", "d-01:3|d-02:3|d-05:3"),
            ("data-analytics-manager", "Analytics Manager", "Manager", "d-04:3|d-06:3|d-05:3"),
            ("data-analytics-senior-manager", "Senior Analytics Manager", "Senior Manager", "d-01:3|d-04:4|d-02:3"),
            ("data-analytics-director", "Director of Analytics", "Director", "d-01:4|d-04:4"),
            ("data-analytics-partner", "Partner, Data & Analytics", "Partner", "d-01:4|d-04:4|d-06:3"),
        ],
    },
}

lines = [
    "-- Named job roles and skill benchmarks per competency (local demo).",
    "",
    "DO $$",
    "DECLARE",
    "    comp_id uuid;",
    "    tv uuid;",
    "    fw uuid;",
    "    lvl uuid;",
    "    profile uuid;",
    "    bench uuid;",
    "    skill_code text;",
    "    v_skill_id uuid;",
    "    prof_rank int;",
    "    prof_code text;",
    "    prof_name text;",
    "    pair text;",
    "    draft_tv uuid;",
    "BEGIN",
    "    SELECT taxonomy_version_id INTO tv FROM taxonomy.version WHERE status = 'published' LIMIT 1;",
    "    IF tv IS NULL THEN RETURN; END IF;",
    "    SELECT framework_id INTO fw FROM job_architecture.framework WHERE code = 'demo-ladder' LIMIT 1;",
    "    IF fw IS NULL THEN RETURN; END IF;",
]

for comp_code, spec in catalogue.items():
    esc_name = spec["name"].replace("'", "''")
    lines.append(f"    SELECT competency_id INTO comp_id FROM taxonomy.competency WHERE code = '{comp_code}' LIMIT 1;")
    lines.append("    IF comp_id IS NOT NULL THEN")
    for skill_code, skill_name, category, definition in spec["skills"]:
        sn = skill_name.replace("'", "''")
        cat = category.replace("'", "''")
        de = definition.replace("'", "''")
        lines.append(
            f"      INSERT INTO taxonomy.skill (skill_id, competency_id, code, display_name, category, definition, status) "
            f"SELECT gen_random_uuid(), comp_id, '{skill_code}', '{sn}', '{cat}', '{de}', 'active' "
            f"WHERE NOT EXISTS (SELECT 1 FROM taxonomy.skill WHERE code = '{skill_code}');"
        )
    lines.append("    END IF;")

    for role_code, role_name, band, targets in spec["roles"]:
        rn = role_name.replace("'", "''")
        purpose = f"Deliver {role_name} outcomes for {spec['name']}.".replace("'", "''")
        lines.append(f"    profile := NULL;")
        lines.append(f"    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = '{role_code}';")
        lines.append("    IF profile IS NULL THEN")
        lines.append(
            f"      SELECT level_id INTO lvl FROM job_architecture.level "
            f"WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = '{band}' LIMIT 1);"
        )
        lines.append("      profile := gen_random_uuid();")
        lines.append(
            f"      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) "
            f"VALUES (profile, fw, lvl, '{role_code}', '{rn}', '{purpose}', '{band}', '{esc_name}', '{comp_code}');"
        )
        lines.append("    ELSE")
        lines.append(
            f"      UPDATE job_architecture.job_profile SET display_name = '{rn}', purpose = '{purpose}', band = '{band}', competency_code = '{comp_code}' "
            f"WHERE profile_id = profile;"
        )
        lines.append("    END IF;")
        lines.append(
            "    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) "
            "SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() "
            "WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');"
        )
        lines.append(
            "    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;"
        )
        for pair in targets.split("|"):
            skill_code, rank_s = pair.split(":")
            lines.append(f"    skill_code := '{skill_code}';")
            lines.append(f"    prof_rank := {int(rank_s)};")
            lines.append("    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;")
            lines.append("    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN")
            lines.append(
                "      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name "
                "FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;"
            )
            lines.append(
                "      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) "
                f"SELECT bench, v_skill_id, skill.code, skill.display_name, '{esc_name}', '{esc_name}', prof_rank, prof_code, prof_name "
                "FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id "
                "ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;"
            )
            lines.append("    END IF;")

lines.extend(
    [
        "    SELECT taxonomy_version_id INTO draft_tv FROM taxonomy.version WHERE status = 'draft' LIMIT 1;",
        "    IF draft_tv IS NULL AND tv IS NOT NULL THEN",
        "      INSERT INTO taxonomy.version (taxonomy_version_id, version_number, status, created_at)",
        "      SELECT gen_random_uuid(), COALESCE(MAX(version_number), 0) + 1, 'draft', now() FROM taxonomy.version",
        "      RETURNING taxonomy_version_id INTO draft_tv;",
        "      INSERT INTO taxonomy.version_skill (",
        "          taxonomy_version_id, skill_id, skill_code, skill_name,",
        "          competency_code, competency_name, practice_code, practice_name,",
        "          category, definition, status)",
        "      SELECT draft_tv, skill_id, skill_code, skill_name,",
        "             competency_code, competency_name, practice_code, practice_name,",
        "             category, definition, status",
        "      FROM taxonomy.version_skill WHERE taxonomy_version_id = tv",
        "      ON CONFLICT DO NOTHING;",
        "      INSERT INTO taxonomy.proficiency (taxonomy_version_id, code, display_name, rank, meaning)",
        "      SELECT draft_tv, code, display_name, rank, meaning",
        "      FROM taxonomy.proficiency WHERE taxonomy_version_id = tv",
        "      ON CONFLICT DO NOTHING;",
        "    END IF;",
        "    IF draft_tv IS NOT NULL THEN",
        "      UPDATE taxonomy.skill AS skill",
        "      SET category = competency.display_name",
        "      FROM taxonomy.competency AS competency",
        "      WHERE competency.competency_id = skill.competency_id",
        "        AND competency.code IN ('data-analytics', 'apptech', 'microsoft', 'emerging-tech');",
        "      INSERT INTO taxonomy.version_skill (",
        "          taxonomy_version_id, skill_id, skill_code, skill_name,",
        "          competency_code, competency_name, practice_code, practice_name,",
        "          category, definition, status)",
        "      SELECT draft_tv,",
        "             skill.skill_id, skill.code, skill.display_name,",
        "             competency.code, competency.display_name,",
        "             practice.code, practice.display_name,",
        "             competency.display_name, skill.definition, skill.status",
        "      FROM taxonomy.skill AS skill",
        "      JOIN taxonomy.competency AS competency ON competency.competency_id = skill.competency_id",
        "      JOIN taxonomy.practice AS practice ON practice.practice_id = competency.practice_id",
        "      WHERE competency.code IN ('data-analytics', 'apptech', 'microsoft', 'emerging-tech')",
        "      ON CONFLICT (taxonomy_version_id, skill_id) DO UPDATE SET",
        "          skill_code = EXCLUDED.skill_code,",
        "          skill_name = EXCLUDED.skill_name,",
        "          competency_code = EXCLUDED.competency_code,",
        "          competency_name = EXCLUDED.competency_name,",
        "          practice_code = EXCLUDED.practice_code,",
        "          practice_name = EXCLUDED.practice_name,",
        "          category = EXCLUDED.category,",
        "          definition = EXCLUDED.definition,",
        "          status = EXCLUDED.status;",
        "      DELETE FROM taxonomy.version_skill AS snapshot",
        "      WHERE snapshot.taxonomy_version_id = draft_tv",
        "        AND NOT EXISTS (SELECT 1 FROM taxonomy.skill AS skill WHERE skill.skill_id = snapshot.skill_id);",
        "    END IF;",
    ]
)

lines.append("END $$;")
lines.append("")

Path(__file__).with_name("seed-competency-job-roles.sql").write_text("\n".join(lines) + "\n", encoding="utf-8")
print("Wrote seed-competency-job-roles.sql")