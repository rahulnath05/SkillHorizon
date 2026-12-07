# Open questions

These are facts the architecture pack does not contain. Answering one either confirms an ADR or forces a revision. Building past the first workforce projection while the blocking set is open will bake in the wrong zones, the wrong identity key, or the wrong assessment policy.

## Blocking

| # | Question | Why it blocks | ADR it touches |
|---|----------|---------------|----------------|
| B1 | Which legal entities and countries are in the first three or four zones, and which data-residency zones does counsel require for that first wave? | Later territories use the same template (ADR-013). The first wave still chooses the real zone boundaries | ADR-001, ADR-013 |
| B2 | Is there one HRIS and one enterprise employee id for all 300,000 people, including contractors? | Without a match key, manager scope and score attribution are unsafe | ADR-005, ADR-009 |
| B3 | Is there one corporate identity provider, or federation per legal entity? | Session and joiner flow | ADR-009 |
| B4 | Are contractors, interns, and alumni in scope for assessment and retention? | Changes the population, the HR feed, and the retention classes | ADR-005 |
| B5 | What may a manager in one country see about a person employed in another? | Defines the only legal cross-zone personal read | ADR-001, ADR-009 |
| B6 | Is the benchmark global, with documented local exceptions, or can a country publish a stricter bar? | Changes reference-data replication. The prototype’s “market fit” and “tightening” rows assume a global bar plus exceptions | ADR-001, ADR-007 |
| B7 | What is the assessment policy: adaptive or fixed form, proctored or not, how often, and who may see item-level feedback? | Sizes the assessment zone and the feedback product. Cannot be retrofitted quietly onto a leaked item bank | ADR-003 |
| B8 | How long must scores, responses, evidence, and audit be kept, and who approves deletion? | Retention jobs and backup design. A guess here becomes a compliance defect | ADR-003, ADR-010 |

## Needed before L&D workflow build, not before the workforce spine

| # | Question | Why it matters |
|---|----------|----------------|
| W1 | Which practices launch first, and how large is each? | Tests the cohort and projection assumptions against a real population |
| W2 | Who is allowed to draft a benchmark, and is there a second approver besides the competency lead? | Pack workflow. The prototype has L&D submit and the lead seal |
| W3 | What happens to in-flight development paths when a benchmark version is superseded? | Gap calculation and fairness |
| W4 | Which external learning platform is first, and how does it report completion? | The connector port exists either way (ADR-012). This chooses the first adapter and the signal it sends: launch link, progress, completion |
| W5 | Is staffing data required to assign a path, or is job profile enough? | Drops or keeps the staffing feed |
| W6 | Which languages must the employee experience support at launch? | Content model for items and benchmarks. Reference data may stay in a source language longer than the employee UI |

## Needed before any export or admin console

| # | Question | Why it matters |
|---|----------|----------------|
| A1 | Which aggregates may leave the zone for the corporate warehouse? | Export contract. Default in this pack is counts and distributions only |
| A2 | Who can run a person-level export, and is it zone-local only? | High-risk command. Easy to over-grant to “admin” |
| A3 | Is there a works-council or equivalent review per country before manager dashboards go live? | Can stop a country even when the software is ready |

## Explicitly deferred

These are real, and they are not allowed to distract the blocking set.

- Packaging for a specific cloud or for an on-prem cluster. The application itself is cloud-agnostic (ADR-014).
- Visual design system for the production UI. The prototype’s Aptora Grove look is a reference, not a decision.
- Item-writing methodology and psychometric models beyond “sealed result in, gap out.”
- A shared multi-tenant installation where many clients share one running system. Each client gets their own installation (ADR-014).
- Mobile native applications. The web shell is the client until a later decision.
- Mira’s conversational assessment. Required, and scheduled after the framework (ADR-004). She does not gain write access to benchmarks, seals, or approvals.

## Needed before scored assessment goes live (ADR-016 to ADR-018)

