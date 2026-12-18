# 27 Profile activation and manager operations

Parent: [Master plan](README.md)

Status: `in-progress`

Depends on [26 Profile assignment acceptance](26-profile-assignment-acceptance.md).

## Outcome

L&D activates published profiles for manager assignment (`catalogue.profile_assignment_activation`). People managers see unassigned reports, activation notices, and profile groups. Competency leads read population counts per profile (no names).

## Implementation notes

- `GET/POST /catalogue/profile-activations` and `activate-for-assignment`
- `GET /practice/profile-assignments?practice=`
- Team snapshot columns: assignment status, declared skill count, designation
- L&D activation centre copy updated; full activate checklist UI still optional