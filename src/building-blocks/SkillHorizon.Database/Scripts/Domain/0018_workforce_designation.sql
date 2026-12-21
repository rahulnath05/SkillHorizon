CREATE TABLE workforce.designation (
    designation_code text PRIMARY KEY,
    display_name text NOT NULL,
    rank integer NOT NULL,
    CONSTRAINT designation_display_name_unique UNIQUE (display_name),
    CONSTRAINT designation_rank_unique UNIQUE (rank),
    CONSTRAINT designation_rank_positive CHECK (rank > 0)
);

INSERT INTO workforce.designation (designation_code, display_name, rank)
VALUES
    ('associate', 'Associate', 1),
    ('senior-associate', 'Senior Associate', 2),
    ('manager', 'Manager', 3),
    ('senior-manager', 'Senior Manager', 4),
    ('director', 'Director', 5),
    ('managing-director', 'Managing Director', 6),
    ('partner', 'Partner', 7);

ALTER TABLE workforce.person
    ADD COLUMN designation_code text REFERENCES workforce.designation (designation_code),
    ADD COLUMN job_profile_id uuid REFERENCES job_architecture.job_profile (profile_id);

CREATE INDEX person_job_profile_idx ON workforce.person (job_profile_id);