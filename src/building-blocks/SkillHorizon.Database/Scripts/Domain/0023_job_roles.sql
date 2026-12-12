-- Job roles: a family is the master definition. A competency variant stores only
-- the differences. Skills stay in skill_language and carry no competency here.

CREATE SCHEMA IF NOT EXISTS job_roles;

CREATE TABLE job_roles.setting (
    key text PRIMARY KEY,
    value text NOT NULL
);

INSERT INTO job_roles.setting (key, value) VALUES ('fairness_mode', 'warn');

CREATE TABLE job_roles.role_family (
    role_family_id uuid PRIMARY KEY,
    code text NOT NULL,
    version integer NOT NULL DEFAULT 1,
    name text NOT NULL,
    summary text NOT NULL DEFAULT '',
    status text NOT NULL DEFAULT 'Draft',
    supersedes_id uuid REFERENCES job_roles.role_family (role_family_id),
    effective_from date,
    effective_to date,
    created_by text NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT role_family_version_positive CHECK (version >= 1),
    CONSTRAINT role_family_status_known CHECK (status IN ('Draft', 'Active', 'Retired')),
    CONSTRAINT role_family_dates CHECK (effective_to IS NULL OR effective_from IS NULL OR effective_to > effective_from),
    CONSTRAINT role_family_code_version UNIQUE (code, version)
);

CREATE UNIQUE INDEX role_family_one_draft ON job_roles.role_family (code) WHERE status = 'Draft';
CREATE INDEX role_family_status_idx ON job_roles.role_family (status);

CREATE TABLE job_roles.role_level (
    role_level_id uuid PRIMARY KEY,
    role_family_id uuid NOT NULL REFERENCES job_roles.role_family (role_family_id) ON DELETE CASCADE,
    level_code text NOT NULL,
    rank smallint NOT NULL,
    designation_band text NOT NULL DEFAULT '',
    CONSTRAINT role_level_code_known CHECK (level_code IN ('Junior', 'Mid', 'Senior', 'Lead', 'Principal')),
    CONSTRAINT role_level_rank_known CHECK (rank BETWEEN 1 AND 5),
    CONSTRAINT role_level_code_unique UNIQUE (role_family_id, level_code),
    CONSTRAINT role_level_rank_unique UNIQUE (role_family_id, rank),
    CONSTRAINT role_level_family_unique UNIQUE (role_level_id, role_family_id)
);

CREATE TABLE job_roles.role_track (
    role_track_id uuid PRIMARY KEY,
    role_family_id uuid NOT NULL REFERENCES job_roles.role_family (role_family_id) ON DELETE CASCADE,
    name text NOT NULL,
    sort_order integer NOT NULL DEFAULT 0,
    CONSTRAINT role_track_name_unique UNIQUE (role_family_id, name),
    CONSTRAINT role_track_family_unique UNIQUE (role_track_id, role_family_id)
);

CREATE TABLE job_roles.role_skill (
    role_skill_id uuid PRIMARY KEY,
    role_family_id uuid NOT NULL REFERENCES job_roles.role_family (role_family_id) ON DELETE CASCADE,
    skill_id uuid NOT NULL REFERENCES skill_language.skill (skill_id) ON DELETE RESTRICT,
    track_id uuid,
    is_core boolean NOT NULL DEFAULT true,
    choice_group_label text,
    sort_order integer NOT NULL DEFAULT 0,
    CONSTRAINT role_skill_track_fk FOREIGN KEY (track_id, role_family_id)
        REFERENCES job_roles.role_track (role_track_id, role_family_id) ON DELETE CASCADE,
    CONSTRAINT role_skill_once UNIQUE (role_family_id, skill_id),
    CONSTRAINT role_skill_family_unique UNIQUE (role_skill_id, role_family_id),
    CONSTRAINT role_skill_choice_common_core CHECK (
        choice_group_label IS NULL OR (track_id IS NULL AND is_core)),
    CONSTRAINT role_skill_choice_label CHECK (
        choice_group_label IS NULL OR length(btrim(choice_group_label)) > 0)
);

CREATE INDEX role_skill_family_idx ON job_roles.role_skill (role_family_id);
CREATE INDEX role_skill_track_idx ON job_roles.role_skill (track_id) WHERE track_id IS NOT NULL;
CREATE INDEX role_skill_skill_idx ON job_roles.role_skill (skill_id);

