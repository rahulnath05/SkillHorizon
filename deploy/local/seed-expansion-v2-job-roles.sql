-- expansion_v2: idempotent patches when job families were seeded from a pre-expansion catalog.

DO $patch$
DECLARE
    v_family_id uuid;
    v_variant_id uuid;
    v_level_id uuid;
    v_track_id uuid;
    v_skill_id uuid;
    v_role_skill_id uuid;
    rec record;
BEGIN
    SELECT role_family_id INTO v_family_id FROM job_roles.role_family WHERE code = 'RF-FE' LIMIT 1;
    IF v_family_id IS NOT NULL THEN
        INSERT INTO job_roles.role_level (role_level_id, role_family_id, level_code, rank, designation_band)
        SELECT gen_random_uuid(), v_family_id, 'Principal', 5, 'Distinguished / Fellow - G6'
        WHERE NOT EXISTS (
            SELECT 1 FROM job_roles.role_level WHERE role_family_id = v_family_id AND level_code = 'Principal');

        SELECT role_level_id INTO v_level_id
        FROM job_roles.role_level WHERE role_family_id = v_family_id AND level_code = 'Principal' LIMIT 1;

        FOR rec IN
            SELECT rs.role_skill_id, s.public_code
            FROM job_roles.role_skill rs
            JOIN skill_language.skill s ON s.skill_id = rs.skill_id
            WHERE rs.role_family_id = v_family_id
              AND s.public_code IN (
                'PRG-013', 'PRG-012', 'PRG-010', 'PRG-011', 'PRG-042', 'APP-001', 'SEP-121',
                'APP-002', 'APP-003', 'APP-004', 'PRG-037', 'PRG-038')
        LOOP
            INSERT INTO job_roles.role_skill_target (role_skill_id, role_level_id, target_level)
            VALUES (
                rec.role_skill_id,
                v_level_id,
                CASE rec.public_code
                    WHEN 'PRG-013' THEN 5 WHEN 'PRG-012' THEN 4 WHEN 'PRG-010' THEN 4 WHEN 'PRG-011' THEN 4
                    WHEN 'PRG-042' THEN 5 WHEN 'APP-001' THEN 4 WHEN 'SEP-121' THEN 4 WHEN 'APP-002' THEN 4
                    WHEN 'APP-003' THEN 4 WHEN 'APP-004' THEN 4 WHEN 'PRG-037' THEN 5 WHEN 'PRG-038' THEN 5
                    ELSE 4
                END)
            ON CONFLICT (role_skill_id, role_level_id) DO UPDATE SET target_level = EXCLUDED.target_level;
        END LOOP;

        FOREACH v_skill_id IN ARRAY (
            SELECT array_agg(skill_id) FROM skill_language.skill WHERE public_code IN ('APP-005', 'SEP-011'))
        LOOP
            INSERT INTO job_roles.role_skill (role_skill_id, role_family_id, skill_id, track_id, is_core, choice_group_label, sort_order)
            SELECT gen_random_uuid(), v_family_id, v_skill_id, NULL, false, NULL, 900
            WHERE NOT EXISTS (
                SELECT 1 FROM job_roles.role_skill rs WHERE rs.role_family_id = v_family_id AND rs.skill_id = v_skill_id);

            SELECT role_skill_id INTO v_role_skill_id
            FROM job_roles.role_skill WHERE role_family_id = v_family_id AND skill_id = v_skill_id LIMIT 1;

            FOR rec IN SELECT role_level_id, level_code FROM job_roles.role_level WHERE role_family_id = v_family_id
            LOOP
                INSERT INTO job_roles.role_skill_target (role_skill_id, role_level_id, target_level)
                SELECT v_role_skill_id, rec.role_level_id,
                    CASE s.public_code
                        WHEN 'APP-005' THEN CASE rec.level_code
                            WHEN 'Senior' THEN 2 WHEN 'Lead' THEN 3 WHEN 'Principal' THEN 4 ELSE 0 END
                        WHEN 'SEP-011' THEN CASE rec.level_code
                            WHEN 'Senior' THEN 1 WHEN 'Lead' THEN 2 WHEN 'Principal' THEN 4 ELSE 0 END
                        ELSE 0
                    END
                FROM skill_language.skill s WHERE s.skill_id = v_skill_id
                ON CONFLICT (role_skill_id, role_level_id) DO UPDATE SET target_level = EXCLUDED.target_level;
            END LOOP;
        END LOOP;
    END IF;

    SELECT v.variant_id INTO v_variant_id
    FROM job_roles.role_variant v
    JOIN job_roles.role_family rf ON rf.role_family_id = v.role_family_id
    JOIN skill_language.competency c ON c.competency_id = v.competency_id
    WHERE rf.code = 'RF-BE' AND c.display_name = 'Microsoft'
    LIMIT 1;

    IF v_variant_id IS NOT NULL THEN
        SELECT skill_id INTO v_skill_id FROM skill_language.skill WHERE public_code = 'PRG-032' LIMIT 1;
        SELECT role_track_id INTO v_track_id
        FROM job_roles.role_track tr
        JOIN job_roles.role_family rf ON rf.role_family_id = tr.role_family_id
        WHERE rf.code = 'RF-BE' AND tr.name = '.NET' LIMIT 1;

        FOR rec IN
            SELECT rl.role_level_id, rl.level_code
            FROM job_roles.role_level rl
            JOIN job_roles.role_family rf ON rf.role_family_id = rl.role_family_id
            WHERE rf.code = 'RF-BE'
        LOOP
            INSERT INTO job_roles.variant_extra_skill (extra_id, variant_id, skill_id, track_id, role_level_id, target_level, is_core)
            VALUES (
                gen_random_uuid(), v_variant_id, v_skill_id, v_track_id, rec.role_level_id,
                CASE rec.level_code WHEN 'Junior' THEN 1 WHEN 'Mid' THEN 2 WHEN 'Senior' THEN 3 WHEN 'Lead' THEN 4 WHEN 'Principal' THEN 5 ELSE 0 END,
                true)
            ON CONFLICT (variant_id, skill_id, role_level_id)
            DO UPDATE SET target_level = EXCLUDED.target_level, is_core = EXCLUDED.is_core, track_id = EXCLUDED.track_id;
        END LOOP;
    END IF;
END $patch$;