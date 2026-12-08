# Decisions

Status of ADR-004 is **Deferred** in time, not dropped. ADR-011, ADR-012, ADR-013, ADR-014, and ADR-015 are **Accepted** as of 9 November 2026. Every other ADR below is **Proposed**. Accepting one is a human decision. Implementation should follow accepted ADRs only.

## ADR-001 — Regional data planes, global reference data

**Context.** The organization employs people in more than one data-protection regime. Assessment responses and evidence files are personal data. Taxonomy and published benchmarks are organizational reference data with little or no personal content.

**Decision.** Each residency zone runs its own web, API, assessment, worker, and databases for the people assigned to that zone. Published taxonomy versions and published benchmark versions replicate in as read-only reference data. Drafts stay in the authoring zone. Cross-zone dashboards use aggregates. Raw responses and evidence bytes stay where they were written.

**Consequences.** Operational cost scales with the number of zones. A global “open the person record” feature needs an explicit legal basis and a designed read path. Benchmark publication is asynchronous across zones.

**Revisit when.** Legal advice shows one zone is sufficient for every employing entity, or when a zone’s population is too small to justify a full plane and a supervised remote-read model is approved instead.

## ADR-002 — The core API is a modular monolith

**Context.** Taxonomy, profiles, benchmarks, attestation, and activation are one consistency boundary. A competency lead’s seal and the published version it seals must commit together. Assessment sittings and learning progress are a different runtime: they talk to learners in bursts and to external learning platforms.

**Decision.** One deployable, `skillhorizon-api`, with modules and a shared database, for the standard and for admission. Separate deployables are `skillhorizon-learning` (assessment, progress, external connectors) and the worker.

**Consequences.** Teams working on different modules share a release train. A bad deploy affects the whole core. That is accepted in exchange for transactional seals and simpler residency.

**Revisit when.** A module has a measured scale or compliance need that the monolith cannot meet without hurting the others. The first candidate would be readiness projection, and only if it threatens the transactional path.

## ADR-003 — The item bank stays in its own database

**Context.** The item bank and response transcripts are more sensitive than benchmark text and more sensitive than a completion message from an external learning site. The scoring path must stay free of admin edits.

**Decision.** Inside `skillhorizon-learning`, assessment has its own database, backups, and audit. Progress, including external assignment ids and completions, has a separate database. The core API authorizes a sitting and later stores the sealed result. It does not store raw responses. Appeals supersede a result. They do not mutate it.

**Consequences.** Two databases inside the learning service, plus the domain database. Sitting tokens must be designed carefully. An external connector can fail or be replaced without opening the item bank. Reporting that wants item statistics is an assessment-side product, not a SQL join from the domain database.

**Revisit when.** A formal ruling says responses must live in the same controlled record as the development path. Even then, item-bank tables stay in their own database.

## ADR-004 — Mira is later, and she is required

**Status.** Deferred in time. Not dropped.

**Context.** The employee workspace is a conversational assessment. Mira conducts the sitting and the coaching chat. That experience is built in a later session, after the framework and the system of record exist. Pack summaries for other personas can use the same assistant. Mira still must not become an unsupervised writer of career records.

**Decision.** Mira is part of the product, and she is not part of the first framework build. There is no assistant in the first shell. She gets no write privilege on benchmarks, seals, grants, or validations. The learning service records the sealed result of a sitting she conducts. A human action remains the core API command for publish, seal, and approval. Item text stays out of any general retrieval corpus.

**Consequences.** The first build leaves a service boundary where the employee conversation will sit. Gap explanation in the early slices is plain product copy. The later session adds Mira without giving her the core database role.

**Revisit when.** The employee conversational assessment is scheduled. Unsupervised writes stay out of scope.

## ADR-005 — HRIS remains the system of record for employment

**Context.** SkillHorizon needs manager, country, legal entity, and employment status for 300,000 people. Maintaining that by hand, or letting it drift from HR, breaks authorization.

**Decision.** The worker projects HR facts into SkillHorizon. SkillHorizon does not originate employment changes. The match key is the HR employee id. Records that cannot be matched are quarantined. Leavers are closed and retained, not deleted on sync.

