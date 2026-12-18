-- Optional extras: never required for step completion or retake requests.

CREATE TABLE skill_bank.practice_item (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    lesson_id       uuid NOT NULL REFERENCES skill_bank.lesson (id) ON DELETE CASCADE,
    sort_order      smallint NOT NULL,
    prompt          text NOT NULL,
    CONSTRAINT ck_practice_item_sort CHECK (sort_order > 0),
    CONSTRAINT uq_practice_item_lesson_order UNIQUE (lesson_id, sort_order)
);
CREATE INDEX ix_practice_item_lesson ON skill_bank.practice_item (lesson_id, sort_order);
COMMENT ON TABLE skill_bank.practice_item IS 'Optional 2–3 practice questions per lesson; separate from the assessment bank.';

CREATE TABLE skill_bank.practice_item_option (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    practice_item_id    uuid NOT NULL REFERENCES skill_bank.practice_item (id) ON DELETE CASCADE,
    label               text NOT NULL,
    option_text         text NOT NULL,
    is_correct          boolean NOT NULL DEFAULT false,
    CONSTRAINT uq_practice_item_option_label UNIQUE (practice_item_id, label)
);
CREATE INDEX ix_practice_item_option_item ON skill_bank.practice_item_option (practice_item_id);
COMMENT ON TABLE skill_bank.practice_item_option IS 'Answer choices for an optional practice question.';

CREATE TABLE skill_bank.weekly_plan (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    learning_path_id        uuid NOT NULL REFERENCES skill_bank.learning_path (id) ON DELETE CASCADE,
    employee_id             text NOT NULL REFERENCES workforce.person (employee_id) ON DELETE CASCADE,
    hours_per_week          numeric(4, 1) NOT NULL,
    week_start              date NOT NULL,
    planned_step_ids        uuid[] NOT NULL DEFAULT '{}',
    expected_finish_date    date,
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_weekly_plan_hours CHECK (hours_per_week > 0 AND hours_per_week <= 168),
    CONSTRAINT uq_weekly_plan_path_week UNIQUE (learning_path_id, week_start)
);
CREATE INDEX ix_weekly_plan_employee ON skill_bank.weekly_plan (employee_id, week_start DESC);
COMMENT ON TABLE skill_bank.weekly_plan IS 'Optional study schedule; never gates path steps or retakes.';