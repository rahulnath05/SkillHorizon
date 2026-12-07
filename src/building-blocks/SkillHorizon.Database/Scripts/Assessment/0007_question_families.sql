-- ADR-017 and ADR-018. Question families served from pre-rendered pools.
--
-- A content release arrives as a bundle with a hash per file. Families,
-- their versions and their rendered instances are written here, and never
-- into the source repository.

CREATE TABLE assessment.content_release (
    release_id uuid PRIMARY KEY,
    content_version text NOT NULL,
    manifest_sha256 text NOT NULL,
    imported_by text NOT NULL,
    imported_at timestamptz NOT NULL,
    family_count integer NOT NULL,
    instance_count integer NOT NULL,
    skill_map jsonb NOT NULL DEFAULT '{}'::jsonb,
    CONSTRAINT content_release_manifest_unique UNIQUE (manifest_sha256)
);

CREATE TABLE assessment.family (
    family_id text PRIMARY KEY,
    skill_code text NOT NULL,
    source_skill text NOT NULL,
    facet text NOT NULL,
    level integer NOT NULL,
    format text NOT NULL,
    family_type text NOT NULL,
    title text NOT NULL,
    open_limit integer NOT NULL,
    status text NOT NULL,
    exposure_count integer NOT NULL DEFAULT 0,
    retired_at timestamptz,
    release_id uuid NOT NULL REFERENCES assessment.content_release (release_id),
    CONSTRAINT family_level_known CHECK (level BETWEEN 1 AND 5),
    CONSTRAINT family_status_known CHECK (status IN ('approved', 'retired')),
    CONSTRAINT family_format_known CHECK (format IN ('standard', 'hands_on'))
);
CREATE INDEX family_skill_level ON assessment.family (skill_code, level) WHERE status = 'approved';

-- IB-05: the item record every family version carries.
CREATE TABLE assessment.family_version (
    family_id text NOT NULL REFERENCES assessment.family (family_id),
    version_label text NOT NULL,
    content_hash text NOT NULL,
    author_name text NOT NULL,
    reviewer_name text NOT NULL,
    rubric_reference text NOT NULL,
    status_label text NOT NULL,
    history jsonb NOT NULL DEFAULT '[]'::jsonb,
    release_id uuid NOT NULL REFERENCES assessment.content_release (release_id),
    PRIMARY KEY (family_id, version_label)
);

-- One rendered version. choices holds only ids and labels; the correct
-- choice, the panel bodies and the probe never leave the service except
-- through the endpoints that are allowed to send them.
CREATE TABLE assessment.instance (
    instance_id uuid PRIMARY KEY,
    family_id text NOT NULL REFERENCES assessment.family (family_id),
    version_label text NOT NULL,
    content_hash text NOT NULL,
    branch text NOT NULL,
    platform text NOT NULL,
    stem text NOT NULL,
    screen text NOT NULL,
    choices jsonb NOT NULL,
    correct_choice uuid NOT NULL,
    panels jsonb NOT NULL,
    probe jsonb NOT NULL,
    served_at timestamptz,
    release_id uuid NOT NULL REFERENCES assessment.content_release (release_id),
    CONSTRAINT instance_hash_unique UNIQUE (content_hash)
);
CREATE INDEX instance_unused ON assessment.instance (family_id) WHERE served_at IS NULL;

ALTER TABLE assessment.served
    ADD CONSTRAINT served_instance_fk FOREIGN KEY (instance_id) REFERENCES assessment.instance (instance_id);
-- A repeat in the zone is impossible, not unlikely.
CREATE UNIQUE INDEX served_instance_once ON assessment.served (instance_id) WHERE instance_id IS NOT NULL;

-- No person sees a family twice.
CREATE TABLE assessment.subject_family (
    subject_id text NOT NULL,
    family_id text NOT NULL REFERENCES assessment.family (family_id),
    seen_at timestamptz NOT NULL,
    PRIMARY KEY (subject_id, family_id)
);

CREATE TABLE assessment.panel_open (
    served_id uuid NOT NULL REFERENCES assessment.served (served_id),
    panel_id text NOT NULL,
    opened_at timestamptz NOT NULL,
    PRIMARY KEY (served_id, panel_id)
);

CREATE TABLE assessment.family_statistic (
    snapshot_id uuid NOT NULL,
    family_id text NOT NULL REFERENCES assessment.family (family_id),
    branch text NOT NULL,
    served_count integer NOT NULL,
    right_count integer NOT NULL,
    median_seconds integer NOT NULL,
    mean_opens numeric NOT NULL,
    as_of timestamptz NOT NULL,
    PRIMARY KEY (snapshot_id, family_id, branch)
);

CREATE TABLE assessment.content_audit (
    audit_id uuid PRIMARY KEY,
    actor_id text NOT NULL,
    action text NOT NULL,
    target text NOT NULL,
    detail jsonb NOT NULL,
    recorded_at timestamptz NOT NULL
);
