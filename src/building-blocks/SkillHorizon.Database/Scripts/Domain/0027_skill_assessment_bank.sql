-- Skill assessment bank (50-skill starter content). See assessment_data/schema.sql and README.
CREATE SCHEMA IF NOT EXISTS skill_bank;

-- Adapted for SkillHorizon: skill_language.skill(public_code), workforce.person, job_roles assignments.

-- Bank content (descriptors, sub-topics, families, questions, options, rubrics, blueprints)
-- uses readable text keys such as 'PRG-015-L3-Q07' so seed files are stable across exports
-- and audit logs can quote the exact item. Runtime tables (attempts, exposures) use bigint identities.
-- Skills stay competency-free: nothing here references competency.

-- ---------- AI skill registry ----------
CREATE TABLE skill_bank.ai_skill_version (
    id              varchar(64) PRIMARY KEY,              -- e.g. 'question-writer@1.0.0'
    ai_skill_code   text NOT NULL,                         -- e.g. 'question-writer'
    version         text NOT NULL,                         -- semantic version of the SKILL.md file
    name            text NOT NULL,
    purpose         text NOT NULL,
    skill_md_path   text NOT NULL,                         -- where the SKILL.md lives in the repo
    released_on     date NOT NULL,
    is_current      boolean NOT NULL DEFAULT true,
    CONSTRAINT uq_ai_skill_version UNIQUE (ai_skill_code, version),
    CONSTRAINT ck_ai_skill_code CHECK (ai_skill_code IN ('level-description-writer','question-writer','level-checker','grader','lesson-writer','result-explainer'))
);
CREATE UNIQUE INDEX uq_ai_skill_one_current ON skill_bank.ai_skill_version(ai_skill_code) WHERE is_current;
COMMENT ON TABLE skill_bank.ai_skill_version IS 'Each versioned AI skill (SKILL.md method file). Every descriptor and question records which version wrote it, for audits.';

-- ---------- level descriptors ----------
CREATE TABLE skill_bank.skill_level_descriptor (
    id                   varchar(24) PRIMARY KEY,          -- '<skill_id>-L<level>', e.g. 'PRG-015-L3'
    skill_id             varchar(16) NOT NULL REFERENCES skill_language.skill (public_code) ON DELETE RESTRICT,
    level                smallint NOT NULL,
    level_name           text NOT NULL,                    -- Awareness, Working, Practitioner, Advanced, Authority
    what_they_know       text NOT NULL,
    what_they_can_do     text NOT NULL,                    -- typical tasks
    independence         text NOT NULL,
    scope                text NOT NULL,                    -- scope and complexity
    out_of_scope         text NOT NULL,                    -- belongs to the next level up
    common_mistakes      text[] NOT NULL DEFAULT '{}',     -- feed realistic wrong answers
    version              integer NOT NULL DEFAULT 1,
    status               text NOT NULL DEFAULT 'draft',
    check_result         text NOT NULL DEFAULT 'pending',  -- second-model check
    ai_skill_version_id  varchar(64) NOT NULL REFERENCES skill_bank.ai_skill_version(id),
    created_at           timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_descriptor_level CHECK (level BETWEEN 1 AND 5),
    CONSTRAINT ck_descriptor_level_name CHECK (level_name IN ('Awareness','Working','Practitioner','Advanced','Authority')),
    CONSTRAINT ck_descriptor_status CHECK (status IN ('draft','live','retired')),
    CONSTRAINT ck_descriptor_check CHECK (check_result IN ('pending','passed','failed')),
    CONSTRAINT ck_descriptor_mistakes CHECK (cardinality(common_mistakes) >= 2),
    CONSTRAINT uq_descriptor_skill_level_version UNIQUE (skill_id, level, version)
);
CREATE INDEX ix_descriptor_skill ON skill_bank.skill_level_descriptor(skill_id);
COMMENT ON TABLE skill_bank.skill_level_descriptor IS 'What each level (L1-L5) means for one skill. Shown to employees and fed to the question and lesson writers.';