**Consequences.** Readiness depends on feed quality. A manager relationship that is wrong in HR is wrong here until HR fixes it. Local overrides, if ever allowed, are explicit, audited, and visible as overrides.

**Revisit when.** The organization has no single HRIS and no enterprise employee id. Then the first project is an identity spine, before SkillHorizon workflow.

## ADR-006 — Cohorts are operating groups; rollups are projections

**Context.** The prototype uses one cohort per job profile. That fits a demo practice and collapses at global headcount. Competency leads still need a population view.

**Decision.** A cohort has a bounded membership inside a practice and a country or org unit, with a lead. Profile, practice, country, and org readiness are snapshots computed by the worker. Creating a cohort is not required in order to see a rollup.

**Consequences.** Two concepts to explain in the product, where the prototype had one. Wave targeting uses cohorts or explicit populations, not “everyone on this profile worldwide” unless a zone budget allows that population to be split.

**Revisit when.** Real cohort sizes in pilot are naturally small and L&D insists on a single global container. Even then, the global container is a projection, and the operating cohort stays bounded.

## ADR-007 — Ladders and profiles are configuration

**Context.** Associate, Sr. Associate, Manager, Sr. Manager, and Director are the demo ladder. A 300,000-person organization will have more than one workforce framework, and levels will change.

**Decision.** Workforce frameworks, levels, and job profiles are data. Code does not switch on those five names. Benchmarks attach to profile ids. HR’s framework code maps onto a SkillHorizon framework during sync.

**Consequences.** The first taxonomy project includes a framework import, which the prototype did not need. Screens must render levels from data.

**Revisit when.** A written workforce policy says the whole organization shares one ladder and will not add another. The data model still should not hardcode the names.

## ADR-008 — Readiness is an as-of projection

**Context.** Practice pages in the prototype derive figures from in-memory people. Doing that live across tens of thousands of people will time out and will disagree with itself mid-request.

**Decision.** Readiness snapshots are written by the worker from sealed results, the benchmark version in force, and current membership. Every displayed rollup shows its as-of time. Commands that change a score or a benchmark mark snapshots dirty; they do not recompute a practice inside the user’s request.

**Consequences.** Figures lag the seal or the score by the projection interval. The UI must say so. Debugging “why is this percent wrong” means inspecting the snapshot inputs, not re-running the page query.

**Revisit when.** A measured request path can compute the largest practice inside the latency budget. Person-level pages may compute directly earlier than practice pages. The practice and org pages stay on snapshots until that measurement exists.

## ADR-009 — Authorization is relationship and scope

**Context.** Persona labels in the prototype are a switcher on the profile. In production the same person may hold an employee workspace and a manager workspace, and must not see the rest of the world. Which of those they are working in is a session choice, described in ADR-011.

**Decision.** Every read and command of personal data is checked against HR-derived relationships and explicit SkillHorizon scopes. IdP groups may grant admin or L&D eligibility. They do not list a manager’s team. The employee workspace is granted only when personal skills or learning are assigned. Impersonation is break-glass only and does not deliver assessment items.

**Consequences.** Authorization tests are part of the domain, not a middleware afterthought. The first workforce sync must be good enough to enforce manager scope, or manager features wait. Personal-learning assignment must be explicit, or people who should only operate the system will also be dropped into an employee path.

**Revisit when.** A central entitlements service already exists and can express “manager of this person”, “lead of this practice”, and “has personal learning assigned”, with an audit trail. SkillHorizon would call it rather than reimplement the grant store. The check still happens on every request.

## ADR-011 — One active workspace, chosen only when several are held

**Status.** Accepted.

**Context.** The HTML prototype lets a person select any persona from the profile. That is how a demo walks every role with one login. In the real organization a person is one identity and may still have more than one job to do inside SkillHorizon. A people manager has direct reports to look after, and usually also has their own skills and learning assigned. An L&D operator who has no personal learning assigned has only the L&D job. Showing every persona to every login, or hiding the choice inside a profile menu, teaches the wrong model and makes it easy to act in the wrong role.

**Decision.** After corporate sign-in, SkillHorizon resolves the workspaces this person holds.

