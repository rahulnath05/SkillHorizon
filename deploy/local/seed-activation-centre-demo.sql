-- Approved, scheduled, active, and blocked variant versions for the L&D activation centre (local demo).
-- Safe to re-run: only promotes rows that are still draft v1, or inserts missing demo rows.

DO $activation_demo$
DECLARE
    v_variant_id uuid;
    v_family_id uuid;
    v_version_id uuid;
    v_v1_id uuid;
    v_go_live timestamptz;
BEGIN
    IF NOT EXISTS (SELECT 1 FROM job_roles.role_family LIMIT 1) THEN
        RAISE NOTICE 'job_roles catalog not present; skip activation centre demo seed';
        RETURN;
    END IF;

    -- RF-DE · Microsoft — approved, new role, approval notes (warn until acknowledged)
    SELECT rv.variant_id, rf.role_family_id, vv.variant_version_id
      INTO v_variant_id, v_family_id, v_version_id
      FROM job_roles.role_variant AS rv
      JOIN job_roles.role_family AS rf ON rf.role_family_id = rv.role_family_id
      JOIN skill_language.competency AS c ON c.competency_id = rv.competency_id
      JOIN job_roles.variant_version AS vv ON vv.variant_id = rv.variant_id AND vv.version_number = 1
     WHERE rf.code = 'RF-DE'
       AND c.display_name = 'Microsoft'
       AND vv.status IN ('draft', 'changes_requested', 'in_review')
     LIMIT 1;

    IF v_version_id IS NOT NULL THEN
        UPDATE job_roles.variant_version
           SET status = 'approved', approved_by = 'Rohit S.', approved_at = now() - interval '4 days'
         WHERE variant_version_id = v_version_id;
        UPDATE job_roles.role_variant
           SET status = 'approved', approved_by = 'Rohit S.', approved_at = now() - interval '4 days',
               working_version_id = NULL
         WHERE variant_id = v_variant_id;

        IF NOT EXISTS (SELECT 1 FROM job_roles.review_request WHERE variant_version_id = v_version_id) THEN
            INSERT INTO job_roles.review_request (
                review_request_id, variant_version_id, competency, assigned_lead, round_number,
                status, decision_note, submitted_by, submitted_at, decided_by, decided_at)
            VALUES (
                gen_random_uuid(), v_version_id, 'Microsoft', 'Rohit S.', 1,
                'approved_with_comments',
                'Approved. ADF as core is right for our Azure accounts.',
                'Kavya N.', now() - interval '5 days', 'Rohit S.', now() - interval '4 days');
        ELSE
            UPDATE job_roles.review_request
               SET status = 'approved_with_comments',
                   decision_note = 'Approved. ADF as core is right for our Azure accounts.',
                   decided_by = 'Rohit S.',
                   decided_at = now() - interval '4 days'
             WHERE variant_version_id = v_version_id;
        END IF;

        INSERT INTO job_roles.role_approval_event (
            event_id, role_family_id, variant_id, action, from_status, to_status, actor_id, comment)
        VALUES (
            gen_random_uuid(), v_family_id, v_variant_id, 'approve', 'in_review', 'approved', 'Rohit S.',
            'Approved. ADF as core is right for our Azure accounts.');
    END IF;

    -- RF-BE · Microsoft — approved, ready (no comments)
    SELECT rv.variant_id, rf.role_family_id, vv.variant_version_id
      INTO v_variant_id, v_family_id, v_version_id
      FROM job_roles.role_variant AS rv
      JOIN job_roles.role_family AS rf ON rf.role_family_id = rv.role_family_id
      JOIN skill_language.competency AS c ON c.competency_id = rv.competency_id
      JOIN job_roles.variant_version AS vv ON vv.variant_id = rv.variant_id AND vv.version_number = 1
     WHERE rf.code = 'RF-BE'
       AND c.display_name = 'Microsoft'
       AND vv.status IN ('draft', 'changes_requested', 'in_review', 'approved')
       AND rv.active_version_id IS NULL
     LIMIT 1;

    IF v_version_id IS NOT NULL THEN
        UPDATE job_roles.variant_version
           SET status = 'approved', approved_by = 'Rohit S.', approved_at = now() - interval '2 days'
         WHERE variant_version_id = v_version_id
           AND status IN ('draft', 'changes_requested', 'in_review');
        UPDATE job_roles.role_variant
           SET status = 'approved', approved_by = 'Rohit S.', approved_at = now() - interval '2 days',
               working_version_id = NULL
         WHERE variant_id = v_variant_id;
        INSERT INTO job_roles.role_approval_event (
            event_id, role_family_id, variant_id, action, from_status, to_status, actor_id, comment)
        SELECT gen_random_uuid(), v_family_id, v_variant_id, 'approve', 'in_review', 'approved', 'Rohit S.', ''
         WHERE NOT EXISTS (
             SELECT 1 FROM job_roles.role_approval_event
              WHERE variant_id = v_variant_id AND action = 'approve' AND actor_id = 'Rohit S.');
    END IF;

    -- RF-CE · Microsoft — v1 live, v2 approved (revision)
    SELECT rv.variant_id, vv.variant_version_id
      INTO v_variant_id, v_v1_id
      FROM job_roles.role_variant AS rv
      JOIN job_roles.role_family AS rf ON rf.role_family_id = rv.role_family_id
      JOIN skill_language.competency AS c ON c.competency_id = rv.competency_id
      JOIN job_roles.variant_version AS vv ON vv.variant_id = rv.variant_id AND vv.version_number = 1
     WHERE rf.code = 'RF-CE'
       AND c.display_name = 'Microsoft'
     LIMIT 1;

    IF v_v1_id IS NOT NULL THEN
        UPDATE job_roles.variant_version
           SET status = 'active',
               approved_by = COALESCE(approved_by, 'Rohit S.'),
               approved_at = COALESCE(approved_at, now() - interval '120 days'),
               effective_date = COALESCE(effective_date, (CURRENT_DATE - 90)),
               activated_by = 'Kavya N.',
               activated_at = now() - interval '90 days'
         WHERE variant_version_id = v_v1_id
           AND status IN ('draft', 'in_review', 'approved', 'active');

        UPDATE job_roles.role_variant
           SET status = 'Active',
               active_version_id = v_v1_id,
               approved_by = 'Rohit S.',
               approved_at = now() - interval '120 days',
               activated_at = now() - interval '90 days',
               effective_from = CURRENT_DATE - 90
         WHERE variant_id = v_variant_id;

        IF NOT EXISTS (
            SELECT 1 FROM job_roles.variant_activation
             WHERE variant_version_id = v_v1_id AND status = 'live') THEN
            INSERT INTO job_roles.variant_activation (
                activation_id, variant_version_id, go_live_at, status, activated_by,
                notify_scope, note, managers_notified)
            VALUES (
                gen_random_uuid(), v_v1_id, now() - interval '90 days', 'live', 'Kavya N.',
                'competency_managers', 'local activation demo', 11);
        END IF;

        IF NOT EXISTS (
            SELECT 1 FROM job_roles.variant_version
             WHERE variant_id = v_variant_id AND version_number = 2) THEN
            INSERT INTO job_roles.variant_version (
                variant_version_id, variant_id, version_number, status, role_data, created_by,
                approved_by, approved_at)
            SELECT gen_random_uuid(), v_variant_id, 2, 'approved', role_data, 'activation-demo-seed',
                   'Rohit S.', now() - interval '2 days'
              FROM job_roles.variant_version
             WHERE variant_version_id = v_v1_id;
        ELSE
            UPDATE job_roles.variant_version
               SET status = 'approved',
                   approved_by = 'Rohit S.',
                   approved_at = now() - interval '2 days'
             WHERE variant_id = v_variant_id
               AND version_number = 2
               AND status IN ('draft', 'changes_requested', 'blocked');
        END IF;

        INSERT INTO job_roles.role_approval_event (
            event_id, role_family_id, variant_id, action, from_status, to_status, actor_id, comment)
        SELECT gen_random_uuid(), rf.role_family_id, v_variant_id, 'approve', 'in_review', 'approved', 'Rohit S.', ''
          FROM job_roles.role_family AS rf
         WHERE rf.code = 'RF-CE'
           AND NOT EXISTS (
               SELECT 1 FROM job_roles.role_approval_event
                WHERE variant_id = v_variant_id AND action = 'approve'
                  AND created_at > now() - interval '1 day');
    END IF;

    -- RF-MLOPS · Data & Analytics — approved but blocked (failed go-live)
    SELECT rv.variant_id, vv.variant_version_id
      INTO v_variant_id, v_version_id
      FROM job_roles.role_variant AS rv
      JOIN job_roles.role_family AS rf ON rf.role_family_id = rv.role_family_id
      JOIN skill_language.competency AS c ON c.competency_id = rv.competency_id
      JOIN job_roles.variant_version AS vv ON vv.variant_id = rv.variant_id AND vv.version_number = 1
     WHERE rf.code = 'RF-MLOPS'
       AND c.display_name = 'Data & Analytics'
       AND rv.active_version_id IS NULL
     LIMIT 1;

    IF v_version_id IS NOT NULL THEN
        UPDATE job_roles.variant_version
           SET status = 'blocked',
               approved_by = 'Rohit S.',
               approved_at = now() - interval '3 days'
         WHERE variant_version_id = v_version_id
           AND status IN ('draft', 'in_review', 'changes_requested', 'approved');
        UPDATE job_roles.role_variant SET status = 'approved' WHERE variant_id = v_variant_id;
    END IF;

    -- RF-FE · Application Technology — scheduled go-live (catalog has no Microsoft variant for this role)
    SELECT rv.variant_id, vv.variant_version_id
      INTO v_variant_id, v_version_id
      FROM job_roles.role_variant AS rv
      JOIN job_roles.role_family AS rf ON rf.role_family_id = rv.role_family_id
      JOIN skill_language.competency AS c ON c.competency_id = rv.competency_id
      JOIN job_roles.variant_version AS vv ON vv.variant_id = rv.variant_id AND vv.version_number = 1
     WHERE rf.code = 'RF-FE'
       AND c.display_name = 'Application Technology'
     LIMIT 1;

    IF v_version_id IS NOT NULL THEN
        UPDATE job_roles.variant_version
           SET status = 'approved', approved_by = 'Rohit S.', approved_at = now() - interval '6 days'
         WHERE variant_version_id = v_version_id AND status IN ('draft', 'in_review', 'changes_requested', 'blocked', 'approved');

        IF NOT EXISTS (
            SELECT 1 FROM job_roles.variant_activation
             WHERE variant_version_id = v_version_id AND status = 'scheduled') THEN
            v_go_live := date_trunc('day', now() AT TIME ZONE 'UTC' + interval '3 days') + interval '9 hours';
            INSERT INTO job_roles.variant_activation (
                activation_id, variant_version_id, go_live_at, status, activated_by, notify_scope, note)
            VALUES (gen_random_uuid(), v_version_id, v_go_live, 'scheduled', 'person-ld', 'competency_managers', 'local demo schedule');
        END IF;
    END IF;

    -- RF-GENAI · Emerging Technology — second scheduled row
    SELECT rv.variant_id, vv.variant_version_id
      INTO v_variant_id, v_version_id
      FROM job_roles.role_variant AS rv
      JOIN job_roles.role_family AS rf ON rf.role_family_id = rv.role_family_id
      JOIN skill_language.competency AS c ON c.competency_id = rv.competency_id
      JOIN job_roles.variant_version AS vv ON vv.variant_id = rv.variant_id AND vv.version_number = 1
     WHERE rf.code = 'RF-GENAI'
       AND c.display_name = 'Emerging Technology'
     LIMIT 1;

    IF v_version_id IS NOT NULL THEN
        UPDATE job_roles.variant_version
           SET status = 'approved', approved_by = 'Vikram P.', approved_at = now() - interval '10 days'
         WHERE variant_version_id = v_version_id AND status IN ('draft', 'in_review', 'changes_requested', 'approved');

        IF NOT EXISTS (
            SELECT 1 FROM job_roles.variant_activation
             WHERE variant_version_id = v_version_id AND status = 'scheduled') THEN
            v_go_live := date_trunc('day', now() AT TIME ZONE 'UTC' + interval '4 days') + interval '9 hours';
            INSERT INTO job_roles.variant_activation (
                activation_id, variant_version_id, go_live_at, status, activated_by, notify_scope, note)
            VALUES (gen_random_uuid(), v_version_id, v_go_live, 'scheduled', 'person-ld', 'competency_managers', 'local demo schedule');
        END IF;
    END IF;

    -- RF-BI · Data & Analytics — recently activated
    SELECT rv.variant_id, vv.variant_version_id
      INTO v_variant_id, v_version_id
      FROM job_roles.role_variant AS rv
      JOIN job_roles.role_family AS rf ON rf.role_family_id = rv.role_family_id
      JOIN skill_language.competency AS c ON c.competency_id = rv.competency_id
      JOIN job_roles.variant_version AS vv ON vv.variant_id = rv.variant_id AND vv.version_number = 1
     WHERE rf.code = 'RF-BI'
       AND c.display_name = 'Data & Analytics'
     LIMIT 1;

    IF v_version_id IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM job_roles.variant_version WHERE variant_version_id = v_version_id AND status = 'active') THEN
        UPDATE job_roles.variant_version
           SET status = 'active',
               approved_by = 'Meera K.',
               approved_at = now() - interval '30 days',
               effective_date = (CURRENT_DATE - 26),
               activated_by = 'Kavya N.',
               activated_at = now() - interval '26 days'
         WHERE variant_version_id = v_version_id;
        UPDATE job_roles.role_variant
           SET status = 'active', active_version_id = v_version_id
         WHERE variant_id = v_variant_id;
        INSERT INTO job_roles.variant_activation (
            activation_id, variant_version_id, go_live_at, status, activated_by, notify_scope, managers_notified)
        VALUES (
            gen_random_uuid(), v_version_id, now() - interval '26 days', 'live', 'Kavya N.',
            'competency_managers', 14)
        ON CONFLICT DO NOTHING;
    END IF;

    -- RF-MLOPS · Emerging Technology — recently activated (already live in demo story)
    SELECT rv.variant_id, vv.variant_version_id
      INTO v_variant_id, v_version_id
      FROM job_roles.role_variant AS rv
      JOIN job_roles.role_family AS rf ON rf.role_family_id = rv.role_family_id
      JOIN skill_language.competency AS c ON c.competency_id = rv.competency_id
      JOIN job_roles.variant_version AS vv ON vv.variant_id = rv.variant_id AND vv.version_number = 1
     WHERE rf.code = 'RF-MLOPS'
       AND c.display_name = 'Emerging Technology'
     LIMIT 1;

    IF v_version_id IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM job_roles.variant_version WHERE variant_version_id = v_version_id AND status = 'active') THEN
        UPDATE job_roles.variant_version
           SET status = 'active',
               approved_by = 'Vikram P.',
               approved_at = now() - interval '20 days',
               effective_date = (CURRENT_DATE - 13),
               activated_by = 'Kavya N.',
               activated_at = now() - interval '13 days'
         WHERE variant_version_id = v_version_id;
        UPDATE job_roles.role_variant
           SET status = 'active', active_version_id = v_version_id
         WHERE variant_id = v_variant_id;
        INSERT INTO job_roles.variant_activation (
            activation_id, variant_version_id, go_live_at, status, activated_by, notify_scope, managers_notified)
        VALUES (
            gen_random_uuid(), v_version_id, now() - interval '13 days', 'live', 'Kavya N.',
            'competency_managers', 7);
    END IF;

    RAISE NOTICE 'Activation centre demo seed applied';
END
$activation_demo$;