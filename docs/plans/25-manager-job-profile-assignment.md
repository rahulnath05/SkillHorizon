# 25 Manager job profile assignment and skill request

Parent: [Master plan](README.md)

Status: `in-progress`

Depends on [24 Employee declared skills](24-employee-job-profile-baseline.md) being `done`, [10 Manager workspace](10-manager-workspace.md) for the team screens, and [08 Employee home](08-employee-home.md) for the home page.

## Outcome

The people manager assigns a job profile to each direct report. To choose well, the manager sees the report's declared skills. When a report has not declared any, or the record is thin, the manager sends a **skill request** through the portal. The employee sees the request on their home page, updates My skills, and sends a confirmation back. The manager then sees the updated record and assigns the profile.

Assessment, path, and readiness use the published benchmark of the assigned profile.

## Concepts

| Term | Meaning |
|------|---------|
| **Skill request** | A manager asks a report to add or update declared skills. States: `open` → `completed` (employee confirms) or `withdrawn` (manager cancels). At most one open request per employee. |
| **Confirmation** | The employee says the record is ready, with an optional note. It closes the request and tells the manager. |
| **Profile assignment** | The manager sets `workforce.person.job_profile_id` to a published profile in the report's competency. |

This is separate from `workforce.profile_confirmation` (the manager attests a profile after a sealed result) and `workforce.profile_correction` (the manager asks L&D to fix catalogue data).

## Out of scope

- Cross-competency moves (admin changes the competency).
- Designation-driven defaults and HR-feed designation changes.
- Employee-initiated profile change requests. Revisit after this slice.
- Email. In-app only for v1.

## Micro-steps

| Step | Work | Status |
|------|------|--------|
| 25.1 | **Manager read of declared skills:** `GET /workforce/team/{employeeId}/declared-skills` for a direct report (`RequireReport`). Team skills shows "No skills declared" or a count per report. | not-started |
| 25.2 | **Request store:** `workforce.skill_request` (`request_id`, `employee_id`, `manager_employee_id`, `status`, `manager_note`, `employee_note`, `requested_at`, `completed_at`). Partial unique index on `employee_id` where `status = 'open'`. Audit `workforce.skill_requested`, `_completed`, `_withdrawn`. | not-started |
| 25.3 | **Manager commands:** `POST /workforce/team/{employeeId}/skill-requests` with a note (max 500 characters); `POST .../{requestId}/withdraw`. Refuse when one is already open. | not-started |
| 25.4 | **Employee home:** `GET /employee/skill-request` returns the open request. The home page shows a task card: manager name, note, date, and "Update my skills". This also counts in My tasks. | not-started |
| 25.5 | **Employee confirmation:** `POST /employee/skill-request/{requestId}/complete` with an optional note. Refuse when no skills are declared. My skills shows a "Send to my manager" bar while a request is open. | not-started |
| 25.6 | **Manager notice:** the completed request shows in the manager's Reviews queue with the declared-skill summary and the employee's note. | not-started |
| 25.7 | **Profile assignment:** `GET /workforce/team/{employeeId}/job-profiles` lists published profiles in the report's competency with their targets, next to the declared levels. `POST /workforce/team/{employeeId}/job-profile` sets `job_profile_id` and writes audit `workforce.job_profile_assigned`. | not-started |
| 25.8 | **Rebaseline on change:** if a report already had a profile, close open path steps and revoke unused sitting authorisation for the old benchmark; the employee needs admission against the new benchmark. Sealed results stay in history. | not-started |
| 25.9 | **Seed:** remove default `job_profile_id` values from `deploy/local/seed-workforce-demo.sql` so demo people start unassigned (closes 24.9). | not-started |
| 25.10 | **Framework tests:** request, duplicate refused, non-manager refused, employee completes, manager assigns, and My skills shows the new targets. | not-started |

## Flow

```mermaid
sequenceDiagram
  participant M as People manager
  participant API as API
  participant E as Employee

  M->>API: GET report declared skills
  alt No or few skills
    M->>API: POST skill request (note)
    E->>API: GET home (open request card)
    E->>API: POST/DELETE declared skills
    E->>API: POST complete (note)
    API-->>M: Completed request in Reviews
  end
  M->>API: GET job profiles for report
  M->>API: POST assign job profile
  E->>API: GET skills (assigned profile targets)
```

## Acceptance (owner review)

1. `mgr-apptech@local` opens Team, sees `at-01` with no declared skills, and sends a request with a note.
2. `at-01@local` sees the request on Home, adds skills, and sends the confirmation with a note.
3. The manager sees the completed request and the declared skills, then assigns Junior Application Developer.
4. `at-01` My skills shows the assigned profile and its targets under "Your skills".
5. A second request while one is open is refused. A manager without the reporting line is refused.

## Open decisions

| # | Question | Proposal |
|---|----------|----------|
| D1 | Can the manager assign without a completed request? | Yes. The request is optional help, not a gate. |
| D2 | Request reminders | None in v1. The card stays on Home until completed or withdrawn. |
| D3 | Show declared levels next to targets after assignment | Yes, as a read-only "you said" column. Never as measured proficiency. |
