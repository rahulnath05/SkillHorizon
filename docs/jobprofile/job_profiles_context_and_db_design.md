# SkillHorizon: Job Profiles, Context and Database Design

Version 1.0, 12 Dec 2026. Companion files:

- `skillhorizon-job-roles.html` is the UI reference: the role list plus a 6-step builder.
- `taxonomy_v5.csv` / `taxonomy_v5.json` is the skill taxonomy, with 1,298 competency-free skills.
- `job_roles_catalog.csv` / `job_roles_catalog.json` is the seed catalog of 24 role families. `build_roles_catalog.py` rebuilds and validates it.

This document is the build context for the Job Profiles module. It contains no diagrams on purpose; everything is described in text, tables and SQL.

---

## 1. What the module is for

SkillHorizon raises employee skill levels year on year. A **job profile** says, for a given role, seniority level and technology stack, which skills a person needs and at what proficiency. Each profile is approved by the competency that owns the people in that role.

Once a person is assigned a profile, SkillHorizon can do four things:

- show the person their resolved skill list and targets;
- compare targets with the person's assessed levels and give a **readiness %** plus a gap list;
- drive learning plans, nominations and the yearly uplift measurement from those gaps;
- show the next level up (or a growth role) as a stretch path.

The design keeps a small number of master definitions and avoids copying a role once per competency, per stack or per level.

---

## 2. Core concepts

### 2.1 Skills are competency-free
A skill (for example `PRG-014 Python programming`) lives once in the taxonomy:

- **Technology area** (13 areas), for example "Programming languages & frameworks";
- **Skill group** (114 groups), for example "Data & scripting languages";
- **Skill** (1,298 skills).

Skills carry no competency, no level and no target. The same Python skill is used by Data Engineers, Backend Developers and GenAI Engineers. The taxonomy columns `competencies` / `primary_competency` are hints for search and filtering only. They do not decide which skills belong to a role.

### 2.2 Role family
A role family is the master definition of a job, for example "Backend Developer". It owns the following parts.

**Levels.** A family enables a subset of five standard levels, and each level maps to a designation band:

| Level | Rank | Designation band (default) |
|---|---|---|
| Junior | 1 | Associate / Engineer, G1–G2 |
| Mid | 2 | Senior Engineer, G3 |
| Senior | 3 | Lead Engineer / Specialist, G4 |
| Lead | 4 | Principal / Architect, G5 |
| Principal | 5 | Distinguished / Fellow, G6 (optional) |

Architect families usually enable Senior, Lead and Principal only. Most delivery roles enable Junior through Lead.

**Common skills.** These apply to everyone in the family whatever their stack. Each one is flagged:

- **Core**: counts toward readiness.
- **Secondary**: shown and developed, but does not count toward readiness.

**Pick any 1 (choice group).** A set of interchangeable single tools, for example *Cloud data platform = Snowflake | Databricks | BigQuery | Microsoft Fabric*. All options share a label. The person needs one of them, and readiness uses the best option they have.

**Tracks (optional).** These are mutually exclusive stacks inside the family, for example Backend `.NET | Python | Java`, Cloud `AWS | Azure | Google Cloud`, Frontend `React | Angular`. Track skills add to the common skills. A person has one primary track and can have an optional secondary track, which is shown as stretch and excluded from readiness.

**Targets.** Every role skill has a target per enabled level, from 0 (not expected yet) to 5.

### 2.3 Competency variants
A competency is the business unit that owns people and delivery. The four are:

- Data & Analytics
- Microsoft
- Application Technology
- Emerging Technology

A family is made available to a competency through a **competency variant**. The variant stores **only the differences** from the family:

