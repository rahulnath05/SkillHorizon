# 21 Mira coaching

Parent: [Master plan](README.md)

Status: `not-started`

Depends on [07 Mira](07-mira.md) and [19 Question families](19-question-families.md) being `done`. Decisions: [ADR-005](../architecture/06-decisions.md), [ADR-023](../architecture/06-decisions.md). Open questions: M3, M7, A3.

## Outcome

Mira coaches on the parts of a skill, not the skill as a whole. After a sitting she shows what each part of a weak skill found ("Analytics engineering, in five parts"), and the path holds only steps that close a weak part. Her Day 1 message shows the HR and staffing facts that set the starting point. A step is closed inside the conversation: attach what shows it was done, name who saw it, and answer two check questions on the part it closes. When a step is late or a date is at risk, she says so and says what would keep the date.

## Out of scope

Step checks moving a working estimate, the midpoint and the quarterly measurement ([22](22-measurement-ladder.md)). Booking a course run in an external system.

## Micro-steps

| Step | Work | Status |
|------|------|--------|
| 21.1 | Workforce projection gains grade, talent group, role band, office, and current assignment (client project and since when) from the HRIS and staffing feeds (ADR-005). Shown in the Day 1 "where this session starts" card. The starting level follows M7 | not-started |
| 21.2 | Facet findings at seal (ADR-023): per skill and facet, questions served and right, from the served rows. Stored in the assessment database, never sent to core | not-started |
| 21.3 | Catalogue items and path steps carry the facet they close. A path built from a sealed result proposes steps only for weak facets, and falls back to the skill when there are no findings | not-started |
| 21.4 | Close a step in the conversation: evidence kind, who saw it (manager or a named colleague, who is asked to confirm), and the existing evidence command. Then two check questions on that facet from the check pool (22.2), with right or wrong shown | not-started |
| 21.5 | Due dates per area and a late flag, if M3 says one sitting per area. Otherwise one due date per sitting | not-started |
| 21.6 | Date risk: steps a measurement depends on, the next run of a course or lab, and the message "take the December run and your date holds; take February and it moves to April", computed by the server | not-started |
| 21.7 | Briefing events for 21.2 to 21.6 added to the 07.3 builder, with their cards | not-started |
