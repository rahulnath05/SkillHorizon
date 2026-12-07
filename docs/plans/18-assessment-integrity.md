# 18 Assessment integrity

Parent: [Master plan](README.md)

Status: `in-progress`
> 3 Dec 2026: built and checked on a local stack, waiting for the owner's review and for the proof tests to be run. Every step stays `in-progress` until then. What was checked is listed under "Local check" below.


Depends on [17 Platform admin](17-platform-admin.md) being `done`. Decision: [ADR-016](../architecture/06-decisions.md).

## Outcome

The server decides every score. The browser never sees or sends a rank, a level, or which choice is correct. An answer is accepted only for the item the service served last in that sitting, before its deadline. Each skill is estimated by a staircase, and a skill whose answers contradict each other is sealed as `not measured`. A test proves that posting rank 5, a foreign item, or a late answer cannot raise a sealed level.

## Out of scope

Question families and pools (slice 19), capacity work (slice 20), proctoring, and the AI-assistance policy (open question A1).

## Micro-steps

| Step | Work | Status |
|------|------|--------|
| 18.1 | `choice` gains an opaque `choice_id`. The sitting API sends `choiceId` and label only; the answer API takes `choiceId`. The service looks up the rank itself. The web sitting page changes in the same step | in-progress |
| 18.2 | `served_item` records sitting, item, served time, and deadline. An answer for any other item, a second answer, or an answer after the deadline is refused or stored as timed out | in-progress |
| 18.3 | Item kind `keyed` with one correct choice and an item level. The studio authors keyed items and no longer sets rank from option order. Existing items become `graded` | in-progress |
| 18.4 | Per-skill staircase on the server, ported from the reference sitting (start from grade and role, steps 1.0, 0.7, 0.5, 0.35, partial = a third of a step, at least 3 items, stop on band or maximum). Seal stores the estimate, band, `measured`, and `items_used`. Contradictory answers seal as `not measured` | in-progress |
| 18.5 | Next-item choice is random within the target level, never repeats an item for the same person, and counts exposure per item | in-progress |
| 18.6 | Per-item and per-sitting working-time limits, from configuration. The sitting page shows the time left; the server is the clock. Pause and resume keep the estimate, band, served items and exposure (AE-12) | in-progress |
| 18.6a | Feedback after each answer follows the answer to open question A7. Until it is decided, the page shows "answer saved" only | in-progress |
| 18.7 | Tests: forged rank, foreign item, replay, and late answer cannot change a sealed level. No rank, key, or correct flag appears in any response body or log | in-progress |

## Local check (3 Dec 2026)

Checked by driving the running stack through the web host, not by the proof tests, which are written but not run.

- No rank, key, correct flag, decisive panel or option rationale reaches the page.
- Refused: a posted rank with no choice, a foreign item, an unknown choice, a second answer to the same item.
- A late answer is saved as timed out. Leaving and coming back voids the open question twice; the third time it counts as timed out.
- A sitting whose time is used up seals the areas with fewer than 3 answers as `not measured`; core accepts the subset and shows them as gaps with no level.
- Sealing twice returns the same result.
- The studio saves a keyed item: the `*` line is stored as the one correct choice and the marker is stripped.
- Finding for review: like the reference sitting, an area stops after 3 answers. With 3 answers a contradiction (right two levels above a wrong) almost never happens, so in practice `not measured` comes from time, not from contradictions.
