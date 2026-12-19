-- Competency Lead local demo: pending approvals, open requests, and scoped lead identity.
-- Idempotent; safe to re-run after catalog + workforce seeds.

DO $cl_demo$
DECLARE
    v_competency_id uuid;
    v_variant_id uuid;
    v_version_id uuid;
    v_family_id uuid;
    v_lead text := 'person-lead';
    rec record;
    v_count int := 0;
BEGIN
    SELECT competency_id INTO v_competency_id
    FROM skill_language.competency
    WHERE display_name = 'Data & Analytics'
    LIMIT 1;

    IF v_competency_id IS NULL THEN
        RAISE NOTICE 'Data & Analytics competency missing; skip competency lead demo seed';
        RETURN;
    END IF;

    UPDATE workforce.person
       SET display_name = 'Data & Analytics Lead'
     WHERE employee_id IN (v_lead, 'lead-data-analytics');

    INSERT INTO workforce.person_competency (employee_id, competency_id)
    SELECT v_lead, taxonomy.competency.competency_id
    FROM taxonomy.competency
    WHERE taxonomy.competency.code = 'data-analytics'
      AND NOT EXISTS (
        SELECT 1 FROM workforce.person_competency
         WHERE employee_id = v_lead
           AND competency_id = taxonomy.competency.competency_id);

    INSERT INTO access.practice_scope (subject_id, practice_code, granted_at)
    VALUES (v_lead, 'data-analytics', now())
    ON CONFLICT DO NOTHING;

    -- Twelve Data & Analytics variants awaiting competency lead review (v2 revisions).
    FOR rec IN
        SELECT v.variant_id, f.role_family_id, f.code
        FROM job_roles.role_variant v
        JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
        WHERE v.competency_id = v_competency_id
        ORDER BY f.code, v.variant_id
        LIMIT 12
    LOOP
        v_variant_id := rec.variant_id;
        v_family_id := rec.role_family_id;

        SELECT variant_version_id INTO v_version_id
        FROM job_roles.variant_version
        WHERE variant_id = v_variant_id AND status = 'in_review'
        LIMIT 1;

        IF v_version_id IS NULL THEN
            v_version_id := gen_random_uuid();
            INSERT INTO job_roles.variant_version (
                variant_version_id, variant_id, version_number, status, role_data, created_by, created_at)
            SELECT v_version_id, v_variant_id,
                   COALESCE((SELECT max(version_number) FROM job_roles.variant_version WHERE variant_id = v_variant_id), 0) + 1,
                   'in_review',
                   COALESCE((SELECT role_data FROM job_roles.variant_version WHERE variant_id = v_variant_id ORDER BY version_number DESC LIMIT 1), '{}'::jsonb),
                   'person-ld', now() - ((v_count % 5) || ' days')::interval
            ON CONFLICT DO NOTHING;

            UPDATE job_roles.role_variant
               SET working_version_id = v_version_id,
                   status = 'Submitted',
                   submitted_at = now() - ((v_count % 5) || ' days')::interval
             WHERE variant_id = v_variant_id;

            INSERT INTO job_roles.review_request (
                review_request_id, variant_version_id, competency, assigned_lead, round_number,
                status, submitted_by, submitted_at)
            VALUES (
                gen_random_uuid(), v_version_id, 'Data & Analytics', v_lead,
                COALESCE((SELECT max(round_number) FROM job_roles.review_request WHERE variant_version_id = v_version_id), 0) + 1,
                'open', 'person-ld', now() - ((v_count % 5) || ' days')::interval)
            ON CONFLICT DO NOTHING;
        END IF;

        v_count := v_count + 1;
    END LOOP;

  -- One approved role waiting for L&D activation (end-to-end handoff).
    SELECT v.variant_id, vv.variant_version_id
      INTO v_variant_id, v_version_id
      FROM job_roles.role_variant v
      JOIN job_roles.variant_version vv ON vv.variant_id = v.variant_id
     WHERE v.competency_id = v_competency_id
       AND vv.status = 'approved'
       AND v.active_version_id IS NULL
     LIMIT 1;

    IF v_variant_id IS NULL THEN
        SELECT v.variant_id INTO v_variant_id
        FROM job_roles.role_variant v
        JOIN job_roles.role_family f ON f.role_family_id = v.role_family_id
        WHERE v.competency_id = v_competency_id AND f.code = 'RF-BI'
        LIMIT 1;

        IF v_variant_id IS NOT NULL THEN
            v_version_id := gen_random_uuid();
            INSERT INTO job_roles.variant_version (
                variant_version_id, variant_id, version_number, status, role_data, created_by, approved_by, approved_at)
            SELECT v_version_id, v_variant_id,
                   COALESCE((SELECT max(version_number) FROM job_roles.variant_version WHERE variant_id = v_variant_id), 0) + 1,
                   'approved', '{}'::jsonb, 'person-ld', v_lead, now() - interval '1 day'
            ON CONFLICT DO NOTHING;

            UPDATE job_roles.role_variant
               SET status = 'Approved', working_version_id = NULL, approved_by = v_lead, approved_at = now() - interval '1 day'
             WHERE variant_id = v_variant_id;
        END IF;
    END IF;

    IF EXISTS (SELECT 1 FROM workforce.person WHERE employee_id = 'mgr-data-analytics') THEN
        INSERT INTO job_roles.missing_role_flag (flag_id, employee_id, competency_id, raised_by, note, status, created_at)
        SELECT gen_random_uuid(), NULL, v_competency_id, 'mgr-data-analytics',
               'Principal Analytics Engineer scope for client advisory', 'open', now() - interval '1 day'
        WHERE NOT EXISTS (
            SELECT 1 FROM job_roles.missing_role_flag
            WHERE competency_id = v_competency_id AND note LIKE 'Principal Analytics%' AND status = 'open');
    END IF;
END $cl_demo$;