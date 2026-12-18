ALTER TABLE activation.wave
    DROP CONSTRAINT IF EXISTS wave_population_positive;

ALTER TABLE activation.wave
    ADD CONSTRAINT wave_population_nonnegative CHECK (population >= 0);

ALTER TABLE activation.admission
    DROP CONSTRAINT IF EXISTS admission_route_known;

ALTER TABLE activation.admission
    ADD CONSTRAINT admission_route_known CHECK (route IN ('launch', 'rolling', 'assignment'));

CREATE TABLE workforce.skill_request (
    request_id uuid PRIMARY KEY,
    employee_id text NOT NULL REFERENCES workforce.person (employee_id),
    manager_employee_id text NOT NULL REFERENCES workforce.person (employee_id),
    status text NOT NULL,
    manager_note text NOT NULL DEFAULT '',
    employee_note text NOT NULL DEFAULT '',
    requested_at timestamptz NOT NULL,
    completed_at timestamptz,
    CONSTRAINT skill_request_status_known CHECK (status IN ('open', 'completed', 'withdrawn'))
);

CREATE UNIQUE INDEX skill_request_one_open_per_employee
    ON workforce.skill_request (employee_id)
    WHERE status = 'open';

CREATE TABLE workforce.profile_assignment (
    assignment_id uuid PRIMARY KEY,
    employee_id text NOT NULL REFERENCES workforce.person (employee_id),
    job_profile_id uuid NOT NULL,
    manager_employee_id text NOT NULL REFERENCES workforce.person (employee_id),
    status text NOT NULL,
    proposed_at timestamptz NOT NULL,
    expires_at timestamptz NOT NULL,
    decided_at timestamptz,
    employee_note text NOT NULL DEFAULT '',
    CONSTRAINT profile_assignment_status_known CHECK (
        status IN ('pending_employee', 'accepted', 'rejected', 'auto_accepted', 'withdrawn', 'superseded'))
);

CREATE UNIQUE INDEX profile_assignment_one_pending_per_employee
    ON workforce.profile_assignment (employee_id)
    WHERE status = 'pending_employee';

CREATE TABLE workforce.profile_change_request (
    request_id uuid PRIMARY KEY,
    assignment_id uuid NOT NULL REFERENCES workforce.profile_assignment (assignment_id),
    employee_id text NOT NULL REFERENCES workforce.person (employee_id),
    recommended_profile_id uuid NOT NULL,
    rationale text NOT NULL DEFAULT '',
    status text NOT NULL,
    manager_employee_id text NOT NULL REFERENCES workforce.person (employee_id),
    manager_note text NOT NULL DEFAULT '',
    manager_response_profile_id uuid,
    filed_at timestamptz NOT NULL,
    decided_at timestamptz,
    CONSTRAINT profile_change_request_status_known CHECK (
        status IN ('open', 'approved', 'rejected', 'manager_counter'))
);

CREATE UNIQUE INDEX profile_change_request_one_open_per_assignment
    ON workforce.profile_change_request (assignment_id)
    WHERE status = 'open';

CREATE TABLE catalogue.profile_assignment_activation (
    activation_id uuid PRIMARY KEY,
    profile_id uuid NOT NULL,
    benchmark_version_id uuid NOT NULL,
    zone_id text NOT NULL,
    activated_at timestamptz NOT NULL,
    activated_by text NOT NULL,
    CONSTRAINT profile_assignment_activation_unique UNIQUE (profile_id, zone_id)
);

CREATE TABLE workforce.manager_activation_notice (
    notice_id uuid PRIMARY KEY,
    manager_employee_id text NOT NULL REFERENCES workforce.person (employee_id),
    activation_id uuid NOT NULL REFERENCES catalogue.profile_assignment_activation (activation_id),
    dismissed_at timestamptz
);

CREATE UNIQUE INDEX manager_activation_notice_unique
    ON workforce.manager_activation_notice (manager_employee_id, activation_id);

ALTER TABLE workforce.team_member
    ADD COLUMN assignment_status text NOT NULL DEFAULT 'unassigned',
    ADD COLUMN declared_skill_count integer NOT NULL DEFAULT 0,
    ADD COLUMN designation_name text NOT NULL DEFAULT '';

-- Local demo: published profiles are assignable without waiting on L&D UI during bootstrap.
INSERT INTO catalogue.profile_assignment_activation (
    activation_id, profile_id, benchmark_version_id, zone_id, activated_at, activated_by)
SELECT
    gen_random_uuid(),
    version.job_profile_id,
    version.benchmark_version_id,
    'local',
    now(),
    'seed'
FROM benchmark.version AS version
WHERE version.status = 'published'
ON CONFLICT (profile_id, zone_id) DO NOTHING;