- One workspace: open it. No chooser.
- More than one: stop on an entry screen that asks which role they are entering as. The list is only the workspaces they hold. A people manager with personal learning sees “people manager” and “employee”. They do not see L&D, competency lead, or platform admin unless those grants exist too.
- The session stores that one active workspace. Navigation and commands are limited to it. Entering the other role means returning to the entry screen. The HTML profile switcher is not replicated.

**Consequences.** The same person has two sessions worth of work over a day, and the product must make returning to the entry screen obvious. Deep links carry the workspace. A link into the team, opened from a session that is currently the employee workspace, sends them through the entry screen rather than silently switching. Authorization still applies underneath: the chooser cannot grant a workspace, and a crafted request for another workspace is refused.

**Revisit when.** A single person must see their own learning and their direct reports on one screen as a deliberate combined workplace. Until that product decision exists, the workplaces stay separate.

## ADR-010 — Postgres is the transactional store

**Context.** The envelope is millions of skill rows and thousands of profiles, with a strong need for transactional publication and seals, per zone.

**Decision.** Domain Postgres for the core API. Inside the learning service, a separate assessment Postgres and a separate progress Postgres. Redis for ephemeral state. Object storage for files. A queue for the outbox. No analytical warehouse on the request path. No event-sourced primary store.

**Consequences.** Projection design has to be good, because the warehouse will not save a slow page. Operators need Postgres fluency. Cross-zone analytical needs are served by aggregate export.

**Revisit when.** A projection cannot meet the practice-page budget after indexing and snapshot design, or audit volume forces an append-only store outside Postgres. Move the projection or the audit log. Leave the transactional aggregates where they are.

## ADR-012 — Assessment and learning progress are one service, with external connectors

**Status.** Accepted.

**Context.** Learning does not all happen inside SkillHorizon. A step may be a SkillHorizon assessment, or a course on an external platform. Progress has to be recorded in one place either way, and a new external platform has to be added without folding that platform’s content into the core monolith. This is a service boundary, not a new persona workspace.

**Decision.** `skillhorizon-learning` is the service for assessments and learning progress.

- The core API decides the benchmark and who is admitted. It does not store sittings, responses, or step progress.
- The learning service runs SkillHorizon assessments and stores path progress.
- Each step names a provider. One provider is SkillHorizon assessment. Others are external learning platforms, each behind a connector that can assign an activity and accept progress or completion.
- The external platform keeps the course and the player. SkillHorizon keeps the assignment and the progress it was told.
- The item bank stays in its own database inside this service (ADR-003).

**Consequences.** The learner’s path can mix an internal assessment and an external course without a second progress store. The first release can ship with only the internal provider, and the connector port is already there. Core readiness is updated from progress events, so a practice page does not call the external platform.

**Revisit when.** An external platform must become the system of record for SkillHorizon progress. The current decision is the opposite: SkillHorizon records progress, the other site hosts the learning.

## ADR-013 — Territories and integrations are configuration

**Status.** Accepted.

**Context.** The first release brings up a few residency zones together, on the order of three or four. Later territories join one at a time. The same product must also turn an integration on for one zone without rewriting the app, and must leave a capability off in a zone that is not ready for it. Country names, legal-entity maps, and connector endpoints cannot be compiled into the services.

**Decision.** One global control registry holds no personal data. It records zones, which legal entities route to which zone, which connectors are enabled in that zone, and which capabilities are on. Every zone runs the same code and the same schemas.

Adding a territory is the same procedure every time:

1. Provision that zone from the shared infrastructure template: web, API, learning, worker, and the three PostgreSQL databases, plus Redis, storage, and the queue.
2. Register the zone in the control registry, status `provisioning`.
3. Map the legal entities that belong there. An entity with no mapping is refused at sign-in. It is never written into some other zone by default.
4. Subscribe the zone to published taxonomy and benchmark replication.
5. Turn on the HR feed for those entities, then the capabilities and connectors that zone is ready for.
6. Mark the zone `active`.

A new integration of a type the learning service already contains is a configuration row: endpoint, a reference to a secret in that zone’s secret store, and an enabled flag. A brand-new connector type, or a brand-new product service, is one code release shipped to every zone, then switched on per zone. Zones do not run different forks of the product.

