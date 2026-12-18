#!/usr/bin/env python3
"""Generate idempotent local SQL for expansion_v2 job-role patches and demo personas."""
from __future__ import annotations

import json
import os
import textwrap
from pathlib import Path

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC_PATH = os.path.join(HERE, "expansion_v2/demo_personas_spec.json")
ROLES_PATH = os.path.join(HERE, "expansion_v2/lead_principal_roles.json")
JOB_ROLES_SQL = os.path.join(HERE, "seed-expansion-v2-job-roles.sql")
DEMO_SQL = os.path.join(HERE, "seed-employee-expansion-v2-demo.sql")


def sql_quote(value: str) -> str:
    return value.replace("'", "''")


def gen_demo_sql(spec: dict) -> str:
    persona_ids = [p["employee_id"] for p in spec["personas"]]
    lines = [
        "-- expansion_v2: six Lead/Principal demo employees (offline lessons, assessments, pending lead-arch).",
        "DO $seed$",
        "DECLARE",
        "    rec record;",
        "    v_variant_id uuid;",
        "    v_version_id uuid;",
        "    v_level_id uuid;",
        "    v_track_id uuid;",
        "    v_family_id uuid;",
        "    v_assignment_id uuid;",
        "    v_path_id uuid;",
        "    v_step_id uuid;",
        "    v_lesson_id uuid;",
        "    v_content jsonb;",
        "    v_descriptor text;",
        "    v_offline_lessons boolean := coalesce(current_setting('skillhorizon.demo_offline_lessons', true), 'true') <> 'false';",
        "    v_step_order int;",
        "BEGIN",
        "",
    ]

    # Workforce persons
    for persona in spec["personas"]:
        lines.append(
            f"""    INSERT INTO workforce.person (
        employee_id, legal_entity_id, country_code, manager_employee_id, employment_status,
        personal_learning_assigned, display_name, projected_at, email)
    VALUES (
        '{persona["employee_id"]}', '{persona["legal_entity_id"]}', 'IN', '{persona["manager_employee_id"]}',
        'active', true, '{sql_quote(persona["display_name"])}', now(), '{persona["email"]}')
    ON CONFLICT (employee_id) DO UPDATE SET
        display_name = EXCLUDED.display_name,
        email = EXCLUDED.email,
        manager_employee_id = EXCLUDED.manager_employee_id,
        personal_learning_assigned = true;"""
        )
        lines.append(
            f"""    UPDATE workforce.person SET designation_code = '{persona["designation_code"]}'
     WHERE employee_id = '{persona["employee_id"]}';"""
        )
        lines.append(
            f"""    INSERT INTO workforce.person_competency (employee_id, competency_id)
    SELECT '{persona["employee_id"]}', competency_id FROM taxonomy.competency WHERE code = '{persona["competency_code"]}'
    ON CONFLICT DO NOTHING;"""
        )
        lines.append(
            f"""    INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)
    SELECT gen_random_uuid(), '{persona["employee_id"]}', 'employee', now()
    WHERE NOT EXISTS (
        SELECT 1 FROM access.workspace_grant WHERE subject_id = '{persona["employee_id"]}' AND workspace = 'employee');"""
        )
        lines.append(
            f"""    INSERT INTO job_roles.skill_profile (employee_id, status, completed_at)
    VALUES ('{persona["employee_id"]}', 'done', now())
    ON CONFLICT (employee_id) DO UPDATE SET status = 'done', completed_at = COALESCE(job_roles.skill_profile.completed_at, now());"""
        )

    lines.append("")
    lines.append("    CREATE TEMP TABLE IF NOT EXISTS expansion_demo_role (")
    lines.append("        employee_id text PRIMARY KEY,")
    lines.append("        family_code text NOT NULL,")
    lines.append("        competency_name text NOT NULL,")
    lines.append("        level_code text NOT NULL,")
    lines.append("        track_name text,")
    lines.append("        decision_status text NOT NULL")
    lines.append("    ) ON COMMIT DROP;")
    lines.append("    TRUNCATE expansion_demo_role;")
    lines.append("    INSERT INTO expansion_demo_role VALUES")

    role_rows = []
    for persona in spec["personas"]:
        assignment = persona["current_assignment"]
        track = assignment.get("track")
        track_sql = "NULL" if not track else f"'{sql_quote(track)}'"
        role_rows.append(
            f"        ('{persona['employee_id']}', '{assignment['role_family_code']}', "
            f"'{sql_quote(persona['competency'])}', '{assignment['level']}', {track_sql}, '{assignment['decision_status']}')"
        )
    lines.append(",\n".join(role_rows) + ";")

    # Role assignment loop (same as seed-employee-demo-journey)
    lines.append(textwrap.dedent(
        """
    FOR rec IN SELECT * FROM expansion_demo_role LOOP
        SELECT rf.role_family_id, v.variant_id, COALESCE(v.active_version_id, vv.variant_version_id)
        INTO v_family_id, v_variant_id, v_version_id
        FROM job_roles.role_family rf
        JOIN job_roles.role_variant v ON v.role_family_id = rf.role_family_id
        JOIN skill_language.competency c ON c.competency_id = v.competency_id
        LEFT JOIN job_roles.variant_version vv
          ON vv.variant_id = v.variant_id AND vv.status IN ('active', 'approved')
        WHERE rf.code = rec.family_code
          AND c.display_name = rec.competency_name
        ORDER BY (v.status = 'Active') DESC, vv.version_number DESC NULLS LAST
        LIMIT 1;

        IF v_variant_id IS NULL THEN
            RAISE EXCEPTION 'expansion demo: missing variant % / %', rec.family_code, rec.competency_name;
        END IF;

        IF v_version_id IS NULL THEN
            SELECT variant_version_id INTO v_version_id
            FROM job_roles.variant_version
            WHERE variant_id = v_variant_id
            ORDER BY version_number DESC
            LIMIT 1;
        END IF;

        SELECT lv.role_level_id INTO v_level_id
        FROM job_roles.role_level lv
        WHERE lv.role_family_id = v_family_id AND lv.level_code = rec.level_code
        LIMIT 1;

        IF rec.track_name IS NULL THEN
            SELECT tr.role_track_id INTO v_track_id
            FROM job_roles.variant_track vt
            JOIN job_roles.role_track tr ON tr.role_track_id = vt.track_id
            WHERE vt.variant_id = v_variant_id AND vt.is_enabled
            ORDER BY tr.sort_order
            LIMIT 1;
        ELSE
            SELECT tr.role_track_id INTO v_track_id
            FROM job_roles.variant_track vt
            JOIN job_roles.role_track tr ON tr.role_track_id = vt.track_id
            WHERE vt.variant_id = v_variant_id AND vt.is_enabled AND tr.name = rec.track_name
            LIMIT 1;
        END IF;

        UPDATE job_roles.variant_version
           SET status = 'active',
               approved_by = COALESCE(approved_by, 'local-seed'),
               approved_at = COALESCE(approved_at, now() - interval '90 days'),
               effective_date = COALESCE(effective_date, CURRENT_DATE - 60),
               activated_by = 'local-seed',
               activated_at = COALESCE(activated_at, now() - interval '60 days')
         WHERE variant_version_id = v_version_id;

        UPDATE job_roles.role_variant
           SET status = 'Active',
               active_version_id = v_version_id,
               approved_by = 'local-seed',
               approved_at = now() - interval '90 days',
               activated_at = now() - interval '60 days',
               effective_from = CURRENT_DATE - 60
         WHERE variant_id = v_variant_id;

        DELETE FROM job_roles.employee_role_assignment
        WHERE employee_id = rec.employee_id AND assignment_type = 'primary'
          AND decision_status = rec.decision_status;

        INSERT INTO job_roles.employee_role_assignment (
            assignment_id, employee_id, variant_id, role_level_id, track_id,
            assignment_type, effective_from, assigned_by, is_provisional, seen_version_id,
            decision_status, proposed_at, decided_at)
        VALUES (
            gen_random_uuid(), rec.employee_id, v_variant_id, v_level_id, v_track_id,
            'primary', CURRENT_DATE - 30, 'local-seed', false, v_version_id,
            rec.decision_status,
            CASE WHEN rec.decision_status = 'approved' THEN now() - interval '30 days' ELSE now() - interval '2 days' END,
            CASE WHEN rec.decision_status = 'approved' THEN now() - interval '30 days' ELSE NULL END);
    END LOOP;
        """
    ))

    # Per-persona assessments, self-added, learning paths
    for persona in spec["personas"]:
        eid = persona["employee_id"]
        if persona["assessment_sessions"]:
            values = []
            for session in persona["assessment_sessions"]:
                values.append(
                    f"        ('{session['skill_id']}', {session['start_level']}, {session['verified_level']}, "
                    f"timestamptz '{session['ended_at']}')"
                )
            lines.append(f"\n    -- {eid} assessments")
            lines.append(
                "    INSERT INTO skill_bank.assessment_session ("
                "employee_id, skill_id, assignment_id, kind, start_level, started_at, ended_at, verified_level, status)"
            )
            lines.append("    SELECT %s, seed.skill_id, a.assignment_id, 'initial', seed.level, seed.ended_at, seed.ended_at, seed.verified, 'completed'"
                         % f"'{eid}'")
            lines.append("    FROM (VALUES")
            lines.append(",\n".join(values))
            lines.append(
                f"""    ) AS seed(skill_id, level, verified, ended_at)
    JOIN job_roles.employee_role_assignment a ON a.employee_id = '{eid}' AND a.assignment_type = 'primary' AND a.effective_to IS NULL
    WHERE a.decision_status = 'approved'
      AND NOT EXISTS (
        SELECT 1 FROM skill_bank.assessment_session s
        WHERE s.employee_id = '{eid}' AND s.skill_id = seed.skill_id AND s.ended_at = seed.ended_at);"""
            )

            # person_skill_level from latest verified per skill
            assessed = {}
            for session in persona["assessment_sessions"]:
                assessed[session["skill_id"]] = (
                    session["verified_level"],
                    session["ended_at"][:10],
                )
            psl = []
            for skill_id, (level, day) in assessed.items():
                psl.append(f"        ('{skill_id}', {level}, '{day}')")
            lines.append(
                f"""    INSERT INTO job_roles.person_skill_level (person_skill_level_id, employee_id, skill_id, current_level, assessed_on, source, created_at)
    SELECT gen_random_uuid(), '{eid}', s.skill_id, seed.level, seed.assessed_on::date, 'assessment', now()
    FROM (VALUES
{",\n".join(psl)}
    ) AS seed(public_code, level, assessed_on)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT ON CONSTRAINT person_skill_level_once DO UPDATE SET
        current_level = GREATEST(job_roles.person_skill_level.current_level, EXCLUDED.current_level),
        assessed_on = GREATEST(job_roles.person_skill_level.assessed_on, EXCLUDED.assessed_on);"""
            )

        if persona["self_added_skills"]:
            declared = []
            progress = []
            for skill in persona["self_added_skills"]:
                declared.append(
                    f"        ('{skill['skill_id']}', {skill['declared_level']}::smallint)"
                )
                verified = skill.get("verified_level")
                if verified is None:
                    progress.append(
                        f"        ('{skill['skill_id']}', {skill['declared_level']}::smallint, 0::smallint, "
                        f"{skill['declared_level']}::smallint, 'not_tested', NULL::timestamptz)"
                    )
                else:
                    gap = max(0, skill["declared_level"] - verified)
                    status = "at_target" if gap == 0 else "gap"
                    progress.append(
                        f"        ('{skill['skill_id']}', {skill['declared_level']}::smallint, {verified}::smallint, "
                        f"{gap}::smallint, '{status}', timestamptz '2026-10-01 10:00:00+00')"
                    )
            lines.append(f"\n    -- {eid} self-added skills")
            lines.append(
                f"""    INSERT INTO workforce.person_declared_skill (employee_id, skill_id, skill_code, note, recorded_at, proficiency_rank)
    SELECT '{eid}', s.skill_id, s.public_code, 'Demo self-added skill', now(), seed.rank
    FROM (VALUES
{",\n".join(declared)}
    ) AS seed(public_code, rank)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET proficiency_rank = EXCLUDED.proficiency_rank;"""
            )
            lines.append(
                f"""    INSERT INTO skill_bank.employee_skill_progress (
        employee_id, skill_id, assignment_id, target_level, verified_level, gap, is_core, status, last_assessed_at, updated_at)
    SELECT '{eid}', seed.public_code, NULL, seed.target, seed.verified, seed.gap, false, seed.status, seed.last_at, now()
    FROM (VALUES
{",\n".join(progress)}
    ) AS seed(public_code, target, verified, gap, status, last_at)
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET
        assignment_id = NULL,
        target_level = EXCLUDED.target_level,
        verified_level = EXCLUDED.verified_level,
        gap = EXCLUDED.gap,
        status = EXCLUDED.status,
        last_assessed_at = EXCLUDED.last_assessed_at,
        updated_at = now()
    WHERE skill_bank.employee_skill_progress.assignment_id IS NULL;"""
            )

        steps = persona["learning_path"]["steps"]
        if steps:
            lines.append(f"\n    -- {eid} learning path")
            for step in steps:
                topic = sql_quote(step["offline_lesson"]["title"])
                lines.append(
                    f"""    IF v_offline_lessons THEN
        SELECT id INTO v_descriptor FROM skill_bank.skill_level_descriptor
         WHERE skill_id = '{step["skill_id"]}' AND level = {step["to_level"]} LIMIT 1;
        IF v_descriptor IS NULL THEN
            RAISE EXCEPTION 'expansion demo: missing descriptor for % level %', '{step["skill_id"]}', {step["to_level"]};
        END IF;
        v_content := jsonb_build_object(
            'schema_version', 'lesson-1.0',
            'skill_id', '{step["skill_id"]}',
            'title', '{topic}',
            'estimated_minutes', 25,
            'intro', jsonb_build_object('title', 'Before you start', 'body', 'Seeded expansion_v2 demo lesson.'),
            'sub_topics', jsonb_build_array(
                jsonb_build_object(
                    'sub_topic_id', 'expansion-core',
                    'title', 'Core ideas',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'explanation', 'body', '{topic}: close this gap with focused practice.'),
                        jsonb_build_object('type', 'example', 'body', 'Apply the ideas on a current squad deliverable.')
                    )),
                jsonb_build_object(
                    'sub_topic_id', 'expansion-apply',
                    'title', 'Apply on the job',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'exercise', 'body', 'List three actions you will take this week.')
                    ))
            ));
        SELECT id INTO v_lesson_id FROM skill_bank.lesson
         WHERE skill_id = '{step["skill_id"]}' AND level = {step["to_level"]} AND status = 'live' LIMIT 1;
        IF v_lesson_id IS NULL THEN
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status,
                ai_skill_version_id, check_result, generation_attempts)
            VALUES (
                '{step["skill_id"]}', {step["to_level"]}, v_descriptor,
                'Demo lesson: {topic}.', v_content, 'live', 'lesson-writer@1.0.0', 'passed', 1)
            RETURNING id INTO v_lesson_id;
        END IF;
    ELSE
        v_lesson_id := NULL;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM skill_bank.learning_path p WHERE p.employee_id = '{eid}' AND p.status = 'active') THEN
        INSERT INTO skill_bank.learning_path (employee_id, kind, status)
        VALUES ('{eid}', 'role', 'active')
        RETURNING id INTO v_path_id;
    ELSE
        SELECT id INTO v_path_id FROM skill_bank.learning_path WHERE employee_id = '{eid}' AND status = 'active' LIMIT 1;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM skill_bank.learning_path_step s
        WHERE s.learning_path_id = v_path_id AND s.skill_id = '{step["skill_id"]}' AND s.from_level = {step["from_level"]} AND s.to_level = {step["to_level"]}
    ) THEN
        SELECT COALESCE(max(step_order), 0) + 1 INTO v_step_order FROM skill_bank.learning_path_step WHERE learning_path_id = v_path_id;
        INSERT INTO skill_bank.learning_path_step (
            learning_path_id, skill_id, from_level, to_level, step_order, status, lesson_id)
        VALUES (v_path_id, '{step["skill_id"]}', {step["from_level"]}, {step["to_level"]}, v_step_order, '{step["status"]}', v_lesson_id);
    END IF;"""
                )

    # lead-arch pending assignment
    lead_arch = next(p for p in spec["personas"] if p["employee_id"] == "lead-arch")
    pending = lead_arch["pending_assignment"]
    comment = sql_quote(pending["manager_comment"])
    lines.append(
        f"""
    DELETE FROM job_roles.employee_role_assignment
    WHERE employee_id = 'lead-arch' AND assignment_type = 'primary' AND decision_status = 'pending_employee';

    INSERT INTO job_roles.employee_role_assignment (
        assignment_id, employee_id, variant_id, role_level_id, track_id, assignment_type, effective_from,
        assigned_by, is_provisional, seen_version_id, decision_status, manager_comment, proposed_at)
    SELECT gen_random_uuid(), 'lead-arch', picked.variant_id, picked.role_level_id, picked.track_id, 'primary', CURRENT_DATE,
           '{pending["assigned_by"]}', false, picked.active_version_id,
           'pending_employee', '{comment}', now() - interval '2 days'
    FROM (
        SELECT v.variant_id, lv.role_level_id, tr.role_track_id AS track_id, v.active_version_id
        FROM job_roles.role_variant AS v
        JOIN job_roles.role_family AS f ON f.role_family_id = v.role_family_id
        JOIN skill_language.competency AS c ON c.competency_id = v.competency_id
        JOIN job_roles.role_level AS lv ON lv.role_family_id = v.role_family_id AND lv.level_code = '{pending["level"]}'
        LEFT JOIN job_roles.variant_track AS vt ON vt.variant_id = v.variant_id AND vt.is_enabled
        LEFT JOIN job_roles.role_track AS tr ON tr.role_track_id = vt.track_id
        WHERE f.code = '{pending["role_family_code"]}'
          AND c.display_name = 'Application Technology'
        ORDER BY tr.sort_order NULLS LAST
        LIMIT 1
    ) AS picked;
"""
    )

    lines.append(
        f"""
    UPDATE skill_bank.assessment_session
       SET status = 'abandoned', ended_at = COALESCE(ended_at, now())
     WHERE employee_id IN ({", ".join(repr(x) for x in persona_ids)}) AND status = 'in_progress';
END $seed$;
"""
    )
    return "\n".join(lines)


def main() -> None:
    with open(SPEC_PATH, encoding="utf-8") as handle:
        spec = json.load(handle)
    with open(DEMO_SQL, "w", encoding="utf-8") as handle:
        handle.write(gen_demo_sql(spec))

    print("Wrote", DEMO_SQL)


if __name__ == "__main__":
    main()