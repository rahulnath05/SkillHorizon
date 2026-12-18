-- L&D activation centre: scheduled go-live, manager notifications, approval-note acknowledgement.

ALTER TABLE job_roles.role_approval_event
    ADD COLUMN IF NOT EXISTS acknowledged_by text,
    ADD COLUMN IF NOT EXISTS acknowledged_at timestamptz;

ALTER TABLE job_roles.variant_version
    DROP CONSTRAINT IF EXISTS variant_version_status_known;

ALTER TABLE job_roles.variant_version
    ADD CONSTRAINT variant_version_status_known CHECK (status IN (
        'draft', 'in_review', 'changes_requested', 'approved', 'active', 'retired', 'blocked'));

CREATE TABLE job_roles.variant_activation (
    activation_id uuid PRIMARY KEY,
    variant_version_id uuid NOT NULL REFERENCES job_roles.variant_version (variant_version_id) ON DELETE CASCADE,
    go_live_at timestamptz NOT NULL,
    status text NOT NULL,
    activated_by text NOT NULL DEFAULT '',
    notify_scope text NOT NULL DEFAULT 'competency_managers',
    note text NOT NULL DEFAULT '',
    batch_id uuid,
    managers_notified integer NOT NULL DEFAULT 0,
    failure_reason text NOT NULL DEFAULT '',
    created_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT variant_activation_status_known CHECK (status IN ('scheduled', 'live', 'cancelled', 'failed')),
    CONSTRAINT variant_activation_notify_scope_known CHECK (notify_scope IN ('competency_managers', 'none')),
    CONSTRAINT variant_activation_managers_notified_nonneg CHECK (managers_notified >= 0)
);

CREATE UNIQUE INDEX variant_activation_one_scheduled
    ON job_roles.variant_activation (variant_version_id)
    WHERE status = 'scheduled';

CREATE INDEX variant_activation_due_idx
    ON job_roles.variant_activation (go_live_at)
    WHERE status = 'scheduled';

CREATE INDEX variant_activation_version_idx
    ON job_roles.variant_activation (variant_version_id, created_at DESC);

CREATE TABLE job_roles.notification (
    notification_id uuid PRIMARY KEY,
    recipient_id text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    notification_type text NOT NULL,
    linked_activation_id uuid REFERENCES job_roles.variant_activation (activation_id) ON DELETE CASCADE,
    message text NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    read_at timestamptz,
    CONSTRAINT notification_type_present CHECK (length(btrim(notification_type)) > 0)
);

CREATE INDEX notification_recipient_idx ON job_roles.notification (recipient_id, created_at DESC);

INSERT INTO job_roles.variant_activation (
    activation_id, variant_version_id, go_live_at, status, activated_by, notify_scope, note, created_at)
SELECT
    gen_random_uuid(),
    vv.variant_version_id,
    (vv.scheduled_for::timestamp AT TIME ZONE 'UTC') + interval '9 hours',
    'scheduled',
    coalesce(vv.approved_by, ''),
    'competency_managers',
    '',
    now()
FROM job_roles.variant_version AS vv
WHERE vv.status = 'approved'
  AND vv.scheduled_for IS NOT NULL
  AND vv.scheduled_for > CURRENT_DATE
  AND NOT EXISTS (
      SELECT 1 FROM job_roles.variant_activation AS va
      WHERE va.variant_version_id = vv.variant_version_id AND va.status = 'scheduled');

UPDATE job_roles.variant_version AS vv
SET scheduled_for = NULL
WHERE vv.status = 'approved'
  AND vv.scheduled_for IS NOT NULL
  AND EXISTS (
      SELECT 1 FROM job_roles.variant_activation AS va
      WHERE va.variant_version_id = vv.variant_version_id AND va.status = 'scheduled');