-- expansion_v2: six Lead/Principal demo employees (offline lessons, assessments, pending lead-arch).
DO $seed$
DECLARE
    rec record;
    v_variant_id uuid;
    v_version_id uuid;
    v_level_id uuid;
    v_track_id uuid;
    v_family_id uuid;
    v_assignment_id uuid;
    v_path_id uuid;
    v_step_id uuid;
    v_lesson_id uuid;
    v_content jsonb;
    v_descriptor text;
    v_offline_lessons boolean := coalesce(current_setting('skillhorizon.demo_offline_lessons', true), 'true') <> 'false';
    v_step_order int;
BEGIN

    INSERT INTO workforce.person (
        employee_id, legal_entity_id, country_code, manager_employee_id, employment_status,
        personal_learning_assigned, display_name, projected_at, email)
    VALUES (
        'lead-dotnet', 'LE-LOCAL', 'IN', 'mgr-microsoft',
        'active', true, 'Lead .NET 01', now(), 'lead-dotnet@local')
    ON CONFLICT (employee_id) DO UPDATE SET
        display_name = EXCLUDED.display_name,
        email = EXCLUDED.email,
        manager_employee_id = EXCLUDED.manager_employee_id,
        personal_learning_assigned = true;
    UPDATE workforce.person SET designation_code = 'senior-manager'
     WHERE employee_id = 'lead-dotnet';
    INSERT INTO workforce.person_competency (employee_id, competency_id)
    SELECT 'lead-dotnet', competency_id FROM taxonomy.competency WHERE code = 'microsoft'
    ON CONFLICT DO NOTHING;
    INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)
    SELECT gen_random_uuid(), 'lead-dotnet', 'employee', now()
    WHERE NOT EXISTS (
        SELECT 1 FROM access.workspace_grant WHERE subject_id = 'lead-dotnet' AND workspace = 'employee');
    INSERT INTO job_roles.skill_profile (employee_id, status, completed_at)
    VALUES ('lead-dotnet', 'done', now())
    ON CONFLICT (employee_id) DO UPDATE SET status = 'done', completed_at = COALESCE(job_roles.skill_profile.completed_at, now());
    INSERT INTO workforce.person (
        employee_id, legal_entity_id, country_code, manager_employee_id, employment_status,
        personal_learning_assigned, display_name, projected_at, email)
    VALUES (
        'principal-dotnet', 'LE-LOCAL', 'IN', 'mgr-microsoft',
        'active', true, 'Principal .NET 01', now(), 'principal-dotnet@local')
    ON CONFLICT (employee_id) DO UPDATE SET
        display_name = EXCLUDED.display_name,
        email = EXCLUDED.email,
        manager_employee_id = EXCLUDED.manager_employee_id,
        personal_learning_assigned = true;
    UPDATE workforce.person SET designation_code = 'director'
     WHERE employee_id = 'principal-dotnet';
    INSERT INTO workforce.person_competency (employee_id, competency_id)
    SELECT 'principal-dotnet', competency_id FROM taxonomy.competency WHERE code = 'microsoft'
    ON CONFLICT DO NOTHING;
    INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)
    SELECT gen_random_uuid(), 'principal-dotnet', 'employee', now()
    WHERE NOT EXISTS (
        SELECT 1 FROM access.workspace_grant WHERE subject_id = 'principal-dotnet' AND workspace = 'employee');
    INSERT INTO job_roles.skill_profile (employee_id, status, completed_at)
    VALUES ('principal-dotnet', 'done', now())
    ON CONFLICT (employee_id) DO UPDATE SET status = 'done', completed_at = COALESCE(job_roles.skill_profile.completed_at, now());
    INSERT INTO workforce.person (
        employee_id, legal_entity_id, country_code, manager_employee_id, employment_status,
        personal_learning_assigned, display_name, projected_at, email)
    VALUES (
        'lead-ai', 'LE-LOCAL', 'IN', 'mgr-emerging-tech',
        'active', true, 'Lead AI 01', now(), 'lead-ai@local')
    ON CONFLICT (employee_id) DO UPDATE SET
        display_name = EXCLUDED.display_name,
        email = EXCLUDED.email,
        manager_employee_id = EXCLUDED.manager_employee_id,
        personal_learning_assigned = true;
    UPDATE workforce.person SET designation_code = 'senior-manager'
     WHERE employee_id = 'lead-ai';
    INSERT INTO workforce.person_competency (employee_id, competency_id)
    SELECT 'lead-ai', competency_id FROM taxonomy.competency WHERE code = 'emerging-tech'
    ON CONFLICT DO NOTHING;
    INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)
    SELECT gen_random_uuid(), 'lead-ai', 'employee', now()
    WHERE NOT EXISTS (
        SELECT 1 FROM access.workspace_grant WHERE subject_id = 'lead-ai' AND workspace = 'employee');
    INSERT INTO job_roles.skill_profile (employee_id, status, completed_at)
    VALUES ('lead-ai', 'done', now())
    ON CONFLICT (employee_id) DO UPDATE SET status = 'done', completed_at = COALESCE(job_roles.skill_profile.completed_at, now());
    INSERT INTO workforce.person (
        employee_id, legal_entity_id, country_code, manager_employee_id, employment_status,
        personal_learning_assigned, display_name, projected_at, email)
    VALUES (
        'lead-react', 'LE-LOCAL', 'IN', 'mgr-apptech',
        'active', true, 'Lead React 01', now(), 'lead-react@local')
    ON CONFLICT (employee_id) DO UPDATE SET
        display_name = EXCLUDED.display_name,
        email = EXCLUDED.email,
        manager_employee_id = EXCLUDED.manager_employee_id,
        personal_learning_assigned = true;
    UPDATE workforce.person SET designation_code = 'senior-manager'
     WHERE employee_id = 'lead-react';
    INSERT INTO workforce.person_competency (employee_id, competency_id)
    SELECT 'lead-react', competency_id FROM taxonomy.competency WHERE code = 'apptech'
    ON CONFLICT DO NOTHING;
    INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)
    SELECT gen_random_uuid(), 'lead-react', 'employee', now()
    WHERE NOT EXISTS (
        SELECT 1 FROM access.workspace_grant WHERE subject_id = 'lead-react' AND workspace = 'employee');
    INSERT INTO job_roles.skill_profile (employee_id, status, completed_at)
    VALUES ('lead-react', 'done', now())
    ON CONFLICT (employee_id) DO UPDATE SET status = 'done', completed_at = COALESCE(job_roles.skill_profile.completed_at, now());
    INSERT INTO workforce.person (
        employee_id, legal_entity_id, country_code, manager_employee_id, employment_status,
        personal_learning_assigned, display_name, projected_at, email)
    VALUES (
        'principal-arch', 'LE-LOCAL', 'IN', 'mgr-apptech',
        'active', true, 'Principal Architect 01', now(), 'principal-arch@local')
    ON CONFLICT (employee_id) DO UPDATE SET
        display_name = EXCLUDED.display_name,
        email = EXCLUDED.email,
        manager_employee_id = EXCLUDED.manager_employee_id,
        personal_learning_assigned = true;
    UPDATE workforce.person SET designation_code = 'director'
     WHERE employee_id = 'principal-arch';
    INSERT INTO workforce.person_competency (employee_id, competency_id)
    SELECT 'principal-arch', competency_id FROM taxonomy.competency WHERE code = 'apptech'
    ON CONFLICT DO NOTHING;
    INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)
    SELECT gen_random_uuid(), 'principal-arch', 'employee', now()
    WHERE NOT EXISTS (
        SELECT 1 FROM access.workspace_grant WHERE subject_id = 'principal-arch' AND workspace = 'employee');
    INSERT INTO job_roles.skill_profile (employee_id, status, completed_at)
    VALUES ('principal-arch', 'done', now())
    ON CONFLICT (employee_id) DO UPDATE SET status = 'done', completed_at = COALESCE(job_roles.skill_profile.completed_at, now());
    INSERT INTO workforce.person (
        employee_id, legal_entity_id, country_code, manager_employee_id, employment_status,
        personal_learning_assigned, display_name, projected_at, email)
    VALUES (
        'lead-arch', 'LE-LOCAL', 'IN', 'mgr-apptech',
        'active', true, 'Lead Architect 01', now(), 'lead-arch@local')
    ON CONFLICT (employee_id) DO UPDATE SET
        display_name = EXCLUDED.display_name,
        email = EXCLUDED.email,
        manager_employee_id = EXCLUDED.manager_employee_id,
        personal_learning_assigned = true;
    UPDATE workforce.person SET designation_code = 'senior-manager'
     WHERE employee_id = 'lead-arch';
    INSERT INTO workforce.person_competency (employee_id, competency_id)
    SELECT 'lead-arch', competency_id FROM taxonomy.competency WHERE code = 'apptech'
    ON CONFLICT DO NOTHING;
    INSERT INTO access.workspace_grant (grant_id, subject_id, workspace, granted_at)
    SELECT gen_random_uuid(), 'lead-arch', 'employee', now()
    WHERE NOT EXISTS (
        SELECT 1 FROM access.workspace_grant WHERE subject_id = 'lead-arch' AND workspace = 'employee');
    INSERT INTO job_roles.skill_profile (employee_id, status, completed_at)
    VALUES ('lead-arch', 'done', now())
    ON CONFLICT (employee_id) DO UPDATE SET status = 'done', completed_at = COALESCE(job_roles.skill_profile.completed_at, now());

    CREATE TEMP TABLE IF NOT EXISTS expansion_demo_role (
        employee_id text PRIMARY KEY,
        family_code text NOT NULL,
        competency_name text NOT NULL,
        level_code text NOT NULL,
        track_name text,
        decision_status text NOT NULL
    ) ON COMMIT DROP;
    TRUNCATE expansion_demo_role;
    INSERT INTO expansion_demo_role VALUES
        ('lead-dotnet', 'RF-BE', 'Microsoft', 'Lead', '.NET', 'approved'),
        ('principal-dotnet', 'RF-BE', 'Microsoft', 'Principal', '.NET', 'approved'),
        ('lead-ai', 'RF-GENAI', 'Emerging Technology', 'Lead', NULL, 'approved'),
        ('lead-react', 'RF-FE', 'Application Technology', 'Lead', 'React', 'approved'),
        ('principal-arch', 'RF-SA', 'Application Technology', 'Principal', NULL, 'approved'),
        ('lead-arch', 'RF-BE', 'Application Technology', 'Senior', '.NET', 'approved');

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


    -- lead-dotnet assessments
    INSERT INTO skill_bank.assessment_session (employee_id, skill_id, assignment_id, kind, start_level, started_at, ended_at, verified_level, status)
    SELECT 'lead-dotnet', seed.skill_id, a.assignment_id, 'initial', seed.level, seed.ended_at, seed.ended_at, seed.verified, 'completed'
    FROM (VALUES
        ('PRG-031', 4, 4, timestamptz '2026-11-12 10:00:00+00'),
        ('PRG-015', 4, 4, timestamptz '2026-11-13 11:00:00+00'),
        ('PRG-032', 2, 2, timestamptz '2026-11-18 09:30:00+00'),
        ('PRG-032', 3, 2, timestamptz '2026-11-18 10:05:00+00'),
        ('APP-020', 3, 3, timestamptz '2026-11-20 14:00:00+00'),
        ('APP-020', 4, 3, timestamptz '2026-11-20 14:40:00+00'),
        ('SEP-031', 3, 3, timestamptz '2026-11-21 15:00:00+00')
    ) AS seed(skill_id, level, verified, ended_at)
    JOIN job_roles.employee_role_assignment a ON a.employee_id = 'lead-dotnet' AND a.assignment_type = 'primary' AND a.effective_to IS NULL
    WHERE a.decision_status = 'approved'
      AND NOT EXISTS (
        SELECT 1 FROM skill_bank.assessment_session s
        WHERE s.employee_id = 'lead-dotnet' AND s.skill_id = seed.skill_id AND s.ended_at = seed.ended_at);
    INSERT INTO job_roles.person_skill_level (person_skill_level_id, employee_id, skill_id, current_level, assessed_on, source, created_at)
    SELECT gen_random_uuid(), 'lead-dotnet', s.skill_id, seed.level, seed.assessed_on::date, 'assessment', now()
    FROM (VALUES
        ('PRG-031', 4, '2026-11-12'),
        ('PRG-015', 4, '2026-11-13'),
        ('PRG-032', 2, '2026-11-18'),
        ('APP-020', 3, '2026-11-20'),
        ('SEP-031', 3, '2026-11-21')
    ) AS seed(public_code, level, assessed_on)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT ON CONSTRAINT person_skill_level_once DO UPDATE SET
        current_level = GREATEST(job_roles.person_skill_level.current_level, EXCLUDED.current_level),
        assessed_on = GREATEST(job_roles.person_skill_level.assessed_on, EXCLUDED.assessed_on);

    -- lead-dotnet self-added skills
    INSERT INTO workforce.person_declared_skill (employee_id, skill_id, skill_code, note, recorded_at, proficiency_rank)
    SELECT 'lead-dotnet', s.skill_id, s.public_code, 'Demo self-added skill', now(), seed.rank
    FROM (VALUES
        ('SEP-007', 2::smallint),
        ('SEC-009', 1::smallint)
    ) AS seed(public_code, rank)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET proficiency_rank = EXCLUDED.proficiency_rank;
    INSERT INTO skill_bank.employee_skill_progress (
        employee_id, skill_id, assignment_id, target_level, verified_level, gap, is_core, status, last_assessed_at, updated_at)
    SELECT 'lead-dotnet', seed.public_code, NULL, seed.target, seed.verified, seed.gap, false, seed.status, seed.last_at, now()
    FROM (VALUES
        ('SEP-007', 2::smallint, 0::smallint, 2::smallint, 'not_tested', NULL::timestamptz),
        ('SEC-009', 1::smallint, 1::smallint, 0::smallint, 'at_target', timestamptz '2026-10-01 10:00:00+00')
    ) AS seed(public_code, target, verified, gap, status, last_at)
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET
        assignment_id = NULL,
        target_level = EXCLUDED.target_level,
        verified_level = EXCLUDED.verified_level,
        gap = EXCLUDED.gap,
        status = EXCLUDED.status,
        last_assessed_at = EXCLUDED.last_assessed_at,
        updated_at = now()
    WHERE skill_bank.employee_skill_progress.assignment_id IS NULL;

    -- lead-dotnet learning path
    IF v_offline_lessons THEN
        SELECT id INTO v_descriptor FROM skill_bank.skill_level_descriptor
         WHERE skill_id = 'PRG-032' AND level = 3 LIMIT 1;
        IF v_descriptor IS NULL THEN
            RAISE EXCEPTION 'expansion demo: missing descriptor for % level %', 'PRG-032', 3;
        END IF;
        v_content := jsonb_build_object(
            'schema_version', 'lesson-1.0',
            'skill_id', 'PRG-032',
            'title', '.NET runtime, dependency injection and configuration in depth',
            'estimated_minutes', 25,
            'intro', jsonb_build_object('title', 'Before you start', 'body', 'Seeded expansion_v2 demo lesson.'),
            'sub_topics', jsonb_build_array(
                jsonb_build_object(
                    'sub_topic_id', 'expansion-core',
                    'title', 'Core ideas',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'explanation', 'body', '.NET runtime, dependency injection and configuration in depth: close this gap with focused practice.'),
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
         WHERE skill_id = 'PRG-032' AND level = 3 AND status = 'live' LIMIT 1;
        IF v_lesson_id IS NULL THEN
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status,
                ai_skill_version_id, check_result, generation_attempts)
            VALUES (
                'PRG-032', 3, v_descriptor,
                'Demo lesson: .NET runtime, dependency injection and configuration in depth.', v_content, 'live', 'lesson-writer@1.0.0', 'passed', 1)
            RETURNING id INTO v_lesson_id;
        END IF;
    ELSE
        v_lesson_id := NULL;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM skill_bank.learning_path p WHERE p.employee_id = 'lead-dotnet' AND p.status = 'active') THEN
        INSERT INTO skill_bank.learning_path (employee_id, kind, status)
        VALUES ('lead-dotnet', 'role', 'active')
        RETURNING id INTO v_path_id;
    ELSE
        SELECT id INTO v_path_id FROM skill_bank.learning_path WHERE employee_id = 'lead-dotnet' AND status = 'active' LIMIT 1;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM skill_bank.learning_path_step s
        WHERE s.learning_path_id = v_path_id AND s.skill_id = 'PRG-032' AND s.from_level = 2 AND s.to_level = 3
    ) THEN
        SELECT COALESCE(max(step_order), 0) + 1 INTO v_step_order FROM skill_bank.learning_path_step WHERE learning_path_id = v_path_id;
        INSERT INTO skill_bank.learning_path_step (
            learning_path_id, skill_id, from_level, to_level, step_order, status, lesson_id)
        VALUES (v_path_id, 'PRG-032', 2, 3, v_step_order, 'open', v_lesson_id);
    END IF;
    IF v_offline_lessons THEN
        SELECT id INTO v_descriptor FROM skill_bank.skill_level_descriptor
         WHERE skill_id = 'PRG-032' AND level = 4 LIMIT 1;
        IF v_descriptor IS NULL THEN
            RAISE EXCEPTION 'expansion demo: missing descriptor for % level %', 'PRG-032', 4;
        END IF;
        v_content := jsonb_build_object(
            'schema_version', 'lesson-1.0',
            'skill_id', 'PRG-032',
            'title', 'Designing and diagnosing .NET services: hosting, performance and upgrades',
            'estimated_minutes', 25,
            'intro', jsonb_build_object('title', 'Before you start', 'body', 'Seeded expansion_v2 demo lesson.'),
            'sub_topics', jsonb_build_array(
                jsonb_build_object(
                    'sub_topic_id', 'expansion-core',
                    'title', 'Core ideas',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'explanation', 'body', 'Designing and diagnosing .NET services: hosting, performance and upgrades: close this gap with focused practice.'),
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
         WHERE skill_id = 'PRG-032' AND level = 4 AND status = 'live' LIMIT 1;
        IF v_lesson_id IS NULL THEN
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status,
                ai_skill_version_id, check_result, generation_attempts)
            VALUES (
                'PRG-032', 4, v_descriptor,
                'Demo lesson: Designing and diagnosing .NET services: hosting, performance and upgrades.', v_content, 'live', 'lesson-writer@1.0.0', 'passed', 1)
            RETURNING id INTO v_lesson_id;
        END IF;
    ELSE
        v_lesson_id := NULL;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM skill_bank.learning_path p WHERE p.employee_id = 'lead-dotnet' AND p.status = 'active') THEN
        INSERT INTO skill_bank.learning_path (employee_id, kind, status)
        VALUES ('lead-dotnet', 'role', 'active')
        RETURNING id INTO v_path_id;
    ELSE
        SELECT id INTO v_path_id FROM skill_bank.learning_path WHERE employee_id = 'lead-dotnet' AND status = 'active' LIMIT 1;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM skill_bank.learning_path_step s
        WHERE s.learning_path_id = v_path_id AND s.skill_id = 'PRG-032' AND s.from_level = 3 AND s.to_level = 4
    ) THEN
        SELECT COALESCE(max(step_order), 0) + 1 INTO v_step_order FROM skill_bank.learning_path_step WHERE learning_path_id = v_path_id;
        INSERT INTO skill_bank.learning_path_step (
            learning_path_id, skill_id, from_level, to_level, step_order, status, lesson_id)
        VALUES (v_path_id, 'PRG-032', 3, 4, v_step_order, 'open', v_lesson_id);
    END IF;
    IF v_offline_lessons THEN
        SELECT id INTO v_descriptor FROM skill_bank.skill_level_descriptor
         WHERE skill_id = 'APP-020' AND level = 4 LIMIT 1;
        IF v_descriptor IS NULL THEN
            RAISE EXCEPTION 'expansion demo: missing descriptor for % level %', 'APP-020', 4;
        END IF;
        v_content := jsonb_build_object(
            'schema_version', 'lesson-1.0',
            'skill_id', 'APP-020',
            'title', 'REST API design for lead engineers: versioning, errors and security',
            'estimated_minutes', 25,
            'intro', jsonb_build_object('title', 'Before you start', 'body', 'Seeded expansion_v2 demo lesson.'),
            'sub_topics', jsonb_build_array(
                jsonb_build_object(
                    'sub_topic_id', 'expansion-core',
                    'title', 'Core ideas',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'explanation', 'body', 'REST API design for lead engineers: versioning, errors and security: close this gap with focused practice.'),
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
         WHERE skill_id = 'APP-020' AND level = 4 AND status = 'live' LIMIT 1;
        IF v_lesson_id IS NULL THEN
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status,
                ai_skill_version_id, check_result, generation_attempts)
            VALUES (
                'APP-020', 4, v_descriptor,
                'Demo lesson: REST API design for lead engineers: versioning, errors and security.', v_content, 'live', 'lesson-writer@1.0.0', 'passed', 1)
            RETURNING id INTO v_lesson_id;
        END IF;
    ELSE
        v_lesson_id := NULL;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM skill_bank.learning_path p WHERE p.employee_id = 'lead-dotnet' AND p.status = 'active') THEN
        INSERT INTO skill_bank.learning_path (employee_id, kind, status)
        VALUES ('lead-dotnet', 'role', 'active')
        RETURNING id INTO v_path_id;
    ELSE
        SELECT id INTO v_path_id FROM skill_bank.learning_path WHERE employee_id = 'lead-dotnet' AND status = 'active' LIMIT 1;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM skill_bank.learning_path_step s
        WHERE s.learning_path_id = v_path_id AND s.skill_id = 'APP-020' AND s.from_level = 3 AND s.to_level = 4
    ) THEN
        SELECT COALESCE(max(step_order), 0) + 1 INTO v_step_order FROM skill_bank.learning_path_step WHERE learning_path_id = v_path_id;
        INSERT INTO skill_bank.learning_path_step (
            learning_path_id, skill_id, from_level, to_level, step_order, status, lesson_id)
        VALUES (v_path_id, 'APP-020', 3, 4, v_step_order, 'in_progress', v_lesson_id);
    END IF;

    -- principal-dotnet assessments
    INSERT INTO skill_bank.assessment_session (employee_id, skill_id, assignment_id, kind, start_level, started_at, ended_at, verified_level, status)
    SELECT 'principal-dotnet', seed.skill_id, a.assignment_id, 'initial', seed.level, seed.ended_at, seed.ended_at, seed.verified, 'completed'
    FROM (VALUES
        ('PRG-032', 5, 5, timestamptz '2026-11-10 10:00:00+00'),
        ('PRG-031', 5, 5, timestamptz '2026-11-11 10:00:00+00'),
        ('SEP-031', 4, 4, timestamptz '2026-11-14 16:00:00+00'),
        ('PRG-015', 3, 3, timestamptz '2026-11-17 10:00:00+00'),
        ('PRG-015', 4, 3, timestamptz '2026-11-17 10:30:00+00'),
        ('APP-020', 4, 4, timestamptz '2026-11-19 13:00:00+00'),
        ('APP-020', 5, 4, timestamptz '2026-11-19 13:45:00+00')
    ) AS seed(skill_id, level, verified, ended_at)
    JOIN job_roles.employee_role_assignment a ON a.employee_id = 'principal-dotnet' AND a.assignment_type = 'primary' AND a.effective_to IS NULL
    WHERE a.decision_status = 'approved'
      AND NOT EXISTS (
        SELECT 1 FROM skill_bank.assessment_session s
        WHERE s.employee_id = 'principal-dotnet' AND s.skill_id = seed.skill_id AND s.ended_at = seed.ended_at);
    INSERT INTO job_roles.person_skill_level (person_skill_level_id, employee_id, skill_id, current_level, assessed_on, source, created_at)
    SELECT gen_random_uuid(), 'principal-dotnet', s.skill_id, seed.level, seed.assessed_on::date, 'assessment', now()
    FROM (VALUES
        ('PRG-032', 5, '2026-11-10'),
        ('PRG-031', 5, '2026-11-11'),
        ('SEP-031', 4, '2026-11-14'),
        ('PRG-015', 3, '2026-11-17'),
        ('APP-020', 4, '2026-11-19')
    ) AS seed(public_code, level, assessed_on)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT ON CONSTRAINT person_skill_level_once DO UPDATE SET
        current_level = GREATEST(job_roles.person_skill_level.current_level, EXCLUDED.current_level),
        assessed_on = GREATEST(job_roles.person_skill_level.assessed_on, EXCLUDED.assessed_on);

    -- principal-dotnet self-added skills
    INSERT INTO workforce.person_declared_skill (employee_id, skill_id, skill_code, note, recorded_at, proficiency_rank)
    SELECT 'principal-dotnet', s.skill_id, s.public_code, 'Demo self-added skill', now(), seed.rank
    FROM (VALUES
        ('SEP-007', 3::smallint),
        ('AIM-096', 1::smallint)
    ) AS seed(public_code, rank)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET proficiency_rank = EXCLUDED.proficiency_rank;
    INSERT INTO skill_bank.employee_skill_progress (
        employee_id, skill_id, assignment_id, target_level, verified_level, gap, is_core, status, last_assessed_at, updated_at)
    SELECT 'principal-dotnet', seed.public_code, NULL, seed.target, seed.verified, seed.gap, false, seed.status, seed.last_at, now()
    FROM (VALUES
        ('SEP-007', 3::smallint, 3::smallint, 0::smallint, 'at_target', timestamptz '2026-10-01 10:00:00+00'),
        ('AIM-096', 1::smallint, 0::smallint, 1::smallint, 'not_tested', NULL::timestamptz)
    ) AS seed(public_code, target, verified, gap, status, last_at)
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET
        assignment_id = NULL,
        target_level = EXCLUDED.target_level,
        verified_level = EXCLUDED.verified_level,
        gap = EXCLUDED.gap,
        status = EXCLUDED.status,
        last_assessed_at = EXCLUDED.last_assessed_at,
        updated_at = now()
    WHERE skill_bank.employee_skill_progress.assignment_id IS NULL;

    -- principal-dotnet learning path
    IF v_offline_lessons THEN
        SELECT id INTO v_descriptor FROM skill_bank.skill_level_descriptor
         WHERE skill_id = 'PRG-015' AND level = 4 LIMIT 1;
        IF v_descriptor IS NULL THEN
            RAISE EXCEPTION 'expansion demo: missing descriptor for % level %', 'PRG-015', 4;
        END IF;
        v_content := jsonb_build_object(
            'schema_version', 'lesson-1.0',
            'skill_id', 'PRG-015',
            'title', 'Advanced SQL for senior engineers: indexing, plans and concurrency',
            'estimated_minutes', 25,
            'intro', jsonb_build_object('title', 'Before you start', 'body', 'Seeded expansion_v2 demo lesson.'),
            'sub_topics', jsonb_build_array(
                jsonb_build_object(
                    'sub_topic_id', 'expansion-core',
                    'title', 'Core ideas',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'explanation', 'body', 'Advanced SQL for senior engineers: indexing, plans and concurrency: close this gap with focused practice.'),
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
         WHERE skill_id = 'PRG-015' AND level = 4 AND status = 'live' LIMIT 1;
        IF v_lesson_id IS NULL THEN
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status,
                ai_skill_version_id, check_result, generation_attempts)
            VALUES (
                'PRG-015', 4, v_descriptor,
                'Demo lesson: Advanced SQL for senior engineers: indexing, plans and concurrency.', v_content, 'live', 'lesson-writer@1.0.0', 'passed', 1)
            RETURNING id INTO v_lesson_id;
        END IF;
    ELSE
        v_lesson_id := NULL;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM skill_bank.learning_path p WHERE p.employee_id = 'principal-dotnet' AND p.status = 'active') THEN
        INSERT INTO skill_bank.learning_path (employee_id, kind, status)
        VALUES ('principal-dotnet', 'role', 'active')
        RETURNING id INTO v_path_id;
    ELSE
        SELECT id INTO v_path_id FROM skill_bank.learning_path WHERE employee_id = 'principal-dotnet' AND status = 'active' LIMIT 1;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM skill_bank.learning_path_step s
        WHERE s.learning_path_id = v_path_id AND s.skill_id = 'PRG-015' AND s.from_level = 3 AND s.to_level = 4
    ) THEN
        SELECT COALESCE(max(step_order), 0) + 1 INTO v_step_order FROM skill_bank.learning_path_step WHERE learning_path_id = v_path_id;
        INSERT INTO skill_bank.learning_path_step (
            learning_path_id, skill_id, from_level, to_level, step_order, status, lesson_id)
        VALUES (v_path_id, 'PRG-015', 3, 4, v_step_order, 'open', v_lesson_id);
    END IF;
    IF v_offline_lessons THEN
        SELECT id INTO v_descriptor FROM skill_bank.skill_level_descriptor
         WHERE skill_id = 'APP-020' AND level = 5 LIMIT 1;
        IF v_descriptor IS NULL THEN
            RAISE EXCEPTION 'expansion demo: missing descriptor for % level %', 'APP-020', 5;
        END IF;
        v_content := jsonb_build_object(
            'schema_version', 'lesson-1.0',
            'skill_id', 'APP-020',
            'title', 'API strategy and governance across services',
            'estimated_minutes', 25,
            'intro', jsonb_build_object('title', 'Before you start', 'body', 'Seeded expansion_v2 demo lesson.'),
            'sub_topics', jsonb_build_array(
                jsonb_build_object(
                    'sub_topic_id', 'expansion-core',
                    'title', 'Core ideas',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'explanation', 'body', 'API strategy and governance across services: close this gap with focused practice.'),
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
         WHERE skill_id = 'APP-020' AND level = 5 AND status = 'live' LIMIT 1;
        IF v_lesson_id IS NULL THEN
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status,
                ai_skill_version_id, check_result, generation_attempts)
            VALUES (
                'APP-020', 5, v_descriptor,
                'Demo lesson: API strategy and governance across services.', v_content, 'live', 'lesson-writer@1.0.0', 'passed', 1)
            RETURNING id INTO v_lesson_id;
        END IF;
    ELSE
        v_lesson_id := NULL;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM skill_bank.learning_path p WHERE p.employee_id = 'principal-dotnet' AND p.status = 'active') THEN
        INSERT INTO skill_bank.learning_path (employee_id, kind, status)
        VALUES ('principal-dotnet', 'role', 'active')
        RETURNING id INTO v_path_id;
    ELSE
        SELECT id INTO v_path_id FROM skill_bank.learning_path WHERE employee_id = 'principal-dotnet' AND status = 'active' LIMIT 1;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM skill_bank.learning_path_step s
        WHERE s.learning_path_id = v_path_id AND s.skill_id = 'APP-020' AND s.from_level = 4 AND s.to_level = 5
    ) THEN
        SELECT COALESCE(max(step_order), 0) + 1 INTO v_step_order FROM skill_bank.learning_path_step WHERE learning_path_id = v_path_id;
        INSERT INTO skill_bank.learning_path_step (
            learning_path_id, skill_id, from_level, to_level, step_order, status, lesson_id)
        VALUES (v_path_id, 'APP-020', 4, 5, v_step_order, 'open', v_lesson_id);
    END IF;

    -- lead-ai assessments
    INSERT INTO skill_bank.assessment_session (employee_id, skill_id, assignment_id, kind, start_level, started_at, ended_at, verified_level, status)
    SELECT 'lead-ai', seed.skill_id, a.assignment_id, 'initial', seed.level, seed.ended_at, seed.ended_at, seed.verified, 'completed'
    FROM (VALUES
        ('PRG-014', 4, 4, timestamptz '2026-11-09 10:00:00+00'),
        ('AIM-096', 4, 4, timestamptz '2026-11-10 12:00:00+00'),
        ('AIM-095', 3, 3, timestamptz '2026-11-16 09:00:00+00'),
        ('AIM-095', 4, 3, timestamptz '2026-11-16 09:40:00+00'),
        ('AIM-106', 2, 2, timestamptz '2026-11-18 11:00:00+00'),
        ('AIM-106', 3, 2, timestamptz '2026-11-18 11:35:00+00')
    ) AS seed(skill_id, level, verified, ended_at)
    JOIN job_roles.employee_role_assignment a ON a.employee_id = 'lead-ai' AND a.assignment_type = 'primary' AND a.effective_to IS NULL
    WHERE a.decision_status = 'approved'
      AND NOT EXISTS (
        SELECT 1 FROM skill_bank.assessment_session s
        WHERE s.employee_id = 'lead-ai' AND s.skill_id = seed.skill_id AND s.ended_at = seed.ended_at);
    INSERT INTO job_roles.person_skill_level (person_skill_level_id, employee_id, skill_id, current_level, assessed_on, source, created_at)
    SELECT gen_random_uuid(), 'lead-ai', s.skill_id, seed.level, seed.assessed_on::date, 'assessment', now()
    FROM (VALUES
        ('PRG-014', 4, '2026-11-09'),
        ('AIM-096', 4, '2026-11-10'),
        ('AIM-095', 3, '2026-11-16'),
        ('AIM-106', 2, '2026-11-18')
    ) AS seed(public_code, level, assessed_on)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT ON CONSTRAINT person_skill_level_once DO UPDATE SET
        current_level = GREATEST(job_roles.person_skill_level.current_level, EXCLUDED.current_level),
        assessed_on = GREATEST(job_roles.person_skill_level.assessed_on, EXCLUDED.assessed_on);

    -- lead-ai self-added skills
    INSERT INTO workforce.person_declared_skill (employee_id, skill_id, skill_code, note, recorded_at, proficiency_rank)
    SELECT 'lead-ai', s.skill_id, s.public_code, 'Demo self-added skill', now(), seed.rank
    FROM (VALUES
        ('SEP-007', 1::smallint),
        ('AIM-160', 2::smallint)
    ) AS seed(public_code, rank)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET proficiency_rank = EXCLUDED.proficiency_rank;
    INSERT INTO skill_bank.employee_skill_progress (
        employee_id, skill_id, assignment_id, target_level, verified_level, gap, is_core, status, last_assessed_at, updated_at)
    SELECT 'lead-ai', seed.public_code, NULL, seed.target, seed.verified, seed.gap, false, seed.status, seed.last_at, now()
    FROM (VALUES
        ('SEP-007', 1::smallint, 0::smallint, 1::smallint, 'not_tested', NULL::timestamptz),
        ('AIM-160', 2::smallint, 2::smallint, 0::smallint, 'at_target', timestamptz '2026-10-01 10:00:00+00')
    ) AS seed(public_code, target, verified, gap, status, last_at)
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET
        assignment_id = NULL,
        target_level = EXCLUDED.target_level,
        verified_level = EXCLUDED.verified_level,
        gap = EXCLUDED.gap,
        status = EXCLUDED.status,
        last_assessed_at = EXCLUDED.last_assessed_at,
        updated_at = now()
    WHERE skill_bank.employee_skill_progress.assignment_id IS NULL;

    -- lead-ai learning path
    IF v_offline_lessons THEN
        SELECT id INTO v_descriptor FROM skill_bank.skill_level_descriptor
         WHERE skill_id = 'AIM-106' AND level = 3 LIMIT 1;
        IF v_descriptor IS NULL THEN
            RAISE EXCEPTION 'expansion demo: missing descriptor for % level %', 'AIM-106', 3;
        END IF;
        v_content := jsonb_build_object(
            'schema_version', 'lesson-1.0',
            'skill_id', 'AIM-106',
            'title', 'Building retrieval pipelines: chunking, retrieval and grounding',
            'estimated_minutes', 25,
            'intro', jsonb_build_object('title', 'Before you start', 'body', 'Seeded expansion_v2 demo lesson.'),
            'sub_topics', jsonb_build_array(
                jsonb_build_object(
                    'sub_topic_id', 'expansion-core',
                    'title', 'Core ideas',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'explanation', 'body', 'Building retrieval pipelines: chunking, retrieval and grounding: close this gap with focused practice.'),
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
         WHERE skill_id = 'AIM-106' AND level = 3 AND status = 'live' LIMIT 1;
        IF v_lesson_id IS NULL THEN
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status,
                ai_skill_version_id, check_result, generation_attempts)
            VALUES (
                'AIM-106', 3, v_descriptor,
                'Demo lesson: Building retrieval pipelines: chunking, retrieval and grounding.', v_content, 'live', 'lesson-writer@1.0.0', 'passed', 1)
            RETURNING id INTO v_lesson_id;
        END IF;
    ELSE
        v_lesson_id := NULL;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM skill_bank.learning_path p WHERE p.employee_id = 'lead-ai' AND p.status = 'active') THEN
        INSERT INTO skill_bank.learning_path (employee_id, kind, status)
        VALUES ('lead-ai', 'role', 'active')
        RETURNING id INTO v_path_id;
    ELSE
        SELECT id INTO v_path_id FROM skill_bank.learning_path WHERE employee_id = 'lead-ai' AND status = 'active' LIMIT 1;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM skill_bank.learning_path_step s
        WHERE s.learning_path_id = v_path_id AND s.skill_id = 'AIM-106' AND s.from_level = 2 AND s.to_level = 3
    ) THEN
        SELECT COALESCE(max(step_order), 0) + 1 INTO v_step_order FROM skill_bank.learning_path_step WHERE learning_path_id = v_path_id;
        INSERT INTO skill_bank.learning_path_step (
            learning_path_id, skill_id, from_level, to_level, step_order, status, lesson_id)
        VALUES (v_path_id, 'AIM-106', 2, 3, v_step_order, 'in_progress', v_lesson_id);
    END IF;
    IF v_offline_lessons THEN
        SELECT id INTO v_descriptor FROM skill_bank.skill_level_descriptor
         WHERE skill_id = 'AIM-106' AND level = 4 LIMIT 1;
        IF v_descriptor IS NULL THEN
            RAISE EXCEPTION 'expansion demo: missing descriptor for % level %', 'AIM-106', 4;
        END IF;
        v_content := jsonb_build_object(
            'schema_version', 'lesson-1.0',
            'skill_id', 'AIM-106',
            'title', 'Evaluating and operating RAG systems at scale',
            'estimated_minutes', 25,
            'intro', jsonb_build_object('title', 'Before you start', 'body', 'Seeded expansion_v2 demo lesson.'),
            'sub_topics', jsonb_build_array(
                jsonb_build_object(
                    'sub_topic_id', 'expansion-core',
                    'title', 'Core ideas',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'explanation', 'body', 'Evaluating and operating RAG systems at scale: close this gap with focused practice.'),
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
         WHERE skill_id = 'AIM-106' AND level = 4 AND status = 'live' LIMIT 1;
        IF v_lesson_id IS NULL THEN
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status,
                ai_skill_version_id, check_result, generation_attempts)
            VALUES (
                'AIM-106', 4, v_descriptor,
                'Demo lesson: Evaluating and operating RAG systems at scale.', v_content, 'live', 'lesson-writer@1.0.0', 'passed', 1)
            RETURNING id INTO v_lesson_id;
        END IF;
    ELSE
        v_lesson_id := NULL;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM skill_bank.learning_path p WHERE p.employee_id = 'lead-ai' AND p.status = 'active') THEN
        INSERT INTO skill_bank.learning_path (employee_id, kind, status)
        VALUES ('lead-ai', 'role', 'active')
        RETURNING id INTO v_path_id;
    ELSE
        SELECT id INTO v_path_id FROM skill_bank.learning_path WHERE employee_id = 'lead-ai' AND status = 'active' LIMIT 1;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM skill_bank.learning_path_step s
        WHERE s.learning_path_id = v_path_id AND s.skill_id = 'AIM-106' AND s.from_level = 3 AND s.to_level = 4
    ) THEN
        SELECT COALESCE(max(step_order), 0) + 1 INTO v_step_order FROM skill_bank.learning_path_step WHERE learning_path_id = v_path_id;
        INSERT INTO skill_bank.learning_path_step (
            learning_path_id, skill_id, from_level, to_level, step_order, status, lesson_id)
        VALUES (v_path_id, 'AIM-106', 3, 4, v_step_order, 'open', v_lesson_id);
    END IF;
    IF v_offline_lessons THEN
        SELECT id INTO v_descriptor FROM skill_bank.skill_level_descriptor
         WHERE skill_id = 'AIM-095' AND level = 4 LIMIT 1;
        IF v_descriptor IS NULL THEN
            RAISE EXCEPTION 'expansion demo: missing descriptor for % level %', 'AIM-095', 4;
        END IF;
        v_content := jsonb_build_object(
            'schema_version', 'lesson-1.0',
            'skill_id', 'AIM-095',
            'title', 'LLM behaviour, limits and model selection for solution leads',
            'estimated_minutes', 25,
            'intro', jsonb_build_object('title', 'Before you start', 'body', 'Seeded expansion_v2 demo lesson.'),
            'sub_topics', jsonb_build_array(
                jsonb_build_object(
                    'sub_topic_id', 'expansion-core',
                    'title', 'Core ideas',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'explanation', 'body', 'LLM behaviour, limits and model selection for solution leads: close this gap with focused practice.'),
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
         WHERE skill_id = 'AIM-095' AND level = 4 AND status = 'live' LIMIT 1;
        IF v_lesson_id IS NULL THEN
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status,
                ai_skill_version_id, check_result, generation_attempts)
            VALUES (
                'AIM-095', 4, v_descriptor,
                'Demo lesson: LLM behaviour, limits and model selection for solution leads.', v_content, 'live', 'lesson-writer@1.0.0', 'passed', 1)
            RETURNING id INTO v_lesson_id;
        END IF;
    ELSE
        v_lesson_id := NULL;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM skill_bank.learning_path p WHERE p.employee_id = 'lead-ai' AND p.status = 'active') THEN
        INSERT INTO skill_bank.learning_path (employee_id, kind, status)
        VALUES ('lead-ai', 'role', 'active')
        RETURNING id INTO v_path_id;
    ELSE
        SELECT id INTO v_path_id FROM skill_bank.learning_path WHERE employee_id = 'lead-ai' AND status = 'active' LIMIT 1;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM skill_bank.learning_path_step s
        WHERE s.learning_path_id = v_path_id AND s.skill_id = 'AIM-095' AND s.from_level = 3 AND s.to_level = 4
    ) THEN
        SELECT COALESCE(max(step_order), 0) + 1 INTO v_step_order FROM skill_bank.learning_path_step WHERE learning_path_id = v_path_id;
        INSERT INTO skill_bank.learning_path_step (
            learning_path_id, skill_id, from_level, to_level, step_order, status, lesson_id)
        VALUES (v_path_id, 'AIM-095', 3, 4, v_step_order, 'open', v_lesson_id);
    END IF;

    -- lead-react assessments
    INSERT INTO skill_bank.assessment_session (employee_id, skill_id, assignment_id, kind, start_level, started_at, ended_at, verified_level, status)
    SELECT 'lead-react', seed.skill_id, a.assignment_id, 'initial', seed.level, seed.ended_at, seed.ended_at, seed.verified, 'completed'
    FROM (VALUES
        ('PRG-037', 4, 4, timestamptz '2026-11-11 14:00:00+00'),
        ('PRG-013', 3, 3, timestamptz '2026-11-15 10:00:00+00'),
        ('PRG-013', 4, 3, timestamptz '2026-11-15 10:35:00+00')
    ) AS seed(skill_id, level, verified, ended_at)
    JOIN job_roles.employee_role_assignment a ON a.employee_id = 'lead-react' AND a.assignment_type = 'primary' AND a.effective_to IS NULL
    WHERE a.decision_status = 'approved'
      AND NOT EXISTS (
        SELECT 1 FROM skill_bank.assessment_session s
        WHERE s.employee_id = 'lead-react' AND s.skill_id = seed.skill_id AND s.ended_at = seed.ended_at);
    INSERT INTO job_roles.person_skill_level (person_skill_level_id, employee_id, skill_id, current_level, assessed_on, source, created_at)
    SELECT gen_random_uuid(), 'lead-react', s.skill_id, seed.level, seed.assessed_on::date, 'assessment', now()
    FROM (VALUES
        ('PRG-037', 4, '2026-11-11'),
        ('PRG-013', 3, '2026-11-15')
    ) AS seed(public_code, level, assessed_on)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT ON CONSTRAINT person_skill_level_once DO UPDATE SET
        current_level = GREATEST(job_roles.person_skill_level.current_level, EXCLUDED.current_level),
        assessed_on = GREATEST(job_roles.person_skill_level.assessed_on, EXCLUDED.assessed_on);

    -- lead-react self-added skills
    INSERT INTO workforce.person_declared_skill (employee_id, skill_id, skill_code, note, recorded_at, proficiency_rank)
    SELECT 'lead-react', s.skill_id, s.public_code, 'Demo self-added skill', now(), seed.rank
    FROM (VALUES
        ('SEP-007', 1::smallint),
        ('SEP-031', 2::smallint)
    ) AS seed(public_code, rank)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET proficiency_rank = EXCLUDED.proficiency_rank;
    INSERT INTO skill_bank.employee_skill_progress (
        employee_id, skill_id, assignment_id, target_level, verified_level, gap, is_core, status, last_assessed_at, updated_at)
    SELECT 'lead-react', seed.public_code, NULL, seed.target, seed.verified, seed.gap, false, seed.status, seed.last_at, now()
    FROM (VALUES
        ('SEP-007', 1::smallint, 0::smallint, 1::smallint, 'not_tested', NULL::timestamptz),
        ('SEP-031', 2::smallint, 2::smallint, 0::smallint, 'at_target', timestamptz '2026-10-01 10:00:00+00')
    ) AS seed(public_code, target, verified, gap, status, last_at)
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET
        assignment_id = NULL,
        target_level = EXCLUDED.target_level,
        verified_level = EXCLUDED.verified_level,
        gap = EXCLUDED.gap,
        status = EXCLUDED.status,
        last_assessed_at = EXCLUDED.last_assessed_at,
        updated_at = now()
    WHERE skill_bank.employee_skill_progress.assignment_id IS NULL;

    -- lead-react learning path
    IF v_offline_lessons THEN
        SELECT id INTO v_descriptor FROM skill_bank.skill_level_descriptor
         WHERE skill_id = 'PRG-013' AND level = 4 LIMIT 1;
        IF v_descriptor IS NULL THEN
            RAISE EXCEPTION 'expansion demo: missing descriptor for % level %', 'PRG-013', 4;
        END IF;
        v_content := jsonb_build_object(
            'schema_version', 'lesson-1.0',
            'skill_id', 'PRG-013',
            'title', 'Advanced TypeScript: generics, conditional types and type-safe React',
            'estimated_minutes', 25,
            'intro', jsonb_build_object('title', 'Before you start', 'body', 'Seeded expansion_v2 demo lesson.'),
            'sub_topics', jsonb_build_array(
                jsonb_build_object(
                    'sub_topic_id', 'expansion-core',
                    'title', 'Core ideas',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'explanation', 'body', 'Advanced TypeScript: generics, conditional types and type-safe React: close this gap with focused practice.'),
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
         WHERE skill_id = 'PRG-013' AND level = 4 AND status = 'live' LIMIT 1;
        IF v_lesson_id IS NULL THEN
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status,
                ai_skill_version_id, check_result, generation_attempts)
            VALUES (
                'PRG-013', 4, v_descriptor,
                'Demo lesson: Advanced TypeScript: generics, conditional types and type-safe React.', v_content, 'live', 'lesson-writer@1.0.0', 'passed', 1)
            RETURNING id INTO v_lesson_id;
        END IF;
    ELSE
        v_lesson_id := NULL;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM skill_bank.learning_path p WHERE p.employee_id = 'lead-react' AND p.status = 'active') THEN
        INSERT INTO skill_bank.learning_path (employee_id, kind, status)
        VALUES ('lead-react', 'role', 'active')
        RETURNING id INTO v_path_id;
    ELSE
        SELECT id INTO v_path_id FROM skill_bank.learning_path WHERE employee_id = 'lead-react' AND status = 'active' LIMIT 1;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM skill_bank.learning_path_step s
        WHERE s.learning_path_id = v_path_id AND s.skill_id = 'PRG-013' AND s.from_level = 3 AND s.to_level = 4
    ) THEN
        SELECT COALESCE(max(step_order), 0) + 1 INTO v_step_order FROM skill_bank.learning_path_step WHERE learning_path_id = v_path_id;
        INSERT INTO skill_bank.learning_path_step (
            learning_path_id, skill_id, from_level, to_level, step_order, status, lesson_id)
        VALUES (v_path_id, 'PRG-013', 3, 4, v_step_order, 'open', v_lesson_id);
    END IF;
    IF v_offline_lessons THEN
        SELECT id INTO v_descriptor FROM skill_bank.skill_level_descriptor
         WHERE skill_id = 'PRG-012' AND level = 1 LIMIT 1;
        IF v_descriptor IS NULL THEN
            RAISE EXCEPTION 'expansion demo: missing descriptor for % level %', 'PRG-012', 1;
        END IF;
        v_content := jsonb_build_object(
            'schema_version', 'lesson-1.0',
            'skill_id', 'PRG-012',
            'title', 'JavaScript foundations for UI engineers',
            'estimated_minutes', 25,
            'intro', jsonb_build_object('title', 'Before you start', 'body', 'Seeded expansion_v2 demo lesson.'),
            'sub_topics', jsonb_build_array(
                jsonb_build_object(
                    'sub_topic_id', 'expansion-core',
                    'title', 'Core ideas',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'explanation', 'body', 'JavaScript foundations for UI engineers: close this gap with focused practice.'),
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
         WHERE skill_id = 'PRG-012' AND level = 1 AND status = 'live' LIMIT 1;
        IF v_lesson_id IS NULL THEN
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status,
                ai_skill_version_id, check_result, generation_attempts)
            VALUES (
                'PRG-012', 1, v_descriptor,
                'Demo lesson: JavaScript foundations for UI engineers.', v_content, 'live', 'lesson-writer@1.0.0', 'passed', 1)
            RETURNING id INTO v_lesson_id;
        END IF;
    ELSE
        v_lesson_id := NULL;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM skill_bank.learning_path p WHERE p.employee_id = 'lead-react' AND p.status = 'active') THEN
        INSERT INTO skill_bank.learning_path (employee_id, kind, status)
        VALUES ('lead-react', 'role', 'active')
        RETURNING id INTO v_path_id;
    ELSE
        SELECT id INTO v_path_id FROM skill_bank.learning_path WHERE employee_id = 'lead-react' AND status = 'active' LIMIT 1;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM skill_bank.learning_path_step s
        WHERE s.learning_path_id = v_path_id AND s.skill_id = 'PRG-012' AND s.from_level = 0 AND s.to_level = 1
    ) THEN
        SELECT COALESCE(max(step_order), 0) + 1 INTO v_step_order FROM skill_bank.learning_path_step WHERE learning_path_id = v_path_id;
        INSERT INTO skill_bank.learning_path_step (
            learning_path_id, skill_id, from_level, to_level, step_order, status, lesson_id)
        VALUES (v_path_id, 'PRG-012', 0, 1, v_step_order, 'open', v_lesson_id);
    END IF;

    -- principal-arch assessments
    INSERT INTO skill_bank.assessment_session (employee_id, skill_id, assignment_id, kind, start_level, started_at, ended_at, verified_level, status)
    SELECT 'principal-arch', seed.skill_id, a.assignment_id, 'initial', seed.level, seed.ended_at, seed.ended_at, seed.verified, 'completed'
    FROM (VALUES
        ('SEP-007', 4, 4, timestamptz '2026-11-13 09:00:00+00'),
        ('SEP-007', 5, 4, timestamptz '2026-11-13 10:00:00+00'),
        ('APP-032', 4, 4, timestamptz '2026-11-20 10:00:00+00')
    ) AS seed(skill_id, level, verified, ended_at)
    JOIN job_roles.employee_role_assignment a ON a.employee_id = 'principal-arch' AND a.assignment_type = 'primary' AND a.effective_to IS NULL
    WHERE a.decision_status = 'approved'
      AND NOT EXISTS (
        SELECT 1 FROM skill_bank.assessment_session s
        WHERE s.employee_id = 'principal-arch' AND s.skill_id = seed.skill_id AND s.ended_at = seed.ended_at);
    INSERT INTO job_roles.person_skill_level (person_skill_level_id, employee_id, skill_id, current_level, assessed_on, source, created_at)
    SELECT gen_random_uuid(), 'principal-arch', s.skill_id, seed.level, seed.assessed_on::date, 'assessment', now()
    FROM (VALUES
        ('SEP-007', 4, '2026-11-13'),
        ('APP-032', 4, '2026-11-20')
    ) AS seed(public_code, level, assessed_on)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT ON CONSTRAINT person_skill_level_once DO UPDATE SET
        current_level = GREATEST(job_roles.person_skill_level.current_level, EXCLUDED.current_level),
        assessed_on = GREATEST(job_roles.person_skill_level.assessed_on, EXCLUDED.assessed_on);

    -- principal-arch self-added skills
    INSERT INTO workforce.person_declared_skill (employee_id, skill_id, skill_code, note, recorded_at, proficiency_rank)
    SELECT 'principal-arch', s.skill_id, s.public_code, 'Demo self-added skill', now(), seed.rank
    FROM (VALUES
        ('CLD-006', 2::smallint),
        ('APP-020', 3::smallint)
    ) AS seed(public_code, rank)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET proficiency_rank = EXCLUDED.proficiency_rank;
    INSERT INTO skill_bank.employee_skill_progress (
        employee_id, skill_id, assignment_id, target_level, verified_level, gap, is_core, status, last_assessed_at, updated_at)
    SELECT 'principal-arch', seed.public_code, NULL, seed.target, seed.verified, seed.gap, false, seed.status, seed.last_at, now()
    FROM (VALUES
        ('CLD-006', 2::smallint, 0::smallint, 2::smallint, 'not_tested', NULL::timestamptz),
        ('APP-020', 3::smallint, 3::smallint, 0::smallint, 'at_target', timestamptz '2026-10-01 10:00:00+00')
    ) AS seed(public_code, target, verified, gap, status, last_at)
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET
        assignment_id = NULL,
        target_level = EXCLUDED.target_level,
        verified_level = EXCLUDED.verified_level,
        gap = EXCLUDED.gap,
        status = EXCLUDED.status,
        last_assessed_at = EXCLUDED.last_assessed_at,
        updated_at = now()
    WHERE skill_bank.employee_skill_progress.assignment_id IS NULL;

    -- principal-arch learning path
    IF v_offline_lessons THEN
        SELECT id INTO v_descriptor FROM skill_bank.skill_level_descriptor
         WHERE skill_id = 'SEP-007' AND level = 5 LIMIT 1;
        IF v_descriptor IS NULL THEN
            RAISE EXCEPTION 'expansion demo: missing descriptor for % level %', 'SEP-007', 5;
        END IF;
        v_content := jsonb_build_object(
            'schema_version', 'lesson-1.0',
            'skill_id', 'SEP-007',
            'title', 'Solution architecture at authority level: standards, governance and portfolio decisions',
            'estimated_minutes', 25,
            'intro', jsonb_build_object('title', 'Before you start', 'body', 'Seeded expansion_v2 demo lesson.'),
            'sub_topics', jsonb_build_array(
                jsonb_build_object(
                    'sub_topic_id', 'expansion-core',
                    'title', 'Core ideas',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'explanation', 'body', 'Solution architecture at authority level: standards, governance and portfolio decisions: close this gap with focused practice.'),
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
         WHERE skill_id = 'SEP-007' AND level = 5 AND status = 'live' LIMIT 1;
        IF v_lesson_id IS NULL THEN
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status,
                ai_skill_version_id, check_result, generation_attempts)
            VALUES (
                'SEP-007', 5, v_descriptor,
                'Demo lesson: Solution architecture at authority level: standards, governance and portfolio decisions.', v_content, 'live', 'lesson-writer@1.0.0', 'passed', 1)
            RETURNING id INTO v_lesson_id;
        END IF;
    ELSE
        v_lesson_id := NULL;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM skill_bank.learning_path p WHERE p.employee_id = 'principal-arch' AND p.status = 'active') THEN
        INSERT INTO skill_bank.learning_path (employee_id, kind, status)
        VALUES ('principal-arch', 'role', 'active')
        RETURNING id INTO v_path_id;
    ELSE
        SELECT id INTO v_path_id FROM skill_bank.learning_path WHERE employee_id = 'principal-arch' AND status = 'active' LIMIT 1;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM skill_bank.learning_path_step s
        WHERE s.learning_path_id = v_path_id AND s.skill_id = 'SEP-007' AND s.from_level = 4 AND s.to_level = 5
    ) THEN
        SELECT COALESCE(max(step_order), 0) + 1 INTO v_step_order FROM skill_bank.learning_path_step WHERE learning_path_id = v_path_id;
        INSERT INTO skill_bank.learning_path_step (
            learning_path_id, skill_id, from_level, to_level, step_order, status, lesson_id)
        VALUES (v_path_id, 'SEP-007', 4, 5, v_step_order, 'open', v_lesson_id);
    END IF;

    -- lead-arch assessments
    INSERT INTO skill_bank.assessment_session (employee_id, skill_id, assignment_id, kind, start_level, started_at, ended_at, verified_level, status)
    SELECT 'lead-arch', seed.skill_id, a.assignment_id, 'initial', seed.level, seed.ended_at, seed.ended_at, seed.verified, 'completed'
    FROM (VALUES
        ('PRG-031', 4, 4, timestamptz '2026-11-06 10:00:00+00'),
        ('APP-020', 3, 3, timestamptz '2026-11-07 10:00:00+00'),
        ('APP-032', 2, 2, timestamptz '2026-11-12 10:00:00+00'),
        ('APP-032', 3, 2, timestamptz '2026-11-12 10:30:00+00')
    ) AS seed(skill_id, level, verified, ended_at)
    JOIN job_roles.employee_role_assignment a ON a.employee_id = 'lead-arch' AND a.assignment_type = 'primary' AND a.effective_to IS NULL
    WHERE a.decision_status = 'approved'
      AND NOT EXISTS (
        SELECT 1 FROM skill_bank.assessment_session s
        WHERE s.employee_id = 'lead-arch' AND s.skill_id = seed.skill_id AND s.ended_at = seed.ended_at);
    INSERT INTO job_roles.person_skill_level (person_skill_level_id, employee_id, skill_id, current_level, assessed_on, source, created_at)
    SELECT gen_random_uuid(), 'lead-arch', s.skill_id, seed.level, seed.assessed_on::date, 'assessment', now()
    FROM (VALUES
        ('PRG-031', 4, '2026-11-06'),
        ('APP-020', 3, '2026-11-07'),
        ('APP-032', 2, '2026-11-12')
    ) AS seed(public_code, level, assessed_on)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT ON CONSTRAINT person_skill_level_once DO UPDATE SET
        current_level = GREATEST(job_roles.person_skill_level.current_level, EXCLUDED.current_level),
        assessed_on = GREATEST(job_roles.person_skill_level.assessed_on, EXCLUDED.assessed_on);

    -- lead-arch self-added skills
    INSERT INTO workforce.person_declared_skill (employee_id, skill_id, skill_code, note, recorded_at, proficiency_rank)
    SELECT 'lead-arch', s.skill_id, s.public_code, 'Demo self-added skill', now(), seed.rank
    FROM (VALUES
        ('SEP-007', 2::smallint),
        ('SEP-031', 2::smallint)
    ) AS seed(public_code, rank)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET proficiency_rank = EXCLUDED.proficiency_rank;
    INSERT INTO skill_bank.employee_skill_progress (
        employee_id, skill_id, assignment_id, target_level, verified_level, gap, is_core, status, last_assessed_at, updated_at)
    SELECT 'lead-arch', seed.public_code, NULL, seed.target, seed.verified, seed.gap, false, seed.status, seed.last_at, now()
    FROM (VALUES
        ('SEP-007', 2::smallint, 0::smallint, 2::smallint, 'not_tested', NULL::timestamptz),
        ('SEP-031', 2::smallint, 2::smallint, 0::smallint, 'at_target', timestamptz '2026-10-01 10:00:00+00')
    ) AS seed(public_code, target, verified, gap, status, last_at)
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET
        assignment_id = NULL,
        target_level = EXCLUDED.target_level,
        verified_level = EXCLUDED.verified_level,
        gap = EXCLUDED.gap,
        status = EXCLUDED.status,
        last_assessed_at = EXCLUDED.last_assessed_at,
        updated_at = now()
    WHERE skill_bank.employee_skill_progress.assignment_id IS NULL;

    -- lead-arch learning path
    IF v_offline_lessons THEN
        SELECT id INTO v_descriptor FROM skill_bank.skill_level_descriptor
         WHERE skill_id = 'APP-020' AND level = 4 LIMIT 1;
        IF v_descriptor IS NULL THEN
            RAISE EXCEPTION 'expansion demo: missing descriptor for % level %', 'APP-020', 4;
        END IF;
        v_content := jsonb_build_object(
            'schema_version', 'lesson-1.0',
            'skill_id', 'APP-020',
            'title', 'REST API design for senior backend engineers: versioning, errors and security',
            'estimated_minutes', 25,
            'intro', jsonb_build_object('title', 'Before you start', 'body', 'Seeded expansion_v2 demo lesson.'),
            'sub_topics', jsonb_build_array(
                jsonb_build_object(
                    'sub_topic_id', 'expansion-core',
                    'title', 'Core ideas',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'explanation', 'body', 'REST API design for senior backend engineers: versioning, errors and security: close this gap with focused practice.'),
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
         WHERE skill_id = 'APP-020' AND level = 4 AND status = 'live' LIMIT 1;
        IF v_lesson_id IS NULL THEN
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status,
                ai_skill_version_id, check_result, generation_attempts)
            VALUES (
                'APP-020', 4, v_descriptor,
                'Demo lesson: REST API design for senior backend engineers: versioning, errors and security.', v_content, 'live', 'lesson-writer@1.0.0', 'passed', 1)
            RETURNING id INTO v_lesson_id;
        END IF;
    ELSE
        v_lesson_id := NULL;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM skill_bank.learning_path p WHERE p.employee_id = 'lead-arch' AND p.status = 'active') THEN
        INSERT INTO skill_bank.learning_path (employee_id, kind, status)
        VALUES ('lead-arch', 'role', 'active')
        RETURNING id INTO v_path_id;
    ELSE
        SELECT id INTO v_path_id FROM skill_bank.learning_path WHERE employee_id = 'lead-arch' AND status = 'active' LIMIT 1;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM skill_bank.learning_path_step s
        WHERE s.learning_path_id = v_path_id AND s.skill_id = 'APP-020' AND s.from_level = 3 AND s.to_level = 4
    ) THEN
        SELECT COALESCE(max(step_order), 0) + 1 INTO v_step_order FROM skill_bank.learning_path_step WHERE learning_path_id = v_path_id;
        INSERT INTO skill_bank.learning_path_step (
            learning_path_id, skill_id, from_level, to_level, step_order, status, lesson_id)
        VALUES (v_path_id, 'APP-020', 3, 4, v_step_order, 'open', v_lesson_id);
    END IF;

    DELETE FROM job_roles.employee_role_assignment
    WHERE employee_id = 'lead-arch' AND assignment_type = 'primary' AND decision_status = 'pending_employee';

    INSERT INTO job_roles.employee_role_assignment (
        assignment_id, employee_id, variant_id, role_level_id, track_id, assignment_type, effective_from,
        assigned_by, is_provisional, seen_version_id, decision_status, manager_comment, proposed_at)
    SELECT gen_random_uuid(), 'lead-arch', picked.variant_id, picked.role_level_id, picked.track_id, 'primary', CURRENT_DATE,
           'mgr-apptech', false, picked.active_version_id,
           'pending_employee', 'Your integration work and design reviews fit the Lead Solution Architect role - please review and confirm.', now() - interval '2 days'
    FROM (
        SELECT v.variant_id, lv.role_level_id, tr.role_track_id AS track_id, v.active_version_id
        FROM job_roles.role_variant AS v
        JOIN job_roles.role_family AS f ON f.role_family_id = v.role_family_id
        JOIN skill_language.competency AS c ON c.competency_id = v.competency_id
        JOIN job_roles.role_level AS lv ON lv.role_family_id = v.role_family_id AND lv.level_code = 'Lead'
        LEFT JOIN job_roles.variant_track AS vt ON vt.variant_id = v.variant_id AND vt.is_enabled
        LEFT JOIN job_roles.role_track AS tr ON tr.role_track_id = vt.track_id
        WHERE f.code = 'RF-SA'
          AND c.display_name = 'Application Technology'
        ORDER BY tr.sort_order NULLS LAST
        LIMIT 1
    ) AS picked;


    UPDATE skill_bank.assessment_session
       SET status = 'abandoned', ended_at = COALESCE(ended_at, now())
     WHERE employee_id IN ('lead-dotnet', 'principal-dotnet', 'lead-ai', 'lead-react', 'principal-arch', 'lead-arch') AND status = 'in_progress';
END $seed$;
