INSERT INTO skill_bank.skill_prerequisite (skill_id, prerequisite_skill_id, note)
VALUES
    ('DBS-043', 'PRG-015', 'Comfort with SQL before warehouse modelling and semantic-model work.'),
    ('DBS-043', 'DBS-041', 'Logical entity modelling before star-schema and mart design.')
ON CONFLICT (skill_id, prerequisite_skill_id) DO NOTHING;