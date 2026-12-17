-- People manager ↔ employee role mapping (step 1): assignment decision lifecycle, profile nudges.

ALTER TABLE job_roles.skill_profile
    ADD COLUMN IF NOT EXISTS reminder_count integer NOT NULL DEFAULT 0;

ALTER TABLE job_roles.skill_profile
    RENAME COLUMN last_reminder_at TO last_reminded_at;

ALTER TABLE job_roles.employee_role_assignment
    ADD COLUMN IF NOT EXISTS decision_status text NOT NULL DEFAULT 'approved',
    ADD COLUMN IF NOT EXISTS rejection_reason text,
    ADD COLUMN IF NOT EXISTS manager_comment text,
    ADD COLUMN IF NOT EXISTS proposed_at timestamptz NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS decided_at timestamptz,
    ADD COLUMN IF NOT EXISTS replaces_assignment_id uuid REFERENCES job_roles.employee_role_assignment (assignment_id) ON DELETE SET NULL;

UPDATE job_roles.employee_role_assignment
SET proposed_at = created_at
WHERE proposed_at IS DISTINCT FROM created_at;

UPDATE job_roles.employee_role_assignment
SET decision_status = 'pending_employee'
WHERE effective_to IS NULL AND is_provisional;

UPDATE job_roles.employee_role_assignment
SET decision_status = 'approved',
    decided_at = COALESCE(decided_at, created_at)
WHERE effective_to IS NULL AND NOT is_provisional;

UPDATE job_roles.employee_role_assignment
SET decision_status = 'superseded'
WHERE effective_to IS NOT NULL;

ALTER TABLE job_roles.employee_role_assignment
    DROP CONSTRAINT IF EXISTS assignment_decision_status_known;

ALTER TABLE job_roles.employee_role_assignment
    ADD CONSTRAINT assignment_decision_status_known CHECK (
        decision_status IN ('pending_employee', 'approved', 'rejected', 'superseded'));

ALTER TABLE job_roles.employee_role_assignment
    DROP CONSTRAINT IF EXISTS assignment_rejection_reason;

ALTER TABLE job_roles.employee_role_assignment
    ADD CONSTRAINT assignment_rejection_reason CHECK (
        decision_status <> 'rejected'
        OR (rejection_reason IS NOT NULL AND length(btrim(rejection_reason)) >= 10));

COMMENT ON COLUMN job_roles.employee_role_assignment.decision_status IS
    'New column; no prior status field. Legacy is_provisional=true → pending_employee; open non-provisional → approved; closed rows → superseded.';

DROP INDEX IF EXISTS job_roles.assignment_open_per_type;

CREATE UNIQUE INDEX assignment_one_approved_primary
    ON job_roles.employee_role_assignment (employee_id, assignment_type)
    WHERE effective_to IS NULL AND decision_status = 'approved';

CREATE UNIQUE INDEX assignment_one_pending_primary
    ON job_roles.employee_role_assignment (employee_id)
    WHERE assignment_type = 'primary' AND decision_status = 'pending_employee';