**Consequences.** The first zone is built with the template, not as a one-off, so the second and the fifteenth are the same run. The control registry is a small global database and a small global service, one copy, not one per territory. Existing zones keep serving if the registry is briefly down, because each zone caches its own routing and connector config. Publishing a benchmark fans out only to zones marked active.

**Revisit when.** A territory has a legal requirement that forces a different data model, not just different config. That would be a fork, and it should be resisted. A smaller zone that should not bear a full plane is the case already described in ADR-001.

## ADR-014 — One product, deployed into the client’s environment

**Status.** Accepted.

**Context.** The first client is one organization of about 300,000 people. The same product has to be available to later clients. Each client chooses where it runs: AWS, another cloud, or their own data center. The application cannot assume Azure, a particular Kubernetes vendor, or a shared SkillHorizon cloud that holds every client’s people.

**Decision.** SkillHorizon is installed once per client. That installation contains that client’s zones, control registry, and data. Clients do not share a database.

The code depends on open protocols, not on a cloud vendor:

| Need | Protocol the code uses | Supplied by the client’s environment |
|------|------------------------|--------------------------------------|
| System of record | PostgreSQL | Any managed or on-prem Postgres |
| Session and hot sitting state | Redis | Any Redis |
| Evidence and exports | S3-compatible object storage | AWS S3, MinIO, or another S3 API |
| Jobs between services | A queue behind a small interface | RabbitMQ on-prem, or the client’s managed queue |
| Sign-in | OpenID Connect | The client’s identity provider |
| Secrets | Environment variables, or a secret-store interface | Files, Vault, or the client’s secret manager |
| Logs and traces | OpenTelemetry | Whatever collector the client runs |
| Runtime | Containers | Kubernetes anywhere, including on-prem |

Infrastructure templates may exist per environment. They are packaging. They are not branches of the application. A zone is still added by ADR-013 inside that client’s installation.

**Consequences.** The first build runs the same containers locally and in the first client’s chosen environment. Vendor SDKs stay at the edge, behind the protocols above. A second client is a new installation, with its own identity provider, HR feed, and zones. A shared multi-tenant service, where many clients live in one running system, is a different product shape and is not this decision.

**Revisit when.** A client requires a database other than PostgreSQL, or several clients must be hosted together in one installation to make the offer viable. Either case is a new ADR before any code forks.

## ADR-015 — Patterns inside the core API

**Status.** Accepted.

**Context.** The core API is one ASP.NET Core service. Modules have to stay replaceable and configurable, and the service has to run in any client environment. A large pattern catalog would hide the few rules that protect seals, grants, and published benchmarks.

**Decision.** The core follows these patterns, and declines the others named below.

| Pattern | How it is used |
|---------|----------------|
| Modular monolith | One project per bounded context, matching the domain schemas. A module exposes a small public API. Other modules do not reach into its tables |
| Ports and adapters | Only at the edge: identity provider, HR feed, queue, object storage, secret store, clock. The domain calls a port. The host supplies the adapter for that environment |
| One command, one transaction | Each use case is an application service. A seal and the benchmark it publishes commit together. There is no generic repository |
| Separate queries | Readiness and lists read stored snapshots. A command marks a snapshot dirty. It does not recompute a practice inside the request |
| Transactional outbox | The event is written in the same transaction as the change. The worker publishes it |
| Grant policy | Before a command runs, the active role and scope are checked. The screen hiding a button is not the control |
| Composition root | The host registers modules, options from environment variables, and the secret-store adapter. Business switches (territory, connector, capability) come from the control registry |
| Immutable publication | A published benchmark version is an insert. A change is a new version |

The core does not use event sourcing, a generic repository, or a distributed transaction across services. Cross-module work inside the core shares one database transaction. Mira, later, is reached through a port on the learning service, not through a reference from the core domain to a model client.

**Consequences.** A new core module is a new library plus a schema, registered in the host. Environment-specific code stays in adapters. The first framework build creates the host, the module boundaries, the grant check, the outbox, and structured logs, before feature logic.

**Revisit when.** A module must be deployed on its own because its load or trust boundary no longer fits this process. That is a new ADR, not a new pattern inside the monolith.

