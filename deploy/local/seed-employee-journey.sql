-- Demo data for person-single: full employee journey (screens 1–7) aligned with docs/plans/employee-screens mockups.
-- Idempotent where practical; safe to re-run after migrations.

DO $$
DECLARE
    v_employee text := 'person-single';
    v_variant_id uuid;
    v_version_id uuid;
    v_level_id uuid;
    v_track_id uuid;
    v_assignment_id uuid;
    v_path_id uuid;
    v_step_id uuid;
    v_family_id uuid;
    v_demo_sess bigint;
BEGIN
    INSERT INTO skill_bank.ai_skill_version (id, ai_skill_code, version, name, purpose, skill_md_path, released_on, is_current)
    VALUES (
        'lesson-checker@1.0.0',
        'lesson-checker',
        '1.0.0',
        'Lesson checker',
        'Checks learning-path lesson JSON before employees see it.',
        'ai_skills/learning-path/learning-path-lesson-checker.md',
        '2026-12-16',
        true)
    ON CONFLICT (id) DO NOTHING;

    SELECT rf.role_family_id, v.variant_id, COALESCE(v.active_version_id, vv.variant_version_id)
    INTO v_family_id, v_variant_id, v_version_id
    FROM job_roles.role_family rf
    JOIN job_roles.role_variant v ON v.role_family_id = rf.role_family_id
    JOIN skill_language.competency c ON c.competency_id = v.competency_id
    LEFT JOIN job_roles.variant_version vv
      ON vv.variant_id = v.variant_id AND vv.status IN ('active', 'approved')
    WHERE rf.code = 'RF-DE'
      AND c.display_name = 'Data & Analytics'
    ORDER BY (v.status = 'Active') DESC, vv.version_number DESC NULLS LAST
    LIMIT 1;

    IF v_variant_id IS NULL THEN
        RAISE EXCEPTION 'seed-employee-journey needs Data Engineer (RF-DE) from the job role catalog seed';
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
    WHERE lv.role_family_id = v_family_id AND lv.level_code = 'Mid'
    LIMIT 1;

    SELECT tr.role_track_id INTO v_track_id
    FROM job_roles.variant_track vt
    JOIN job_roles.role_track tr ON tr.role_track_id = vt.track_id
    WHERE vt.variant_id = v_variant_id AND vt.is_enabled
    ORDER BY tr.sort_order
    LIMIT 1;

    IF v_level_id IS NULL THEN
        RAISE EXCEPTION 'seed-employee-journey needs Mid level on RF-DE';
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

    UPDATE workforce.person
       SET display_name = 'Priya Sharma',
           email = 'person-single@local',
           projected_at = now()
     WHERE employee_id = v_employee;

    INSERT INTO workforce.person_competency (employee_id, competency_id)
    SELECT v_employee, competency_id FROM taxonomy.competency WHERE code = 'data-analytics'
    ON CONFLICT DO NOTHING;

    DELETE FROM job_roles.employee_role_assignment
    WHERE employee_id = v_employee AND assignment_type = 'primary';

    INSERT INTO job_roles.employee_role_assignment (
        assignment_id, employee_id, variant_id, role_level_id, track_id,
        assignment_type, effective_from, assigned_by, is_provisional, seen_version_id,
        decision_status, proposed_at, decided_at)
    VALUES (
        gen_random_uuid(), v_employee, v_variant_id, v_level_id, v_track_id,
        'primary', CURRENT_DATE - 45, 'local-seed', false, v_version_id,
        'approved', now() - interval '45 days', now() - interval '45 days');

    SELECT assignment_id INTO v_assignment_id
    FROM job_roles.employee_role_assignment
    WHERE employee_id = v_employee AND assignment_type = 'primary'
      AND decision_status = 'approved' AND effective_to IS NULL
    LIMIT 1;

    -- Verified levels (assessment source) used when progress sync runs.
    INSERT INTO job_roles.person_skill_level (person_skill_level_id, employee_id, skill_id, current_level, assessed_on, source, created_at)
    SELECT gen_random_uuid(), v_employee, s.skill_id, seed.level, seed.assessed_on::date, 'assessment', now()
    FROM (VALUES
        ('PRG-015', 4, '2026-12-12'),
        ('PRG-014', 3, '2026-12-05'),
        ('DNG-043', 1, '2026-12-08'),
        ('DNG-016', 2, '2026-12-04'),
        ('DBS-001', 3, '2026-12-03'),
        ('DBS-043', 2, '2026-12-03'),
        ('DBS-073', 3, '2026-12-06'),
        ('DNG-050', 1, '2026-12-08'),
        ('DMG-011', 2, '2026-12-09'),
        ('SEP-031', 1, '2026-12-10'),
        ('AIM-106', 2, '2026-12-11'),
        ('SEC-009', 1, '2026-12-11')
    ) AS seed(public_code, level, assessed_on)
    JOIN skill_language.skill s ON s.public_code = seed.public_code
    ON CONFLICT ON CONSTRAINT person_skill_level_once DO NOTHING;

    -- Sitting history for My skills expanders.
    INSERT INTO skill_bank.assessment_session (
        employee_id, skill_id, assignment_id, kind, start_level, started_at, ended_at, verified_level, status)
    SELECT v_employee, seed.skill_id, v_assignment_id, 'initial', seed.level, seed.ended_at, seed.ended_at, seed.verified, 'completed'
    FROM (VALUES
        ('PRG-015', 4, 4, timestamptz '2026-12-12 14:00:00+00'),
        ('PRG-015', 3, 3, timestamptz '2026-12-02 10:00:00+00'),
        ('PRG-014', 3, 3, timestamptz '2026-12-05 11:00:00+00'),
        ('DNG-043', 1, 1, timestamptz '2026-12-08 09:00:00+00'),
        ('DNG-043', 2, 1, timestamptz '2026-12-08 09:30:00+00'),
        ('DNG-016', 2, 2, timestamptz '2026-12-04 15:00:00+00'),
        ('DBS-001', 3, 3, timestamptz '2026-12-03 12:00:00+00'),
        ('DBS-043', 2, 2, timestamptz '2026-12-03 13:00:00+00'),
        ('DBS-073', 3, 3, timestamptz '2026-12-06 16:00:00+00'),
        ('DNG-050', 1, 1, timestamptz '2026-12-08 10:00:00+00'),
        ('DNG-050', 2, 1, timestamptz '2026-12-08 10:30:00+00'),
        ('DMG-011', 2, 2, timestamptz '2026-12-09 11:00:00+00'),
        ('SEP-031', 1, 1, timestamptz '2026-12-10 09:00:00+00'),
        ('AIM-106', 2, 2, timestamptz '2026-12-11 10:00:00+00'),
        ('SEC-009', 1, 1, timestamptz '2026-12-11 11:00:00+00')
    ) AS seed(skill_id, level, verified, ended_at)
    WHERE NOT EXISTS (
        SELECT 1 FROM skill_bank.assessment_session s
        WHERE s.employee_id = v_employee AND s.skill_id = seed.skill_id AND s.ended_at = seed.ended_at);

    -- Added skills (not on role definition): progress rows only (assignment_id NULL).
    INSERT INTO skill_bank.employee_skill_progress (
        employee_id, skill_id, assignment_id, target_level, verified_level, gap, is_core, status, last_assessed_at, cooldown_until, updated_at)
    SELECT v_employee, seed.code, NULL, seed.target, seed.verified, seed.gap, false, seed.status,
           seed.last_assessed, seed.cooldown_until, now()
    FROM (VALUES
        ('SEP-031', 2::smallint, 1::smallint, 1::smallint, 'gap', timestamptz '2026-12-10 09:00:00+00', NULL::timestamptz),
        ('ANL-017', 2::smallint, 0::smallint, 2::smallint, 'not_tested', NULL::timestamptz, NULL::timestamptz),
        ('AIM-106', 2::smallint, 2::smallint, 0::smallint, 'at_target', timestamptz '2026-12-11 10:00:00+00', NULL::timestamptz),
        ('SEC-009', 1::smallint, 1::smallint, 0::smallint, 'at_target', timestamptz '2026-12-11 11:00:00+00', NULL::timestamptz)
    ) AS seed(code, target, verified, gap, status, last_assessed, cooldown_until)
    ON CONFLICT (employee_id, skill_id) DO UPDATE SET
        target_level = EXCLUDED.target_level,
        verified_level = EXCLUDED.verified_level,
        gap = EXCLUDED.gap,
        status = EXCLUDED.status,
        last_assessed_at = EXCLUDED.last_assessed_at,
        cooldown_until = EXCLUDED.cooldown_until,
        updated_at = now()
    WHERE skill_bank.employee_skill_progress.assignment_id IS NULL;

    UPDATE skill_bank.employee_skill_progress
       SET cooldown_until = timestamptz '2026-12-22 00:00:00+00'
     WHERE employee_id = v_employee AND skill_id = 'DNG-050';

    -- Learning path for Apache Spark L1 → L2 (step open; lesson materialises on first open).
    IF NOT EXISTS (SELECT 1 FROM skill_bank.learning_path p WHERE p.employee_id = v_employee AND p.status = 'active') THEN
        INSERT INTO skill_bank.learning_path (employee_id, kind, status)
        VALUES (v_employee, 'role', 'active')
        RETURNING id INTO v_path_id;
    ELSE
        SELECT id INTO v_path_id FROM skill_bank.learning_path WHERE employee_id = v_employee AND status = 'active' LIMIT 1;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM skill_bank.learning_path_step s
        WHERE s.learning_path_id = v_path_id AND s.skill_id = 'DNG-043' AND s.status IN ('open', 'in_progress')
    ) THEN
        INSERT INTO skill_bank.learning_path_step (
            learning_path_id, skill_id, from_level, to_level, step_order, status)
        VALUES (v_path_id, 'DNG-043', 1, 2, 1, 'open')
        RETURNING id INTO v_step_id;
    END IF;

    UPDATE skill_bank.assessment_session
       SET status = 'abandoned', ended_at = COALESCE(ended_at, now())
     WHERE employee_id = v_employee AND status = 'in_progress';

    -- Demo result screen: Spark sitting with L1 pass and L2 fail (levels in "What happened in this sitting").
    SELECT id INTO v_demo_sess
    FROM skill_bank.assessment_session
    WHERE employee_id = v_employee
      AND skill_id = 'DNG-043'
      AND status = 'completed'
    ORDER BY ended_at DESC
    LIMIT 1;

    IF v_demo_sess IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM skill_bank.assessment_attempt WHERE session_id = v_demo_sess)
    THEN
        INSERT INTO skill_bank.assessment_attempt (
            employee_id, skill_id, assignment_id, blueprint_id, level_tested, session_id,
            started_at, submitted_at, score_percent, outcome)
        VALUES (
            v_employee,
            'DNG-043',
            v_assignment_id,
            (SELECT id FROM skill_bank.test_blueprint WHERE skill_id = 'DNG-043' AND level = 1 AND is_active LIMIT 1),
            1,
            v_demo_sess,
            timestamptz '2026-12-08 09:00:00+00',
            timestamptz '2026-12-08 09:12:00+00',
            87.50,
            'passed');

        INSERT INTO skill_bank.assessment_attempt (
            employee_id, skill_id, assignment_id, blueprint_id, level_tested, session_id,
            started_at, submitted_at, score_percent, outcome)
        VALUES (
            v_employee,
            'DNG-043',
            v_assignment_id,
            (SELECT id FROM skill_bank.test_blueprint WHERE skill_id = 'DNG-043' AND level = 2 AND is_active LIMIT 1),
            2,
            v_demo_sess,
            timestamptz '2026-12-08 09:15:00+00',
            timestamptz '2026-12-08 09:28:00+00',
            50.00,
            'failed');
    END IF;

    IF v_demo_sess IS NOT NULL THEN
        UPDATE skill_bank.assessment_attempt
           SET score_percent = 87.50, outcome = 'passed'
         WHERE session_id = v_demo_sess AND level_tested = 1;

        UPDATE skill_bank.assessment_attempt
           SET score_percent = 50.00, outcome = 'failed'
         WHERE session_id = v_demo_sess AND level_tested = 2;
    END IF;

    UPDATE skill_bank.employee_skill_progress esp
       SET last_assessed_at = COALESCE(
               esp.last_assessed_at,
               (SELECT MAX(s.ended_at)
                FROM skill_bank.assessment_session s
                WHERE s.employee_id = v_employee AND s.skill_id = esp.skill_id AND s.status = 'completed')),
           last_session_id = COALESCE(
               esp.last_session_id,
               (SELECT s.id
                FROM skill_bank.assessment_session s
                WHERE s.employee_id = v_employee AND s.skill_id = esp.skill_id AND s.status = 'completed'
                ORDER BY s.ended_at DESC
                LIMIT 1))
     WHERE esp.employee_id = v_employee;
END $$;