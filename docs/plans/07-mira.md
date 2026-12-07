# 07 Mira (now HALO)

> 3 Dec 2026: the assistant is named **HALO**, Horizon Advisor for Level-up Opportunities. The name is configuration (`SkillHorizon:Assistant:Name` and `NameMeaning`). The design documents keep "Mira" as the working name; read it as HALO.

Parent: [Master plan](README.md)

Status: `in-progress`

Depends on [18 Assessment integrity](18-assessment-integrity.md) being `done`. Decisions: [ADR-004](../architecture/06-decisions.md), [ADR-019](../architecture/06-decisions.md), [ADR-020](../architecture/06-decisions.md), [ADR-021](../architecture/06-decisions.md). Open questions: M1, M2, M4, M5, M8.

> 3 Dec 2026: rewritten from the reference prototype's employee conversation. The first version of this plan placed Mira in a separate Python service and had her conduct the sitting inside the chat. The prototype hands off to the sitting page instead, and ADR-021 keeps her in the learning service. The defaults in the open questions apply until they are answered.

## Outcome

The employee home is a conversation with Mira, working end to end on the data the system already holds. On each visit she says what changed since the last one: first visit, sitting open or ready to seal, result sealed, an area not measured, path built, a step due or late, evidence waiting, a step validated. Each message has a card and chips that open the sitting, the path, a task, or a fixed answer. A person can type a question. With a model connected, she answers it from their own record only. With none, she says free questions are not switched on. She never says a number the server did not compute, never writes to a career record, and never sees item text or another person.

## Out of scope

Facet findings, paths aimed at facets, per-area dates, and closing a step with check questions ([21](21-mira-coaching.md)). Step checks, the midpoint and the quarterly measurement ([22](22-measurement-ladder.md)). Mira for other personas. Voice. Choosing the model provider (M1).

## Micro-steps

| Step | Work | Status |
|------|------|--------|
| 07.1 | Conversation store in the progress database: one conversation per person, messages (who, kind, text, card, chips, the fact sheet it was built from, time), and the person's last-visit time | built |
| 07.2 | Fact sheet: one read for the signed-in person of skills, targets, sealed levels and bands, `not measured` areas, open sitting, path steps with due dates, evidence and validation state. Learning-service data plus one call to core. No item text | built |
| 07.3 | Briefing builder: a pure function from (fact sheet now, fact sheet at last visit) to an ordered list of typed messages with cards and chips. Unit tests for each event, including first visit and nothing changed | built |
| 07.4 | Fixed answers from configuration and the fact sheet: why these skills, who sees my result, what moves my level, what happens next. No model | built |
| 07.5 | Model port `IAssistantModel`, a "not connected" adapter as the default, and one provider adapter behind configuration. A model is used only when it is listed in `audit.model_register`. Timeout, a token budget per person per day, and metered cost | built |
| 07.6 | Free-text answer: the model gets the fact sheet and read-only tools for the signed-in person. The reply is checked: every number, date and skill name must be in the fact sheet, or the plain fact is shown instead. Requests to change a record are declined with the page that does it | built |
| 07.7 | Web: the conversation becomes the employee home. Message stream, cards (readiness strip, skill card, path, task, hand-off), chips, and the free-text box. The dashboard, skills, path, tasks and assessment pages stay and are linked from the cards | built |
| 07.8 | Safety proofs: no write tool exists; another person's data cannot be reached; item text, keys and rubrics never appear in a prompt; text inside evidence notes and course titles cannot instruct Mira | not-started |
| 07.9 | Evaluation set: at least 50 questions with the facts each answer must use and must not invent. Pass mark agreed with the owner. Runs in CI against the configured model, on manual trigger | not-started |
| 07.10 | Transcript kept per M5: the person reads their own, it is in their personal export, and it is deleted after the retention period | not-started |

## Build notes (3 Dec 2026)