## ADR-016 — The server decides the score

**Status.** Proposed.

**Context.** Today the sitting sends each choice to the browser with its rank, the browser posts a rank back, and the learning service stores that rank as the measured level without checking it. Anyone can post rank 5. The service also accepts an answer for any item on the skill, not only the item it served, and the sealed level is the rank of one answer. Choices are authored so that the last option is always the top rank. A score that the client can set is not a measurement.

**Decision.**

- The browser sees a choice as an opaque `choiceId` and its label. It never sees a rank, a correct flag, or an item level. It posts the `choiceId`.
- The service records which item it served and when. It accepts an answer only for the item it served last in that sitting, before that item's deadline.
- Items have a kind. `keyed`: one correct choice, and the item has a level. `graded`: each choice carries a rank, kept on the server (the current studio items). `free_text`: marked against the rubric as today.
- Each skill is estimated by a staircase on the server, the same engine as the persona reference (ET-01). It starts from the person's grade, talent group and current project, never from a self-rating. A right answer moves the estimate up and a wrong one down; a free-text answer marked partial moves it down by a third of a step; a graded answer moves it toward the chosen rank. Step sizes shrink: 1.0, 0.7, 0.5, 0.35. The next item is the unserved one nearest the rounded estimate. A skill stops after at least 3 items, once the estimate's band is narrow enough or the configured maximum is reached. The sealed level is the estimate to one decimal, with its band.
- No level is published for a skill when the answers contradict each other: a right answer two or more levels above a wrong one. That skill is sealed as `not measured`, not as a low score. This is the same rule the prototype shows (ET-01).
- Each item has a time limit, and the sitting has a total working-time limit (30 minutes in the reference). A late answer is stored as timed out and counts as wrong.
- A sitting can be interrupted and resumed (AE-12). It resumes from the estimate and band at the pause, with the items already served and the exposure record kept, so none of them can reappear. Time away does not count as working time.
- Free text is marked against the rubric the SME published, and the person sees which rubric bands they met (ET-02). Machine marking ships only with published agreement against human scorers.

**Consequences.** `choice` gains a `choice_id` and a correct flag; `response` stores the `choice_id`, the outcome, and the time taken; `sitting` stores the running estimate, band, working time and pause state; `sealed_proficiency` gains `measured`, `band` and `items_used`. Whether the person sees right or wrong after each answer is open question A7: the reference shows it, and that conflicts with keeping keys on the server. The studio must author keyed items. The sitting API changes shape, so the web client changes in the same slice. Old graded items keep working, and they still cannot leak their rank.

**Revisit when.** Calibrated item statistics exist and the policy owner wants an IRT estimate instead of a staircase. That replaces the estimator, not the rule that the server decides.

## ADR-017 — Question families are served from pre-rendered version pools

**Status.** Proposed.

**Context.** A fixed bank repeats. In a simulation of 5,000 people, 99.9% of the questions people got had already been given to someone else. A question family is one reviewed scenario with branches (which change the deciding fact and the right answer), platforms (Azure, AWS, Google Cloud), and surface slots. The generator renders thousands of distinct versions per family, and in the same simulation 20,000 questions were served with no repeat. From L3 the deciding fact sits behind evidence panels (or commands, in hands-on families) and the person may open only three. The generator and its checker exist in Python, outside this repo.

**Decision.**

- Families are authored and checked in the family format, in a private content repository (ADR-018).
- A build step renders each approved family version into a pool of distinct instances: stem, screen, panels, four choices, the correct choice, branch, platform, and a content hash. Keys are computed and checked offline, by the same code the experts review.
- The learning service imports pools into the assessment database and serves instances. It does not render templates at run time.
- Selection per skill: take a family at the target level that this person has not seen, prefer a facet they have not seen, then the family shown least in the zone. No family is shown in more than 15% of sittings; the ceiling counts wave and rolling-intake sittings together. Then draw an instance of it never served in the zone. A unique constraint on served instances makes a repeat impossible, not unlikely.
- Panels are sent one at a time, only when opened, up to the family's open limit, enforced by the service. Which panels were opened is stored as evidence.
- The probe and its rubric are stored with the instance for a validator. The person does not see them.
- Every family version carries the item record the RFP asks for (IB-05): reference, skill, target level, type, rubric version, author, reviewer, version with change history, and status. A score challenge is answered from that record and the instance served.

