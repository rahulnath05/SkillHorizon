-- Skill language is the replacement catalogue: technology area, skill group, and skill
-- are separate tables. The existing taxonomy schema is left in place.

CREATE SCHEMA IF NOT EXISTS skill_language;

CREATE TABLE skill_language.area (
    area_id uuid PRIMARY KEY,
    code text NOT NULL,
    display_name text NOT NULL,
    description text NOT NULL DEFAULT '',
    sort_order integer NOT NULL,
    CONSTRAINT skill_language_area_code_unique UNIQUE (code),
    CONSTRAINT skill_language_area_sort_unique UNIQUE (sort_order),
    CONSTRAINT skill_language_area_sort_positive CHECK (sort_order > 0)
);

CREATE UNIQUE INDEX skill_language_area_name_ci ON skill_language.area (lower(display_name));

CREATE TABLE skill_language.skill_group (
    group_id uuid PRIMARY KEY,
    area_id uuid NOT NULL REFERENCES skill_language.area (area_id),
    display_name text NOT NULL,
    description text NOT NULL DEFAULT '',
    sort_order integer NOT NULL,
    CONSTRAINT skill_language_group_sort_unique UNIQUE (area_id, sort_order),
    CONSTRAINT skill_language_group_sort_positive CHECK (sort_order > 0)
);

CREATE UNIQUE INDEX skill_language_group_name_ci ON skill_language.skill_group (area_id, lower(display_name));

CREATE TABLE skill_language.skill (
    skill_id uuid PRIMARY KEY,
    group_id uuid NOT NULL REFERENCES skill_language.skill_group (group_id),
    public_code text NOT NULL,
    display_name text NOT NULL,
    skill_type text NOT NULL,
    definition text NOT NULL,
    v4_code text,
    sort_order integer NOT NULL,
    CONSTRAINT skill_language_skill_code_unique UNIQUE (public_code),
    CONSTRAINT skill_language_skill_sort_unique UNIQUE (group_id, sort_order),
    CONSTRAINT skill_language_skill_sort_positive CHECK (sort_order > 0),
    CONSTRAINT skill_language_skill_type_known CHECK (
        skill_type IN ('Technical', 'Tool / technology', 'Methodology', 'Behavioural')
    )
);

CREATE UNIQUE INDEX skill_language_skill_name_ci ON skill_language.skill (group_id, lower(display_name));

CREATE TABLE skill_language.skill_alias (
    skill_id uuid NOT NULL REFERENCES skill_language.skill (skill_id) ON DELETE CASCADE,
    alias text NOT NULL,
    PRIMARY KEY (skill_id, alias)
);

CREATE TABLE skill_language.competency (
    competency_id uuid PRIMARY KEY,
    display_name text NOT NULL,
    CONSTRAINT skill_language_competency_name_unique UNIQUE (display_name)
);

CREATE UNIQUE INDEX skill_language_competency_name_ci ON skill_language.competency (lower(display_name));

CREATE TABLE skill_language.skill_competency (
    skill_id uuid NOT NULL REFERENCES skill_language.skill (skill_id) ON DELETE CASCADE,
    competency_id uuid NOT NULL REFERENCES skill_language.competency (competency_id),
    is_primary boolean NOT NULL,
    PRIMARY KEY (skill_id, competency_id)
);

CREATE UNIQUE INDEX skill_language_one_primary
    ON skill_language.skill_competency (skill_id)
    WHERE is_primary;

CREATE TABLE skill_language.proficiency (
    rank integer PRIMARY KEY,
    code text NOT NULL,
    display_name text NOT NULL,
    meaning text NOT NULL,
    CONSTRAINT skill_language_proficiency_code_unique UNIQUE (code),
    CONSTRAINT skill_language_proficiency_rank_positive CHECK (rank > 0)
);

INSERT INTO skill_language.proficiency (rank, code, display_name, meaning) VALUES
    (1, 'L1', 'Awareness', 'Explains core concepts and completes defined tasks with close guidance.'),
    (2, 'L2', 'Working', 'Applies the skill independently in familiar, well-scoped situations.'),
    (3, 'L3', 'Practitioner', 'Owns varied work, resolves common ambiguity and produces reliable outcomes.'),
    (4, 'L4', 'Advanced', 'Designs approaches, governs quality and guides others through complex work.'),
    (5, 'L5', 'Authority', 'Shapes enterprise standards, strategy and external market practice.');