- **enabled or disabled tracks**, for example Backend in Microsoft enables `.NET` only;
- **target overrides**, a different target for one skill at one level (for example Spark expected at L4 at Senior in Data & Analytics);
- **excluded skills**, base skills removed for this competency (for example Microsoft's Data Engineer variant removes Snowflake and BigQuery from the pick-any-1 group);
- **extra skills**, skills added for this competency with their own targets (for example Azure Data Factory for Microsoft's Data Engineer).

If a family changes (say a new common skill is added), every variant inherits the change automatically unless the variant explicitly overrides or excludes that skill.

### 2.4 Resolved profile
What a person actually sees is the **resolved profile**:

> resolved = common skills + chosen-track skills (if that track is enabled in the variant) + variant extra skills − variant excluded skills, with target = variant override if present, else the family target, at the person's level.

### 2.5 Proficiency scale (L1–L5)

| Level | Name | Definition |
|---|---|---|
| 0 | Not expected | Not required at this role level (target only) |
| L1 | Awareness | Explains core concepts and completes defined tasks with close guidance |
| L2 | Working | Applies the skill independently in familiar, well-scoped situations |
| L3 | Practitioner | Owns varied work, resolves common ambiguity and produces reliable outcomes |
| L4 | Advanced | Designs approaches, governs quality and guides others through complex work |
| L5 | Authority | Shapes enterprise standards, strategy and external market practice |

---

## 3. Personas and the end-to-end flow

### 3.1 L&D / Capability team (owns role families)
L&D builds a family in the 6-step builder, matching the HTML reference.

**Step 1: Basics.** Name, code, summary, and which levels are enabled, with their designation bands.

**Step 2: Common skills.** Pick skills from the taxonomy (search by name, alias, area or group). For each skill, set Core or Secondary, and optionally a pick-any-1 group label.

**Step 3: Tracks.** Optional. Add tracks and their skills. The fairness meter shows per-level skill count and points for each track.

**Step 4: Targets.** A grid of skills by enabled levels. The progression check runs live.

**Step 5: Competency variants.** Kept simple. For each competency, toggle "available", tick the enabled tracks, and optionally add overrides, exclusions or extra skills. Most variants need no changes.

**Step 6: Review & submit.** A summary of validation results; then submit each variant to its competency lead.

L&D activates approved variants on an effective date.

### 3.2 Competency Lead (approves own variant)
The lead sees only variants for their competency, shown as the resolved profile per level and track with the differences highlighted. They can approve, or reject with a comment, which returns the variant to Draft. A lead cannot edit the family; they request changes through comments.

### 3.3 People Manager (assigns)
The manager picks, for each direct report:

- Role family (only families with an Active variant for the report's competency);
- Level (prefilled from the designation band);
- Track (only tracks enabled in that variant), plus an optional secondary track;
- an optional **growth role**, a second assignment of type `growth` (next level or another family) that is shown as a stretch path.

The manager sees each person's readiness % and top gaps.

### 3.4 Employee (consumes)
The employee sees their resolved skill list with target, current level and gap, their readiness %, the next level's targets, and any growth role. Self-assessments create `person_skill_level` rows with `source = 'self'`. Manager or assessment results use other sources, and the latest validated value wins (see 4.5).

### 3.5 Lifecycle summary
Variant status moves Draft, then Submitted, then Approved, then Active, then Retired. Rejected sends it back to Draft. A family version is Active when at least one of its variants is Active. Assignments always point at a **variant**, never directly at a family. That way a person's targets are traceable to one approved, versioned definition.

---

## 4. Business rules

### 4.1 Progression (blocking)
Within a family, a skill's target must hold or rise from each enabled level to the next. For example `Junior 2, Mid 3, Senior 3, Lead 4` is valid, and `Mid 3, Senior 2` is a drop. The check applies to:

- base common skills;
- track skills;
- every **resolved** variant, that is, after overrides and extras are applied.

A drop **blocks** submit, approve and activate, and the API returns `422` with the offending skill and levels. Disabled levels are skipped. A target of 0 means "not expected yet" and may only be followed by 0 or a higher value.

### 4.2 Track fairness (warning by default, configurable)
For a family with two or more tracks, at every enabled level each enabled track must have the same number of skills with target > 0 (`n`) and the same total target points (`pts`). This applies to the base family and to each resolved variant, using only its enabled tracks. A breach shows a warning in the builder. A setting, `fairness_mode = 'warn' | 'block'`, stored per tenant, decides whether submit is blocked. The default is `warn`. The seed catalog passes 100% in block mode.

### 4.3 Versioning and effective dates
- A role family row is a **version**: `(code, version)` is unique. Children (levels, tracks, skills, targets, variants) belong to that version.
- Editing an Active family **creates a new Draft version** by deep-copying the family and all its children. The live version stays Active and keeps serving assignments.
- When the new version's variant is activated with `effective_from = D`, the old variant for the same competency gets `effective_to = D` and status Retired on D. Assignments that pointed at the old variant are re-pointed by inserting new assignment rows from D: same level code, same track name. The old rows are closed with `effective_to = D`, so history stays intact.
- Variants carry their own `version` within a family version. Re-approving after an edit increments it.
- Everything is append-only for audit: approvals, rejections and activations write `role_approval_event`.

### 4.4 Validation on save and submit (summary)
- Every skill id exists in the taxonomy and is active.
- A skill appears at most once per family (common or one track). An extra skill may not duplicate a family skill.
- A choice group needs at least 2 options and all of them must be Core. After variant exclusions, at least 2 options remain, or the group collapses to a normal Core skill if only 1 is left (warning).
- A variant has at least one enabled track when the family has tracks.
- Progression (blocking) and fairness (per setting) both pass.

### 4.5 Current level of a person
`person_skill_level` keeps history. For each skill, the **current** value is the latest row by `assessed_on`, with source priority used to break a same-day tie: `assessment` > `manager` > `certification` > `self`. A missing row counts as 0.

### 4.6 Readiness formula
Readiness is computed over **Core** skills of the resolved primary profile at the person's level, with target > 0:

> readiness % = Σ min(current, target) / Σ target × 100

- Secondary skills are excluded, and so are secondary-track skills.
- **Pick any 1:** each choice group counts once, using the option with the highest `min(current, target)`. A tie goes to the lower target, then to the skill id. Over-achievement on one skill never compensates for another skill, because each term is capped at its target.
- A gap is `target − current` where it is positive. Gaps are listed for core and secondary skills, and the readiness figure uses core only.
- Example from the seed catalog (Backend Developer, Application Technology variant, Mid, Python track): 4 common core skills worth 12 points plus 3 Python track skills worth 8 points, so Σtarget = 20. Docker is Secondary, so it is excluded. A person scoring Σmin = 19 (FastAPI at L2 against a target of L3) is **95%** ready.

---

## 5. API contract (REST, JSON)

All endpoints need a bearer token. Role checks are noted against each endpoint. Errors use `{ "error": { "code": "...", "message": "...", "details": [...] } }`.

| Status | When |
|---|---|
| 400 | Malformed request |
| 403 | Persona not allowed |
| 404 | Not found |
| 409 | Version or status conflict |
| 422 | Validation failed: progression, fairness in block mode, or unknown skill |

### GET /api/taxonomy
Query: `q` (search name/alias), `area`, `group`, `page`, `pageSize` (default 50, max 200).
```json
{ "areas": [ { "id": 3, "name": "Programming languages & frameworks",
    "groups": [ { "id": 21, "name": "Data & scripting languages",
      "skills": [ { "id": "PRG-014", "name": "Python programming", "type": "Technical", "aliases": ["Python"] } ] } ] } ],
  "page": 1, "pageSize": 50, "total": 1298 }
```

### GET /api/roles
Query: `status`, `competency`, `q`. Returns the latest version per family code.
```json
{ "items": [ { "id": 101, "code": "RF-BE", "name": "Backend Developer", "version": 2, "status": "Active",
    "levels": ["Junior","Mid","Senior","Lead","Principal"], "tracks": [".NET","Python","Java"],
    "variants": [ { "id": 501, "competency": "Application Technology", "status": "Active", "version": 1 },
                  { "id": 502, "competency": "Microsoft", "status": "Approved", "version": 1 } ] } ] }
```
`GET /api/roles/:id` returns the full definition: levels, tracks, roleSkills with targets per level, and variants with tracks, overrides, extras and exclusions. Its shape is the same as one `role_families[]` entry in `job_roles_catalog.json`.

### POST /api/roles  (L&D)  ·  PUT /api/roles/:id  (L&D)
Body:
```json
{ "code": "RF-BE", "name": "Backend Developer", "summary": "...",
  "levels": [ { "level": "Junior", "designationBand": "Associate / Engineer G1-G2" }, { "level": "Mid" } ],
  "tracks": [ { "name": ".NET" }, { "name": "Python" } ],
  "roleSkills": [ { "skillId": "APP-020", "track": null, "isCore": true, "choiceGroup": null,
                    "targets": { "Junior": 2, "Mid": 3 } } ],
  "variants": [ { "competency": "Microsoft", "enabledTracks": [".NET"],
                  "overrides": [ { "skillId": "APP-020", "level": "Senior", "target": 5 } ],
                  "excludedSkills": [], "extraSkills": [ { "skillId": "CLD-009", "track": ".NET", "isCore": false,
                                                           "targets": { "Senior": 2, "Lead": 3 } } ] } ] }
```
- `POST` creates version 1 in Draft and returns `201` with `{ id, version, validation: { progression: [], fairness: [] } }`.
- `PUT` on a Draft version updates it in place.
- `PUT` on an Active version returns `201` with a **new Draft version** (`version + 1`, deep copy plus changes). The Active version is untouched.
- Optimistic locking: send `If-Match: <version>`. A mismatch returns `409`.

### POST /api/roles/:id/submit  (L&D)
Body: `{ "variantIds": [501, 502], "comment": "..." }`. Runs every validation. On success, the variants move Draft to Submitted, one `role_approval_event` row is written per variant, and the competency leads are notified. The response is `200` with `{ variants: [{ id, status }] }`, or `422` with `details`.

### POST /api/variants/:id/approve  (Competency Lead of that competency)
Body: `{ "decision": "approve" | "reject", "comment": "required when reject" }`. Approve moves Submitted to Approved and stamps `approved_by` / `approved_at`. Reject moves it back to Draft. Both write an event row.

### POST /api/variants/:id/activate  (L&D)
Body: `{ "effectiveFrom": "2027-01-01" }`. The variant must be Approved, and validations are re-run. On success:

- the variant becomes Active and gets `activated_at` and `effective_from`;
- the previous Active variant for the same family code and competency is set to Retired with `effective_to`;
- open assignments are migrated as described in 4.3.

Returns `200` with `{ id, status, effectiveFrom, migratedAssignments }`.

### POST /api/assignments  (People Manager for direct reports, or L&D)
Body:
```json
{ "personId": 9001, "variantId": 501, "level": "Mid", "track": "Python", "secondaryTrack": null,
  "assignmentType": "primary", "effectiveFrom": "2027-01-01" }
```
The rules:

- the variant must be Active;
- the level must be enabled in the family;
- the track must be enabled in the variant (and is required if the family has tracks);
- the secondary track must differ from the track.

A new primary assignment closes the previous open primary assignment at `effectiveFrom`. At most one `growth` assignment can be open at a time. Returns `201` with the assignment.

### GET /api/people/:id/readiness
Query: `asOf` (date, default today), `type` = `primary` (default) or `growth`.
```json
{ "personId": 9001, "asOf": "2027-01-15", "role": "Backend Developer", "competency": "Application Technology",
  "level": "Mid", "track": "Python", "readinessPct": 95.0, "achievedPoints": 19, "targetPoints": 20,
  "skills": [ { "skillId": "PRG-023", "name": "FastAPI", "isCore": true, "choiceGroup": null,
                "target": 3, "current": 2, "gap": 1, "countsForReadiness": true } ],
  "gaps": [ { "skillId": "PRG-023", "name": "FastAPI", "target": 3, "current": 2, "gap": 1 } ] }
```
Visible to the person, their manager chain, L&D and the competency lead.

---

## 6. PostgreSQL schema (DDL)

Target: PostgreSQL 15 or later (uses `UNIQUE NULLS NOT DISTINCT`). All the DDL below parses with the PostgreSQL 17 parser.

Conventions:

- surrogate `bigint` identity keys;
- the taxonomy skill keeps its business id (`PRG-014`) as its primary key, so imports and exports stay readable;
- all times are `timestamptz`;
- level targets are `smallint` from 0 to 5.

```sql
-- ---------- reference ----------
CREATE TABLE person (
    id              bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    employee_code   text NOT NULL UNIQUE,
    full_name       text NOT NULL,
    email           text UNIQUE,
    manager_id      bigint REFERENCES person(id),
    is_active       boolean NOT NULL DEFAULT true
);
COMMENT ON TABLE person IS 'Minimal stand-in; point the FKs at your HR employee table instead if you have one.';

CREATE TABLE taxonomy_area (
    id          bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name        text NOT NULL UNIQUE,
    sort_order  integer NOT NULL DEFAULT 0
);

CREATE TABLE taxonomy_skill_group (
    id          bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    area_id     bigint NOT NULL REFERENCES taxonomy_area(id) ON DELETE RESTRICT,
    name        text NOT NULL,
    sort_order  integer NOT NULL DEFAULT 0,
    CONSTRAINT uq_skill_group UNIQUE (area_id, name)
);
CREATE INDEX ix_skill_group_area ON taxonomy_skill_group(area_id);

CREATE TABLE skill (
    id              varchar(16) PRIMARY KEY,
    skill_group_id  bigint NOT NULL REFERENCES taxonomy_skill_group(id) ON DELETE RESTRICT,
    name            text NOT NULL,
    skill_type      text NOT NULL DEFAULT 'Technical',
    aliases         text[] NOT NULL DEFAULT '{}',
    definition      text,
    is_active       boolean NOT NULL DEFAULT true,
    created_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_skill_id_format CHECK (id ~ '^[A-Z]{3}-[0-9]{3}$'),
    CONSTRAINT uq_skill_name_in_group UNIQUE (skill_group_id, name)
);
CREATE INDEX ix_skill_group ON skill(skill_group_id);
CREATE INDEX ix_skill_name_lower ON skill(lower(name));
CREATE INDEX ix_skill_aliases ON skill USING gin (aliases);

CREATE TABLE competency (
    id              bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    code            varchar(8) NOT NULL UNIQUE,
    name            text NOT NULL UNIQUE,
    lead_person_id  bigint REFERENCES person(id),
    is_active       boolean NOT NULL DEFAULT true
);

-- ---------- role family (one row per version) ----------
CREATE TABLE role_family (
    id              bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    code            varchar(32) NOT NULL,
    version         integer NOT NULL DEFAULT 1,
    name            text NOT NULL,
    summary         text,
    status          text NOT NULL DEFAULT 'Draft',
    supersedes_id   bigint REFERENCES role_family(id),
    effective_from  date,
    effective_to    date,
    created_by      bigint REFERENCES person(id),
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_role_family_version UNIQUE (code, version),
    CONSTRAINT ck_role_family_version CHECK (version >= 1),
    CONSTRAINT ck_role_family_status CHECK (status IN ('Draft','Active','Retired')),
    CONSTRAINT ck_role_family_dates CHECK (effective_to IS NULL OR effective_from IS NULL OR effective_to > effective_from)
);
CREATE UNIQUE INDEX uq_role_family_one_draft ON role_family(code) WHERE status = 'Draft';
CREATE INDEX ix_role_family_status ON role_family(status);

CREATE TABLE role_level (
    id                bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    role_family_id    bigint NOT NULL REFERENCES role_family(id) ON DELETE CASCADE,
    level_code        text NOT NULL,
    rank              smallint NOT NULL,
    designation_band  text,
    CONSTRAINT ck_role_level_code CHECK (level_code IN ('Junior','Mid','Senior','Lead','Principal')),
    CONSTRAINT ck_role_level_rank CHECK (rank BETWEEN 1 AND 5),
    CONSTRAINT uq_role_level_code UNIQUE (role_family_id, level_code),
    CONSTRAINT uq_role_level_rank UNIQUE (role_family_id, rank),
    CONSTRAINT uq_role_level_family UNIQUE (id, role_family_id)
);

CREATE TABLE role_track (
    id              bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    role_family_id  bigint NOT NULL REFERENCES role_family(id) ON DELETE CASCADE,
    name            text NOT NULL,
    sort_order      integer NOT NULL DEFAULT 0,
    CONSTRAINT uq_role_track_name UNIQUE (role_family_id, name),
    CONSTRAINT uq_role_track_family UNIQUE (id, role_family_id)
);

CREATE TABLE role_skill (
    id                  bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    role_family_id      bigint NOT NULL REFERENCES role_family(id) ON DELETE CASCADE,
    skill_id            varchar(16) NOT NULL REFERENCES skill(id) ON DELETE RESTRICT,
    track_id            bigint,
    is_core             boolean NOT NULL DEFAULT true,
    choice_group_label  text,
    sort_order          integer NOT NULL DEFAULT 0,
    CONSTRAINT fk_role_skill_track FOREIGN KEY (track_id, role_family_id)
        REFERENCES role_track(id, role_family_id) ON DELETE CASCADE,
    CONSTRAINT uq_role_skill UNIQUE (role_family_id, skill_id),
    CONSTRAINT uq_role_skill_family UNIQUE (id, role_family_id),
    CONSTRAINT ck_choice_group_common_core CHECK (
        choice_group_label IS NULL OR (track_id IS NULL AND is_core)),
    CONSTRAINT ck_choice_group_label CHECK (choice_group_label IS NULL OR length(btrim(choice_group_label)) > 0)
);
CREATE INDEX ix_role_skill_family ON role_skill(role_family_id);
CREATE INDEX ix_role_skill_track ON role_skill(track_id) WHERE track_id IS NOT NULL;
CREATE INDEX ix_role_skill_skill ON role_skill(skill_id);

CREATE TABLE role_skill_target (
    role_skill_id   bigint NOT NULL REFERENCES role_skill(id) ON DELETE CASCADE,
    role_level_id   bigint NOT NULL REFERENCES role_level(id) ON DELETE CASCADE,
    target_level    smallint NOT NULL,
    CONSTRAINT pk_role_skill_target PRIMARY KEY (role_skill_id, role_level_id),
    CONSTRAINT ck_role_skill_target CHECK (target_level BETWEEN 0 AND 5)
);
CREATE INDEX ix_role_skill_target_level ON role_skill_target(role_level_id);

-- ---------- competency variants (differences only) ----------
CREATE TABLE role_variant (
    id              bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    role_family_id  bigint NOT NULL REFERENCES role_family(id) ON DELETE CASCADE,
    competency_id   bigint NOT NULL REFERENCES competency(id) ON DELETE RESTRICT,
    version         integer NOT NULL DEFAULT 1,
    status          text NOT NULL DEFAULT 'Draft',
    notes           text,
    submitted_at    timestamptz,
    approved_by     bigint REFERENCES person(id),
    approved_at     timestamptz,
    activated_at    timestamptz,
    effective_from  date,
    effective_to    date,
    created_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_role_variant UNIQUE (role_family_id, competency_id, version),
    CONSTRAINT uq_role_variant_family UNIQUE (id, role_family_id),
    CONSTRAINT ck_role_variant_version CHECK (version >= 1),
    CONSTRAINT ck_role_variant_status CHECK (status IN ('Draft','Submitted','Approved','Active','Retired')),
    CONSTRAINT ck_role_variant_approved CHECK (
        status NOT IN ('Approved','Active') OR (approved_by IS NOT NULL AND approved_at IS NOT NULL)),
    CONSTRAINT ck_role_variant_active CHECK (
        status <> 'Active' OR (activated_at IS NOT NULL AND effective_from IS NOT NULL)),
    CONSTRAINT ck_role_variant_dates CHECK (effective_to IS NULL OR effective_from IS NULL OR effective_to > effective_from)
);
CREATE UNIQUE INDEX uq_role_variant_one_active ON role_variant(role_family_id, competency_id) WHERE status = 'Active';
CREATE INDEX ix_role_variant_competency_status ON role_variant(competency_id, status);

CREATE TABLE variant_track (
    variant_id  bigint NOT NULL REFERENCES role_variant(id) ON DELETE CASCADE,
    track_id    bigint NOT NULL REFERENCES role_track(id) ON DELETE CASCADE,
    is_enabled  boolean NOT NULL DEFAULT true,
    CONSTRAINT pk_variant_track PRIMARY KEY (variant_id, track_id)
);
CREATE INDEX ix_variant_track_track ON variant_track(track_id);

CREATE TABLE variant_override (
    id              bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    variant_id      bigint NOT NULL REFERENCES role_variant(id) ON DELETE CASCADE,
    role_skill_id   bigint NOT NULL REFERENCES role_skill(id) ON DELETE CASCADE,
    role_level_id   bigint REFERENCES role_level(id) ON DELETE CASCADE,
    target_level    smallint,
    is_excluded     boolean NOT NULL DEFAULT false,
    CONSTRAINT uq_variant_override UNIQUE NULLS NOT DISTINCT (variant_id, role_skill_id, role_level_id),
    CONSTRAINT ck_variant_override_shape CHECK (
        (is_excluded AND role_level_id IS NULL AND target_level IS NULL)
        OR (NOT is_excluded AND role_level_id IS NOT NULL AND target_level BETWEEN 0 AND 5))
);
CREATE INDEX ix_variant_override_variant ON variant_override(variant_id);
CREATE INDEX ix_variant_override_skill ON variant_override(role_skill_id);

CREATE TABLE variant_extra_skill (
    id              bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    variant_id      bigint NOT NULL REFERENCES role_variant(id) ON DELETE CASCADE,
    skill_id        varchar(16) NOT NULL REFERENCES skill(id) ON DELETE RESTRICT,
    track_id        bigint REFERENCES role_track(id) ON DELETE CASCADE,
    role_level_id   bigint NOT NULL REFERENCES role_level(id) ON DELETE CASCADE,
    target_level    smallint NOT NULL,
    is_core         boolean NOT NULL DEFAULT true,
    CONSTRAINT uq_variant_extra UNIQUE (variant_id, skill_id, role_level_id),
    CONSTRAINT ck_variant_extra_target CHECK (target_level BETWEEN 0 AND 5)
);
CREATE INDEX ix_variant_extra_variant_level ON variant_extra_skill(variant_id, role_level_id);

-- ---------- audit ----------
CREATE TABLE role_approval_event (
    id              bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    role_family_id  bigint NOT NULL REFERENCES role_family(id) ON DELETE CASCADE,
    variant_id      bigint REFERENCES role_variant(id) ON DELETE CASCADE,
    action          text NOT NULL,
    from_status     text,
    to_status       text,
    actor_id        bigint NOT NULL REFERENCES person(id),
    comment         text,
    payload         jsonb,
    acknowledged_by bigint REFERENCES person(id),       -- L&D acknowledged the lead's approve-with-comments note
    acknowledged_at timestamptz,
    created_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_approval_action CHECK (action IN
        ('create','edit','new_version','submit','approve','reject','activate','retire')),
    CONSTRAINT ck_approval_reject_comment CHECK (action <> 'reject' OR coalesce(btrim(comment), '') <> '')
);
CREATE INDEX ix_approval_event_family ON role_approval_event(role_family_id, created_at DESC);
CREATE INDEX ix_approval_event_variant ON role_approval_event(variant_id, created_at DESC);

-- ---------- people ----------
CREATE TABLE employee_role_assignment (
    id                  bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    person_id           bigint NOT NULL REFERENCES person(id) ON DELETE CASCADE,
    variant_id          bigint NOT NULL REFERENCES role_variant(id) ON DELETE RESTRICT,
    role_level_id       bigint NOT NULL REFERENCES role_level(id) ON DELETE RESTRICT,
    track_id            bigint REFERENCES role_track(id) ON DELETE RESTRICT,
    secondary_track_id  bigint REFERENCES role_track(id) ON DELETE RESTRICT,
    assignment_type     text NOT NULL DEFAULT 'primary',
    effective_from      date NOT NULL,
    effective_to        date,
    assigned_by         bigint REFERENCES person(id),
    created_at          timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_assignment_type CHECK (assignment_type IN ('primary','growth')),
    CONSTRAINT ck_assignment_dates CHECK (effective_to IS NULL OR effective_to > effective_from),
    CONSTRAINT ck_assignment_secondary CHECK (
        secondary_track_id IS NULL OR (track_id IS NOT NULL AND secondary_track_id <> track_id))
);
CREATE UNIQUE INDEX uq_assignment_open_per_type
    ON employee_role_assignment(person_id, assignment_type) WHERE effective_to IS NULL;
CREATE INDEX ix_assignment_person_dates ON employee_role_assignment(person_id, effective_from, effective_to);
CREATE INDEX ix_assignment_variant ON employee_role_assignment(variant_id);

CREATE TABLE person_skill_level (
    id              bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    person_id       bigint NOT NULL REFERENCES person(id) ON DELETE CASCADE,
    skill_id        varchar(16) NOT NULL REFERENCES skill(id) ON DELETE RESTRICT,
    current_level   smallint NOT NULL,
    source          text NOT NULL,
    assessed_on     date NOT NULL,
    assessed_by     bigint REFERENCES person(id),
    evidence_url    text,
    created_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_person_skill_level CHECK (current_level BETWEEN 0 AND 5),
    CONSTRAINT ck_person_skill_source CHECK (source IN ('self','manager','assessment','certification')),
    CONSTRAINT uq_person_skill_level UNIQUE (person_id, skill_id, assessed_on, source)
);
CREATE INDEX ix_person_skill_latest ON person_skill_level(person_id, skill_id, assessed_on DESC);
```

### 6.1 Integrity rules the application enforces
Some rules cross tables, so plain CHECKs cannot express them. Enforce these in the service layer, or in triggers if preferred.

- `role_skill_target.role_level_id`, `variant_override.role_level_id` and `variant_extra_skill.role_level_id` must belong to the same family as the skill or variant. The composite unique keys `uq_role_level_family`, `uq_role_skill_family` and `uq_role_variant_family` exist so these can be turned into composite FKs if you add a `role_family_id` column to the child rows.
- `variant_track` and `variant_extra_skill.track_id` must reference tracks of the variant's family. A variant has one `variant_track` row per family track.
- The assignment's `role_level_id`, `track_id` and `secondary_track_id` must belong to the variant's family, and `track_id` must be enabled in `variant_track`.
- Progression and fairness (section 4) are checked on submit, approve and activate.
- Status transitions follow 3.5, and each transition inserts a `role_approval_event` row in the same transaction.

### 6.1a Activation and notification tables (Activation centre)
Approval and activation are separate steps. The lead approves the content; L&D decides when it goes live and who is told. The Activation centre needs two more tables. They sit beside `role_variant`. They do not store assignment progress: manager-side assignment is a later piece.

```sql
CREATE TABLE variant_activation (
    id              bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    batch_id        text        NOT NULL,                 -- one id per "Activate" click, shared by a bulk selection and its single notification
    variant_id      bigint      NOT NULL REFERENCES role_variant(id),
    go_live_at      date        NOT NULL,                 -- today for "activate now", a future date when scheduled
    status          text        NOT NULL DEFAULT 'scheduled', -- scheduled | live | cancelled
    notify_scope    text        NOT NULL DEFAULT 'competency_managers', -- competency_managers | none
    note            text,                                  -- optional L&D note, included in the notification
    activated_by    bigint      NOT NULL REFERENCES person(id),
    created_at      timestamptz NOT NULL DEFAULT now(),
    cancelled_at    timestamptz,
    CONSTRAINT ck_activation_status CHECK (status IN ('scheduled','live','cancelled')),
    CONSTRAINT ck_activation_scope  CHECK (notify_scope IN ('competency_managers','none'))
);
-- at most one open (scheduled or live) activation per variant
CREATE UNIQUE INDEX uq_activation_open ON variant_activation(variant_id) WHERE status IN ('scheduled','live');

CREATE TABLE notification (
    id              bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    activation_id   bigint      NOT NULL REFERENCES variant_activation(id),
    recipient_id    bigint      NOT NULL REFERENCES person(id),  -- a people manager of employees tagged to the competency
    kind            text        NOT NULL DEFAULT 'benchmark_live',
    subject         text        NOT NULL,
    body            text        NOT NULL,                        -- includes the L&D note when present
    status          text        NOT NULL DEFAULT 'queued',       -- queued | sent | failed
    send_at         timestamptz NOT NULL,                        -- the go-live date for scheduled activations
    sent_at         timestamptz,
    CONSTRAINT ck_notification_status CHECK (status IN ('queued','sent','failed'))
);
CREATE INDEX ix_notification_queue ON notification(status, send_at);
```

Rules:

- **Audience.** Each employee is tagged to exactly one competency. The audience is the distinct people managers of the employees tagged to the variant's competency. A bulk activation across several competencies creates one notification per manager per batch, listing every version that applies to their team.
- **Go-live.** Activating with today's date sets the variant Active at once and retires the version it replaces. A future date writes a `scheduled` row; a nightly job makes it `live`, retires the replaced version and releases the queued notifications. Cancelling sets `cancelled`, and the variant returns to the "ready" list. Rescheduling updates `go_live_at` and `send_at`.
- **Pre-activation checks** (`GET /api/variants/:id/activation-checks`). Blocking: every enabled level has targets and progression passes; every skill is still active in the taxonomy (not retired or merged); at least one track is enabled when the role uses tracks; every designation maps to a level. Warning: the lead's approve-with-comments notes are not yet acknowledged (`role_approval_event.acknowledged_by/at`); skills with no assessment or training linked. Blocking checks are re-run inside `POST /api/activations` and the call fails with `409` if any fail.
- **Retire** (`POST /api/variants/:id/retire`). Sets the variant Retired with `effective_to`. No new assignments are made against it, and people who currently hold it are flagged to their managers for reassignment.
- **Impact preview** for a revision (employees on the older version, average readiness before and after) is computed from the readiness query in section 8 against the new targets. It is an estimate and is not stored.

### 6.1b People manager view (My team)
The manager page needs a few more fields and tables. Learning plans (trainings, assessments, yearly goals) are parked and not modelled here.

```sql
-- every employee is pre-tagged to exactly one competency
ALTER TABLE person
    ADD COLUMN competency_id bigint REFERENCES competency(id),
    ADD COLUMN designation   text;

-- team membership history: who managed a person, and when. There is no HR joining date,
-- so "added to your team on" = from_date of the person's current (open) membership.
CREATE TABLE person_team_membership (
    id          bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    person_id   bigint NOT NULL REFERENCES person(id) ON DELETE CASCADE,
    manager_id  bigint NOT NULL REFERENCES person(id),
    from_date   date NOT NULL,
    to_date     date,
    CONSTRAINT ck_team_membership_dates CHECK (to_date IS NULL OR to_date >= from_date)
);
CREATE UNIQUE INDEX uq_team_membership_open ON person_team_membership(person_id) WHERE to_date IS NULL;
CREATE INDEX ix_team_membership_manager ON person_team_membership(manager_id, to_date);

-- skill profile status (an assignment needs status = 'done')
CREATE TABLE skill_profile (
    person_id        bigint PRIMARY KEY REFERENCES person(id) ON DELETE CASCADE,
    status           text NOT NULL DEFAULT 'not_started',
    completed_at     timestamptz,
    last_reminder_at timestamptz,
    CONSTRAINT ck_skill_profile_status CHECK (status IN ('not_started','in_progress','done'))
);

-- current profile per skill: self rating + manager confirmation or adjustment
CREATE TABLE employee_skill (
    person_id       bigint NOT NULL REFERENCES person(id) ON DELETE CASCADE,
    skill_id        varchar(16) NOT NULL REFERENCES skill(id) ON DELETE RESTRICT,
    self_level      smallint NOT NULL,
    manager_level   smallint,
    status          text NOT NULL DEFAULT 'pending',
    adjusted_reason text,
    reviewed_by     bigint REFERENCES person(id),
    reviewed_at     timestamptz,
    PRIMARY KEY (person_id, skill_id),
    CONSTRAINT ck_employee_skill_levels CHECK (self_level BETWEEN 0 AND 5 AND (manager_level IS NULL OR manager_level BETWEEN 0 AND 5)),
    CONSTRAINT ck_employee_skill_status CHECK (status IN ('pending','confirmed','adjusted')),
    CONSTRAINT ck_employee_skill_review CHECK (status = 'pending' OR (manager_level IS NOT NULL AND reviewed_by IS NOT NULL)),
    CONSTRAINT ck_employee_skill_reason CHECK (status <> 'adjusted' OR coalesce(btrim(adjusted_reason), '') <> '')
);

-- assignments: provisional pre-selection, change reason, why it ended, last version the manager reviewed
ALTER TABLE employee_role_assignment
    ADD COLUMN is_provisional  boolean NOT NULL DEFAULT false,
    ADD COLUMN change_reason   text,
    ADD COLUMN end_reason      text,
    ADD COLUMN seen_variant_id bigint REFERENCES role_variant(id),
    ADD CONSTRAINT ck_assignment_end_reason CHECK (end_reason IS NULL OR end_reason IN ('changed','moved_out','role_retired'));
CREATE UNIQUE INDEX uq_assignment_open_primary ON employee_role_assignment(person_id)
    WHERE assignment_type = 'primary' AND effective_to IS NULL;

-- "Flag missing role": a note from a manager to the competency lead
CREATE TABLE missing_role_flag (
    id              bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    person_id       bigint NOT NULL REFERENCES person(id) ON DELETE CASCADE,
    competency_id   bigint NOT NULL REFERENCES competency(id),
    raised_by       bigint NOT NULL REFERENCES person(id),
    text            text NOT NULL,
    status          text NOT NULL DEFAULT 'open',
    created_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_missing_role_text CHECK (btrim(text) <> ''),
    CONSTRAINT ck_missing_role_status CHECK (status IN ('open','acknowledged','closed'))
);
```

Rules:

- **Roles a manager can use.** Only ACTIVE variants of the person's competency (`person.competency_id`).
- **Profile first.** Manager assign needs a built skill profile (`skill_profile.status = 'done'` and at least one `employee_skill` row); until then, only profile reminders. Primary assignments start in `workflow_status = 'pending_employee'` and become official after the employee approves (`approved`). Growth assignments skip employee approval and insert as `approved`.
- **Current level.** For readiness, the current level is `employee_skill.manager_level` when the manager has confirmed or adjusted it, otherwise `self_level`. Each confirm or adjust also writes a `person_skill_level` row (source `manager`), so history is kept. An adjustment needs a reason, which the employee can see.
- **Level suggestion.** The level is suggested from the designation through the designation bands in the Levels table (sample: Associate Consultant → Junior, Consultant → Mid, Senior Consultant → Senior, Lead Consultant → Lead, Principal Consultant → Principal). When the role does not use that level, the nearest level is offered.
- **New versions.** Activation moves open assignments to the new variant (4.3). The page shows "Changed: vN live" while `seen_variant_id` is older than the live variant, and "Got it" updates it.
- **Team membership.** `person_team_membership` records each period a person was under a manager (`from_date`, `to_date`; `to_date` NULL = current, at most one open row per person). When a person moves to another manager, the open row is closed and a new one opened. `added_to_team_on` for the manager pages is the `from_date` of the open row; it is derived, not stored (it could be exposed as a view column).
- **Yet-to-be-mapped tags** are derived, not stored, and there are no "New joiner" or "Moved in" tags (no HR joining data is available, and where a person came from is not shown):
  - **Role retired**: the last assignment ended with `end_reason = 'role_retired'`.
  - **Profile pending**: `skill_profile.status <> 'done'`.
  - **Overdue**: unmapped and more than 30 days since `added_to_team_on` (the `from_date` of the open membership).
  - Every unmapped person shows "Added to your team on <added_to_team_on>".
- **Remove assignment** sets `effective_to` and `end_reason = 'moved_out'`. A **missing-role flag** is a note to the competency lead, who can turn it into a profile request.

### 6.2 Loading the seed catalog
`job_roles_catalog.json` maps one-to-one onto these tables:

| JSON | Table |
|---|---|
| `role_families[]` | `role_family` (version 1, Draft) |
| `levels[]` | `role_level` |
| `tracks[]` | `role_track` |
| `role_skills[]` | `role_skill`, with `targets` going to `role_skill_target` |
| `variants[]` | `role_variant` (status Draft) |
| `enabled_tracks` | `variant_track` (`is_enabled = true`) |
| `disabled_tracks` | `variant_track` (`is_enabled = false`) |
| `overrides[]` | `variant_override` |
| `excluded_skills[]` | `variant_override` (`is_excluded = true`) |
| `extra_skills[]` | `variant_extra_skill`, one row per level |

Load the taxonomy (`taxonomy_area`, `taxonomy_skill_group`, `skill`) from `taxonomy_v5.csv` first.

---

## 7. Query 1: resolve an employee's effective skill list and targets

Parameters: `$1` = person_id, `$2` = as-of date, `$3` = assignment type (`'primary'` or `'growth'`). The query returns every resolved skill with its target at the person's level. Rows from the secondary track are flagged and are not counted for readiness.

```sql
WITH asg AS (
    SELECT a.person_id, a.variant_id, a.role_level_id, a.track_id, a.secondary_track_id,
           v.role_family_id
    FROM employee_role_assignment a
    JOIN role_variant v ON v.id = a.variant_id
    WHERE a.person_id = $1
      AND a.assignment_type = $3
      AND a.effective_from <= $2
      AND (a.effective_to IS NULL OR a.effective_to > $2)
    ORDER BY a.effective_from DESC
    LIMIT 1
),
base AS (
    SELECT rs.id AS role_skill_id, rs.skill_id, rs.track_id, rs.is_core, rs.choice_group_label,
           rst.target_level,
           (rs.track_id IS NOT NULL AND rs.track_id IS NOT DISTINCT FROM asg.secondary_track_id) AS from_secondary_track
    FROM asg
    JOIN role_skill rs        ON rs.role_family_id = asg.role_family_id
    JOIN role_skill_target rst ON rst.role_skill_id = rs.id AND rst.role_level_id = asg.role_level_id
    WHERE (
            rs.track_id IS NULL
         OR (rs.track_id IN (asg.track_id, asg.secondary_track_id)
             AND EXISTS (SELECT 1 FROM variant_track vt
                         WHERE vt.variant_id = asg.variant_id
                           AND vt.track_id = rs.track_id
                           AND vt.is_enabled))
          )
      AND NOT EXISTS (SELECT 1 FROM variant_override x
                      WHERE x.variant_id = asg.variant_id
                        AND x.role_skill_id = rs.id
                        AND x.is_excluded)
),
resolved AS (
    SELECT b.skill_id, b.track_id, b.is_core, b.choice_group_label,
           COALESCE(o.target_level, b.target_level) AS target_level,
           b.from_secondary_track,
           CASE WHEN o.id IS NULL THEN 'role' ELSE 'variant_override' END AS target_source
    FROM base b
    CROSS JOIN asg
    LEFT JOIN variant_override o
           ON o.variant_id = asg.variant_id
          AND o.role_skill_id = b.role_skill_id
          AND o.role_level_id = asg.role_level_id
          AND NOT o.is_excluded
    UNION ALL
    SELECT e.skill_id, e.track_id, e.is_core, NULL::text, e.target_level,
           (e.track_id IS NOT NULL AND e.track_id IS NOT DISTINCT FROM asg.secondary_track_id),
           'variant_extra'
    FROM asg
    JOIN variant_extra_skill e
      ON e.variant_id = asg.variant_id
     AND e.role_level_id = asg.role_level_id
    WHERE e.track_id IS NULL
       OR (e.track_id IN (asg.track_id, asg.secondary_track_id)
           AND EXISTS (SELECT 1 FROM variant_track vt
                       WHERE vt.variant_id = asg.variant_id
                         AND vt.track_id = e.track_id
                         AND vt.is_enabled))
)
SELECT r.skill_id, s.name AS skill, g.name AS skill_group, ar.name AS technology_area,
       t.name AS track, r.is_core, r.choice_group_label, r.target_level,
       r.target_source, r.from_secondary_track
FROM resolved r
JOIN skill s                 ON s.id = r.skill_id
JOIN taxonomy_skill_group g  ON g.id = s.skill_group_id
JOIN taxonomy_area ar        ON ar.id = g.area_id
LEFT JOIN role_track t       ON t.id = r.track_id
WHERE r.target_level > 0
ORDER BY r.from_secondary_track, r.is_core DESC, r.choice_group_label NULLS FIRST, t.name NULLS FIRST, s.name;
```

## 8. Query 2: readiness % and gaps

The parameters are the same as Query 1. The query returns one row containing:

- `readiness_pct`, `achieved_points` and `target_points`, computed over Core skills of the primary profile, with each pick-any-1 group counted once through its best option;
- a `gaps` JSON array covering core and secondary skills, and the primary and secondary track, ordered by gap size.

```sql
WITH asg AS (
    SELECT a.person_id, a.variant_id, a.role_level_id, a.track_id, a.secondary_track_id,
           v.role_family_id
    FROM employee_role_assignment a
    JOIN role_variant v ON v.id = a.variant_id
    WHERE a.person_id = $1
      AND a.assignment_type = $3
      AND a.effective_from <= $2
      AND (a.effective_to IS NULL OR a.effective_to > $2)
    ORDER BY a.effective_from DESC
    LIMIT 1
),
base AS (
    SELECT rs.id AS role_skill_id, rs.skill_id, rs.track_id, rs.is_core, rs.choice_group_label,
           rst.target_level,
           (rs.track_id IS NOT NULL AND rs.track_id IS NOT DISTINCT FROM asg.secondary_track_id) AS from_secondary_track
    FROM asg
    JOIN role_skill rs         ON rs.role_family_id = asg.role_family_id
    JOIN role_skill_target rst ON rst.role_skill_id = rs.id AND rst.role_level_id = asg.role_level_id
    WHERE (
            rs.track_id IS NULL
         OR (rs.track_id IN (asg.track_id, asg.secondary_track_id)
             AND EXISTS (SELECT 1 FROM variant_track vt
                         WHERE vt.variant_id = asg.variant_id
                           AND vt.track_id = rs.track_id
                           AND vt.is_enabled))
          )
      AND NOT EXISTS (SELECT 1 FROM variant_override x
                      WHERE x.variant_id = asg.variant_id
                        AND x.role_skill_id = rs.id
                        AND x.is_excluded)
),
resolved AS (
    SELECT b.skill_id, b.is_core, b.choice_group_label,
           COALESCE(o.target_level, b.target_level) AS target_level,
           b.from_secondary_track
    FROM base b
    CROSS JOIN asg
    LEFT JOIN variant_override o
           ON o.variant_id = asg.variant_id
          AND o.role_skill_id = b.role_skill_id
          AND o.role_level_id = asg.role_level_id
          AND NOT o.is_excluded
    UNION ALL
    SELECT e.skill_id, e.is_core, NULL::text, e.target_level,
           (e.track_id IS NOT NULL AND e.track_id IS NOT DISTINCT FROM asg.secondary_track_id)
    FROM asg
    JOIN variant_extra_skill e
      ON e.variant_id = asg.variant_id
     AND e.role_level_id = asg.role_level_id
    WHERE e.track_id IS NULL
       OR (e.track_id IN (asg.track_id, asg.secondary_track_id)
           AND EXISTS (SELECT 1 FROM variant_track vt
                       WHERE vt.variant_id = asg.variant_id
                         AND vt.track_id = e.track_id
                         AND vt.is_enabled))
),
current_level AS (
    SELECT DISTINCT ON (psl.skill_id) psl.skill_id, psl.current_level
    FROM person_skill_level psl
    WHERE psl.person_id = $1
      AND psl.assessed_on <= $2
    ORDER BY psl.skill_id, psl.assessed_on DESC,
             CASE psl.source WHEN 'assessment' THEN 1 WHEN 'manager' THEN 2
                             WHEN 'certification' THEN 3 ELSE 4 END
),
scored AS (
    SELECT r.*, COALESCE(c.current_level, 0) AS current_level,
           LEAST(COALESCE(c.current_level, 0), r.target_level) AS achieved
    FROM resolved r
    LEFT JOIN current_level c ON c.skill_id = r.skill_id
    WHERE r.target_level > 0
),
ranked AS (
    SELECT s.*,
           CASE WHEN s.choice_group_label IS NULL THEN 1
                ELSE ROW_NUMBER() OVER (PARTITION BY s.choice_group_label
                                        ORDER BY s.achieved DESC, s.target_level ASC, s.skill_id)
           END AS pick_rank
    FROM scored s
    WHERE s.is_core AND NOT s.from_secondary_track
),
counted AS (
    SELECT * FROM ranked WHERE pick_rank = 1
),
summary AS (
    SELECT COALESCE(SUM(achieved), 0)     AS achieved_points,
           COALESCE(SUM(target_level), 0) AS target_points,
           ROUND(100.0 * SUM(achieved) / NULLIF(SUM(target_level), 0), 1) AS readiness_pct
    FROM counted
),
gaps AS (
    SELECT jsonb_agg(jsonb_build_object(
               'skill_id', s.skill_id, 'skill', k.name,
               'is_core', s.is_core, 'choice_group', s.choice_group_label,
               'secondary_track', s.from_secondary_track,
               'target', s.target_level, 'current', s.current_level,
               'gap', s.target_level - s.current_level)
           ORDER BY (s.target_level - s.current_level) DESC, s.is_core DESC, k.name) AS gaps
    FROM scored s
    JOIN skill k ON k.id = s.skill_id
    WHERE s.current_level < s.target_level
      AND (s.choice_group_label IS NULL
           OR s.skill_id IN (SELECT skill_id FROM counted WHERE choice_group_label IS NOT NULL))
)
SELECT $1::bigint AS person_id, $2::date AS as_of,
       su.readiness_pct, su.achieved_points, su.target_points,
       COALESCE(g.gaps, '[]'::jsonb) AS gaps
FROM summary su CROSS JOIN gaps g;
```

Notes:

- For a pick-any-1 group, only the chosen (best) option is reported as a gap. The other options are alternatives, not gaps.
- Readiness for the growth role uses the same query with `$3 = 'growth'`.
- For team dashboards, wrap the CTE chain in a SQL function `resolve_person_skills(person_id, as_of, type)` and call it per person, or turn `asg` into a set over all of a manager's reports and add `person_id` to every partition and join.
- Useful indexes already exist: `ix_assignment_person_dates`, `ix_person_skill_latest`, `pk_role_skill_target` and `ix_variant_override_variant`.

---

## 9. Seed catalog summary (job_roles_catalog.*)

There are 24 role families, built only from verified `taxonomy_v5` skill ids. Every variant starts as **Draft v1** so that L&D and the competency leads review it before activation.

| Code | Role family | Levels | Tracks / pick-any-1 | Competency variants |
|---|---|---|---|---|
| RF-DE | Data Engineer | Junior–Principal | Pick 1 cloud data platform | Data & Analytics, Application Technology, Microsoft |
| RF-BI | Power BI / BI Developer | Junior–Lead | none | Data & Analytics, Microsoft |
| RF-DA | Data Analyst | Junior–Lead | Pick 1 BI tool | Data & Analytics |
| RF-DS | Data Scientist | Junior–Lead | none | Data & Analytics, Emerging Technology |
| RF-DAR | Data Architect | Senior–Principal | none | Data & Analytics |
| RF-DGQ | Data Governance & Quality Specialist | Junior–Lead | Pick 1 data catalog | Data & Analytics |
| RF-PPD | Power Platform Developer | Junior–Lead | none | Microsoft |
| RF-D365 | Dynamics 365 Consultant | Junior–Lead | Customer Engagement / Finance & Operations | Microsoft |
| RF-M365 | Microsoft 365 & Copilot Specialist | Junior–Lead | none | Microsoft |
| RF-MSI | Microsoft Security & Identity Engineer | Junior–Lead | none | Microsoft, Application Technology |
| RF-BE | Backend Developer | Junior–Principal | .NET / Python / Java | Application Technology (all), Microsoft (.NET) |
| RF-FE | Frontend Developer | Junior–Lead | React / Angular | Application Technology |
| RF-MOB | Mobile App Developer | Junior–Lead | iOS / Android / Cross-platform | Application Technology |
| RF-CE | Cloud Engineer | Junior–Principal | AWS / Azure / Google Cloud | Application Technology (all), Microsoft (Azure) |
| RF-DEVOPS | DevOps / Site Reliability Engineer | Junior–Lead | Pick 1 CI/CD platform | Application Technology |
| RF-QA | QA & Test Automation Engineer | Junior–Lead | Pick 1 UI automation tool | Application Technology |
| RF-SA | Solution Architect | Senior–Principal | none | Application Technology, Microsoft |
| RF-SEC | Cybersecurity Engineer | Junior–Lead | Pick 1 SIEM platform | Application Technology |
| RF-EAD | Enterprise Applications Developer | Junior–Lead | SAP / Salesforce / ServiceNow | Application Technology |
| RF-GENAI | Generative AI / LLM Engineer | Junior–Principal | Pick 1 LLM platform | Emerging Technology, Data & Analytics |
| RF-AGENT | Agentic AI Engineer | Junior–Lead | Pick 1 agent framework | Emerging Technology |
| RF-MLOPS | MLOps Engineer | Junior–Lead | Pick 1 ML platform | Emerging Technology, Data & Analytics |
| RF-AIGOV | AI Governance & Responsible AI Specialist | Mid–Lead | none | Emerging Technology, Data & Analytics |
| RF-RPA | Intelligent Automation / RPA Engineer | Junior–Lead | UiPath / Automation Anywhere / Power Automate | Emerging Technology (all), Application Technology (UiPath, Power Automate) |

Design decisions taken while building the catalog:

- **Analytics Engineer** was folded into Data Engineer to keep the catalog at 24 families. Re-add it from `build_roles_catalog.py` if needed.
- **Full-stack Developer** is covered by assigning Backend as primary and Frontend as the growth role.
- **Frontend tracks** have one skill each (React vs Angular), because the taxonomy has no RxJS or NgRx skills. They are still fair.
- **Mobile tracks** have two skills each.

### CSV record types (job_roles_catalog.csv)

| record_type | Meaning |
|---|---|
| `base_skill` | A common skill of the family. A non-empty `choice_group` marks a pick-any-1 option. |
| `track_skill` | A skill that belongs to the named `track`. |
| `variant_config` | One row per competency variant. `enabled_tracks` lists the enabled tracks; `notes` holds the version, status and intent. |
| `variant_override` | A difference stored by a variant. There are three kinds, told apart by `notes`: a target override (one level column filled), `EXCLUDED:` (skill removed), and `EXTRA:` (skill added, with full targets). |

In the target columns:

- `L1`–`L5` is the target;
- `-` means "not expected yet" (0);
- a blank cell means the level is not enabled for that family.

The file is UTF-8 with a BOM, so Excel opens it correctly.
