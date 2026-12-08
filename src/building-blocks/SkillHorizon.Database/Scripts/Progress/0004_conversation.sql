-- The employee assistant's conversation (ADR-020, plan 07.1).
-- One conversation per person. Each message keeps the fact sheet it was built from,
-- so any number the assistant said can be traced back to the record.
CREATE TABLE progress.conversation (
    subject_id text PRIMARY KEY,
    started_at timestamptz NOT NULL,
    last_visit_at timestamptz,
    last_facts jsonb
);

CREATE TABLE progress.conversation_message (
    message_id uuid PRIMARY KEY,
    subject_id text NOT NULL REFERENCES progress.conversation (subject_id),
    sender text NOT NULL,
    kind text NOT NULL,
    body text NOT NULL,
    card jsonb,
    chips jsonb NOT NULL DEFAULT '[]'::jsonb,
    facts jsonb,
    worded_by text NOT NULL DEFAULT 'template',
    created_at timestamptz NOT NULL,
    CONSTRAINT conversation_sender_known CHECK (sender IN ('assistant', 'person')),
    CONSTRAINT conversation_body_length CHECK (length(body) <= 4000)
);

CREATE INDEX conversation_message_subject ON progress.conversation_message (subject_id, created_at);

-- Model use per person per day, for the token budget and metered cost (ADR-021).
CREATE TABLE progress.assistant_usage (
    subject_id text NOT NULL,
    used_on date NOT NULL,
    calls integer NOT NULL DEFAULT 0,
    input_tokens integer NOT NULL DEFAULT 0,
    output_tokens integer NOT NULL DEFAULT 0,
    PRIMARY KEY (subject_id, used_on)
);
