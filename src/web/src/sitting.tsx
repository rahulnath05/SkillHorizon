import { useCallback, useEffect, useState } from "react";
import { NavLink } from "react-router-dom";
import {
  answerFollowUp,
  answerSitting,
  getAssessment,
  getLatestResult,
  getSkills,
  type LatestResult,
  type PersonSkill,
  openSittingPanel,
  sealSitting,
  startSitting,
  type AssessmentSummary,
  type OpenSitting,
  type SittingFollowUp,
  type SittingItem,
  type SkillGap,
} from "./api";
import { PageHead } from "./frame";
import { gapText, levelLabel, useTitle } from "./ui";

/**
 * The employee sitting. ADR-016: the page sends which option was picked, by
 * id, and nothing else. It never learns which option is right, and after an
 * answer it says only that the answer was saved (open question A7).
 */
export function Sitting() {
  useTitle("Assessment");
  const [summary, setSummary] = useState<AssessmentSummary | null>(null);
  const [open, setOpen] = useState<OpenSitting | null>(null);
  const [choiceId, setChoiceId] = useState<string | null>(null);
  const [responseBody, setResponseBody] = useState("");
  const [gap, setGap] = useState<SkillGap[] | null>(null);
  const [result, setResult] = useState<LatestResult | null>(null);
  const [targets, setTargets] = useState<PersonSkill[]>([]);
  const [targetsFailed, setTargetsFailed] = useState(false);
  const [problem, setProblem] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  const load = useCallback(async () => {
    try {
      const [next, latest, skillsPayload] = await Promise.all([getAssessment(), getLatestResult(), getSkills().catch(() => null)]);
      setSummary(next);
      setResult(latest);
      setTargets(skillsPayload?.skills ?? []);
      setTargetsFailed(skillsPayload === null);
      if (next.gap.length > 0) setGap(next.gap);
      setProblem(null);
    } catch (error) {
      setProblem(error instanceof Error ? error.message : "The assessment could not be loaded.");
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const shownGap = gap ?? (summary && summary.gap.length > 0 ? summary.gap : null);

  function show(next: OpenSitting) {
    setOpen(next);
    setChoiceId(null);
    setResponseBody("");
    setProblem(null);
  }

  return (
    <section className="sitting" data-screen="sitting">
      <PageHead
        eyebrow="Employee · Assessment"
        title="Your assessment"
        lede="Each answer decides how hard the next question is. The level is worked out on the server from your answers, and an area whose answers point in different directions is reported as not measured, not as a low score."
      />
      {problem ? (
        <p className="gate-alert" role="alert">
          {problem}
          <button type="button" className="team-retry" onClick={() => void load()}>Try again</button>
        </p>
      ) : null}
      {result ? <ResultCard result={result} targets={targets} targetsFailed={targetsFailed} onRetry={() => void load()} /> : null}
      {shownGap && !result ? (
        <article className="surface-card">
          <header>
            <div>
              <h2>Sealed gap</h2>
              <p className="card-note">From the sealed result</p>
            </div>
          </header>
          <GapList gap={shownGap} />
        </article>
      ) : null}
      {!shownGap && summary && !summary.wave ? <p className="empty-note">No assessment wave is open for you.</p> : null}
      {!shownGap && summary?.wave && !open ? (
        <article className="surface-card">
          <header>
            <div>
              <h2>{summary.wave.profileName}</h2>
              <p className="card-note">{summary.wave.population} admitted on this wave · about 30 minutes of working time · you can stop and come back</p>
            </div>
          </header>
          <button
            type="button"
            className="draft-publish"
            disabled={pending}
            onClick={() => {
              setPending(true);
              void startSitting(summary.wave!.waveId)
                .then(show)
                .catch((error: unknown) => {
                  setProblem(error instanceof Error ? error.message : "The sitting could not be opened.");
                })
                .finally(() => setPending(false));
            }}
          >
            Start or continue assessment
          </button>
        </article>
      ) : null}
      {!shownGap && open?.notice ? <p className="sit-note" role="status">{open.notice}</p> : null}
      {!shownGap && open?.followUp ? (
        <FollowUpForm
          key={open.followUp.stepId}
          followUp={open.followUp}
          choiceId={choiceId}
          pending={pending}
          onChoice={setChoiceId}
          onSubmit={() => {
            if (choiceId === null) return;
            setPending(true);
            void answerFollowUp({ token: open.token, sittingId: open.sittingId, stepId: open.followUp!.stepId, optionId: choiceId })
              .then(show)
              .catch((error: unknown) => {
                setProblem(error instanceof Error ? error.message : "That answer was not saved.");
              })
              .finally(() => setPending(false));
          }}
        />
      ) : null}
      {!shownGap && open?.item ? (
        <ItemForm
          key={open.item.itemId}
          open={open}
          item={open.item}
          choiceId={choiceId}
          responseBody={responseBody}
          pending={pending}
          onChoice={setChoiceId}
          onResponse={setResponseBody}
          onProblem={setProblem}
          onPanel={(panelId, body, opensLeft) =>
            setOpen((current) =>
              current?.item
                ? {
                    ...current,
                    item: {
                      ...current.item,
                      opensLeft,
                      panels: current.item.panels.map((panel) => (panel.panelId === panelId ? { ...panel, body } : panel)),
                    },
                  }
                : current,
            )
          }
          onSubmit={() => {
            const item = open.item!;
            if (item.freeText ? responseBody.trim().length === 0 : choiceId === null) return;
            setPending(true);
            void answerSitting({
              token: open.token,
              sittingId: open.sittingId,
              itemId: item.itemId,
              choiceId: item.freeText ? undefined : choiceId ?? undefined,
              responseBody: item.freeText ? responseBody.trim() : undefined,
            })
              .then(show)
              .catch((error: unknown) => {
                setProblem(error instanceof Error ? error.message : "That answer was not saved.");
              })
              .finally(() => setPending(false));
          }}
        />
      ) : null}
      {!shownGap && open?.readyToSeal ? (
        <article className="surface-card">
          <header>
            <div>
              <h2>All areas are finished</h2>
              <p className="card-note">Sealing records your levels. It cannot be changed afterwards.</p>
            </div>
          </header>
          <button
            type="button"
            className="draft-publish"
            disabled={pending}
            onClick={() => {
              setPending(true);
              void sealSitting({ token: open.token, sittingId: open.sittingId })
                .then(async (next) => {
                  setGap(next.gap);
                  setOpen(null);
                  setProblem(null);
                  setResult(await getLatestResult());
                })
                .catch((error: unknown) => {
                  setProblem(error instanceof Error ? error.message : "The result could not be sealed.");
                })
                .finally(() => setPending(false));
            }}
          >
            Seal result
          </button>
        </article>
      ) : null}
    </section>
  );
}

function useCountdown(seconds: number, resetKey: string): number {
  const [left, setLeft] = useState(seconds);
  useEffect(() => {
    setLeft(seconds);
    const started = Date.now();
    const timer = window.setInterval(() => {
      setLeft(Math.max(0, seconds - Math.floor((Date.now() - started) / 1000)));
    }, 1000);
    return () => window.clearInterval(timer);
  }, [seconds, resetKey]);
  return left;
}

function clock(seconds: number): string {
  const minutes = Math.floor(seconds / 60);
  const rest = seconds % 60;
  return `${minutes}:${rest.toString().padStart(2, "0")}`;
}

function ItemForm({
  open,
  item,
  choiceId,
  responseBody,
  pending,
  onChoice,
  onResponse,
  onProblem,
  onPanel,
  onSubmit,
}: {
  open: OpenSitting;
  item: SittingItem;
  choiceId: string | null;
  responseBody: string;
  pending: boolean;
  onChoice: (choiceId: string) => void;
  onResponse: (value: string) => void;
  onProblem: (message: string | null) => void;
  onPanel: (panelId: string, body: string, opensLeft: number) => void;
  onSubmit: () => void;
}) {
  const left = useCountdown(item.secondsLeft, item.itemId);
  const sittingLeft = useCountdown(open.progress?.sittingSecondsLeft ?? 0, item.itemId);
  const [opening, setOpening] = useState<string | null>(null);
  const handsOn = item.format === "hands_on";
  const progress = open.progress;
  const letters = "ABCDEFGH";

  return (
    <form
      className="sit2"
      data-format={item.format}
      onSubmit={(event) => {
        event.preventDefault();
        onSubmit();
      }}
    >
      <div className="sit2-head">
        <div>
          <span className="sit2-eyebrow">
            Area {progress?.skillNumber ?? 1} of {progress?.skillCount ?? 1} · question {progress?.itemNumber ?? 1}
          </span>
          <b>{item.skillName}</b>
        </div>
        <div className="sit2-time" aria-live="polite">
          <u className={left <= 30 ? "late" : ""}>{clock(left)}</u>
          <span>this question · {clock(sittingLeft)} left in the sitting</span>
        </div>
      </div>
      <div className="sit2-box">
        <div className="sit2-top">
          <b>{handsOn ? "Hands-on" : "Scenario"}</b>
          {item.panels.length > 0 ? (
            <span>
              {handsOn ? "Commands" : "Evidence"}: you may open {item.openLimit} · {item.opensLeft} left
            </span>
          ) : null}
        </div>
        <p className="sit2-stem">{item.prompt}</p>
        {item.screen ? <pre className={handsOn ? "sit2-screen term" : "sit2-screen"}>{item.screen}</pre> : null}
        {item.panels.length > 0 ? (
          <div className="sit2-panels">
            {item.panels.map((panel) => (
              <div key={panel.panelId} className={panel.body !== null ? "sit2-panel opened" : "sit2-panel"}>
                <button
                  type="button"
                  className={handsOn ? "sit2-cmd" : "sit2-ev"}
                  disabled={panel.body !== null || item.opensLeft === 0 || opening !== null || pending}
                  onClick={() => {
                    setOpening(panel.panelId);
                    void openSittingPanel({ token: open.token, sittingId: open.sittingId, panelId: panel.panelId })
                      .then((opened) => {
                        onPanel(opened.panelId, opened.body, opened.opensLeft);
                        onProblem(null);
                      })
                      .catch((error: unknown) => onProblem(error instanceof Error ? error.message : "That panel could not be opened."))
                      .finally(() => setOpening(null));
                  }}
                >
                  {handsOn ? <span className="prompt">$ </span> : null}
                  {panel.title}
                </button>
                {panel.body !== null ? <pre className={handsOn ? "term" : ""}>{panel.body}</pre> : null}
              </div>
            ))}
          </div>
        ) : null}
        {item.freeText ? (
          <label className="sit2-free">
            Your answer
            <textarea value={responseBody} onChange={(event) => onResponse(event.target.value)} required />
          </label>
        ) : (
          <fieldset className="sit2-opts">
            <legend className="sr">Choose an answer</legend>
            {item.choices.map((choice, index) => (
              <label key={choice.choiceId} className={choiceId === choice.choiceId ? "sit2-opt picked" : "sit2-opt"}>
                <input type="radio" name="response" checked={choiceId === choice.choiceId} onChange={() => onChoice(choice.choiceId)} />
                <i>{letters[index] ?? index + 1}</i>
                <span>{choice.label}</span>
              </label>
            ))}
          </fieldset>
        )}
        <div className="sit2-foot">
          <span>Your answer is final once saved. The page does not show whether it was right.</span>
          <button type="submit" className="draft-publish" disabled={pending || (item.freeText ? responseBody.trim().length === 0 : choiceId === null)}>
            Save answer
          </button>
        </div>
      </div>
    </form>
  );
}

// Follow-up pilot: a choice-only follow-up to the last answer. No clock, and it never changes the level.
function FollowUpForm({
  followUp,
  choiceId,
  pending,
  onChoice,
  onSubmit,
}: {
  followUp: SittingFollowUp;
  choiceId: string | null;
  pending: boolean;
  onChoice: (choiceId: string) => void;
  onSubmit: () => void;
}) {
  const letters = "ABCDEFGH";
  return (
    <form
      className="sit2 sit2-followup"
      data-stage={followUp.stage}
      onSubmit={(event) => {
        event.preventDefault();
        onSubmit();
      }}
    >
      <div className="sit2-head">
        <div>
          <span className="sit2-eyebrow">{followUp.stage === "why" ? "Follow-up to your last answer" : "Follow-up · one more"}</span>
          <b>{followUp.skillName}</b>
        </div>
      </div>
      <div className="sit2-box">
        <div className="sit2-top">
          <b>{followUp.stage === "why" ? "Why" : "Prove it"}</b>
          <span>No time limit · does not change your level</span>
        </div>
        {followUp.youChose ? (
          <p className="sit2-youchose">
            <small>You chose</small>
            {followUp.youChose}
          </p>
        ) : null}
        <p className="sit2-stem">{followUp.question}</p>
        <fieldset className="sit2-opts">
          <legend className="sr">Choose one</legend>
          {followUp.options.map((option, index) => (
            <label key={option.choiceId} className={choiceId === option.choiceId ? "sit2-opt picked" : "sit2-opt"}>
              <input type="radio" name="followup" checked={choiceId === option.choiceId} onChange={() => onChoice(option.choiceId)} />
              <i>{letters[index] ?? index + 1}</i>
              <span>{option.label}</span>
            </label>
          ))}
        </fieldset>
        <div className="sit2-foot">
          <span>This explains your answer. It has no time limit and does not change your level.</span>
          <button type="submit" className="draft-publish" disabled={pending || choiceId === null}>
            Save and continue
          </button>
        </div>
      </div>
    </form>
  );
}

/** The latest sealed result: when, the level per area, and the answers behind it. */
function ResultCard({ result, targets, targetsFailed, onRetry }: { result: LatestResult; targets: PersonSkill[]; targetsFailed: boolean; onRetry: () => void }) {
  const answered = result.areas.reduce((sum, area) => sum + area.answered, 0);
  const keyed = result.areas.reduce((sum, area) => sum + area.keyed, 0);
  const right = result.areas.reduce((sum, area) => sum + area.right, 0);
  const graded = result.areas.reduce((sum, area) => sum + area.gradedLevels.length, 0);
  const sealedOn = new Date(result.sealedAt).toLocaleDateString("en-GB", { day: "numeric", month: "long", year: "numeric" });
  return (
    <article className="surface-card result-card" data-result={result.resultId}>
      <header>
        <div>
          <h2>Your result</h2>
          <p className="card-note">Sealed {sealedOn}</p>
        </div>
      </header>
      <p className="result-status">
        You have taken this round's assessment. Each round allows one sitting; a new round opens when learning and development start one.
      </p>
      {result.fromAnswers ? (
        <p className="result-score">
          You answered <b>{answered}</b> questions.
          {keyed > 0 ? <> On questions with one right answer you got <b>{right} of {keyed}</b> right.</> : null}
          {graded > 0 ? <> {graded} {graded === 1 ? "was a graded question" : "were graded questions"}: each option stands for a level, so there is no right or wrong, only the level you picked.</> : null}
          {" "}Your level comes from how hard the questions were and how you answered them, not from a count alone.
        </p>
      ) : (
        <p className="result-demo" role="note">
          This result was loaded as demonstration data, without answers, so there is no score to show. The levels are as loaded.
        </p>
      )}
      <div className="team-scroll">
        <table className="team-table result-table">
          <thead>
            <tr>
              <th>Area</th>
              <th>Your level</th>
              <th>Target</th>
              {result.fromAnswers ? <><th>Answered</th><th>Right answers</th><th>Graded: levels you picked</th></> : null}
            </tr>
          </thead>
          <tbody>
            {result.areas.map((area) => {
              const target = targets.find((row) => row.skillCode === area.skillCode);
              const atTarget = target ? area.measured && area.levelRank >= target.targetRank : false;
              const note = result.followUps.find((row) => row.skillCode === area.skillCode)?.note;
              return (
                <tr key={area.skillCode}>
                  <td>
                    <b>{area.skillName}</b>
                    {note ? <small className="sit-followup-note">Follow-ups: {note} This does not change the level.</small> : null}
                  </td>
                  <td className={area.measured ? (atTarget ? "result-good" : "result-gap") : "result-muted"}>
                    {area.measured ? levelLabel(area.levelRank, area.levelName) : "Not measured"}
                  </td>
                  <td>{target ? levelLabel(target.targetRank, target.targetName) : targetsFailed ? <span className="result-muted">Not loaded</span> : "—"}</td>
                  {result.fromAnswers ? (
                    <>
                      <td>{area.answered}</td>
                      <td>
                        {area.keyed > 0 ? `${area.right} of ${area.keyed}` : "—"}
                        {area.hardest > 0 ? <small className="result-muted">hardest right: L{area.hardest}</small> : null}
                        {area.timedOut > 0 ? <small className="result-muted">{area.timedOut} ran out of time</small> : null}
                      </td>
                      <td>{area.gradedLevels.length > 0 ? area.gradedLevels.map((level) => `L${level}`).join(", ") : "—"}</td>
                    </>
                  ) : null}
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
      {targetsFailed ? (
        <p className="gate-alert" role="alert">
          Your target levels could not be loaded, so this card cannot say which skills need work.
          <button type="button" className="team-retry" onClick={onRetry}>Try again</button>
        </p>
      ) : (
        <NextSteps result={result} targets={targets} />
      )}
    </article>
  );
}

/** What to do after a sealed result: close the gaps on the path, hand work in, and wait for the next round. */
function NextSteps({ result, targets }: { result: LatestResult; targets: PersonSkill[] }) {
  const scored = result.areas.flatMap((area) => {
    const target = targets.find((row) => row.skillCode === area.skillCode);
    return target ? [{ area, target }] : [];
  });
  if (scored.length === 0) return null;
  const below = scored.filter(({ area, target }) => !area.measured || area.levelRank < target.targetRank);
  const atTarget = scored.length - below.length;
  return (
    <section className="result-next" aria-labelledby="result-next-title">
      <h3 id="result-next-title">What happens next</h3>
      <p className="result-next-lede">
        {below.length === 0 ? (
          <>You are at or above target on all <b>{scored.length}</b> skills. There is nothing to close; keep your level up until the next round.</>
        ) : (
          <>
            You are at or above target on <b>{atTarget} of {scored.length}</b> skills.{" "}
            {below.length === 1 ? "1 skill needs" : `${below.length} skills need`} work:{" "}
            {below.map(({ area }) => area.skillName).join(", ")}.
          </>
        )}
      </p>
      <ol className="result-next-steps">
        {below.length > 0 ? (
          <>
            <li>
              <b>Build your path.</b> It gives you one learning step for each skill below target, with a provider and a due date.
            </li>
            <li>
              <b>Do the steps and hand work in.</b> Your open steps are in My tasks. Upload a certificate or a piece of work to close a step.
            </li>
          </>
        ) : null}
        <li>
          <b>Your level changes at the next round.</b> Only a sealed assessment moves your recorded level; path steps and files do not. Learning and development open the next round.
        </li>
        <li>
          <b>Who sees this.</b> You see your whole result. Your manager sees the level for each skill, not your answers. Learning and development see totals across people.
        </li>
      </ol>
      <div className="result-next-actions">
        {below.length > 0 ? (
          <>
            <NavLink className="fill-btn" to="/workspace/path">Build my path</NavLink>
            <NavLink className="outline-btn" to="/workspace/tasks">Open my tasks</NavLink>
          </>
        ) : null}
        <NavLink className="outline-btn" to="/workspace/skills">See my skills</NavLink>
      </div>
    </section>
  );
}

function GapList({ gap }: { gap: SkillGap[] }) {
  return (
    <div>
      <ul className="gap-list">
        {gap.map((skill) => (
          <li key={skill.skillName}>
            <b>{skill.skillName}</b>
            <span>
              {skill.currentName ? levelLabel(skill.currentRank, skill.currentName) : "Not measured yet"} → needs {levelLabel(skill.targetRank, skill.targetName)} ·{" "}
              {gapText(skill.currentRank, skill.targetRank, Boolean(skill.currentName))}
            </span>
          </li>
        ))}
      </ul>
    </div>
  );
}