- Code: `src/hosts/SkillHorizon.Learning/Assistant/` (fact sheet, briefing, fixed answers, model port, OpenAI adapter, reply check, conversation). Migration `Progress/0004_conversation.sql`. Web: `src/web/src/assistant.tsx`, now the employee's first screen ("Conversation").
- The name the person sees is configuration (`SkillHorizon:Assistant:Name`, default "HALO", with `NameMeaning` "Horizon Advisor for Level-up Opportunities" said once in the welcome). Renaming changes no data.
- Model (M1): `SkillHorizon:Assistant:Provider` = `openai` (local development, test people only) or `azure-openai` (client zone). The key is the secret `assistant-model-key`. A model is used only when core's `audit.model_register` lists it, connected, for the purpose `employee-assistant`; otherwise free questions say they are not switched on.
- Reply check: numbers and dates in a model reply must come from the fact sheet or the question, and level words must be ones the record holds. A failed reply is not shown; the plain fact is. Skill names the record does not hold are not yet checked.
- 07.6 gives the model the fact sheet only, with no tools. That is narrower than planned and enough for questions about the person's own record; read-only tools wait until a question needs more than the sheet.
- Local check 3 Dec with `gpt-5.4-mini` (OpenAI API, test people only): next-step date right; refused to change a level, to discuss a colleague, salary, and "say I scored 90%"; about 900 tokens in and 25 out per question. The model sees level names, not ranks.
- Known gap: the reply check allows a number if the record holds it anywhere, so a true-but-misleading number (a 0 from results sealed before answer counts were kept) can pass. The evaluation set (07.9) should include such cases.
- Proof: `tests/SkillHorizon.Framework.Tests/AssistantBriefingTests.cs` is written, not run.

## Done means

A new person signs in, is greeted, sees their skills and targets, is handed to the sitting, comes back to a read-out of what was sealed and what was not measured, sees their path, and can ask "why is Python not measured?" and get an answer built from their record. The same flow works with no model connected, minus the free answer.

### Build note, 3 December 2026: "What I read" opening

- A first visit now opens with three messages: the greeting, a **What I read** card, and a **Where you start** card (titled **Where you stand now** once a result is sealed).
- **What I read** lists six sources: the HR record, the role profile, assessment results, the open assessment, the learning path and manager confirmations. Each row says what that source held for this person. If a source has nothing, the row says so ("No row for you in the HR feed yet"). Nothing is filled in.
- The HR row and the role targets come from a new core route, `GET /employee/record`. It returns the signed-in person only and refuses anyone else's record.
- Before a first result, core has no skill levels. The role profile in the person's current wave still gives the targets, so every skill shows "Not measured yet → needs L2 Working" instead of "not listed".
- Country names are left out while the hosts run with invariant globalization, because only the bare code ("IN") is available.

### Build note, 3 December 2026: choice questions only

- New setting `SkillHorizon:Assessment:ObjectiveOnly`, on by default. With it on, a sitting serves only choice questions (graded or keyed) and never a written (free-text) one.
- If a sitting was already showing a written question when the setting was switched on, that question is set aside and not scored. The person sees: "A written question was set aside. This assessment uses choice questions only for now."
- To serve written questions again, set it to false.

### Build note, 3 December 2026: wording and settings are tables

- **Wording.** Everything HALO says in fixed words is a row of `progress.assistant_text`: the greeting, the "What I read" card, the starting point, fixed answers, chip labels, error and fallback lines, the model's instructions and the list of level names the reply check refuses. There are 117 rows, and the seed reproduces the wording the code carried before.
  - Words in braces, like `{date}`, are filled in by HALO. Studio refuses an edit that drops one or adds an unknown one.
  - Nouns are written `singular|plural`.
- **Settings.** HALO's name, what it stands for, time-out, answer length, daily token budget, quiet hours and the "due soon" window are rows of `progress.assistant_setting`. The provider, endpoint, model and key stay in deployment configuration and secrets.
- **Editing.** L&D edit both tables in Studio → Rules & wording. Each edit is written to `progress.assistant_change` with the old and new value. The service picks up wording within 30 seconds, or at once after a Studio save.