-- ---------- sub-topics (drive the test outline) ----------
CREATE TABLE skill_bank.sub_topic (
    id             varchar(32) PRIMARY KEY,                -- '<descriptor_id>-ST<n>', e.g. 'PRG-015-L3-ST2'
    descriptor_id  varchar(24) NOT NULL REFERENCES skill_bank.skill_level_descriptor(id) ON DELETE CASCADE,
    skill_id       varchar(16) NOT NULL REFERENCES skill_language.skill (public_code) ON DELETE RESTRICT,
    level          smallint NOT NULL,
    name           text NOT NULL,
    description    text NOT NULL,
    sort_order     smallint NOT NULL,
    CONSTRAINT ck_sub_topic_level CHECK (level BETWEEN 1 AND 5),
    CONSTRAINT uq_sub_topic_name UNIQUE (descriptor_id, name),
    CONSTRAINT uq_sub_topic_order UNIQUE (descriptor_id, sort_order)
);
CREATE INDEX ix_sub_topic_skill_level ON skill_bank.sub_topic(skill_id, level);
COMMENT ON TABLE skill_bank.sub_topic IS '4 to 6 topics inside one skill level. Questions and blueprint slots are tagged with one.';

-- ---------- question families ----------
CREATE TABLE skill_bank.question_family (
    id            varchar(32) PRIMARY KEY,                 -- '<skill_id>-L<level>-F<nn>'
    skill_id      varchar(16) NOT NULL REFERENCES skill_language.skill (public_code) ON DELETE RESTRICT,
    level         smallint NOT NULL,
    sub_topic_id  varchar(32) NOT NULL REFERENCES skill_bank.sub_topic(id) ON DELETE RESTRICT,
    idea          text NOT NULL,                           -- the one idea all variants test
    created_at    timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_family_level CHECK (level BETWEEN 1 AND 5)
);
CREATE INDEX ix_family_skill_level ON skill_bank.question_family(skill_id, level);
COMMENT ON TABLE skill_bank.question_family IS 'Variants of the same idea. A test never shows two questions from one family.';

-- ---------- questions ----------
CREATE TABLE skill_bank.question (
    id                      varchar(32) PRIMARY KEY,       -- '<skill_id>-L<level>-Q<nn>'
    skill_id                varchar(16) NOT NULL REFERENCES skill_language.skill (public_code) ON DELETE RESTRICT,
    level                   smallint NOT NULL,
    sub_topic_id            varchar(32) NOT NULL REFERENCES skill_bank.sub_topic(id) ON DELETE RESTRICT,
    question_family_id      varchar(32) NOT NULL REFERENCES skill_bank.question_family(id) ON DELETE RESTRICT,
    question_style          text NOT NULL,                 -- the thinking skill / item type
    response_format         text NOT NULL,                 -- how the person answers
    stem                    text NOT NULL,
    code_snippet            text,                          -- code, config or data shown with the stem
    snippet_language        text,
    explanation             text NOT NULL,                 -- overall teaching point shown after the test
    difficulty_estimate     numeric(3,2) NOT NULL,         -- AI guess for someone exactly at this level: 0.20 easy, 0.50 typical, 0.80 hard
    estimated_seconds       integer NOT NULL,
    scoring_rule            text NOT NULL,
    status                  text NOT NULL DEFAULT 'active', -- active = in the scored bank; pilot = trial item, shown but not scored
    is_scored               boolean NOT NULL DEFAULT true,
    needs_fact_recheck      boolean NOT NULL DEFAULT false, -- answer depends on time-sensitive facts (licensing, retired tools, error codes, renames)
    source                  text NOT NULL DEFAULT 'ai_generated',
    ai_skill_version_id     varchar(64) NOT NULL REFERENCES skill_bank.ai_skill_version(id),
    blind_check_result      text NOT NULL DEFAULT 'pending',  -- second model guesses the level without seeing the tag
    answer_key_check_result text NOT NULL DEFAULT 'pending',  -- second model re-solves the item
    report_count            integer NOT NULL DEFAULT 0,
    times_shown             integer NOT NULL DEFAULT 0,
    times_correct           integer NOT NULL DEFAULT 0,
    version                 integer NOT NULL DEFAULT 1,
    created_at              timestamptz NOT NULL DEFAULT now(),
    retired_at              timestamptz,
    CONSTRAINT ck_question_level CHECK (level BETWEEN 1 AND 5),
    CONSTRAINT ck_question_style CHECK (question_style IN ('recall','apply','analyse_debug','tradeoff_scenario','spot_the_flaw','ranking','multi_select','case_study','strategy_standards')),
    CONSTRAINT ck_question_format CHECK (response_format IN ('single_choice','multi_select','ranking','choice_with_justification')),
    CONSTRAINT ck_question_scoring CHECK (scoring_rule IN ('exact','partial_credit','pairwise_order','choice_plus_rubric')),
    CONSTRAINT ck_question_status CHECK (status IN ('pilot','active','rested','retired')),
    CONSTRAINT ck_question_scored CHECK (NOT (is_scored AND status = 'pilot')),
    CONSTRAINT ck_question_source CHECK (source IN ('ai_generated','sme_written','sme_edited')),
    CONSTRAINT ck_question_checks CHECK (blind_check_result IN ('pending','agreed','disagreed') AND answer_key_check_result IN ('pending','agreed','disagreed')),
    CONSTRAINT ck_question_difficulty CHECK (difficulty_estimate BETWEEN 0 AND 1),
    CONSTRAINT ck_question_seconds CHECK (estimated_seconds BETWEEN 15 AND 600),
    CONSTRAINT ck_question_snippet_lang CHECK (code_snippet IS NULL OR snippet_language IS NOT NULL)
);
CREATE INDEX ix_question_pick ON skill_bank.question(skill_id, level, sub_topic_id, status);
CREATE INDEX ix_question_family ON skill_bank.question(question_family_id);
CREATE UNIQUE INDEX uq_question_stem ON skill_bank.question(skill_id, md5(lower(stem || coalesce(code_snippet,''))));
COMMENT ON TABLE skill_bank.question IS 'Scored question bank. Picked by the adaptive test through test_blueprint slots.';

