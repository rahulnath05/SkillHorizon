-- Remove demo/offline lessons so the next step open runs Gemini lesson generation.
-- Requires GEMINI_API_KEY on the API container.
--
-- Usage (from repo root):
--   docker compose exec -T postgres psql -U skillhorizon -d skillhorizon_domain -v ON_ERROR_STOP=1 -f - < deploy/local/reset-seeded-lessons-for-live-ai.sql
-- Or on host port 15432:
--   psql "postgresql://skillhorizon:skillhorizon@localhost:15432/skillhorizon_domain" -v ON_ERROR_STOP=1 -f deploy/local/reset-seeded-lessons-for-live-ai.sql

BEGIN;

-- Demo lesson markers from seed-employee-demo-journey.sql
CREATE TEMP TABLE _demo_lesson_ids ON COMMIT DROP AS
SELECT l.id
FROM skill_bank.lesson l
WHERE l.status IN ('live', 'fallback')
  AND (
    l.content->'intro'->>'body' ILIKE '%seeded lesson%'
    OR l.content->'intro'->>'body' ILIKE '%demo lesson%'
    OR l.intro_text ILIKE 'Demo lesson%'
    OR l.intro_text ILIKE 'Spark L2 demo lesson%'
    OR EXISTS (
      SELECT 1
      FROM jsonb_array_elements(l.content->'sub_topics') st
      WHERE st->>'sub_topic_id' IN ('demo-core', 'demo-apply', 'spark-core')
    )
  );

DELETE FROM skill_bank.lesson_progress
WHERE lesson_id IN (SELECT id FROM _demo_lesson_ids);

UPDATE skill_bank.learning_path_step
   SET lesson_id = NULL
 WHERE lesson_id IN (SELECT id FROM _demo_lesson_ids);

DELETE FROM skill_bank.lesson l
 WHERE l.id IN (SELECT id FROM _demo_lesson_ids)
   AND NOT EXISTS (
     SELECT 1 FROM skill_bank.learning_path_step s WHERE s.lesson_id = l.id
   );

COMMIT;