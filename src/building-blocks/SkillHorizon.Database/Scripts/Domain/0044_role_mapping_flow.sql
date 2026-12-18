-- People manager ↔ employee role mapping (step 1): assignment decision lifecycle, profile nudges.
-- Legacy assignment rows are not preserved; demo seeds repopulate person-single and manager team data.

ALTER TABLE job_roles.skill_profile
    ADD COLUMN IF NOT EXISTS reminder_count integer NOT NULL DEFAULT 0;

DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'job_roles' AND table_name = 'skill_profile' AND column_name = 'last_reminder_at')
    THEN
        ALTER TABLE job_roles.skill_profile RENAME COLUMN last_reminder_at TO last_reminded_at;
    END IF;
END $$;

ALTER TABLE job_roles.employee_role_assignment
    ADD COLUMN IF NOT EXISTS decision_status text NOT NULL DEFAULT 'approved',
    ADD COLUMN IF NOT EXISTS rejection_reason text,
    ADD COLUMN IF NOT EXISTS manager_comment text,
    ADD COLUMN IF NOT EXISTS proposed_at timestamptz NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS decided_at timestamptz,
    ADD COLUMN IF NOT EXISTS replaces_assignment_id uuid REFERENCES job_roles.employee_role_assignment (assignment_id) ON DELETE SET NULL;

DELETE FROM job_roles.employee_role_assignment;

UPDATE job_roles.skill_profile
SET reminder_count = 0,
    last_reminded_at = NULL;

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

DROP INDEX IF EXISTS job_roles.assignment_open_per_type;

CREATE UNIQUE INDEX IF NOT EXISTS assignment_one_approved_primary
    ON job_roles.employee_role_assignment (employee_id, assignment_type)
    WHERE effective_to IS NULL AND decision_status = 'approved';

CREATE UNIQUE INDEX IF NOT EXISTS assignment_one_pending_primary
    ON job_roles.employee_role_assignment (employee_id)
    WHERE assignment_type = 'primary' AND decision_status = 'pending_employee';