import { useCallback, useEffect, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import {
  getLearningPathScreen,
  saveLearningPathWeeklyPlan,
  type LearningPathScreen,
  type LearningPathStepCard,
} from "../api";
import { LearningPathShell } from "./learning-path-shell";
import { useTitle } from "../ui";

const MONTHS = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

function shortDate(iso: string) {
  const day = iso.slice(0, 10);
  const d = new Date(`${day}T00:00:00`);
  return `${d.getDate()} ${MONTHS[d.getMonth()]}`;
}

const STATUS_LABEL: Record<string, { label: string; className: string }> = {
  open: { label: "Not started", className: "not_started" },
  in_progress: { label: "In progress", className: "in_progress" },
  done_by_employee: { label: "Lesson done", className: "lesson_done" },
  retake_waiting: { label: "Lesson done", className: "lesson_done" },
  ready_for_retake: { label: "Ready for retake", className: "ready" },
  passed: { label: "Passed", className: "passed" },
};

function StepRow({ step }: { step: LearningPathStepCard }) {
  const st = STATUS_LABEL[step.status] ?? STATUS_LABEL.open;
  const inProgress = step.status === "in_progress";
  const cooldown = step.cooldownUntil;
  let dateLine: string | null = null;
  if (cooldown) {
    const d = shortDate(cooldown);
    dateLine =
      step.status === "retake_waiting"
        ? `Retake available from ${d}`
        : `Retake available from ${d} · lessons are open now`;
  }

  return (
    <div className="emp-lp-step">
      <div className="jump">
        L{step.fromLevel} → L{step.toLevel}
        <small>Lesson L{step.toLevel}</small>
      </div>
      <span className={`emp-lp-chip ${st.className}`}>{st.label}</span>
      <div className="emp-lp-prog">
        <div className="bar">
          <i style={{ width: `${step.lessonPercent}%` }} />
        </div>
        <div className="lbl">Lesson {step.lessonPercent}% read</div>
      </div>
      <div className="emp-lp-info">
        {dateLine ? <div className={`date${step.status !== "retake_waiting" ? " cool" : " cool"}`}>{dateLine}</div> : null}
        {step.focusAreaNames.length > 0 ? (
          <div className="emp-lp-focus">
            {step.focusAreaNames.map((name) => (
              <span key={name}>{name}</span>
            ))}
          </div>
        ) : null}
      </div>
      <div className="act">
        <Link
          className={`emp-lp-btn-sm${inProgress ? " primary" : ""}`}
          to={`/workspace/learning-path-step?step=${step.stepId}`}
        >
          {inProgress ? "Continue" : "Open"}
        </Link>
      </div>
    </div>
  );
}

function SkillGroupCard({
  order,
  group,
}: {
  order: number;
  group: LearningPathScreen["roleSkillGroups"][number];
}) {
  return (
    <div className="emp-lp-card emp-lp-group">
      <div className="emp-lp-ghead">
        <span className="num">{order}</span>
        <span className="name">{group.skillName}</span>
        <span className="id">{group.skillCode}</span>
        <span className={`emp-lp-tag${group.tagLabel === "Other" ? " other" : ""}`}>{group.tagLabel}</span>
        <span className="gap">
          Verified L{group.verifiedLevel} · Target L{group.targetLevel}
        </span>
      </div>
      {group.steps.map((step) => (
        <StepRow key={step.stepId} step={step} />
      ))}
    </div>
  );
}

export function LearningPathPage() {
  const [params] = useSearchParams();
  const highlightSkill = params.get("skill");
  const [data, setData] = useState<LearningPathScreen | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [editingWeekly, setEditingWeekly] = useState(false);
  const [weeklyHours, setWeeklyHours] = useState(3);
  const [weeklySaving, setWeeklySaving] = useState(false);
  useTitle("My learning path");

  const load = useCallback(() => {
    void getLearningPathScreen()
      .then((view) => {
        setData(view);
        setError(null);
        if (view.weeklyPlan) setWeeklyHours(view.weeklyPlan.hoursPerWeek);
      })
      .catch((err: unknown) => {
        setError(err instanceof Error ? err.message : "Could not load your learning path.");
      });
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  useEffect(() => {
    if (!highlightSkill || !data) return;
    const el = document.querySelector(`[data-skill-code="${CSS.escape(highlightSkill)}"]`);
    el?.scrollIntoView({ behavior: "smooth", block: "start" });
  }, [highlightSkill, data]);

  async function submitWeekly(e: React.FormEvent) {
    e.preventDefault();
    if (!data?.rolePathId) return;
    setWeeklySaving(true);
    try {
      await saveLearningPathWeeklyPlan(data.rolePathId, weeklyHours);
      setEditingWeekly(false);
      load();
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : "Could not save weekly plan.");
    } finally {
      setWeeklySaving(false);
    }
  }

  const roleStepCount = data?.roleSkillGroups.reduce((n, g) => n + g.steps.length, 0) ?? 0;
  const otherStepCount = data?.otherSkillGroups.reduce((n, g) => n + g.steps.length, 0) ?? 0;

  return (
    <LearningPathShell>
      <Link className="emp-lp-back" to="/workspace/skills">
        ← My skills
      </Link>

      {error ? <p className="emp-lp-error">{error}</p> : null}

      {data ? (
        <>
          <header className="emp-lp-head">
            <div>
              <h1>My learning path</h1>
              <p className="emp-lp-who">
                {data.displayName}
                {data.roleTitle ? <span> · {data.roleTitle}</span> : null}
              </p>
              <p className="emp-lp-summary">
                {data.stepsToGo} steps to go · about {data.readingHoursLeft} hours of reading left
              </p>
            </div>
            <div className="emp-lp-weekly">
              {editingWeekly && data.rolePathId ? (
                <>
                  <span className="opt">Optional</span>
                  <form onSubmit={(e) => void submitWeekly(e)}>
                    <label className="s" htmlFor="emp-lp-wh">
                      Hours per week
                    </label>
                    <input
                      id="emp-lp-wh"
                      type="number"
                      min={1}
                      max={40}
                      step={0.5}
                      value={weeklyHours}
                      onChange={(e) => setWeeklyHours(Number(e.target.value))}
                    />
                    <button className="save" type="submit" disabled={weeklySaving}>
                      Save
                    </button>
                  </form>
                </>
              ) : data.weeklyPlan ? (
                <>
                  <span className="opt">Optional</span>
                  <div>
                    <div className="t">
                      Weekly study time: <b>{data.weeklyPlan.hoursPerWeek} hours</b>
                    </div>
                    <div className="s">Estimated finish: {shortDate(data.weeklyPlan.expectedFinishDate)}</div>
                  </div>
                  <button className="chg" type="button" onClick={() => setEditingWeekly(true)}>
                    Change
                  </button>
                </>
              ) : (
                <>
                  <span className="opt">Optional</span>
                  <span className="s">Weekly study time</span>
                  <button
                    className="chg"
                    type="button"
                    onClick={() => {
                      if (!data.rolePathId) return;
                      setEditingWeekly(true);
                    }}
                    disabled={!data.rolePathId}
                  >
                    Set
                  </button>
                </>
              )}
            </div>
          </header>

          <p className="emp-lp-suggest">
            <b>Suggested order</b>
            <span>This is only a suggestion. Open any step you like.</span>
          </p>

          <section className="emp-lp-sec">
            <div className="emp-lp-sec-head">
              <h2>Role skills</h2>
              <span className="cnt">
                {data.roleSkillGroups.length} skills · {roleStepCount} steps
              </span>
            </div>
            {data.roleSkillGroups.map((g) => (
              <div key={g.skillCode} data-skill-code={g.skillCode}>
                <SkillGroupCard order={g.suggestedOrder} group={g} />
              </div>
            ))}
            {data.notTestedSkills.map((s) => (
              <div key={s.skillCode} className="emp-lp-card emp-lp-prompt">
                <div className="txt">
                  <b>Not tested: {s.skillName}</b>
                  <span> · Take the assessment to see if you need a step</span>
                </div>
                <Link
                  className="emp-lp-btn-sm"
                  to={`/workspace/start-assessment?skill=${encodeURIComponent(s.skillCode)}`}
                >
                  Take the assessment
                </Link>
              </div>
            ))}
          </section>

          {data.otherSkillGroups.length > 0 ? (
            <section className="emp-lp-sec other">
              <div className="emp-lp-sec-head">
                <h2>Other skills I added</h2>
                <span className="cnt">
                  {data.otherSkillGroups.length} skills · {otherStepCount} steps
                </span>
              </div>
              {data.otherSkillGroups.map((g) => (
                <SkillGroupCard key={g.skillCode} order={g.suggestedOrder} group={g} />
              ))}
            </section>
          ) : null}

          {data.completedSteps.length > 0 ? (
            <section className="emp-lp-sec done">
              <div className="emp-lp-card emp-lp-done">
                <details>
                  <summary>
                    Completed · {data.completedSteps.length} step{data.completedSteps.length === 1 ? "" : "s"}
                  </summary>
                  {data.completedSteps.map((c) => (
                    <div className="emp-lp-step" key={c.stepId}>
                      <div className="jump">
                        {c.skillName} · L{c.fromLevel} → L{c.toLevel}
                      </div>
                      <span className="emp-lp-chip passed">Passed</span>
                      <div className="emp-lp-prog" />
                      <div className="emp-lp-info">
                        {c.passedOn ? <div className="date">Passed on {shortDate(c.passedOn)}</div> : null}
                      </div>
                      <div className="act" />
                    </div>
                  ))}
                </details>
              </div>
            </section>
          ) : null}
        </>
      ) : !error ? (
        <p className="emp-lp-summary">Loading your learning path…</p>
      ) : (
        <Link className="emp-lp-btn-sm primary" to="/workspace/skills">
          Back to My skills
        </Link>
      )}
    </LearningPathShell>
  );
}

export function LearningPathStepPlaceholderPage() {
  useTitle("Step detail");
  return (
    <LearningPathShell>
      <Link className="emp-lp-back" to="/workspace/learning-path">
        ← My learning path
      </Link>
      <div className="employee-placeholder" style={{ marginTop: 24 }}>
        <h1 style={{ fontSize: "26px", marginBottom: 8 }}>Step detail</h1>
        <p style={{ color: "var(--emp-muted)", marginBottom: 24 }}>
          Screen 6 is the next slice. You can return to your path and open any other step.
        </p>
        <Link className="emp-lp-btn-sm primary" to="/workspace/learning-path">
          Back to My learning path
        </Link>
      </div>
    </LearningPathShell>
  );
}