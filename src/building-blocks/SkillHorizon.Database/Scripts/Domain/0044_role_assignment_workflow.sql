-- People manager role mapping: employee approval workflow (primary assignments only).

ALTER TABLE job_roles.employee_role_assignment
    ADD COLUMN workflow_status text,
    ADD COLUMN proposed_at timestamptz,
    ADD COLUMN decided_at timestamptz,
    ADD COLUMN rejection_reason text,
    ADD COLUMN manager_comment text,
    ADD COLUMN supersedes_assignment_id uuid REFERENCES job_roles.employee_role_assignment (assignment_id);

UPDATE job_roles.employee_role_assignment
SET
    proposed_at = created_at,
    workflow_status = CASE
        WHEN assignment_type <> 'primary' THEN 'approved'
        WHEN effective_to IS NOT NULL THEN 'superseded'
        WHEN is_provisional THEN 'pending_employee'
        ELSE 'approved'
    END
WHERE workflow_status IS NULL;

UPDATE job_roles.employee_role_assignment
SET decided_at = COALESCE(decided_at, created_at)
WHERE workflow_status IN ('approved', 'rejected', 'superseded');

ALTER TABLE job_roles.employee_role_assignment
    ALTER COLUMN workflow_status SET NOT NULL;

ALTER TABLE job_roles.employee_role_assignment
    ALTER COLUMN workflow_status SET DEFAULT 'approved',
    ALTER COLUMN proposed_at SET DEFAULT now();

CREATE OR REPLACE FUNCTION job_roles.employee_role_assignment_before_insert()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    NEW.workflow_status := COALESCE(NEW.workflow_status, 'approved');
    NEW.proposed_at := COALESCE(NEW.proposed_at, now());
    IF NEW.workflow_status IN ('approved', 'superseded') AND NEW.decided_at IS NULL THEN
        NEW.decided_at := now();
    END IF;
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS employee_role_assignment_before_insert ON job_roles.employee_role_assignment;
CREATE TRIGGER employee_role_assignment_before_insert
    BEFORE INSERT ON job_roles.employee_role_assignment
    FOR EACH ROW
    EXECUTE FUNCTION job_roles.employee_role_assignment_before_insert();

ALTER TABLE job_roles.employee_role_assignment
    ADD CONSTRAINT employee_role_assignment_workflow_known CHECK (
        workflow_status IN ('pending_employee', 'approved', 'rejected', 'superseded')),
    ADD CONSTRAINT employee_role_assignment_reject_reason CHECK (
        workflow_status <> 'rejected' OR coalesce(btrim(rejection_reason), '') <> ''),
    ADD CONSTRAINT employee_role_assignment_decided CHECK (
        workflow_status NOT IN ('approved', 'rejected')
        OR decided_at IS NOT NULL);

CREATE UNIQUE INDEX employee_role_assignment_one_pending_primary
    ON job_roles.employee_role_assignment (employee_id)
    WHERE assignment_type = 'primary'
      AND workflow_status = 'pending_employee'
      AND effective_to IS NULL;

-- Skill profile nudges
ALTER TABLE job_roles.skill_profile
    RENAME COLUMN last_reminder_at TO last_reminded_at;

ALTER TABLE job_roles.skill_profile
    ADD COLUMN reminder_count integer NOT NULL DEFAULT 0;

ALTER TABLE job_roles.skill_profile
    ADD CONSTRAINT skill_profile_reminder_count_nonneg CHECK (reminder_count >= 0);

-- In-app notifications (employees and managers)
ALTER TABLE job_roles.notification
    ADD COLUMN linked_assignment_id uuid REFERENCES job_roles.employee_role_assignment (assignment_id) ON DELETE SET NULL,
    ADD COLUMN payload jsonb;

CREATE INDEX notification_assignment_idx
    ON job_roles.notification (linked_assignment_id)
    WHERE linked_assignment_id IS NOT NULL;