-- Phase 1: 60-day role readiness window, per-assignment skill timeline progress, no assessment cool-down lock.

ALTER TABLE job_roles.role_variant
    ADD COLUMN IF NOT EXISTS readiness_window_days integer NOT NULL DEFAULT 60;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'role_variant_readiness_window_positive')
    THEN
        ALTER TABLE job_roles.role_variant
            ADD CONSTRAINT role_variant_readiness_window_positive CHECK (readiness_window_days > 0);
    END IF;
END $$;

ALTER TABLE job_roles.employee_role_assignment
    ADD COLUMN IF NOT EXISTS assigned_at timestamptz,
    ADD COLUMN IF NOT EXISTS due_at timestamptz;

UPDATE job_roles.employee_role_assignment a
SET assigned_at = COALESCE(
        a.decided_at,
        a.created_at,
        (a.effective_from::timestamp AT TIME ZONE 'UTC'))
WHERE a.assigned_at IS NULL;

UPDATE job_roles.employee_role_assignment a
SET due_at = a.assigned_at + (v.readiness_window_days * interval '1 day')
FROM job_roles.role_variant v
WHERE v.variant_id = a.variant_id
  AND a.due_at IS NULL
  AND a.assigned_at IS NOT NULL;

UPDATE job_roles.employee_role_assignment
SET due_at = assigned_at + interval '60 days'
WHERE due_at IS NULL AND assigned_at IS NOT NULL;

ALTER TABLE job_roles.employee_role_assignment
    ALTER COLUMN assigned_at SET DEFAULT now();

UPDATE job_roles.employee_role_assignment
SET assigned_at = now()
WHERE assigned_at IS NULL;

ALTER TABLE job_roles.employee_role_assignment
    ALTER COLUMN assigned_at SET NOT NULL,
    ALTER COLUMN due_at SET NOT NULL;

CREATE TABLE IF NOT EXISTS job_roles.role_assignment_skill_progress (
    assignment_id           uuid NOT NULL REFERENCES job_roles.employee_role_assignment (assignment_id) ON DELETE CASCADE,
    skill_id                uuid NOT NULL REFERENCES skill_language.skill (skill_id) ON DELETE RESTRICT,
    skill_code              varchar(16) NOT NULL,
    sort_order              integer NOT NULL DEFAULT 0,
    status                  text NOT NULL DEFAULT 'not_started',
    started_at              timestamptz,
    cleared_at              timestamptz,
    last_failed_at          timestamptz,
    latest_start_day        integer,
    soft_retake_start_day   integer,
    missed_sub_topics       jsonb NOT NULL DEFAULT '[]'::jsonb,
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_role_assignment_skill_progress PRIMARY KEY (assignment_id, skill_id),
    CONSTRAINT role_assignment_skill_progress_status_known CHECK (
        status IN ('not_started', 'benchmark_learning', 'assessment_pending', 'retake_pending', 'cleared')),
    CONSTRAINT role_assignment_skill_progress_day_nonneg CHECK (
        (latest_start_day IS NULL OR latest_start_day >= 0)
        AND (soft_retake_start_day IS NULL OR soft_retake_start_day >= 0))
);

CREATE INDEX IF NOT EXISTS role_assignment_skill_progress_assignment_idx
    ON job_roles.role_assignment_skill_progress (assignment_id);
CREATE INDEX IF NOT EXISTS role_assignment_skill_progress_status_idx
    ON job_roles.role_assignment_skill_progress (assignment_id, status);

COMMENT ON COLUMN job_roles.role_variant.readiness_window_days IS 'L&D override for role readiness window length (e.g. 60, 90, 120 days).';
COMMENT ON TABLE job_roles.role_assignment_skill_progress IS 'Per-skill readiness timeline state for an employee role assignment (employee-facing; competency-free).';

-- Assessment engine no longer blocks retakes via progress cool-down.
COMMENT ON COLUMN skill_bank.employee_skill_progress.cooldown_until IS 'Legacy column; retakes are not blocked by cool-down after Phase 1 readiness timeline.';

CREATE OR REPLACE FUNCTION job_roles.set_assignment_timeline_defaults()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    IF NEW.assigned_at IS NULL THEN
        NEW.assigned_at := COALESCE(NEW.decided_at, NEW.created_at, now());
    END IF;
    IF NEW.due_at IS NULL THEN
        SELECT NEW.assigned_at + (v.readiness_window_days * interval '1 day')
        INTO NEW.due_at
        FROM job_roles.role_variant v
        WHERE v.variant_id = NEW.variant_id;
        IF NEW.due_at IS NULL THEN
            NEW.due_at := NEW.assigned_at + interval '60 days';
        END IF;
    END IF;
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_assignment_timeline_defaults ON job_roles.employee_role_assignment;
CREATE TRIGGER trg_assignment_timeline_defaults
    BEFORE INSERT OR UPDATE OF variant_id, assigned_at, decided_at
    ON job_roles.employee_role_assignment
    FOR EACH ROW
    EXECUTE FUNCTION job_roles.set_assignment_timeline_defaults();