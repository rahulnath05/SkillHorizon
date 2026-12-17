-- Demo employees across four competencies: approved roles, assessments, learning paths with offline lessons.
-- Runs after job role catalog (API migrate + IJobRoles.Seed) and seed-employee-journey.sql.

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
    v_demo_sess bigint;
    v_content jsonb;
    v_descriptor text;
    v_offline_lessons boolean := coalesce(current_setting('skillhorizon.demo_offline_lessons', true), 'true') <> 'false';
BEGIN
    INSERT INTO skill_bank.ai_skill_version (id, ai_skill_code, version, name, purpose, skill_md_path, released_on, is_current)
    VALUES (
        'lesson-writer@1.0.0',
        'lesson-writer',
        '1.0.0',
        'Lesson writer',
        'Writes structured learning-path lessons for demo and production.',
        'ai_skills/learning-path/learning-path-lesson-writer.md',
        '2026-12-16',
        true)
    ON CONFLICT (id) DO NOTHING;

    CREATE TEMP TABLE IF NOT EXISTS demo_role_target (
        employee_id text PRIMARY KEY,
        family_code text NOT NULL,
        competency_name text NOT NULL,
        level_code text NOT NULL,
        track_name text
    ) ON COMMIT DROP;

    TRUNCATE demo_role_target;
    INSERT INTO demo_role_target (employee_id, family_code, competency_name, level_code, track_name) VALUES
        ('da-05', 'RF-DE', 'Data & Analytics', 'Mid', NULL),
        ('da-08', 'RF-BI', 'Data & Analytics', 'Mid', NULL),
        ('at-03', 'RF-FE', 'Application Technology', 'Mid', 'React'),
        ('ms-03', 'RF-MSI', 'Microsoft', 'Mid', NULL),
        ('et-02', 'RF-GENAI', 'Emerging Technology', 'Mid', NULL);

    FOR rec IN SELECT * FROM demo_role_target LOOP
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
            RAISE EXCEPTION 'demo seed: missing variant % / %', rec.family_code, rec.competency_name;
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

        INSERT INTO job_roles.skill_profile (employee_id, status, completed_at)
        VALUES (rec.employee_id, 'done', now())
        ON CONFLICT (employee_id) DO UPDATE SET status = 'done', completed_at = COALESCE(job_roles.skill_profile.completed_at, now());

        DELETE FROM job_roles.employee_role_assignment
        WHERE employee_id = rec.employee_id AND assignment_type = 'primary';

        INSERT INTO job_roles.employee_role_assignment (
            assignment_id, employee_id, variant_id, role_level_id, track_id,
            assignment_type, effective_from, assigned_by, is_provisional, seen_version_id,
            decision_status, proposed_at, decided_at)
        VALUES (
            gen_random_uuid(), rec.employee_id, v_variant_id, v_level_id, v_track_id,
            'primary', CURRENT_DATE - 30, 'local-seed', false, v_version_id,
            'approved', now() - interval '30 days', now() - interval '30 days');

        SELECT assignment_id INTO v_assignment_id
        FROM job_roles.employee_role_assignment
        WHERE employee_id = rec.employee_id AND assignment_type = 'primary'
          AND decision_status = 'approved' AND effective_to IS NULL
        LIMIT 1;
    END LOOP;

    -- da-05 · Data Engineer Mid
    INSERT INTO job_roles.person_skill_level (person_skill_level_id, employee_id, skill_id, current_level, assessed_on, source, created_at)
    SELECT gen_random_uuid(), 'da-05', s.skill_id, seed.level, seed.assessed_on::date, 'assessment', now()
    FROM (VALUES
        ('PRG-015', 4, '2026-11-20'),
        ('PRG-014', 3, '2026-11-18'),
        ('DNG-043', 1, '2026-11-22'),
        ('DBS-001', 3, '2026-11-15'),
        ('DBS-043', 2, '2026-11-14')
    ) AS seed(public_code, level, assessed_on)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT ON CONSTRAINT person_skill_level_once DO NOTHING;

    INSERT INTO skill_bank.assessment_session (
        employee_id, skill_id, assignment_id, kind, start_level, started_at, ended_at, verified_level, status)
    SELECT 'da-05', seed.skill_id, a.assignment_id, 'initial', seed.level, seed.ended_at, seed.ended_at, seed.verified, 'completed'
    FROM (VALUES
        ('PRG-015', 4, 4, timestamptz '2026-11-20 10:00:00+00'),
        ('DNG-043', 1, 1, timestamptz '2026-11-22 09:00:00+00'),
        ('DNG-043', 2, 1, timestamptz '2026-11-22 09:35:00+00'),
        ('DBS-001', 3, 3, timestamptz '2026-11-15 12:00:00+00')
    ) AS seed(skill_id, level, verified, ended_at)
    JOIN job_roles.employee_role_assignment a ON a.employee_id = 'da-05' AND a.assignment_type = 'primary' AND a.effective_to IS NULL
    WHERE NOT EXISTS (
        SELECT 1 FROM skill_bank.assessment_session s
        WHERE s.employee_id = 'da-05' AND s.skill_id = seed.skill_id AND s.ended_at = seed.ended_at);

    -- da-08 · Power BI Mid
    INSERT INTO job_roles.person_skill_level (person_skill_level_id, employee_id, skill_id, current_level, assessed_on, source, created_at)
    SELECT gen_random_uuid(), 'da-08', s.skill_id, seed.level, seed.assessed_on::date, 'assessment', now()
    FROM (VALUES
        ('ANL-015', 3, '2026-11-10'),
        ('ANL-017', 1, '2026-11-12'),
        ('ANL-021', 2, '2026-11-08')
    ) AS seed(public_code, level, assessed_on)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT ON CONSTRAINT person_skill_level_once DO NOTHING;

    INSERT INTO skill_bank.assessment_session (
        employee_id, skill_id, assignment_id, kind, start_level, started_at, ended_at, verified_level, status)
    SELECT 'da-08', seed.skill_id, a.assignment_id, 'initial', seed.level, seed.ended_at, seed.ended_at, seed.verified, 'completed'
    FROM (VALUES
        ('ANL-015', 3, 3, timestamptz '2026-11-10 11:00:00+00'),
        ('ANL-017', 1, 1, timestamptz '2026-11-12 14:00:00+00'),
        ('ANL-017', 2, 1, timestamptz '2026-11-12 14:30:00+00')
    ) AS seed(skill_id, level, verified, ended_at)
    JOIN job_roles.employee_role_assignment a ON a.employee_id = 'da-08' AND a.assignment_type = 'primary' AND a.effective_to IS NULL
    WHERE NOT EXISTS (
        SELECT 1 FROM skill_bank.assessment_session s
        WHERE s.employee_id = 'da-08' AND s.skill_id = seed.skill_id AND s.ended_at = seed.ended_at);

    -- at-03 · Frontend Mid (React)
    INSERT INTO job_roles.person_skill_level (person_skill_level_id, employee_id, skill_id, current_level, assessed_on, source, created_at)
    SELECT gen_random_uuid(), 'at-03', s.skill_id, seed.level, seed.assessed_on::date, 'assessment', now()
    FROM (VALUES
        ('PRG-013', 3, '2026-11-05'),
        ('PRG-012', 1, '2026-11-07'),
        ('PRG-037', 2, '2026-11-04')
    ) AS seed(public_code, level, assessed_on)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT ON CONSTRAINT person_skill_level_once DO NOTHING;

    INSERT INTO skill_bank.assessment_session (
        employee_id, skill_id, assignment_id, kind, start_level, started_at, ended_at, verified_level, status)
    SELECT 'at-03', seed.skill_id, a.assignment_id, 'initial', seed.level, seed.ended_at, seed.ended_at, seed.verified, 'completed'
    FROM (VALUES
        ('PRG-013', 3, 3, timestamptz '2026-11-05 10:00:00+00'),
        ('PRG-012', 1, 1, timestamptz '2026-11-07 15:00:00+00'),
        ('PRG-012', 2, 1, timestamptz '2026-11-07 15:25:00+00')
    ) AS seed(skill_id, level, verified, ended_at)
    JOIN job_roles.employee_role_assignment a ON a.employee_id = 'at-03' AND a.assignment_type = 'primary' AND a.effective_to IS NULL
    WHERE NOT EXISTS (
        SELECT 1 FROM skill_bank.assessment_session s
        WHERE s.employee_id = 'at-03' AND s.skill_id = seed.skill_id AND s.ended_at = seed.ended_at);

    -- ms-03 · Microsoft security & identity Mid
    INSERT INTO job_roles.person_skill_level (person_skill_level_id, employee_id, skill_id, current_level, assessed_on, source, created_at)
    SELECT gen_random_uuid(), 'ms-03', s.skill_id, seed.level, seed.assessed_on::date, 'assessment', now()
    FROM (VALUES
        ('SEC-010', 3, '2026-11-06'),
        ('SEC-009', 1, '2026-11-11'),
        ('SEC-001', 2, '2026-11-09')
    ) AS seed(public_code, level, assessed_on)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT ON CONSTRAINT person_skill_level_once DO NOTHING;

    INSERT INTO skill_bank.assessment_session (
        employee_id, skill_id, assignment_id, kind, start_level, started_at, ended_at, verified_level, status)
    SELECT 'ms-03', seed.skill_id, a.assignment_id, 'initial', seed.level, seed.ended_at, seed.ended_at, seed.verified, 'completed'
    FROM (VALUES
        ('SEC-010', 3, 3, timestamptz '2026-11-06 09:00:00+00'),
        ('SEC-009', 1, 1, timestamptz '2026-11-11 13:00:00+00'),
        ('SEC-009', 2, 1, timestamptz '2026-11-11 13:20:00+00')
    ) AS seed(skill_id, level, verified, ended_at)
    JOIN job_roles.employee_role_assignment a ON a.employee_id = 'ms-03' AND a.assignment_type = 'primary' AND a.effective_to IS NULL
    WHERE NOT EXISTS (
        SELECT 1 FROM skill_bank.assessment_session s
        WHERE s.employee_id = 'ms-03' AND s.skill_id = seed.skill_id AND s.ended_at = seed.ended_at);

    -- et-02 · GenAI Mid
    INSERT INTO job_roles.person_skill_level (person_skill_level_id, employee_id, skill_id, current_level, assessed_on, source, created_at)
    SELECT gen_random_uuid(), 'et-02', s.skill_id, seed.level, seed.assessed_on::date, 'assessment', now()
    FROM (VALUES
        ('PRG-014', 3, '2026-11-03'),
        ('AIM-095', 1, '2026-11-08'),
        ('AIM-096', 2, '2026-11-02')
    ) AS seed(public_code, level, assessed_on)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT ON CONSTRAINT person_skill_level_once DO NOTHING;

    INSERT INTO skill_bank.assessment_session (
        employee_id, skill_id, assignment_id, kind, start_level, started_at, ended_at, verified_level, status)
    SELECT 'et-02', seed.skill_id, a.assignment_id, 'initial', seed.level, seed.ended_at, seed.ended_at, seed.verified, 'completed'
    FROM (VALUES
        ('PRG-014', 3, 3, timestamptz '2026-11-03 10:00:00+00'),
        ('AIM-095', 1, 1, timestamptz '2026-11-08 11:00:00+00'),
        ('AIM-095', 2, 1, timestamptz '2026-11-08 11:30:00+00')
    ) AS seed(skill_id, level, verified, ended_at)
    JOIN job_roles.employee_role_assignment a ON a.employee_id = 'et-02' AND a.assignment_type = 'primary' AND a.effective_to IS NULL
    WHERE NOT EXISTS (
        SELECT 1 FROM skill_bank.assessment_session s
        WHERE s.employee_id = 'et-02' AND s.skill_id = seed.skill_id AND s.ended_at = seed.ended_at);

    -- Self-added skills (Skills I added)
    INSERT INTO workforce.person_declared_skill (employee_id, skill_id, skill_code, note, recorded_at, proficiency_rank)
    SELECT seed.employee_id, s.skill_id, s.public_code, 'Demo self-added skill', now(), seed.rank
    FROM (VALUES
        ('da-05', 'ANL-017', 2::smallint),
        ('da-05', 'SEC-009', 1::smallint),
        ('at-03', 'PRG-011', 2::smallint),
        ('at-03', 'APP-004', 1::smallint)
    ) AS seed(employee_id, public_code, rank)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET proficiency_rank = EXCLUDED.proficiency_rank;

    INSERT INTO skill_bank.employee_skill_progress (
        employee_id, skill_id, assignment_id, target_level, verified_level, gap, is_core, status, last_assessed_at, updated_at)
    SELECT seed.employee_id, seed.public_code, NULL, seed.target, seed.verified, seed.gap, false, seed.status, seed.last_at, now()
    FROM (VALUES
        ('da-05', 'ANL-017', 2::smallint, 0::smallint, 2::smallint, 'not_tested', NULL::timestamptz),
        ('da-05', 'SEC-009', 1::smallint, 1::smallint, 0::smallint, 'at_target', timestamptz '2026-10-01 10:00:00+00'),
        ('at-03', 'PRG-011', 2::smallint, 2::smallint, 0::smallint, 'at_target', timestamptz '2026-10-05 10:00:00+00'),
        ('at-03', 'APP-004', 1::smallint, 0::smallint, 1::smallint, 'not_tested', NULL::timestamptz)
    ) AS seed(employee_id, public_code, target, verified, gap, status, last_at)
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET
        assignment_id = NULL,
        target_level = EXCLUDED.target_level,
        verified_level = EXCLUDED.verified_level,
        gap = EXCLUDED.gap,
        status = EXCLUDED.status,
        last_assessed_at = EXCLUDED.last_assessed_at,
        updated_at = now()
    WHERE skill_bank.employee_skill_progress.assignment_id IS NULL;

    -- Learning paths + offline lessons for gap skills
    FOR rec IN
        SELECT * FROM (VALUES
            ('da-05', 'DNG-043', 1::smallint, 2::smallint, 'Apache Spark foundations'),
            ('da-08', 'ANL-017', 1::smallint, 2::smallint, 'Power BI data modelling'),
            ('at-03', 'PRG-012', 1::smallint, 2::smallint, 'JavaScript for UI engineers'),
            ('ms-03', 'SEC-009', 1::smallint, 2::smallint, 'Entra ID and Conditional Access'),
            ('et-02', 'AIM-095', 1::smallint, 2::smallint, 'LLM application patterns')
        ) AS t(employee_id, skill_id, from_level, to_level, topic)
    LOOP
        SELECT id INTO v_descriptor
        FROM skill_bank.skill_level_descriptor
        WHERE skill_id = rec.skill_id AND level = rec.to_level
        LIMIT 1;
        IF v_descriptor IS NULL THEN
            RAISE EXCEPTION 'demo seed: missing descriptor for % level %', rec.skill_id, rec.to_level;
        END IF;
        v_lesson_id := NULL;
        IF v_offline_lessons THEN
        v_content := jsonb_build_object(
            'schema_version', 'lesson-1.0',
            'skill_id', rec.skill_id,
            'title', rec.topic,
            'estimated_minutes', 25,
            'intro', jsonb_build_object(
                'title', 'Before you start',
                'body', 'This seeded lesson supports the local demo. Read the sections, then return to My learning path.'),
            'sub_topics', jsonb_build_array(
                jsonb_build_object(
                    'sub_topic_id', 'demo-core',
                    'title', 'Core ideas',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'explanation', 'body', 'You are closing a skill gap on ' || rec.topic || '. These notes mirror what a generated lesson would cover.'),
                        jsonb_build_object('type', 'example', 'body', 'Walk through a realistic scenario with your squad: define the outcome, list constraints, and note how you would validate success.')
                    )),
                jsonb_build_object(
                    'sub_topic_id', 'demo-apply',
                    'title', 'Apply on the job',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'explanation', 'body', 'Pick one task from your current project and map it to the benchmark level you are targeting.'),
                        jsonb_build_object('type', 'exercise', 'body', 'Write three bullet actions you will take this week and share them with your manager.')
                    ))
            ));

        SELECT id INTO v_lesson_id
        FROM skill_bank.lesson
        WHERE skill_id = rec.skill_id AND level = rec.to_level AND status = 'live'
        LIMIT 1;

        IF v_lesson_id IS NULL THEN
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status,
                ai_skill_version_id, check_result, generation_attempts)
            VALUES (
                rec.skill_id, rec.to_level, v_descriptor,
                'Demo lesson for ' || rec.topic || '.',
                v_content, 'live', 'lesson-writer@1.0.0', 'passed', 1)
            RETURNING id INTO v_lesson_id;
        END IF;
        END IF;

        IF NOT EXISTS (SELECT 1 FROM skill_bank.learning_path p WHERE p.employee_id = rec.employee_id AND p.status = 'active') THEN
            INSERT INTO skill_bank.learning_path (employee_id, kind, status)
            VALUES (rec.employee_id, 'role', 'active')
            RETURNING id INTO v_path_id;
        ELSE
            SELECT id INTO v_path_id FROM skill_bank.learning_path WHERE employee_id = rec.employee_id AND status = 'active' LIMIT 1;
        END IF;

        IF NOT EXISTS (
            SELECT 1 FROM skill_bank.learning_path_step s
            WHERE s.learning_path_id = v_path_id AND s.skill_id = rec.skill_id AND s.status IN ('open', 'in_progress')
        ) THEN
            INSERT INTO skill_bank.learning_path_step (
                learning_path_id, skill_id, from_level, to_level, step_order, status, lesson_id)
            VALUES (v_path_id, rec.skill_id, rec.from_level, rec.to_level, 1, 'open', v_lesson_id);
        ELSE
            UPDATE skill_bank.learning_path_step s
               SET lesson_id = COALESCE(s.lesson_id, v_lesson_id)
             WHERE s.learning_path_id = v_path_id AND s.skill_id = rec.skill_id AND s.status IN ('open', 'in_progress');
        END IF;
    END LOOP;

    -- person-single: attach offline lesson to Spark step (compose demo)
    SELECT id INTO v_path_id FROM skill_bank.learning_path WHERE employee_id = 'person-single' AND status = 'active' LIMIT 1;
    IF v_path_id IS NOT NULL AND v_offline_lessons THEN
        SELECT id INTO v_descriptor FROM skill_bank.skill_level_descriptor WHERE skill_id = 'DNG-043' AND level = 2 LIMIT 1;
        v_content := jsonb_build_object(
            'schema_version', 'lesson-1.0',
            'skill_id', 'DNG-043',
            'title', 'Apache Spark for data engineers',
            'estimated_minutes', 25,
            'intro', jsonb_build_object('title', 'Overview', 'body', 'Priya''s demo lesson for the Spark gap step.'),
            'sub_topics', jsonb_build_array(
                jsonb_build_object(
                    'sub_topic_id', 'spark-core',
                    'title', 'Spark runtime',
                    'sections', jsonb_build_array(
                        jsonb_build_object('type', 'explanation', 'body', 'Understand driver, executors, and stages before tuning jobs.'),
                        jsonb_build_object('type', 'example', 'body', 'Compare narrow vs wide transformations on a small dataset.')
                    ))
            ));
        SELECT id INTO v_lesson_id FROM skill_bank.lesson WHERE skill_id = 'DNG-043' AND level = 2 AND status = 'live' LIMIT 1;
        IF v_lesson_id IS NULL THEN
            INSERT INTO skill_bank.lesson (
                skill_id, level, descriptor_id, intro_text, content, status, ai_skill_version_id, check_result, generation_attempts)
            VALUES ('DNG-043', 2, v_descriptor, 'Spark L2 demo lesson.', v_content, 'live', 'lesson-writer@1.0.0', 'passed', 1)
            RETURNING id INTO v_lesson_id;
        END IF;
        UPDATE skill_bank.learning_path_step
           SET lesson_id = COALESCE(lesson_id, v_lesson_id)
         WHERE learning_path_id = v_path_id AND skill_id = 'DNG-043' AND status IN ('open', 'in_progress');
    END IF;

    UPDATE skill_bank.assessment_session
       SET status = 'abandoned', ended_at = COALESCE(ended_at, now())
     WHERE employee_id IN ('da-05', 'da-08', 'at-03', 'ms-03', 'et-02') AND status = 'in_progress';

    -- Meera Shah (pm-ready): pending RF-DE Mid — runs after variants are activated above.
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
        JOIN job_roles.role_family AS f ON f.role_family_id = v.role_family_id
        JOIN skill_language.competency AS c ON c.competency_id = v.competency_id
        JOIN job_roles.role_level AS lv ON lv.role_family_id = v.role_family_id AND lv.level_code = 'Mid'
        LEFT JOIN job_roles.variant_version AS vv ON vv.variant_version_id = v.active_version_id
        LEFT JOIN job_roles.variant_track AS vt ON vt.variant_id = v.variant_id AND vt.is_enabled
        LEFT JOIN job_roles.role_track AS tr ON tr.role_track_id = vt.track_id
        WHERE c.display_name = 'Data & Analytics'
          AND f.code = 'RF-DE'
          AND (v.status = 'Active' OR vv.status = 'active')
        LIMIT 1
    ) AS picked;
END $seed$;