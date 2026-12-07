-- The bank summary was a frozen snapshot: it was written once, with
-- ON CONFLICT DO NOTHING, so every item authored afterwards was invisible
-- to it. The screen listed 26 real items under a summary that claimed 2.
-- A projection of the item table has nothing of its own to store, so it
-- becomes a view and can no longer go stale.

DROP TABLE assessment.bank_depth;

CREATE VIEW assessment.bank_depth AS
WITH covered AS (
    SELECT skill_code FROM assessment.item
    UNION
    SELECT skill_code FROM assessment.bank_plan
),
depth AS (
    SELECT covered.skill_code,
           count(item.item_id)::int AS item_count,
           count(rubric.item_id)::int AS typed_count,
           count(item.item_id) FILTER (WHERE item.difficulty = 1)::int AS l1,
           count(item.item_id) FILTER (WHERE item.difficulty = 2)::int AS l2,
           count(item.item_id) FILTER (WHERE item.difficulty = 3)::int AS l3,
           count(item.item_id) FILTER (WHERE item.difficulty = 4)::int AS l4,
           count(item.item_id) FILTER (WHERE item.difficulty = 5)::int AS l5
    FROM covered
    LEFT JOIN assessment.item AS item ON item.skill_code = covered.skill_code
    LEFT JOIN assessment.rubric AS rubric ON rubric.item_id = item.item_id
    GROUP BY covered.skill_code
),
-- Population is what the bank has actually been answered by. There is no
-- source of outside norms in this system, so a bank is either sat locally
-- or it has no population at all. No threshold is invented here.
answered AS (
    SELECT skill_code, count(DISTINCT sitting_id)::int AS sitting_count
    FROM assessment.response
    GROUP BY skill_code
),
-- An expert owns a skill by naming its code in their coverage row.
owned AS (
    SELECT btrim(lower(token)) AS skill_code,
           string_agg(sme.expert_name, ', ' ORDER BY sme.expert_name) AS expert_name
    FROM assessment.sme_coverage AS coverage
    JOIN assessment.sme AS sme ON sme.sme_id = coverage.sme_id
    CROSS JOIN LATERAL unnest(string_to_array(coverage.skills_owned, ',')) AS token
    WHERE btrim(token) <> ''
    GROUP BY 1
)
SELECT depth.skill_code,
       CASE WHEN COALESCE(answered.sitting_count, 0) = 0 THEN 'None' ELSE 'Local' END AS population_band,
       CASE WHEN depth.item_count = 0 THEN 0
            ELSE round(100.0 * depth.typed_count / depth.item_count, 1) END AS typed_percent,
       depth.l1 AS spread_l1,
       depth.l2 AS spread_l2,
       depth.l3 AS spread_l3,
       depth.l4 AS spread_l4,
       depth.l5 AS spread_l5,
       COALESCE(owned.expert_name, 'Unassigned') AS sme_name,
       -- The engine walks a staircase from L1 to L5. A band with no item
       -- breaks the walk, so the bank is too thin whatever its total is.
       -- Past that, a bank nobody has sat cannot be calibrated, so it is
       -- in review until it carries real responses.
       CASE
           WHEN depth.l1 = 0 OR depth.l2 = 0 OR depth.l3 = 0 OR depth.l4 = 0 OR depth.l5 = 0 THEN 'thin'
           WHEN COALESCE(answered.sitting_count, 0) = 0 THEN 'review'
           ELSE 'live'
       END AS state
FROM depth
LEFT JOIN answered ON answered.skill_code = depth.skill_code
LEFT JOIN owned ON owned.skill_code = lower(depth.skill_code);

-- Both of these were claims about the item table held as stored text and
-- numbers, so they went stale the same way. They are read from the items now.
ALTER TABLE assessment.bank_plan DROP COLUMN current_count;
ALTER TABLE assessment.bank_plan DROP COLUMN phase;