| # | Question | Why it matters |
|---|----------|----------------|
| A1 | An AI answered 59 of 60 hands-on L3–L5 versions when it could choose which commands to run. Are L3+ results provisional until a manager or expert validates them, or is the sitting proctored? | Multiple choice alone does not prove L3+ for someone using an AI. This decides whether validation is required before a level counts. It extends B7 |
| A2 | Time limit per item by level, and per sitting | ADR-016 deadlines. Reference sitting is 30 minutes. Proposed per item: 2 min at L1–L2, 5 min at L3, 8 min at L4–L5 |
| A3 | How narrow the band must be before a skill stops, the maximum items per skill, and who signs off the estimator | ADR-016. Reference: at least 3 items, about 8 at most. A psychometric owner should approve it before results are used for decisions |
| A4 | Pool size per family, and how far ahead of exposure to top it up | ADR-017 storage and repeat guarantee |
| A5 | Who may run the content importer, and does a release need a second approver? | ADR-018. The importer changes what is served |
| A6 | Free-text marking is keyword matching today. Is it kept, replaced by expert marking, or dropped for scored sittings? | Keyword marking is easy to game and should not seal a level on its own |
| A7 | The reference sitting shows right or wrong, the correct option, and "the next question moves up" after every answer. Keep that, show it only after the sitting is sealed, or not at all? | Showing the key during the sitting lets people copy keys and read the staircase. With families every version is different, which lowers the cost, but the direction note still tells the person whether they were right. Decides 18.1 and 19.5 |

## Needed before Mira's conversation goes live (ADR-019 to ADR-023)

Each question has a default, so plan 07 can be built before it is answered. The default is what ships until the owner decides.

| # | Question | Why it matters |
|---|----------|----------------|
| M1 | Which language model, from which provider, and may a person's fact sheet leave the zone to reach it? | ADR-001 and ADR-021. The fact sheet is personal data (levels, gaps, dates). Default: no model connected. Briefings, cards, chips and fixed answers work without one. A model is connected per zone only after this is answered, with an in-region endpoint and the model listed in `audit.model_register`<br>**Answered 3 Dec 2026 (for now):** start with OpenAI. The OpenAI API is used for local development with test people only. A client zone uses Azure OpenAI in the client's own subscription and region, so the fact sheet stays in the zone's region; that is the same adapter with a different address and key. A model is still used only when it is listed in `audit.model_register` for the purpose `employee-assistant`. Revisit with a second adapter (Anthropic) for comparison once the evaluation set (07.9) exists |
| M2 | Mira inside the learning service, or a separate service (plan 07 first said Python)? | ADR-021. Default: inside the learning service, behind the model port |
| M3 | One sitting for all areas, or one short sitting per area with its own due date? | The prototype says both: day 1 says "one sitting, all six areas", while the hand-off card and its data assume six sittings landing on different days. Default: one sitting, as built in slice 18. Per-area dates (plan 21.5) wait for this answer |
| M4 | Is the first release plan 07 only (conversation on the data that exists), with plans 21 and 22 after? | Scope. Default: yes |
| M5 | Who can read a person's conversation, and for how long is it kept? | Transcripts hold personal data and may hold things a person would not say to a manager. Default: the person only; kept 12 months; included in their personal export (A2); not visible to the manager or L&D |
| M6 | Does the manager see the working estimate (ADR-022), or only the recorded level? | A manager acting on a practice number is the failure ADR-022 exists to stop. Default: recorded level only |
| M7 | Does the sitting start from grade and current project (the prototype's "where this session starts"), or from the target level? | ADR-016 and A3. Needs grade and project in the workforce feed (plan 21.1) and a psychometric sign-off. Default: target level, as built |
| M8 | May Mira answer questions outside the person's record, such as general career advice or what a course covers? | ADR-019 keeps her to the record. Default: no; she says she can only speak to their record and points to the path |
