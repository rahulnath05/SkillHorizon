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

function readingLeftLabel(minutes: number) {
  if (minutes <= 0) return null;
  if (minutes < 60) return `~${minutes} min reading left`;
  const hours = Math.round((minutes / 60) * 10) / 10;
  return `~${hours} hr${hours === 1 ? "" : "s"} reading left`;
}

function StepRow({ step }: { step: LearningPathStepCard }) {
  const st = STATUS_LABEL[step.status] ?? STATUS_LABEL.open;
  const inProgress = step.status === "in_progress";
  const cooldown = step.cooldownUntil;
  const readingLeft = readingLeftLabel(step.remainingMinutes);
  let dateLine: string | null = null;
  if (cooldown) {
    const d = shortDate(cooldown);
    dateLine =
      step.status === "retake_waiting"
        ? `Retake available from ${d}`
        : `Retake available from ${d} · lessons are open now`;
  }

  return (
    <div className={`emp-lp-step${inProgress ? " is-active" : ""}`}>
      <div className="jump">
        L{step.fromLevel} → L{step.toLevel}
        <small>Lesson at level {step.toLevel}</small>
      </div>
      <span className={`emp-lp-chip ${st.className}`}>{st.label}</span>
      <div className="emp-lp-prog">
        <div className="bar">
          <i style={{ width: `${step.lessonPercent}%` }} />
        </div>
        <div className="lbl">Lesson {step.lessonPercent}% read</div>
      </div>
      <div className="emp-lp-info">
        {readingLeft ? <div className="emp-lp-reading">{readingLeft}</div> : null}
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
      {group.steps.length > 0 ? (
        <div className="emp-lp-step-cols" aria-hidden="true">
          <div>Level</div>
          <div>Status</div>
          <div>Lesson progress</div>
          <div>Focus &amp; timing</div>
          <div />
        </div>
      ) : null}
      {group.steps.map((step) => (
        <StepRow key={step.stepId} step={step} />
      ))}
    </div>
  );
}

function WeeklyPlanPanel({
  data,
  editingWeekly,
  weeklyHours,
  weeklySaving,
  onEdit,
  onChangeHours,
  onSubmit,
}: {
  data: LearningPathScreen;
  editingWeekly: boolean;
  weeklyHours: number;
  weeklySaving: boolean;
  onEdit: () => void;
  onChangeHours: (hours: number) => void;
  onSubmit: (e: React.FormEvent) => void;
}) {
  return (
    <aside className="emp-lp-weekly" aria-label="Weekly study plan">
      <div className="emp-lp-weekly-head">
        <span className="opt">Optional</span>
        <span className="emp-lp-weekly-title">Study pace</span>
      </div>
      {editingWeekly && data.rolePathId ? (
        <form className="emp-lp-weekly-form" onSubmit={onSubmit}>
          <label className="s" htmlFor="emp-lp-wh">
            Hours per week
          </label>
          <div className="emp-lp-weekly-fields">
            <input
              id="emp-lp-wh"
              type="number"
              min={1}
              max={40}
              step={0.5}
              value={weeklyHours}
              onChange={(e) => onChangeHours(Number(e.target.value))}
            />
            <button className="save" type="submit" disabled={weeklySaving}>
              Save
            </button>
          </div>
        </form>
      ) : data.weeklyPlan ? (
        <>
          <p className="emp-lp-weekly-stat">
            <b>{data.weeklyPlan.hoursPerWeek}</b> hrs / week
          </p>
          <p className="s">Est. finish {shortDate(data.weeklyPlan.expectedFinishDate)}</p>
          <button className="chg" type="button" onClick={onEdit}>
            Change plan
          </button>
        </>
      ) : (
        <>
          <p className="s">Set hours per week to see an estimated finish date.</p>
          <button className="chg" type="button" onClick={onEdit} disabled={!data.rolePathId}>
            Set plan
          </button>
        </>
      )}
    </aside>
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
  const completedCount = data?.completedSteps.length ?? 0;
  const pathTotal = (data?.stepsToGo ?? 0) + completedCount;
  const pathDonePct = pathTotal > 0 ? Math.round((100 * completedCount) / pathTotal) : 0;

  return (
    <LearningPathShell>
      <Link className="emp-lp-back" to="/workspace/skills">
        ← My skills
      </Link>

      {error ? <p className="emp-lp-error">{error}</p> : null}

      {data ? (
        <>
          <header className="emp-lp-head">
            <h1>My learning path</h1>
            <p className="emp-lp-who">
              {data.displayName}
              {data.roleTitle ? <span> · {data.roleTitle}</span> : null}
            </p>
          </header>

          <section className="emp-lp-overview" aria-label="Path overview">
            <div className="emp-lp-overview-main">
              <div className="emp-lp-stats">
                <div className="emp-lp-stat">
                  <span className="emp-lp-stat-val">{data.stepsToGo}</span>
                  <span className="emp-lp-stat-lbl">Steps to go</span>
                </div>
                <div className="emp-lp-stat">
                  <span className="emp-lp-stat-val">{data.readingHoursLeft}</span>
                  <span className="emp-lp-stat-lbl">Hrs reading left</span>
                </div>
                <div className="emp-lp-stat">
                  <span className="emp-lp-stat-val">{completedCount}</span>
                  <span className="emp-lp-stat-lbl">Steps passed</span>
                </div>
              </div>
              {pathTotal > 0 ? (
                <div className="emp-lp-path-progress">
                  <div className="emp-lp-path-progress-meta">
                    <span>Overall path progress</span>
                    <span className="emp-lp-path-progress-pct">{pathDonePct}%</span>
                  </div>
                  <div
                    className="emp-lp-path-progress-bar"
                    role="progressbar"
                    aria-valuenow={completedCount}
                    aria-valuemin={0}
                    aria-valuemax={pathTotal}
                    aria-label={`${completedCount} of ${pathTotal} steps passed`}
                  >
                    <i style={{ width: `${pathDonePct}%` }} />
                  </div>
                </div>
              ) : null}
            </div>
            <WeeklyPlanPanel
              data={data}
              editingWeekly={editingWeekly}
              weeklyHours={weeklyHours}
              weeklySaving={weeklySaving}
              onEdit={() => setEditingWeekly(true)}
              onChangeHours={setWeeklyHours}
              onSubmit={(e) => void submitWeekly(e)}
            />
          </section>

          <p className="emp-lp-callout" role="note">
            <strong>Suggested order</strong>
            <span>This is only a suggestion. Open any step when you are ready.</span>
          </p>

          <section className="emp-lp-sec">
            <div className="emp-lp-sec-head">
              <h2>Role skills</h2>
              <span className="cnt">
                {data.roleSkillGroups.length} skill{data.roleSkillGroups.length === 1 ? "" : "s"} · {roleStepCount}{" "}
                step{roleStepCount === 1 ? "" : "s"}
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
                  {data.otherSkillGroups.length} skill{data.otherSkillGroups.length === 1 ? "" : "s"} · {otherStepCount}{" "}
                  step{otherStepCount === 1 ? "" : "s"}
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