**Consequences.** One generator, so no port drifts from the reviewed version. Storage grows with pools: about 6 KB per hands-on instance, so 1,000 instances for each of 40 families on 61 skills is about 15 GB per zone. Pools are sized to expected exposure and topped up before they run out; the service raises an alarm at 80% used. Family statistics (right-answer rate per branch, time, panel opens) become an assessment-side product (ADR-003).

**Revisit when.** Pool storage or refresh becomes the bottleneck. Then the renderer is ported into the service, with golden tests that compare its output to the reference generator per seed.

## ADR-018 — Item bank content never enters the source repository

**Status.** Proposed.

**Context.** This repository is public. Items, families, rendered pools and answer keys are the asset that must not leak (ADR-003, and the scale and security note). Today items are seeded from fixture code in the repo.

**Decision.** Real items, families, pools and keys live only in a private content store and in the assessment database. They reach a zone as a bundle: one archive, a manifest with a hash per file, and the content version. An importer, callable only with the assessment authoring grant, checks the manifest, refuses families that are not approved, and writes an audit row. Tests and local seeds use synthetic families that test the engine and say nothing about any skill.

**Consequences.** A content release is separate from a code release. The fixture items in `ItemFixture.cs` become synthetic. Anyone who can run the importer can change what is served, so the importer is audited like a seal.

**Revisit when.** The repository becomes private and the content owner accepts the bank living next to the code. Even then, keys stay out of logs and out of the browser.

## ADR-019 — Mira says only what the record says

> 3 Dec 2026: the employee assistant is named HALO (Horizon Advisor for Level-up Opportunities). ADR-019 to ADR-023 keep "Mira" as the working name.

**Status.** Proposed.

**Context.** The employee home in the reference prototype is a conversation with Mira. She greets the person, reads back their skills and results, builds their path, closes steps, warns when a date is at risk, and answers questions. Every number she says (a level, a band, a date, a count of questions) is something a person may act on or repeat to a manager. A language model that writes those numbers itself will sometimes write a wrong one, and nobody can tell which.

