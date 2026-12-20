-- Managing Director sits between Director and Partner on the workforce ladder.

UPDATE workforce.designation SET rank = 7 WHERE designation_code = 'partner';

INSERT INTO workforce.designation (designation_code, display_name, rank)
VALUES ('managing-director', 'Managing Director', 6)
ON CONFLICT (designation_code) DO UPDATE SET display_name = EXCLUDED.display_name, rank = EXCLUDED.rank;

UPDATE job_architecture.level AS lvl
SET rank = 7
FROM job_architecture.framework AS fw
WHERE fw.framework_id = lvl.framework_id
  AND fw.code = 'demo-ladder'
  AND lvl.code = 'partner';

INSERT INTO job_architecture.level (level_id, framework_id, code, display_name, rank)
SELECT
    'd0000002-0000-4000-8000-000000000007'::uuid,
    fw.framework_id,
    'managing-director',
    'Managing Director',
    6
FROM job_architecture.framework AS fw
WHERE fw.code = 'demo-ladder'
ON CONFLICT (framework_id, code) DO UPDATE SET display_name = EXCLUDED.display_name, rank = EXCLUDED.rank;