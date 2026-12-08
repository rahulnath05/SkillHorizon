# 23 Follow-up pilot

Status: in-progress. Built and checked locally on 3 December 2026; moved to tables the same day. Not committed until the owner's local review.

## What it is

After some family questions, the sitting asks a short follow-up. Every follow-up is multiple choice; none is typed (the assessment is choice-only for now, see `ObjectiveOnly`).

1. **Why.** "Which fact in this case decided your answer?" The person picks one reason.
2. **Prove it** (L4 and L5 only). "Which check would best show that your choice works?" The person picks one check.

A follow-up explains a level. It never moves the estimate. That holds until data shows a follow-up predicts the level as well as an SME does.

## How it adapts to the person

These are the starting rows of `assessment.followup_rule`. L&D change them in Studio (Rules & wording → Follow-up rules).

| Rule | What happens |
|---|---|
| L1 question | No follow-up. |
| L2 question | Only after a right answer above the person's current estimate, to check whether it was luck. |
| L3 question | Always one "why". |
| L4 and L5 question | Always a "why". The "prove it" step follows only when the "why" was sound. |
| Reasons shown | Chosen from the answer given. They always include the reason behind the chosen answer, plus the key's reason when the two differ. One or two other reasons from the screen fill the rest. "I wasn't sure" is always the last option. |
| Checks shown | The check for this case, plus two checks that fit other cases of the same family, plus one weak check. |

## What the pairing shows

| Answer | Reason picked | Signal | Plain words on the result |
|---|---|---|---|
| Right | The key's reason | sound | "reasons matched the case" |
| Right | Another reason | lucky | "right answer with another reason" |
| Wrong | The reason behind their answer | misread | "read the case another way" |
| Wrong | The key's reason | mismatch | "saw the right fact but chose another fix" |
| Any | "I wasn't sure" | guess | "marked as not sure" |

The browser never sees which option is sound. Tags stay on the server, in `assessment.followup_step_option.tag`.

## Where everything lives: tables, not code or JSON

Everything that drives a follow-up is a table row. L&D edit the rows in Studio → **Rules & wording**. Each save is written to `assessment.content_audit` (action `table.edited`) with the old and new value, and the service uses it at once.

| Table | What a row holds | Where it comes from |
|---|---|---|
| `assessment.followup_rule` | Per level: when to ask (never, on a surprise, always), the surprise margin, how many reasons to show, whether to ask "prove it", and the wording of both questions and the "not sure" option. | Seeded by the migration. |
| `assessment.followup_family` | Per family: follow-ups on or off, its own "prove it" question, its weak check. | First load from the signed bundle; edited in Studio. |
| `assessment.family_branch` | Per version of the case: the deciding fact, the right option, the check that proves it. | Fact and right option from the bundle (structure). The check is first loaded from the bundle and edited in Studio. |
| `assessment.family_option` | Per option: the reason behind it. Empty means "use the deciding fact of the version where it is right". | First load from the bundle; edited in Studio. |
| `assessment.instance_option` | Which family option each choice of a rendered version is. | The bundle (`option_key` on each choice). |
| `assessment.followup_step`, `followup_step_option` | What was shown to a person and what they picked. | Written by the sitting. |

- **First load.** Reasons and checks are written in the private taxonomy folder (`skillhorizon_taxonomy/pilot_families/followups.json`) and travel once in the signed bundle. A later bundle fills only what is empty, so an edit made in Studio is never overwritten.
- **Same on every platform.** Follow-up text has no placeholders; the importer and Studio refuse one.
- **Never public.** The content holds answer keys, so it is never committed to this repository.

## Pilot families (10)

| Level | Families |
|---|---|
| L2 | C-01-F2-01, C-01-F2-02 |
| L3 | C-01-F3-01, C-01-F3-03, C-01-F3-06 |
| L4 | C-01-F4-02, C-01-F4-05, C-01-F4-07 |
| L5 | C-01-F5-01, C-01-F5-02 |

All 10 are still marked technical review, with SME sign-off pending. They serve only in zones that accept unapproved content (local).

## Settings (`assessment.setting`)

Sitting settings are rows too (Studio → Rules & wording → Sitting settings). The service reads them every 30 seconds and right after a save; configuration only gives the starting values.

- `FollowUps` (default true) turns the follow-ups on or off.
- `PreferFollowUpFamilies` (default true, pilot only) decides which family is served when several are equally near the target: one with follow-ups goes first. Without it, a sitting of about 3 family questions rarely draws one of the pilot 10. Turn it off once the pilot has enough answers.

## Checked on 3 December 2026

- Ran a scripted sitting through the web shell as test person 33.
  - An L4 question asked the "why"; a sound reason led to the "prove it" step.
  - The sealed result carried the note: "1 of 1 reasons matched the case; 1 of 1 checks would prove it."
- Not done yet:
  - The tests have not been run.
  - No SME has reviewed the reasons or checks.
  - Follow-up notes are not yet shown on My skills or read by HALO.
