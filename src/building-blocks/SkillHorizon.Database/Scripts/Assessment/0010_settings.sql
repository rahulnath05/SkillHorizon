-- Sitting rules as table rows (plan 23). L&D edit them in Studio; the learning
-- service reads them every 30 seconds and after a save. Configuration still sets
-- the starting values for a new zone; a row here wins over configuration.
-- name is the AssessmentOptions property it sets.
CREATE TABLE assessment.setting (
    name        text PRIMARY KEY,
    value       text NOT NULL,
    kind        text NOT NULL,
    description text NOT NULL DEFAULT '',
    updated_by  text NOT NULL DEFAULT 'seed',
    updated_at  timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT setting_kind CHECK (kind IN ('text', 'int', 'number', 'bool'))
);

INSERT INTO assessment.setting (name, value, kind, description) VALUES
    ('SittingSeconds',         '1800',                'int',    'Total working time for a sitting, in seconds.'),
    ('ItemSeconds',            '120,120,300,480,480', 'text',   'Time limit per question for levels 1 to 5, in seconds, comma separated.'),
    ('MinItems',               '3',                   'int',    'Fewest answers before an area can stop and a level is set.'),
    ('MaxItems',               '8',                   'int',    'Most questions in one area.'),
    ('StopBand',               '0.35',                'number', 'An area may stop once the next question could move the estimate by no more than this.'),
    ('MaxResumes',             '2',                   'int',    'How many in-flight questions a sitting may set aside on resume.'),
    ('ExposureCeilingPercent', '15',                  'number', 'No family or question is shown in more than this share of sittings.'),
    ('ExposureCeilingFloor',   '100',                 'int',    'The ceiling applies once the zone has this many sittings.'),
    ('PoolAlarmPercent',       '80',                  'number', 'Raise the pool alarm once a family has used this share of its versions.'),
    ('ObjectiveOnly',          'true',                'bool',   'Serve only choice questions. Written questions wait until marking them is proven.'),
    ('FollowUps',              'true',                'bool',   'Ask follow-ups after family questions that have them.'),
    ('PreferFollowUpFamilies', 'true',                'bool',   'Pilot: among equally good families, serve one with follow-ups first.')
ON CONFLICT (name) DO NOTHING;
