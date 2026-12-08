-- Follow-ups (plan 23). After some family questions the sitting asks a choice-only
-- follow-up: "which fact decided your answer?" and, at the higher levels, "which
-- check would prove it?". Everything that drives them is a table row: the rules
-- per level, and per family the branches, a reason per option and a check per
-- branch. L&D edit the rows in Studio; each edit is written to content_audit.
-- The browser sees only the options picked for this person's answer, never which
-- one is sound.

-- When a follow-up is asked, per family level.
--   ask: none, surprise (only a right answer above where the estimate stood), always.
CREATE TABLE assessment.followup_rule (
    level           integer PRIMARY KEY,
    ask             text NOT NULL,
    surprise_margin numeric NOT NULL DEFAULT 0.5,
    reasons_shown   integer NOT NULL DEFAULT 3,
    ask_proof       boolean NOT NULL DEFAULT false,
    why_question    text NOT NULL,
    unsure_text     text NOT NULL,
    proof_question  text NOT NULL,
    updated_by      text NOT NULL DEFAULT 'seed',
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT followup_rule_level CHECK (level BETWEEN 1 AND 5),
    CONSTRAINT followup_rule_ask CHECK (ask IN ('none', 'surprise', 'always')),
    CONSTRAINT followup_rule_reasons CHECK (reasons_shown BETWEEN 2 AND 6)
);

INSERT INTO assessment.followup_rule (level, ask, surprise_margin, reasons_shown, ask_proof, why_question, unsure_text, proof_question) VALUES
    (1, 'none',     0.5, 3, false, 'Which fact in this case decided your answer?', 'I wasn''t sure; it seemed the most likely.', 'Which check would best show that your choice works?'),
    (2, 'surprise', 0.5, 3, false, 'Which fact in this case decided your answer?', 'I wasn''t sure; it seemed the most likely.', 'Which check would best show that your choice works?'),
    (3, 'always',   0.5, 3, false, 'Which fact in this case decided your answer?', 'I wasn''t sure; it seemed the most likely.', 'Which check would best show that your choice works?'),
    (4, 'always',   0.5, 3, true,  'Which fact in this case decided your answer?', 'I wasn''t sure; it seemed the most likely.', 'Which check would best show that your choice works?'),
    (5, 'always',   0.5, 3, true,  'Which fact in this case decided your answer?', 'I wasn''t sure; it seemed the most likely.', 'Which check would best show that your choice works?');

-- The structure of a family, from the signed bundle: each branch (one version of
-- the case), the fact that decides it, and the option that is right in it.
-- check_text is the check that would prove that branch's answer (content, editable).
CREATE TABLE assessment.family_branch (
    family_id      text NOT NULL REFERENCES assessment.family (family_id),
    branch         text NOT NULL,
    label          text NOT NULL,
    correct_option text NOT NULL,
    check_text     text,
    updated_by     text NOT NULL DEFAULT 'import',
    updated_at     timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (family_id, branch)
);

-- Every option a family can show. reason is what someone who picks it believes.
-- When it is empty and the option is right in some branch, that branch's label
-- is the reason; an option that is never right needs a reason of its own.
CREATE TABLE assessment.family_option (
    family_id  text NOT NULL REFERENCES assessment.family (family_id),
    option_key text NOT NULL,
    reason     text,
    updated_by text NOT NULL DEFAULT 'import',
    updated_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (family_id, option_key)
);

-- Follow-ups switched on per family. proof_question, when set, replaces the
-- level's; weak_check is the plausible but weak check shown beside the real ones.
CREATE TABLE assessment.followup_family (
    family_id      text PRIMARY KEY REFERENCES assessment.family (family_id),
    enabled        boolean NOT NULL DEFAULT true,
    proof_question text,
    weak_check     text,
    updated_by     text NOT NULL DEFAULT 'import',
    updated_at     timestamptz NOT NULL DEFAULT now()
);

-- Which family option each choice of a rendered version is.
CREATE TABLE assessment.instance_option (
    instance_id uuid NOT NULL REFERENCES assessment.instance (instance_id),
    choice_id   uuid NOT NULL,
    option_key  text NOT NULL,
    PRIMARY KEY (instance_id, choice_id)
);

-- One row per follow-up question shown, and its options. tag says what an option
-- signals (key, chosen, other, unsure; sound, other, weak) and stays on the server.
-- A follow-up answer explains a level; it never moves the estimate.
CREATE TABLE assessment.followup_step (
    step_id      uuid PRIMARY KEY,
    sitting_id   uuid NOT NULL REFERENCES assessment.sitting (sitting_id),
    served_id    uuid NOT NULL REFERENCES assessment.served (served_id),
    skill_code   text NOT NULL,
    stage        text NOT NULL CHECK (stage IN ('why', 'proof')),
    question     text NOT NULL,
    you_chose    text,
    answer_right boolean NOT NULL,
    chosen       uuid,
    signal       text CHECK (signal IS NULL OR signal IN (
                     'sound', 'lucky', 'misread', 'mismatch', 'inconsistent', 'guess',
                     'proof_sound', 'proof_other', 'proof_weak', 'skipped')),
    created_at   timestamptz NOT NULL,
    answered_at  timestamptz,
    UNIQUE (served_id, stage)
);

CREATE INDEX followup_step_open ON assessment.followup_step (sitting_id) WHERE answered_at IS NULL;

CREATE TABLE assessment.followup_step_option (
    step_id   uuid NOT NULL REFERENCES assessment.followup_step (step_id),
    option_id uuid NOT NULL,
    position  integer NOT NULL,
    label     text NOT NULL,
    tag       text NOT NULL CHECK (tag IN ('key', 'chosen', 'other', 'unsure', 'sound', 'weak')),
    PRIMARY KEY (step_id, option_id)
);
