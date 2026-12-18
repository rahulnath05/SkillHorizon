-- Align taxonomy draft snapshot with the four zone competencies (published snapshots stay immutable).

DO $$
DECLARE
    draft_tv uuid;
    published_tv uuid;
BEGIN
    SELECT taxonomy_version_id INTO published_tv FROM taxonomy.version WHERE status = 'published' LIMIT 1;
    SELECT taxonomy_version_id INTO draft_tv FROM taxonomy.version WHERE status = 'draft' LIMIT 1;

    IF draft_tv IS NULL AND published_tv IS NOT NULL THEN
        INSERT INTO taxonomy.version (taxonomy_version_id, version_number, status, created_at)
        SELECT gen_random_uuid(), COALESCE(MAX(version_number), 0) + 1, 'draft', now()
        FROM taxonomy.version
        RETURNING taxonomy_version_id INTO draft_tv;

        INSERT INTO taxonomy.version_skill (
            taxonomy_version_id, skill_id, skill_code, skill_name,
            competency_code, competency_name, practice_code, practice_name,
            category, definition, status)
        SELECT draft_tv, skill_id, skill_code, skill_name,
               competency_code, competency_name, practice_code, practice_name,
               category, definition, status
        FROM taxonomy.version_skill
        WHERE taxonomy_version_id = published_tv
        ON CONFLICT DO NOTHING;

        INSERT INTO taxonomy.proficiency (taxonomy_version_id, code, display_name, rank, meaning)
        SELECT draft_tv, code, display_name, rank, meaning
        FROM taxonomy.proficiency
        WHERE taxonomy_version_id = published_tv
        ON CONFLICT DO NOTHING;
    END IF;

    IF draft_tv IS NULL THEN
        RETURN;
    END IF;

    UPDATE taxonomy.skill AS skill
    SET category = competency.display_name
    FROM taxonomy.competency AS competency
    WHERE competency.competency_id = skill.competency_id
      AND competency.code IN ('data-analytics', 'apptech', 'microsoft', 'emerging-tech');

    INSERT INTO taxonomy.version_skill (
        taxonomy_version_id, skill_id, skill_code, skill_name,
        competency_code, competency_name, practice_code, practice_name,
        category, definition, status)
    SELECT draft_tv,
           skill.skill_id, skill.code, skill.display_name,
           competency.code, competency.display_name,
           practice.code, practice.display_name,
           competency.display_name, skill.definition, skill.status
    FROM taxonomy.skill AS skill
    JOIN taxonomy.competency AS competency ON competency.competency_id = skill.competency_id
    JOIN taxonomy.practice AS practice ON practice.practice_id = competency.practice_id
    WHERE competency.code IN ('data-analytics', 'apptech', 'microsoft', 'emerging-tech')
    ON CONFLICT (taxonomy_version_id, skill_id) DO UPDATE SET
        skill_code = EXCLUDED.skill_code,
        skill_name = EXCLUDED.skill_name,
        competency_code = EXCLUDED.competency_code,
        competency_name = EXCLUDED.competency_name,
        practice_code = EXCLUDED.practice_code,
        practice_name = EXCLUDED.practice_name,
        category = EXCLUDED.category,
        definition = EXCLUDED.definition,
        status = EXCLUDED.status;

    DELETE FROM taxonomy.version_skill AS snapshot
    WHERE snapshot.taxonomy_version_id = draft_tv
      AND NOT EXISTS (
          SELECT 1 FROM taxonomy.skill AS skill WHERE skill.skill_id = snapshot.skill_id);
END $$;