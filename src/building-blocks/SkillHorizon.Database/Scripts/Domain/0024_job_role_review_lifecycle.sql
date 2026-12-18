-- Per-competency variant versions, review rounds, benchmark cycles, readiness snapshots.

CREATE TABLE job_roles.benchmark_cycle (
    cycle_id uuid PRIMARY KEY,
    name text NOT NULL,
    start_date date NOT NULL,
    end_date date,
    status text NOT NULL DEFAULT 'planned',
    created_by text NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT benchmark_cycle_name_present CHECK (length(btrim(name)) > 0),
    CONSTRAINT benchmark_cycle_status_known CHECK (status IN ('planned', 'open', 'closed')),
    CONSTRAINT benchmark_cycle_dates CHECK (end_date IS NULL OR end_date >= start_date)
);

CREATE TABLE job_roles.variant_version (
    variant_version_id uuid PRIMARY KEY,
    variant_id uuid NOT NULL REFERENCES job_roles.role_variant (variant_id) ON DELETE CASCADE,
    version_number integer NOT NULL,
    cycle_id uuid REFERENCES job_roles.benchmark_cycle (cycle_id) ON DELETE SET NULL,
    status text NOT NULL DEFAULT 'draft',
    effective_date date,
    scheduled_for date,
    role_data jsonb NOT NULL DEFAULT '{}'::jsonb,
    created_by text NOT NULL DEFAULT '',
    created_at timestamptz NOT NULL DEFAULT now(),
    approved_by text,
    approved_at timestamptz,
    activated_by text,
    activated_at timestamptz,
    CONSTRAINT variant_version_number_positive CHECK (version_number >= 1),
    CONSTRAINT variant_version_unique UNIQUE (variant_id, version_number),
    CONSTRAINT variant_version_status_known CHECK (status IN (
        'draft', 'in_review', 'changes_requested', 'approved', 'active', 'retired')),
    CONSTRAINT variant_version_approved CHECK (
        status NOT IN ('approved', 'active')
        OR (approved_by IS NOT NULL AND approved_at IS NOT NULL)),
    CONSTRAINT variant_version_active CHECK (
        status <> 'active' OR (activated_by IS NOT NULL AND activated_at IS NOT NULL AND effective_date IS NOT NULL))
);

CREATE UNIQUE INDEX variant_version_one_active
    ON job_roles.variant_version (variant_id) WHERE status = 'active';

CREATE INDEX variant_version_variant_idx ON job_roles.variant_version (variant_id, version_number DESC);
CREATE INDEX variant_version_status_idx ON job_roles.variant_version (status);

CREATE TABLE job_roles.review_request (
    review_request_id uuid PRIMARY KEY,
    variant_version_id uuid NOT NULL REFERENCES job_roles.variant_version (variant_version_id) ON DELETE CASCADE,
    competency text NOT NULL,
    assigned_lead text NOT NULL DEFAULT '',
    round_number integer NOT NULL DEFAULT 1,
    status text NOT NULL DEFAULT 'open',
    decision_note text NOT NULL DEFAULT '',
    submitted_by text NOT NULL,
    submitted_at timestamptz NOT NULL DEFAULT now(),
    decided_by text,
    decided_at timestamptz,
    CONSTRAINT review_request_round_positive CHECK (round_number >= 1),
    CONSTRAINT review_request_status_known CHECK (status IN (
        'open', 'approved', 'approved_with_comments', 'changes_requested')),
    CONSTRAINT review_request_decided CHECK (
        status = 'open' OR (decided_by IS NOT NULL AND decided_at IS NOT NULL))
);

CREATE INDEX review_request_version_idx ON job_roles.review_request (variant_version_id, round_number DESC);
CREATE INDEX review_request_open_idx ON job_roles.review_request (status) WHERE status = 'open';

CREATE TABLE job_roles.review_comment (
    review_comment_id uuid PRIMARY KEY,
    review_request_id uuid NOT NULL REFERENCES job_roles.review_request (review_request_id) ON DELETE CASCADE,
    author_id text NOT NULL,
    comment_type text NOT NULL,
    skill_id uuid,
    level_code text,
    current_target smallint,
    suggested_target smallint,
    comment_text text NOT NULL DEFAULT '',
    status text NOT NULL DEFAULT 'open',
    resolved_by text,
    resolved_at timestamptz,
    created_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT review_comment_type_known CHECK (comment_type IN ('general', 'skill', 'suggestion')),
    CONSTRAINT review_comment_status_known CHECK (status IN ('open', 'accepted', 'resolved', 'rejected')),
    CONSTRAINT review_comment_suggestion_target CHECK (
        suggested_target IS NULL OR suggested_target BETWEEN 0 AND 5),
    CONSTRAINT review_comment_text_present CHECK (length(btrim(comment_text)) > 0 OR comment_type = 'suggestion')
);

CREATE INDEX review_comment_request_idx ON job_roles.review_comment (review_request_id, created_at);

CREATE TABLE job_roles.status_history (
    status_history_id uuid PRIMARY KEY,
    variant_version_id uuid NOT NULL REFERENCES job_roles.variant_version (variant_version_id) ON DELETE CASCADE,
    old_status text,
    new_status text NOT NULL,
    changed_by text NOT NULL,
    changed_at timestamptz NOT NULL DEFAULT now(),
    note text NOT NULL DEFAULT ''
);

CREATE INDEX status_history_version_idx ON job_roles.status_history (variant_version_id, changed_at DESC);

CREATE TABLE job_roles.readiness_snapshot (
    readiness_snapshot_id uuid PRIMARY KEY,
    employee_id text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    variant_id uuid NOT NULL REFERENCES job_roles.role_variant (variant_id) ON DELETE CASCADE,
    variant_version_id uuid NOT NULL REFERENCES job_roles.variant_version (variant_version_id) ON DELETE CASCADE,
    cycle_id uuid REFERENCES job_roles.benchmark_cycle (cycle_id) ON DELETE SET NULL,
    readiness_pct numeric(5, 1) NOT NULL,
    captured_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT readiness_snapshot_pct_range CHECK (readiness_pct >= 0 AND readiness_pct <= 100)
);

CREATE INDEX readiness_snapshot_employee_cycle_idx
    ON job_roles.readiness_snapshot (employee_id, cycle_id, captured_at DESC);

ALTER TABLE job_roles.role_variant
    ADD COLUMN active_version_id uuid REFERENCES job_roles.variant_version (variant_version_id) ON DELETE SET NULL,
    ADD COLUMN working_version_id uuid REFERENCES job_roles.variant_version (variant_version_id) ON DELETE SET NULL;

ALTER TABLE job_roles.role_variant
    DROP CONSTRAINT IF EXISTS role_variant_status_known;

ALTER TABLE job_roles.role_variant
    ADD CONSTRAINT role_variant_status_known CHECK (status IN (
        'Draft', 'Submitted', 'Approved', 'Active', 'Retired',
        'draft', 'in_review', 'changes_requested', 'approved', 'active', 'retired'));