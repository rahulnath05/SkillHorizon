-- Named job roles and skill benchmarks per competency (local demo).

DO $$
DECLARE
    comp_id uuid;
    tv uuid;
    fw uuid;
    lvl uuid;
    profile uuid;
    bench uuid;
    skill_code text;
    v_skill_id uuid;
    prof_rank int;
    prof_code text;
    prof_name text;
    pair text;
    draft_tv uuid;
BEGIN
    SELECT taxonomy_version_id INTO tv FROM taxonomy.version WHERE status = 'published' LIMIT 1;
    IF tv IS NULL THEN RETURN; END IF;
    SELECT framework_id INTO fw FROM job_architecture.framework WHERE code = 'demo-ladder' LIMIT 1;
    IF fw IS NULL THEN RETURN; END IF;
    SELECT competency_id INTO comp_id FROM taxonomy.competency WHERE code = 'apptech' LIMIT 1;
    IF comp_id IS NOT NULL THEN
      INSERT INTO taxonomy.skill (skill_id, competency_id, code, display_name, category, definition, status) SELECT gen_random_uuid(), comp_id, 'at-01', 'Application architecture', 'Engineering', 'Shapes service boundaries teams can ship against.', 'active' WHERE NOT EXISTS (SELECT 1 FROM taxonomy.skill WHERE code = 'at-01');
      INSERT INTO taxonomy.skill (skill_id, competency_id, code, display_name, category, definition, status) SELECT gen_random_uuid(), comp_id, 'at-02', 'React / TypeScript', 'Delivery', 'Builds maintainable product UI and shared components.', 'active' WHERE NOT EXISTS (SELECT 1 FROM taxonomy.skill WHERE code = 'at-02');
      INSERT INTO taxonomy.skill (skill_id, competency_id, code, display_name, category, definition, status) SELECT gen_random_uuid(), comp_id, 'at-03', 'API & integration design', 'Platform', 'Defines contracts between systems and teams.', 'active' WHERE NOT EXISTS (SELECT 1 FROM taxonomy.skill WHERE code = 'at-03');
      INSERT INTO taxonomy.skill (skill_id, competency_id, code, display_name, category, definition, status) SELECT gen_random_uuid(), comp_id, 'at-04', 'CI/CD & DevOps', 'Platform', 'Keeps releases predictable and reversible.', 'active' WHERE NOT EXISTS (SELECT 1 FROM taxonomy.skill WHERE code = 'at-04');
      INSERT INTO taxonomy.skill (skill_id, competency_id, code, display_name, category, definition, status) SELECT gen_random_uuid(), comp_id, 'at-05', 'Application security', 'Trust', 'Bakes security into design, build, and release.', 'active' WHERE NOT EXISTS (SELECT 1 FROM taxonomy.skill WHERE code = 'at-05');
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'apptech-associate';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Associate' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'apptech-associate', 'Junior Application Developer', 'Deliver Junior Application Developer outcomes for Apptech.', 'Associate', 'Apptech', 'apptech');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Junior Application Developer', purpose = 'Deliver Junior Application Developer outcomes for Apptech.', band = 'Associate', competency_code = 'apptech' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'at-01';
    prof_rank := 2;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'at-02';
    prof_rank := 2;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'at-04';
    prof_rank := 2;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'apptech-senior-associate';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Senior Associate' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'apptech-senior-associate', 'Application Developer', 'Deliver Application Developer outcomes for Apptech.', 'Senior Associate', 'Apptech', 'apptech');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Application Developer', purpose = 'Deliver Application Developer outcomes for Apptech.', band = 'Senior Associate', competency_code = 'apptech' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'at-01';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'at-02';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'at-03';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'at-04';
    prof_rank := 2;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'apptech-manager';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Manager' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'apptech-manager', 'Application Delivery Manager', 'Deliver Application Delivery Manager outcomes for Apptech.', 'Manager', 'Apptech', 'apptech');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Application Delivery Manager', purpose = 'Deliver Application Delivery Manager outcomes for Apptech.', band = 'Manager', competency_code = 'apptech' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'at-01';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'at-03';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'at-05';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'apptech-senior-manager';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Senior Manager' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'apptech-senior-manager', 'Senior Application Manager', 'Deliver Senior Application Manager outcomes for Apptech.', 'Senior Manager', 'Apptech', 'apptech');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Senior Application Manager', purpose = 'Deliver Senior Application Manager outcomes for Apptech.', band = 'Senior Manager', competency_code = 'apptech' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'at-03';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'at-04';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'at-05';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'apptech-director';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Director' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'apptech-director', 'Director, Application Technology', 'Deliver Director, Application Technology outcomes for Apptech.', 'Director', 'Apptech', 'apptech');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Director, Application Technology', purpose = 'Deliver Director, Application Technology outcomes for Apptech.', band = 'Director', competency_code = 'apptech' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'at-01';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'at-05';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'apptech-partner';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Partner' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'apptech-partner', 'Partner, Apptech', 'Deliver Partner, Apptech outcomes for Apptech.', 'Partner', 'Apptech', 'apptech');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Partner, Apptech', purpose = 'Deliver Partner, Apptech outcomes for Apptech.', band = 'Partner', competency_code = 'apptech' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'at-01';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'at-03';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'at-05';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'apptech-mobile-lead';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Senior Associate' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'apptech-mobile-lead', 'Mobile Engineering Lead', 'Deliver Mobile Engineering Lead outcomes for Apptech.', 'Senior Associate', 'Apptech', 'apptech');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Mobile Engineering Lead', purpose = 'Deliver Mobile Engineering Lead outcomes for Apptech.', band = 'Senior Associate', competency_code = 'apptech' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'at-02';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'at-03';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'apptech-integration-architect';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Director' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'apptech-integration-architect', 'Integration Architect', 'Deliver Integration Architect outcomes for Apptech.', 'Director', 'Apptech', 'apptech');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Integration Architect', purpose = 'Deliver Integration Architect outcomes for Apptech.', band = 'Director', competency_code = 'apptech' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'at-03';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'at-04';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Apptech', 'Apptech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    SELECT competency_id INTO comp_id FROM taxonomy.competency WHERE code = 'microsoft' LIMIT 1;
    IF comp_id IS NOT NULL THEN
      INSERT INTO taxonomy.skill (skill_id, competency_id, code, display_name, category, definition, status) SELECT gen_random_uuid(), comp_id, 'ms-01', 'Microsoft 365', 'Productivity', 'Deploys and governs M365 workloads.', 'active' WHERE NOT EXISTS (SELECT 1 FROM taxonomy.skill WHERE code = 'ms-01');
      INSERT INTO taxonomy.skill (skill_id, competency_id, code, display_name, category, definition, status) SELECT gen_random_uuid(), comp_id, 'ms-02', 'Power Platform', 'Low-code', 'Delivers apps, flows, and copilot extensions.', 'active' WHERE NOT EXISTS (SELECT 1 FROM taxonomy.skill WHERE code = 'ms-02');
      INSERT INTO taxonomy.skill (skill_id, competency_id, code, display_name, category, definition, status) SELECT gen_random_uuid(), comp_id, 'ms-03', 'Azure infrastructure', 'Cloud', 'Designs resilient Azure foundations.', 'active' WHERE NOT EXISTS (SELECT 1 FROM taxonomy.skill WHERE code = 'ms-03');
      INSERT INTO taxonomy.skill (skill_id, competency_id, code, display_name, category, definition, status) SELECT gen_random_uuid(), comp_id, 'ms-04', 'Identity & Entra ID', 'Security', 'Controls access across the Microsoft stack.', 'active' WHERE NOT EXISTS (SELECT 1 FROM taxonomy.skill WHERE code = 'ms-04');
      INSERT INTO taxonomy.skill (skill_id, competency_id, code, display_name, category, definition, status) SELECT gen_random_uuid(), comp_id, 'ms-05', 'Dynamics 365', 'Business apps', 'Implements CRM/ERP solutions on D365.', 'active' WHERE NOT EXISTS (SELECT 1 FROM taxonomy.skill WHERE code = 'ms-05');
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'microsoft-associate';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Associate' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'microsoft-associate', 'M365 Support Analyst', 'Deliver M365 Support Analyst outcomes for Microsoft.', 'Associate', 'Microsoft', 'microsoft');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'M365 Support Analyst', purpose = 'Deliver M365 Support Analyst outcomes for Microsoft.', band = 'Associate', competency_code = 'microsoft' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'ms-01';
    prof_rank := 2;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'ms-04';
    prof_rank := 2;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'microsoft-senior-associate';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Senior Associate' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'microsoft-senior-associate', 'Power Platform Developer', 'Deliver Power Platform Developer outcomes for Microsoft.', 'Senior Associate', 'Microsoft', 'microsoft');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Power Platform Developer', purpose = 'Deliver Power Platform Developer outcomes for Microsoft.', band = 'Senior Associate', competency_code = 'microsoft' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'ms-02';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'ms-04';
    prof_rank := 2;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'ms-03';
    prof_rank := 2;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'microsoft-manager';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Manager' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'microsoft-manager', 'Microsoft Practice Manager', 'Deliver Microsoft Practice Manager outcomes for Microsoft.', 'Manager', 'Microsoft', 'microsoft');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Microsoft Practice Manager', purpose = 'Deliver Microsoft Practice Manager outcomes for Microsoft.', band = 'Manager', competency_code = 'microsoft' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'ms-01';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'ms-02';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'ms-04';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'microsoft-senior-manager';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Senior Manager' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'microsoft-senior-manager', 'Senior Microsoft Delivery Manager', 'Deliver Senior Microsoft Delivery Manager outcomes for Microsoft.', 'Senior Manager', 'Microsoft', 'microsoft');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Senior Microsoft Delivery Manager', purpose = 'Deliver Senior Microsoft Delivery Manager outcomes for Microsoft.', band = 'Senior Manager', competency_code = 'microsoft' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'ms-03';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'ms-05';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'ms-04';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'microsoft-director';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Director' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'microsoft-director', 'Director, Microsoft', 'Deliver Director, Microsoft outcomes for Microsoft.', 'Director', 'Microsoft', 'microsoft');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Director, Microsoft', purpose = 'Deliver Director, Microsoft outcomes for Microsoft.', band = 'Director', competency_code = 'microsoft' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'ms-03';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'ms-04';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'microsoft-partner';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Partner' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'microsoft-partner', 'Partner, Microsoft', 'Deliver Partner, Microsoft outcomes for Microsoft.', 'Partner', 'Microsoft', 'microsoft');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Partner, Microsoft', purpose = 'Deliver Partner, Microsoft outcomes for Microsoft.', band = 'Partner', competency_code = 'microsoft' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'ms-03';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'ms-04';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'ms-05';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'microsoft-azure-engineer';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Senior Associate' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'microsoft-azure-engineer', 'Azure Cloud Engineer', 'Deliver Azure Cloud Engineer outcomes for Microsoft.', 'Senior Associate', 'Microsoft', 'microsoft');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Azure Cloud Engineer', purpose = 'Deliver Azure Cloud Engineer outcomes for Microsoft.', band = 'Senior Associate', competency_code = 'microsoft' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'ms-03';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'ms-04';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'microsoft-d365-consultant';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Manager' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'microsoft-d365-consultant', 'Dynamics 365 Consultant', 'Deliver Dynamics 365 Consultant outcomes for Microsoft.', 'Manager', 'Microsoft', 'microsoft');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Dynamics 365 Consultant', purpose = 'Deliver Dynamics 365 Consultant outcomes for Microsoft.', band = 'Manager', competency_code = 'microsoft' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'ms-05';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'ms-02';
    prof_rank := 2;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Microsoft', 'Microsoft', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    SELECT competency_id INTO comp_id FROM taxonomy.competency WHERE code = 'emerging-tech' LIMIT 1;
    IF comp_id IS NOT NULL THEN
      INSERT INTO taxonomy.skill (skill_id, competency_id, code, display_name, category, definition, status) SELECT gen_random_uuid(), comp_id, 'et-01', 'GenAI & LLM patterns', 'AI', 'Ships safe copilots and RAG solutions.', 'active' WHERE NOT EXISTS (SELECT 1 FROM taxonomy.skill WHERE code = 'et-01');
      INSERT INTO taxonomy.skill (skill_id, competency_id, code, display_name, category, definition, status) SELECT gen_random_uuid(), comp_id, 'et-02', 'ML model lifecycle', 'AI', 'Owns training, deployment, and monitoring.', 'active' WHERE NOT EXISTS (SELECT 1 FROM taxonomy.skill WHERE code = 'et-02');
      INSERT INTO taxonomy.skill (skill_id, competency_id, code, display_name, category, definition, status) SELECT gen_random_uuid(), comp_id, 'et-03', 'IoT & edge', 'Edge', 'Connects devices, telemetry, and control planes.', 'active' WHERE NOT EXISTS (SELECT 1 FROM taxonomy.skill WHERE code = 'et-03');
      INSERT INTO taxonomy.skill (skill_id, competency_id, code, display_name, category, definition, status) SELECT gen_random_uuid(), comp_id, 'et-04', 'Responsible innovation', 'Governance', 'Sets guardrails for emerging bets.', 'active' WHERE NOT EXISTS (SELECT 1 FROM taxonomy.skill WHERE code = 'et-04');
      INSERT INTO taxonomy.skill (skill_id, competency_id, code, display_name, category, definition, status) SELECT gen_random_uuid(), comp_id, 'et-05', 'Rapid prototyping', 'Lab', 'Turns ideas into testable pilots.', 'active' WHERE NOT EXISTS (SELECT 1 FROM taxonomy.skill WHERE code = 'et-05');
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'emerging-tech-associate';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Associate' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'emerging-tech-associate', 'Emerging Tech Analyst', 'Deliver Emerging Tech Analyst outcomes for Emerging Tech.', 'Associate', 'Emerging Tech', 'emerging-tech');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Emerging Tech Analyst', purpose = 'Deliver Emerging Tech Analyst outcomes for Emerging Tech.', band = 'Associate', competency_code = 'emerging-tech' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'et-05';
    prof_rank := 2;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'et-01';
    prof_rank := 2;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'emerging-tech-senior-associate';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Senior Associate' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'emerging-tech-senior-associate', 'ML Engineer', 'Deliver ML Engineer outcomes for Emerging Tech.', 'Senior Associate', 'Emerging Tech', 'emerging-tech');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'ML Engineer', purpose = 'Deliver ML Engineer outcomes for Emerging Tech.', band = 'Senior Associate', competency_code = 'emerging-tech' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'et-02';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'et-01';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'et-05';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'emerging-tech-manager';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Manager' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'emerging-tech-manager', 'Innovation Delivery Manager', 'Deliver Innovation Delivery Manager outcomes for Emerging Tech.', 'Manager', 'Emerging Tech', 'emerging-tech');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Innovation Delivery Manager', purpose = 'Deliver Innovation Delivery Manager outcomes for Emerging Tech.', band = 'Manager', competency_code = 'emerging-tech' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'et-04';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'et-05';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'et-02';
    prof_rank := 2;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'emerging-tech-senior-manager';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Senior Manager' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'emerging-tech-senior-manager', 'Senior Emerging Tech Manager', 'Deliver Senior Emerging Tech Manager outcomes for Emerging Tech.', 'Senior Manager', 'Emerging Tech', 'emerging-tech');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Senior Emerging Tech Manager', purpose = 'Deliver Senior Emerging Tech Manager outcomes for Emerging Tech.', band = 'Senior Manager', competency_code = 'emerging-tech' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'et-04';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'et-02';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'et-03';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'emerging-tech-director';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Director' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'emerging-tech-director', 'Director, Emerging Technology', 'Deliver Director, Emerging Technology outcomes for Emerging Tech.', 'Director', 'Emerging Tech', 'emerging-tech');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Director, Emerging Technology', purpose = 'Deliver Director, Emerging Technology outcomes for Emerging Tech.', band = 'Director', competency_code = 'emerging-tech' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'et-04';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'et-02';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'emerging-tech-partner';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Partner' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'emerging-tech-partner', 'Partner, Emerging Tech', 'Deliver Partner, Emerging Tech outcomes for Emerging Tech.', 'Partner', 'Emerging Tech', 'emerging-tech');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Partner, Emerging Tech', purpose = 'Deliver Partner, Emerging Tech outcomes for Emerging Tech.', band = 'Partner', competency_code = 'emerging-tech' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'et-04';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'et-01';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'et-02';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'emerging-tech-genai-engineer';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Senior Associate' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'emerging-tech-genai-engineer', 'GenAI Engineer', 'Deliver GenAI Engineer outcomes for Emerging Tech.', 'Senior Associate', 'Emerging Tech', 'emerging-tech');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'GenAI Engineer', purpose = 'Deliver GenAI Engineer outcomes for Emerging Tech.', band = 'Senior Associate', competency_code = 'emerging-tech' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'et-01';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'et-04';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'emerging-tech-iot-architect';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Director' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'emerging-tech-iot-architect', 'IoT Solution Architect', 'Deliver IoT Solution Architect outcomes for Emerging Tech.', 'Director', 'Emerging Tech', 'emerging-tech');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'IoT Solution Architect', purpose = 'Deliver IoT Solution Architect outcomes for Emerging Tech.', band = 'Director', competency_code = 'emerging-tech' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'et-03';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'et-04';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Emerging Tech', 'Emerging Tech', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    SELECT competency_id INTO comp_id FROM taxonomy.competency WHERE code = 'data-analytics' LIMIT 1;
    IF comp_id IS NOT NULL THEN
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'data-analytics-associate';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Associate' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'data-analytics-associate', 'Data Analyst', 'Deliver Data Analyst outcomes for Data & Analytics.', 'Associate', 'Data & Analytics', 'data-analytics');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Data Analyst', purpose = 'Deliver Data Analyst outcomes for Data & Analytics.', band = 'Associate', competency_code = 'data-analytics' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'd-05';
    prof_rank := 2;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'd-06';
    prof_rank := 2;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'd-04';
    prof_rank := 2;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'data-analytics-senior-associate';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Senior Associate' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'data-analytics-senior-associate', 'Senior Data Engineer', 'Deliver Senior Data Engineer outcomes for Data & Analytics.', 'Senior Associate', 'Data & Analytics', 'data-analytics');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Senior Data Engineer', purpose = 'Deliver Senior Data Engineer outcomes for Data & Analytics.', band = 'Senior Associate', competency_code = 'data-analytics' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'd-01';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'd-02';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'd-05';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'data-analytics-manager';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Manager' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'data-analytics-manager', 'Analytics Manager', 'Deliver Analytics Manager outcomes for Data & Analytics.', 'Manager', 'Data & Analytics', 'data-analytics');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Analytics Manager', purpose = 'Deliver Analytics Manager outcomes for Data & Analytics.', band = 'Manager', competency_code = 'data-analytics' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'd-04';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'd-06';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'd-05';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'data-analytics-senior-manager';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Senior Manager' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'data-analytics-senior-manager', 'Senior Analytics Manager', 'Deliver Senior Analytics Manager outcomes for Data & Analytics.', 'Senior Manager', 'Data & Analytics', 'data-analytics');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Senior Analytics Manager', purpose = 'Deliver Senior Analytics Manager outcomes for Data & Analytics.', band = 'Senior Manager', competency_code = 'data-analytics' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'd-01';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'd-04';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'd-02';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'data-analytics-director';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Director' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'data-analytics-director', 'Director of Analytics', 'Deliver Director of Analytics outcomes for Data & Analytics.', 'Director', 'Data & Analytics', 'data-analytics');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Director of Analytics', purpose = 'Deliver Director of Analytics outcomes for Data & Analytics.', band = 'Director', competency_code = 'data-analytics' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'd-01';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'd-04';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    profile := NULL;
    SELECT profile_id INTO profile FROM job_architecture.job_profile WHERE code = 'data-analytics-partner';
    IF profile IS NULL THEN
      SELECT level_id INTO lvl FROM job_architecture.level WHERE framework_id = fw AND code = (SELECT designation_code FROM workforce.designation WHERE display_name = 'Partner' LIMIT 1);
      profile := gen_random_uuid();
      INSERT INTO job_architecture.job_profile (profile_id, framework_id, level_id, code, display_name, purpose, band, family_name, competency_code) VALUES (profile, fw, lvl, 'data-analytics-partner', 'Partner, Data & Analytics', 'Deliver Partner, Data & Analytics outcomes for Data & Analytics.', 'Partner', 'Data & Analytics', 'data-analytics');
    ELSE
      UPDATE job_architecture.job_profile SET display_name = 'Partner, Data & Analytics', purpose = 'Deliver Partner, Data & Analytics outcomes for Data & Analytics.', band = 'Partner', competency_code = 'data-analytics' WHERE profile_id = profile;
    END IF;
    INSERT INTO benchmark.version (benchmark_version_id, job_profile_id, taxonomy_version_id, version_number, status, published_at, created_at) SELECT gen_random_uuid(), profile, tv, 1, 'published', now(), now() WHERE NOT EXISTS (SELECT 1 FROM benchmark.version WHERE job_profile_id = profile AND status = 'published');
    SELECT benchmark_version_id INTO bench FROM benchmark.version WHERE job_profile_id = profile AND status = 'published' LIMIT 1;
    skill_code := 'd-01';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'd-04';
    prof_rank := 4;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    skill_code := 'd-06';
    prof_rank := 3;
    SELECT s.skill_id INTO v_skill_id FROM taxonomy.skill AS s WHERE s.code = skill_code LIMIT 1;
    IF v_skill_id IS NOT NULL AND bench IS NOT NULL THEN
      SELECT rank, code, display_name INTO prof_rank, prof_code, prof_name FROM taxonomy.proficiency WHERE taxonomy_version_id = tv AND rank = prof_rank LIMIT 1;
      INSERT INTO benchmark.target (benchmark_version_id, skill_id, skill_code, skill_name, competency_name, practice_name, proficiency_rank, proficiency_code, proficiency_name) SELECT bench, v_skill_id, skill.code, skill.display_name, 'Data & Analytics', 'Data & Analytics', prof_rank, prof_code, prof_name FROM taxonomy.skill AS skill WHERE skill.skill_id = v_skill_id ON CONFLICT (benchmark_version_id, skill_id) DO NOTHING;
    END IF;
    SELECT taxonomy_version_id INTO draft_tv FROM taxonomy.version WHERE status = 'draft' LIMIT 1;
    IF draft_tv IS NULL AND tv IS NOT NULL THEN
      INSERT INTO taxonomy.version (taxonomy_version_id, version_number, status, created_at)
      SELECT gen_random_uuid(), COALESCE(MAX(version_number), 0) + 1, 'draft', now() FROM taxonomy.version
      RETURNING taxonomy_version_id INTO draft_tv;
      INSERT INTO taxonomy.version_skill (
          taxonomy_version_id, skill_id, skill_code, skill_name,
          competency_code, competency_name, practice_code, practice_name,
          category, definition, status)
      SELECT draft_tv, skill_id, skill_code, skill_name,
             competency_code, competency_name, practice_code, practice_name,
             category, definition, status
      FROM taxonomy.version_skill WHERE taxonomy_version_id = tv
      ON CONFLICT DO NOTHING;
      INSERT INTO taxonomy.proficiency (taxonomy_version_id, code, display_name, rank, meaning)
      SELECT draft_tv, code, display_name, rank, meaning
      FROM taxonomy.proficiency WHERE taxonomy_version_id = tv
      ON CONFLICT DO NOTHING;
    END IF;
    IF draft_tv IS NOT NULL THEN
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
        AND NOT EXISTS (SELECT 1 FROM taxonomy.skill AS skill WHERE skill.skill_id = snapshot.skill_id);
    END IF;
END $$;

