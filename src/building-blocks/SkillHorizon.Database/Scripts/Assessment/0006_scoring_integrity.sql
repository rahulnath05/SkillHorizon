-- ADR-016. The server decides the score.
--
-- Until now the browser saw every choice's rank and posted a rank back, and
-- that number was sealed as the measured level. A choice now has an opaque
-- id, the browser posts the id, and the rank or correct flag stays here.

ALTER TABLE assessment.choice ADD COLUMN choice_id uuid NOT NULL DEFAULT gen_random_uuid();
ALTER TABLE assessment.choice ADD CONSTRAINT choice_id_unique UNIQUE (choice_id);
ALTER TABLE assessment.choice ADD COLUMN is_correct boolean NOT NULL DEFAULT false;

-- graded: each choice carries a rank (the studio's original items).
-- keyed: one correct choice, and the item has a level.
-- free_text: marked against its rubric.
ALTER TABLE assessment.item ADD COLUMN kind text NOT NULL DEFAULT 'graded';
UPDATE assessment.item SET kind = 'free_text' WHERE item_id IN (SELECT item_id FROM assessment.rubric);
ALTER TABLE assessment.item ADD CONSTRAINT item_kind_known CHECK (kind IN ('graded', 'keyed', 'free_text'));
ALTER TABLE assessment.item ADD COLUMN exposure_count integer NOT NULL DEFAULT 0;
ALTER TABLE assessment.item ADD COLUMN retired_at timestamptz;
CREATE UNIQUE INDEX choice_one_correct ON assessment.choice (item_id) WHERE is_correct;

-- Working time, and how many times an interrupted item was set aside.
ALTER TABLE assessment.sitting ADD COLUMN limit_seconds integer NOT NULL DEFAULT 1800;
ALTER TABLE assessment.sitting ADD COLUMN used_seconds integer NOT NULL DEFAULT 0;
ALTER TABLE assessment.sitting ADD COLUMN resumes integer NOT NULL DEFAULT 0;

-- The running staircase for each skill in a sitting.
CREATE TABLE assessment.skill_estimate (
    sitting_id uuid NOT NULL REFERENCES assessment.sitting (sitting_id),
    skill_code text NOT NULL,
    skill_name text NOT NULL,
    sort_order integer NOT NULL,
    start_rank integer NOT NULL,
    top_rank integer NOT NULL,
    theta numeric NOT NULL,
    items_used integer NOT NULL DEFAULT 0,
    max_right integer,
    min_wrong integer,
    done boolean NOT NULL DEFAULT false,
    measured boolean,
    PRIMARY KEY (sitting_id, skill_code),
    CONSTRAINT skill_estimate_theta CHECK (theta >= 1 AND theta <= top_rank)
);

-- Every item the service has put in front of a person, and when.
-- One sitting has at most one open item; an answer is accepted only for it.
CREATE TABLE assessment.served (
    served_id uuid PRIMARY KEY,
    sitting_id uuid NOT NULL REFERENCES assessment.sitting (sitting_id),
    skill_code text NOT NULL,
    item_id uuid REFERENCES assessment.item (item_id),
    instance_id uuid,
    difficulty integer NOT NULL,
    item_seconds integer NOT NULL,
    served_at timestamptz NOT NULL,
    deadline_at timestamptz NOT NULL,
    closed_at timestamptz,
    outcome text,
    seconds integer,
    CONSTRAINT served_one_source CHECK ((item_id IS NULL) <> (instance_id IS NULL)),
    CONSTRAINT served_outcome_known CHECK (outcome IS NULL OR outcome IN ('right', 'part', 'wrong', 'timed_out', 'graded', 'voided'))
);
CREATE UNIQUE INDEX served_open_one ON assessment.served (sitting_id) WHERE closed_at IS NULL;
CREATE UNIQUE INDEX served_item_once ON assessment.served (sitting_id, item_id) WHERE item_id IS NOT NULL;

-- No person is served the same item twice, across sittings.
CREATE TABLE assessment.subject_seen (
    subject_id text NOT NULL,
    item_id uuid NOT NULL REFERENCES assessment.item (item_id),
    seen_at timestamptz NOT NULL,
    PRIMARY KEY (subject_id, item_id)
);

-- The browser's rank is no longer stored. What is stored is what the
-- service worked out: the choice, the outcome, and the time taken.
ALTER TABLE assessment.response ALTER COLUMN selected_rank DROP NOT NULL;
ALTER TABLE assessment.response ADD COLUMN served_id uuid REFERENCES assessment.served (served_id);
ALTER TABLE assessment.response ADD COLUMN choice_id uuid;
ALTER TABLE assessment.response ADD COLUMN outcome text;
ALTER TABLE assessment.response ADD COLUMN seconds integer;

ALTER TABLE assessment.sealed_proficiency ADD COLUMN measured boolean NOT NULL DEFAULT true;
ALTER TABLE assessment.sealed_proficiency ADD COLUMN estimate numeric;
ALTER TABLE assessment.sealed_proficiency ADD COLUMN band numeric;
ALTER TABLE assessment.sealed_proficiency ADD COLUMN items_used integer;
