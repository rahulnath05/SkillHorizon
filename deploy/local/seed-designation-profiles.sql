-- Canonical job profiles per competency and designation band (demo ladder + Partner).

INSERT INTO job_architecture.framework (framework_id, code, display_name)
VALUES ('d0000001-0000-4000-8000-000000000001', 'demo-ladder', 'Demo designation ladder')
ON CONFLICT (code) DO NOTHING;

INSERT INTO job_architecture.level (level_id, framework_id, code, display_name, rank)
SELECT v.level_id, f.framework_id, v.code, v.display_name, v.rank
FROM job_architecture.framework AS f
CROSS JOIN (
    VALUES
        ('d0000002-0000-4000-8000-000000000001'::uuid, 'associate', 'Associate', 1),
        ('d0000002-0000-4000-8000-000000000002'::uuid, 'senior-associate', 'Senior Associate', 2),
        ('d0000002-0000-4000-8000-000000000003'::uuid, 'manager', 'Manager', 3),
        ('d0000002-0000-4000-8000-000000000004'::uuid, 'senior-manager', 'Senior Manager', 4),
        ('d0000002-0000-4000-8000-000000000005'::uuid, 'director', 'Director', 5),
        ('d0000002-0000-4000-8000-000000000007'::uuid, 'managing-director', 'Managing Director', 6),
        ('d0000002-0000-4000-8000-000000000006'::uuid, 'partner', 'Partner', 7)
) AS v(level_id, code, display_name, rank)
WHERE f.code = 'demo-ladder'
ON CONFLICT (framework_id, code) DO UPDATE SET display_name = EXCLUDED.display_name, rank = EXCLUDED.rank;

INSERT INTO job_architecture.job_profile (
    profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code)
SELECT
    ('d0000003-' || substr(md5(comp.code || ':' || des.code), 1, 4) || '-4000-8000-' || substr(md5(comp.code || ':' || des.code), 5, 12))::uuid,
    f.framework_id,
    lvl.level_id,
    comp.code || '-' || des.code,
    comp.name || ' · ' || des.display_name,
    'Demo role for ' || comp.name || ' at ' || des.display_name || ' designation.',
    des.display_name,
    comp.name,
    comp.code
FROM job_architecture.framework AS f
CROSS JOIN (
    VALUES
        ('data-analytics', 'Data & Analytics'),
        ('apptech', 'Apptech'),
        ('microsoft', 'Microsoft'),
        ('emerging-tech', 'Emerging Tech')
) AS comp(code, name)
CROSS JOIN workforce.designation AS des
JOIN job_architecture.level AS lvl
    ON lvl.framework_id = f.framework_id AND lvl.code = des.designation_code
WHERE f.code = 'demo-ladder'
ON CONFLICT (code) DO UPDATE SET
    display_name = EXCLUDED.display_name,
    band = EXCLUDED.band,
    competency_code = EXCLUDED.competency_code,
    purpose = EXCLUDED.purpose;