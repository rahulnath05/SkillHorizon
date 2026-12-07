-- Slice 20 load-test finding (3 Dec 2026): a counter column on item and family,
-- bumped inside every serve, made every sitting wait in line on the same row
-- lock. Exposure is now counted from the rows a serve already writes
-- (subject_seen, subject_family), so no two sittings update the same row.
ALTER TABLE assessment.item DROP COLUMN exposure_count;
ALTER TABLE assessment.family DROP COLUMN exposure_count;

CREATE INDEX subject_seen_item ON assessment.subject_seen (item_id);
CREATE INDEX subject_family_family ON assessment.subject_family (family_id);
CREATE INDEX instance_family ON assessment.instance (family_id);