**Decision.**
- Facts are computed by the server, never by the model. Each turn has a fact sheet: the person's skills, targets, sealed levels, bands, `not measured` areas, path steps, due dates, evidence state and validation state, read from the existing stores.
- The model may word the facts and answer a free question. It may not add a fact. Every number, date and skill name in a reply must appear in that turn's fact sheet. A reply that fails the check is not shown, and Mira says it plainly from the fact sheet instead.
- Mira's tools are read-only and scoped to the signed-in person: my skills, my result, my path, my tasks, my documents. She has no tool that writes, and no tool that reads another person.
- Item text, answer keys, rubrics and other people's records never enter a prompt or a retrieval corpus (ADR-003, ADR-018).
- Text a person or a provider wrote (evidence notes, course titles, uploaded file names) is data inside the prompt, never an instruction.
- Mira says that she suggests and the measurement decides (the prototype's rule card). Nothing she says changes a recorded level.

**Consequences.** Mira can be wrong only in wording, not in numbers. A fact the server cannot compute cannot be said, so new facts need new server work first. Answers are shorter and less chatty than a free model would give. The check rejects some good answers; the fallback is the plain fact.

**Revisit when.** A measured evaluation shows the model never adds a wrong fact across an agreed test set, and a client asks for richer free answers.

## ADR-020 — The conversation is a briefing built from the record

**Status.** Proposed.

**Context.** The prototype plays a scripted story over 94 days: day 1, day 2, day 7, day 20, day 45, day 94. A real person opens the home screen whenever they like. What Mira says must come from what changed for that person, not from a script.

**Decision.**
- Each visit opens with a briefing: what changed since the person's last visit, in a fixed order of importance. The events are the ones the record already holds or will hold: first visit, sitting open or ready to seal, result sealed, an area `not measured`, path built, step due soon, step late, evidence waiting for validation, step validated, measurement date set or at risk.
- Each event becomes a typed message: a short sentence plus a card the web already knows how to draw (skill card, readiness strip, path, step close, hand-off to a page). The sentence comes from a template; with a model connected, the model may reword it under ADR-019.
- Chips are typed actions: open a page, run a step, or ask a fixed question. Fixed questions ("Why these six skills?", "Who sees my result?") are answered from configuration and the person's data, with no model.
- The free-text box is always there. With no model connected, it says that free questions are not switched on in this zone.
- Messages are stored per person in the zone (the progress database), with the fact sheet each was built from. Nothing is replayed from a script.

**Consequences.** Mira works with no model at all: briefing, cards, chips and fixed answers are deterministic and testable. A model adds wording and free answers only. The existing pages stay; the conversation links into them.

**Revisit when.** People ask for a different order or frequency of briefings, measured from use.

## ADR-021 — Mira runs in the learning service, behind a model port

**Status.** Proposed. Amends the Python service in plan 07; ADR-004 still holds.

**Context.** Plan 07 placed Mira in a separate Python service. The briefing, the fact sheet and the step-close flow all read the progress and assessment stores that the learning service already owns. A second service would need the same reads through a new API and a new deployment in every zone.

**Decision.**
- Mira's conversation, briefing and fact sheet live in the learning service, which already holds the person's sitting, path and evidence, and calls core for skills and targets.
- The model is reached through one port (`IAssistantModel`). The default adapter is "not connected". A zone connects a model by configuration, and the model is listed in `audit.model_register` with its purpose before it is used.
- Each call has a timeout, a token budget per person per day, and a metered cost. A model failure falls back to the template sentence.
- Mira still has no database role on benchmarks, seals, grants or validations (ADR-004). The learning service's own writes for her are the transcript and the step-close flow that already exists.

**Consequences.** One less service per zone. Swapping the model provider is an adapter, not a rewrite. If the AI work later needs its own runtime (Python libraries, separate scaling), the port is where it moves out.

**Revisit when.** Open question M2 is answered "separate service", or model work needs libraries .NET does not have.

## ADR-022 — Four measurements, and only one moves the record

**Status.** Proposed.

**Context.** The prototype names four measurements and what each may move: the baseline (all skills, sets the level), the step check (2 questions after a step, moves the working estimate), the midpoint (5 questions on the weak parts, tells the person if they are on track), and the quarterly measurement (5 new questions, moves the recorded level). Today the system has one: the sitting, which seals a level.

**Decision.**
- The recorded level changes only through a sealed sitting: the baseline or the quarterly measurement. Both run on the ADR-016 engine and the ADR-017 pools.
- The step check and the midpoint produce a working estimate. It is stored apart from the recorded level, labelled "working estimate" wherever it is shown, and never sent to core as a proficiency.
- Step checks and midpoints draw from their own pool of check questions, not from the scored pools, so practice never exposes a scored version.
- Finishing a course or uploading evidence moves nothing by itself. Only the check questions move the working estimate.

**Consequences.** Two numbers per skill, and the screen must never mix them up. Check-question pools are a second content stream with their own review. Managers see the recorded level; whether they also see the working estimate is open question M6.

**Revisit when.** The psychometric owner (A3) agrees that check-question results may count toward a recorded level.

## ADR-023 — Facet findings explain a level and never replace it

**Status.** Proposed.

**Context.** The prototype breaks a skill into its parts ("Analytics engineering, in five parts") and builds the path only for the weak parts. Question families already carry a facet. The sealed level today is one estimate per skill.

**Decision.**
- At seal, the learning service also stores, per skill and facet, how many questions were served and how many were right, from the served rows. This is a finding, not a level: it has no band and is never sent to core.
- A facet is called weak only when it had at least two questions and most were wrong. With fewer questions, Mira says the part was not probed enough to judge.
- Path steps carry the facet they close. A path built from a sealed result proposes steps only for weak facets; with no facet findings, it falls back to the skill (slice 04 today).

**Consequences.** Families need enough facet spread per sitting for findings to mean anything, which pushes the stop rule (A3) toward more than three questions per skill. Catalogue items need a facet tag.

**Revisit when.** The psychometric owner approves facet-level estimates with a band.