CREATE TABLE skill_bank.question_option (
    id             varchar(36) PRIMARY KEY,                -- '<question_id>-<label>'
    question_id    varchar(32) NOT NULL REFERENCES skill_bank.question(id) ON DELETE CASCADE,
    label          char(1) NOT NULL,                       -- display order A, B, C ...
    option_text    text NOT NULL,
    is_correct     boolean NOT NULL DEFAULT false,         -- not used for ranking items
    correct_rank   smallint,                               -- ranking items only: 1 = first
    explanation    text NOT NULL,                          -- why this option is right or wrong
    CONSTRAINT ck_option_label CHECK (label ~ '^[A-F]$'),
    CONSTRAINT ck_option_rank CHECK (correct_rank IS NULL OR correct_rank BETWEEN 1 AND 6),
    CONSTRAINT uq_option_label UNIQUE (question_id, label)
);
CREATE INDEX ix_option_question ON skill_bank.question_option(question_id);
COMMENT ON TABLE skill_bank.question_option IS 'Answer choices. Single choice: exactly one is_correct. Multi-select: 2+ correct. Ranking: correct_rank 1..n.';

CREATE TABLE skill_bank.question_rubric (
    id                  varchar(40) PRIMARY KEY,           -- '<question_id>-R<n>'
    question_id         varchar(32) NOT NULL REFERENCES skill_bank.question(id) ON DELETE CASCADE,
    criterion_no        smallint NOT NULL,
    criterion           text NOT NULL,                     -- what the justification must show
    max_points          smallint NOT NULL,
    full_credit         text NOT NULL,
    partial_credit      text NOT NULL,
    no_credit           text NOT NULL,
    example_strong      text,                              -- example answers anchor the AI grader
    example_weak        text,
    CONSTRAINT ck_rubric_points CHECK (max_points BETWEEN 1 AND 5),
    CONSTRAINT uq_rubric_criterion UNIQUE (question_id, criterion_no)
);
COMMENT ON TABLE skill_bank.question_rubric IS 'Marking guide for L5 written justifications. Graded by two AI runs; the grade counts only when they agree.';

-- ---------- test blueprint (fixed outline per skill per level) ----------
CREATE TABLE skill_bank.test_blueprint (
    id                   varchar(28) PRIMARY KEY,          -- '<skill_id>-L<level>-BP<version>'
    skill_id             varchar(16) NOT NULL REFERENCES skill_language.skill (public_code) ON DELETE RESTRICT,
    level                smallint NOT NULL,
    version              integer NOT NULL DEFAULT 1,
    question_count       smallint NOT NULL,
    time_limit_seconds   integer NOT NULL,
    pass_mark_percent    smallint NOT NULL,
    max_per_family       smallint NOT NULL DEFAULT 1,
    pilot_items_per_test smallint NOT NULL DEFAULT 0,      -- extra unscored trial items added on top (0 until new questions are added)
    justify_choice_weight numeric(3,2) NOT NULL DEFAULT 0.40, -- L5 written questions: share of the item score from picking the right option
    justify_rubric_weight numeric(3,2) NOT NULL DEFAULT 0.60, -- ... and from the rubric-graded justification
    step_down_on_fail    boolean NOT NULL DEFAULT true,    -- adaptive: a fail moves the person to level-1
    is_active            boolean NOT NULL DEFAULT true,
    CONSTRAINT ck_blueprint_level CHECK (level BETWEEN 1 AND 5),
    CONSTRAINT ck_blueprint_pass CHECK (pass_mark_percent BETWEEN 50 AND 100),
    CONSTRAINT ck_blueprint_time CHECK (time_limit_seconds BETWEEN 300 AND 1800),
    CONSTRAINT ck_blueprint_weights CHECK (justify_choice_weight + justify_rubric_weight = 1),
    CONSTRAINT uq_blueprint UNIQUE (skill_id, level, version)
);
CREATE UNIQUE INDEX uq_blueprint_one_active ON skill_bank.test_blueprint(skill_id, level) WHERE is_active;
COMMENT ON TABLE skill_bank.test_blueprint IS 'The fixed outline of one skill-level test. Each slot is filled at random from the bank.';

