# 24 Employee declared skills

Parent: [Master plan](README.md)

Status: `in-progress`

Depends on [01 Workforce](01-workforce.md), [02 Benchmarks](02-benchmarks.md), and [08 Employee home](08-employee-home.md) being `done`.

## Outcome

An employee adds the skills they have from the published taxonomy and rates each one on the proficiency scale (L1 Awareness to L5 Authority), with an optional note. They can change the level or remove a skill. My skills leads with this record. The people manager uses it later to choose the right job profile (slice [25](25-manager-job-profile-assignment.md)).

There is **no default job profile**. A profile comes from the people manager. When a person already has `workforce.person.job_profile_id`, My skills shows that profile and its published targets below the declared skills. Otherwise it says the people manager assigns the profile.

Declared levels are self-reported. They never change benchmark targets, sitting item selection, or sealed proficiency.

## Concepts

| Term | Meaning |
|------|---------|
| **Declared skill** | A taxonomy skill the employee says they have, with a self-rated rank 1–5 and an optional note (max 240 characters). Stored in `workforce.person_declared_skill`. |
| **Assigned job profile** | `workforce.person.job_profile_id`. Set by the people manager (slice 25) or by admin provisioning today. |
| **Competency** | At most one per person (`person_competency_one_employee_idx`). Assign replaces or refuses a second. |

## Out of scope

- Default profile resolution from competency and designation.
- Designation changes from the HR feed.
- The people manager assigning profiles and requesting skills (slice 25).
- Using declared levels in sitting or scoring.

## Micro-steps

| Step | Work | Status |
|------|------|--------|
| 24.1 | **Single competency:** unique index on `person_competency(employee_id)`; admin assign replaces or refuses (`PlatformProvisioningStore.ReplacePersonCompetencyAsync`). | done |
| 24.2 | **Read model:** `IPersonGap.ReadSkillsViewAsync` returns the assigned profile (if any) and its targets. Sealed proficiency shows only when the seal matches the assigned profile. | done |
| 24.3 | **Data:** `0019_employee_profile_baseline.sql`, then `0020_employee_declared_skills.sql` renames the table to `person_declared_skill` and adds `proficiency_rank` (1–5). | done |
| 24.4 | **Commands:** `IDeclaredSkills`. API `GET /employee/skill-catalog` (all active skills, own competency first, plus levels), `POST /employee/declared-skills` (add or change), `DELETE /employee/declared-skills/{skillCode}`. Shell proxies `/api/skill-catalog` and `/api/declared-skills`. | done |
| 24.5 | **My skills UI:** "Your skills" list with Edit and Remove; add form with a skill picker grouped by competency, a level picker, and a note. The profile card shows only when a profile is assigned. | done |
| 24.6 | **Activation:** wave admit refuses a person whose assigned profile measures a different benchmark; an unassigned person is still admitted. | done |
| 24.7 | **Manager read:** Team skills uses the report's assigned profile targets and name. | done |
| 24.8 | **Test:** `EmployeeProfileBaselineTests` covers the catalogue, add, change level, refusing rank 9, and remove. | done |
| 24.9 | **Local seed:** `deploy/local/seed-workforce-demo.sql` still sets `job_profile_id` for demo people (for example `at-01` → `apptech-associate`). Clear it here or in slice 25. | not-started |

## Acceptance (owner review)

1. Sign in as `at-01@local`. My skills opens with "Your skills" and an add form.
2. Add a skill at L2 with a note. It appears in the list. Edit it to L3. Remove it.
3. A person with no assigned profile sees "No job profile is assigned yet" instead of a target sheet.
4. `person-nogrant` and `person-unmapped` are unchanged (refused at workspace entry).