CREATE TABLE job_roles.role_skill_target (
    role_skill_id uuid NOT NULL REFERENCES job_roles.role_skill (role_skill_id) ON DELETE CASCADE,
    role_level_id uuid NOT NULL REFERENCES job_roles.role_level (role_level_id) ON DELETE CASCADE,
    target_level smallint NOT NULL,
    CONSTRAINT role_skill_target_pk PRIMARY KEY (role_skill_id, role_level_id),
    CONSTRAINT role_skill_target_range CHECK (target_level BETWEEN 0 AND 5)
);

CREATE INDEX role_skill_target_level_idx ON job_roles.role_skill_target (role_level_id);

CREATE TABLE job_roles.role_variant (
    variant_id uuid PRIMARY KEY,
    role_family_id uuid NOT NULL REFERENCES job_roles.role_family (role_family_id) ON DELETE CASCADE,
    competency_id uuid NOT NULL REFERENCES skill_language.competency (competency_id) ON DELETE RESTRICT,
    version integer NOT NULL DEFAULT 1,
    status text NOT NULL DEFAULT 'Draft',
    notes text NOT NULL DEFAULT '',
    submitted_at timestamptz,
    approved_by text,
    approved_at timestamptz,
    activated_at timestamptz,
    effective_from date,
    effective_to date,
    created_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT role_variant_version_unique UNIQUE (role_family_id, competency_id, version),
    CONSTRAINT role_variant_family_unique UNIQUE (variant_id, role_family_id),
    CONSTRAINT role_variant_version_positive CHECK (version >= 1),
    CONSTRAINT role_variant_status_known CHECK (status IN ('Draft', 'Submitted', 'Approved', 'Active', 'Retired')),
    CONSTRAINT role_variant_approved CHECK (
        status NOT IN ('Approved', 'Active') OR (approved_by IS NOT NULL AND approved_at IS NOT NULL)),
    CONSTRAINT role_variant_active CHECK (
        status <> 'Active' OR (activated_at IS NOT NULL AND effective_from IS NOT NULL)),
    CONSTRAINT role_variant_dates CHECK (effective_to IS NULL OR effective_from IS NULL OR effective_to > effective_from)
);

CREATE UNIQUE INDEX role_variant_one_active
    ON job_roles.role_variant (role_family_id, competency_id) WHERE status = 'Active';
CREATE INDEX role_variant_competency_status_idx ON job_roles.role_variant (competency_id, status);

CREATE TABLE job_roles.variant_track (
    variant_id uuid NOT NULL REFERENCES job_roles.role_variant (variant_id) ON DELETE CASCADE,
    track_id uuid NOT NULL REFERENCES job_roles.role_track (role_track_id) ON DELETE CASCADE,
    is_enabled boolean NOT NULL DEFAULT true,
    CONSTRAINT variant_track_pk PRIMARY KEY (variant_id, track_id)
);

CREATE INDEX variant_track_track_idx ON job_roles.variant_track (track_id);

CREATE TABLE job_roles.variant_override (
    override_id uuid PRIMARY KEY,
    variant_id uuid NOT NULL REFERENCES job_roles.role_variant (variant_id) ON DELETE CASCADE,
    role_skill_id uuid NOT NULL REFERENCES job_roles.role_skill (role_skill_id) ON DELETE CASCADE,
    role_level_id uuid REFERENCES job_roles.role_level (role_level_id) ON DELETE CASCADE,
    target_level smallint,
    is_excluded boolean NOT NULL DEFAULT false,
    CONSTRAINT variant_override_shape CHECK (
        (is_excluded AND role_level_id IS NULL AND target_level IS NULL)
        OR (NOT is_excluded AND role_level_id IS NOT NULL AND target_level BETWEEN 0 AND 5))
);

CREATE UNIQUE INDEX variant_override_once
    ON job_roles.variant_override (variant_id, role_skill_id, role_level_id) NULLS NOT DISTINCT;
CREATE INDEX variant_override_variant_idx ON job_roles.variant_override (variant_id);
CREATE INDEX variant_override_skill_idx ON job_roles.variant_override (role_skill_id);