CREATE TABLE skill_bank.test_blueprint_slot (
    blueprint_id     varchar(28) NOT NULL REFERENCES skill_bank.test_blueprint(id) ON DELETE CASCADE,
    slot_no          smallint NOT NULL,
    sub_topic_id     varchar(32) NOT NULL REFERENCES skill_bank.sub_topic(id) ON DELETE RESTRICT,
    response_format  text,                                 -- NULL = any format at this level
    weight           numeric(4,2) NOT NULL DEFAULT 1,
    CONSTRAINT pk_blueprint_slot PRIMARY KEY (blueprint_id, slot_no),
    CONSTRAINT ck_slot_format CHECK (response_format IS NULL OR response_format IN ('single_choice','multi_select','ranking','choice_with_justification'))
);
COMMENT ON TABLE skill_bank.test_blueprint_slot IS 'One question position in a blueprint: which sub-topic (and optionally format) it draws from.';

-- ---------- runtime: attempts and exposures ----------
CREATE TABLE skill_bank.assessment_attempt (
    id                  bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    employee_id         text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    skill_id            varchar(16) NOT NULL REFERENCES skill_language.skill (public_code) ON DELETE RESTRICT,
    assignment_id       uuid REFERENCES job_roles.employee_role_assignment (assignment_id) ON DELETE SET NULL,
    blueprint_id        varchar(28) NOT NULL REFERENCES skill_bank.test_blueprint(id),
    level_tested        smallint NOT NULL,
    started_at          timestamptz NOT NULL DEFAULT now(),
    submitted_at        timestamptz,
    score_percent       numeric(5,2),
    outcome             text NOT NULL DEFAULT 'in_progress',
    CONSTRAINT ck_attempt_level CHECK (level_tested BETWEEN 1 AND 5),
    CONSTRAINT ck_attempt_outcome CHECK (outcome IN ('in_progress','passed','failed','abandoned','voided'))
);
CREATE INDEX ix_attempt_employee_skill ON skill_bank.assessment_attempt(employee_id, skill_id, started_at DESC);
COMMENT ON TABLE skill_bank.assessment_attempt IS 'Minimal: one skill-level test sitting. A fail starts a new attempt one level down.';

CREATE TABLE skill_bank.question_exposure (
    id                   bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    attempt_id           bigint NOT NULL REFERENCES skill_bank.assessment_attempt(id) ON DELETE CASCADE,
    employee_id          text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    question_id          varchar(32) NOT NULL REFERENCES skill_bank.question(id) ON DELETE RESTRICT,
    slot_no              smallint,                         -- NULL for extra pilot items
    is_scored            boolean NOT NULL,                 -- false = trial (pilot) item, does not count
    shown_at             timestamptz NOT NULL DEFAULT now(),
    answered_at          timestamptz,
    selected_option_ids  text[] NOT NULL DEFAULT '{}',     -- ranking: in the order the person put them
    justification_text   text,
    score                numeric(4,3),                     -- 0 to 1 after partial credit / rubric
    grading_runs         jsonb,                            -- each AI grading run with model and verdict
    grades_agree         boolean,
    reported             boolean NOT NULL DEFAULT false,   -- 'report this question'
    time_taken_seconds   integer,
    CONSTRAINT ck_exposure_score CHECK (score IS NULL OR score BETWEEN 0 AND 1),
    CONSTRAINT uq_exposure_attempt_question UNIQUE (attempt_id, question_id)
);
CREATE INDEX ix_exposure_employee_question ON skill_bank.question_exposure(employee_id, question_id);   -- no repeats on retakes
CREATE INDEX ix_exposure_question_time ON skill_bank.question_exposure(question_id, shown_at DESC); -- resting / retirement
COMMENT ON TABLE skill_bank.question_exposure IS 'Which question was shown to whom, in which attempt, the answer and grade. Drives no-repeat, resting, retirement, appeals and audit.';