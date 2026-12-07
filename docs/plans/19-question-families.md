# 19 Question families

Parent: [Master plan](README.md)

Status: `in-progress`
> 3 Dec 2026: built and checked on a local stack, waiting for the owner's review and for the proof tests to be run. Every step stays `in-progress` until then. What was checked is listed under "Local check" below.


Depends on [18 Assessment integrity](18-assessment-integrity.md) being `done`. Decisions: [ADR-017](../architecture/06-decisions.md), [ADR-018](../architecture/06-decisions.md).

## Outcome

A sitting serves question-family instances from pre-rendered pools. No person sees a family twice, and no instance is served twice in a zone. From L3 the deciding fact sits behind panels or commands, sent one at a time up to the open limit. Content arrives as a signed bundle through an audited importer; the public repository holds synthetic families only. A replay of 5,000 sittings shows 0 repeated instances.

## Out of scope

Authoring families and the generator itself (they live in the private content repository), SME sign-off of real content, and Mira.

## Micro-steps

| Step | Work | Status |
|------|------|--------|
| 19.1 | Schema: `family`, `family_version` (with the IB-05 item record: author, reviewer, rubric version, status, change history), `instance` (unique content hash, branch, platform, correct choice, panels, probe), `served_instance` (unique per zone), `panel_open` | in-progress |
| 19.2 | Bundle format with a hash manifest. Importer requires the authoring grant, checks every hash, refuses unapproved families, and writes an audit row. Synthetic fixture bundle for tests | in-progress |
| 19.3 | Selection: unseen family at the target level, unseen facet first, least-exposed family, then an unused instance claimed with `FOR UPDATE SKIP LOCKED`. No family in more than 15% of sittings, counting waves and rolling intake together. Alarm when a pool passes 80% used | in-progress |
| 19.4 | Panel endpoint: sends one panel on request, enforces the open limit, records which panels were opened | in-progress |
| 19.5 | Sitting page: screen, panel list with the open budget, terminal style for hands-on families, timer. Matches the persona HTMLs | in-progress |
| 19.6 | Probe and rubric stored per instance and shown to a validator, never to the person | in-progress |
| 19.7 | Family statistics snapshot: right-answer rate per branch and level, time taken, panel opens. A family can be retired without deleting history | in-progress |
| 19.8 | Import the C-01 pilot in a private environment and replay 5,000 sittings: 0 repeated instances, no family over 15% exposure | in-progress |

## Local check (3 Dec 2026)

- The C-01 pilot (65 families, 45,500 versions) imports through the web host with a local key, mapped C-01 → e-01. It is labelled "Not approved (technical_review)", and the local zone allows that only because `AllowUnapprovedContent` is set in `compose.yaml`.
- Families with panels serve at levels 3-5. The panel limit holds: the fourth open is refused. Panel text reaches the page only when opened.
- The studio lists families with pool use, previews one version with its key (taking it out of the pool), and can retire a family.
- 19.8: across 5,845 sittings run on 3 Dec (4,203 family versions served, in 1,437 of them), 0 versions were served twice, no person met a family twice, and the most-used family was in 2.6% of sittings. A clean replay where all 5,000 sittings reach the family area is still to do.