CREATE TABLE job_roles.variant_extra_skill (
    extra_id uuid PRIMARY KEY,
    variant_id uuid NOT NULL REFERENCES job_roles.role_variant (variant_id) ON DELETE CASCADE,
    skill_id uuid NOT NULL REFERENCES skill_language.skill (skill_id) ON DELETE RESTRICT,
    track_id uuid REFERENCES job_roles.role_track (role_track_id) ON DELETE CASCADE,
    role_level_id uuid NOT NULL REFERENCES job_roles.role_level (role_level_id) ON DELETE CASCADE,
    target_level smallint NOT NULL,
    is_core boolean NOT NULL DEFAULT true,
    CONSTRAINT variant_extra_unique UNIQUE (variant_id, skill_id, role_level_id),
    CONSTRAINT variant_extra_target CHECK (target_level BETWEEN 0 AND 5)
);

CREATE INDEX variant_extra_variant_level_idx ON job_roles.variant_extra_skill (variant_id, role_level_id);

CREATE TABLE job_roles.role_approval_event (
    event_id uuid PRIMARY KEY,
    role_family_id uuid NOT NULL REFERENCES job_roles.role_family (role_family_id) ON DELETE CASCADE,
    variant_id uuid REFERENCES job_roles.role_variant (variant_id) ON DELETE CASCADE,
    action text NOT NULL,
    from_status text,
    to_status text,
    actor_id text NOT NULL,
    comment text,
    payload jsonb,
    created_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT approval_action_known CHECK (action IN
        ('create', 'edit', 'new_version', 'submit', 'approve', 'reject', 'activate', 'retire')),
    CONSTRAINT approval_reject_comment CHECK (action <> 'reject' OR coalesce(btrim(comment), '') <> '')
);

CREATE INDEX approval_event_family_idx ON job_roles.role_approval_event (role_family_id, created_at DESC);
CREATE INDEX approval_event_variant_idx ON job_roles.role_approval_event (variant_id, created_at DESC);

CREATE TABLE job_roles.employee_role_assignment (
    assignment_id uuid PRIMARY KEY,
    employee_id text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    variant_id uuid NOT NULL REFERENCES job_roles.role_variant (variant_id) ON DELETE RESTRICT,
    role_level_id uuid NOT NULL REFERENCES job_roles.role_level (role_level_id) ON DELETE RESTRICT,
    track_id uuid REFERENCES job_roles.role_track (role_track_id) ON DELETE RESTRICT,
    secondary_track_id uuid REFERENCES job_roles.role_track (role_track_id) ON DELETE RESTRICT,
    assignment_type text NOT NULL DEFAULT 'primary',
    effective_from date NOT NULL,
    effective_to date,
    assigned_by text,
    created_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT assignment_type_known CHECK (assignment_type IN ('primary', 'growth')),
    CONSTRAINT assignment_dates CHECK (effective_to IS NULL OR effective_to > effective_from),
    CONSTRAINT assignment_secondary CHECK (
        secondary_track_id IS NULL OR (track_id IS NOT NULL AND secondary_track_id <> track_id))
);

CREATE UNIQUE INDEX assignment_open_per_type
    ON job_roles.employee_role_assignment (employee_id, assignment_type) WHERE effective_to IS NULL;
CREATE INDEX assignment_person_dates_idx ON job_roles.employee_role_assignment (employee_id, effective_from, effective_to);
CREATE INDEX assignment_variant_idx ON job_roles.employee_role_assignment (variant_id);

CREATE TABLE job_roles.person_skill_level (
    person_skill_level_id uuid PRIMARY KEY,
    employee_id text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    skill_id uuid NOT NULL REFERENCES skill_language.skill (skill_id) ON DELETE RESTRICT,
    current_level smallint NOT NULL,
    source text NOT NULL,
    assessed_on date NOT NULL,
    assessed_by text,
    evidence_url text,
    created_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT person_skill_level_range CHECK (current_level BETWEEN 0 AND 5),
    CONSTRAINT person_skill_source_known CHECK (source IN ('self', 'manager', 'assessment', 'certification')),
    CONSTRAINT person_skill_level_once UNIQUE (employee_id, skill_id, assessed_on, source)
);

CREATE INDEX person_skill_latest_idx ON job_roles.person_skill_level (employee_id, skill_id, assessed_on DESC);
