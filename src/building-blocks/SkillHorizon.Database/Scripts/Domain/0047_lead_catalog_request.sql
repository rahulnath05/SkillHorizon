CREATE TABLE job_roles.lead_catalog_request (
    request_id uuid PRIMARY KEY,
    competency_id uuid NOT NULL,
    raised_by text NOT NULL REFERENCES workforce.person (employee_id),
    kind text NOT NULL,
    origin text NOT NULL,
    status text NOT NULL,
    title text NOT NULL,
    payload jsonb NOT NULL DEFAULT '{}'::jsonb,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT lead_catalog_request_kind CHECK (kind IN ('job_role', 'technology')),
    CONSTRAINT lead_catalog_request_origin CHECK (origin IN ('self', 'ld')),
    CONSTRAINT lead_catalog_request_status CHECK (status IN ('draft', 'with_ld', 'review', 'added'))
);

CREATE INDEX lead_catalog_request_competency_idx
    ON job_roles.lead_catalog_request (competency_id, updated_at DESC);