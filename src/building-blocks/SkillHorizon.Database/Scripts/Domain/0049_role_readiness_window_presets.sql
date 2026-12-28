ALTER TABLE job_roles.role_variant
    DROP CONSTRAINT IF EXISTS role_variant_readiness_window_positive;

ALTER TABLE job_roles.role_variant
    DROP CONSTRAINT IF EXISTS role_variant_readiness_window_preset;

ALTER TABLE job_roles.role_variant
    ADD CONSTRAINT role_variant_readiness_window_preset
        CHECK (readiness_window_days IN (60, 90, 120, 180));

UPDATE job_roles.role_variant
SET readiness_window_days = 60
WHERE readiness_window_days NOT IN (60, 90, 120, 180);