# 26 Profile assignment acceptance

Parent: [Master plan](README.md)

Status: `in-progress`

Depends on [25 Manager job profile assignment](25-manager-job-profile-assignment.md).

## Outcome

Managers propose a job profile; employees accept, reject, or counter-propose within fourteen days. Acceptance sets `person.job_profile_id` and admits the person to an open wave when budget allows. Auto-accept runs from `ProfileAssignmentExpiryWorker`.

## Implementation notes

- Table `workforce.profile_assignment` and `workforce.profile_change_request` in `0021_manager_profile_assignment.sql`
- APIs under `/employee/profile-assignment/*` and manager change-request decide
- `POST /commands/waves/open` for empty waves; `AdmitOnProfileAcceptedAsync` uses route `assignment`