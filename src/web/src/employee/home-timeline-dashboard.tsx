import type { ReactNode } from "react";
import type { EmployeeHomeTimelinePayload } from "../api";
import { fmtInstant, fmtShortDate, pendingTrackLabel, timelineProgressPct } from "./home-timeline-utils";

type Props = {
  timeline: EmployeeHomeTimelinePayload;
  onOpenLearningPlan: () => void;
};

export function HomeTimelineDashboard({ timeline, onOpenLearningPlan }: Props) {
  const { role, metrics, checkpoints, weeklyActivity, bufferForecast } = timeline;
  const progress = timelineProgressPct(role.dayCount, role.windowDays);
  const overdueDays = role.isOverdue ? Math.max(0, role.dayCount - role.windowDays) : 0;

  const milestoneDays = [
    { label: "Day 0", day: 0 },
    ...checkpoints.map((c) => ({ label: `${c.checkpointPercent}%`, day: c.checkpointDay })),
    { label: "Due", day: role.windowDays },
  ];

  return (
    <div className="emp-tl-dashboard">
      <section className="emp-tl-role-card" aria-labelledby="emp-tl-role-title">
        <div className="emp-tl-role-main">
          <p className="emp-tl-eyebrow">Active role</p>
          <h2 id="emp-tl-role-title">{role.roleName}</h2>
          <p className="emp-tl-role-dates">
            Assigned <time dateTime={role.assignedAt}>{fmtInstant(role.assignedAt)}</time>
            <span aria-hidden="true"> · </span>
            Deadline <time dateTime={role.dueAt}>{fmtInstant(role.dueAt)}</time>
          </p>
        </div>
        <p className="emp-tl-retake-policy">
          Retakes: <strong>No cool-down</strong> · review recommended
        </p>
      </section>

      <p className="emp-tl-summary">{timeline.statusSummary}</p>

      <div className="emp-tl-kpis">
        <KpiCard
          title="Window"
          primary={`Day ${role.dayCount} of ${role.windowDays}`}
          detail={`${role.pctWindowUsed}% of window used`}
          footnote={
            role.isOverdue
              ? `${overdueDays} day${overdueDays === 1 ? "" : "s"} past due`
              : `${role.daysLeft} day${role.daysLeft === 1 ? "" : "s"} remaining`
          }
          tone={role.isOverdue ? "alert" : "default"}
        />
        <KpiCard
          title="Cleared vs expected"
          primary={
            <>
              <b>{metrics.actualCleared}</b> / {metrics.expectedCleared}
            </>
          }
          detail="skills cleared"
          footnote={
            metrics.retakePendingCount > 0
              ? `${metrics.retakePendingCount} retake${metrics.retakePendingCount === 1 ? "" : "s"} pending`
              : metrics.clearedGap > 0
                ? `${metrics.clearedGap} behind expected`
                : "On or ahead of pace"
          }
          tone={metrics.clearedGap > 0 || metrics.retakePendingCount > 0 ? "warn" : "ok"}
        />
        <KpiCard
          title="Started vs expected"
          primary={
            <>
              <b>{metrics.actualStarted}</b> / {metrics.expectedStarted}
            </>
          }
          detail="skills started"
          footnote={metrics.startedGap > 0 ? `${metrics.startedGap} behind expected` : "On or ahead of pace"}
          tone={metrics.startedGap > 0 ? "warn" : "default"}
        />
        <KpiCard
          title="Weekly cleared"
          primary={
            <>
              <b>{weeklyActivity.clearedThisWeek}</b> vs {weeklyActivity.clearedLastWeek}
            </>
          }
          detail="this week vs last"
          footnote={`${weeklyActivity.attemptsThisWeek} attempt${weeklyActivity.attemptsThisWeek === 1 ? "" : "s"} this week · ${weeklyActivity.startedThisWeek} skill${weeklyActivity.startedThisWeek === 1 ? "" : "s"} started`}
        />
      </div>

      <section
        className={`emp-tl-track-wrap${role.isOverdue ? " is-overdue" : ""}`}
        aria-label="60-day readiness timeline"
      >
        <div className="emp-tl-track-head">
          <h2>Readiness window</h2>
          <span className="emp-tl-today-label">
            Today: Day {role.dayCount}
            {role.isOverdue ? " (overdue)" : ""}
          </span>
        </div>
        <div className="emp-tl-track">
          <div className="emp-tl-track-fill" style={{ width: `${Math.min(100, progress)}%` }} />
          <div
            className="emp-tl-today-marker"
            style={{ left: `${Math.min(100, progress)}%` }}
            aria-hidden="true"
          >
            <span />
          </div>
          {milestoneDays.map((m) => (
            <div
              key={`${m.label}-${m.day}`}
              className="emp-tl-milestone"
              style={{ left: `${role.windowDays === 0 ? 0 : (m.day / role.windowDays) * 100}%` }}
            >
              <i />
              <span>{m.label}</span>
              <small>Day {m.day}</small>
            </div>
          ))}
        </div>
      </section>

      <div className="emp-tl-callouts">
        <section className="emp-tl-callout" aria-labelledby="emp-tl-pace-title">
          <h2 id="emp-tl-pace-title">Pace gap &amp; retake loop</h2>
          <dl className="emp-tl-dl">
            <div>
              <dt>Cleared</dt>
              <dd>
                {metrics.actualCleared} actual · {metrics.expectedCleared} expected
              </dd>
            </div>
            <div>
              <dt>Started</dt>
              <dd>
                {metrics.actualStarted} actual · {metrics.expectedStarted} expected
              </dd>
            </div>
          </dl>
          <p className="emp-tl-callout-note">{timeline.slippageReason ?? "No slippage pattern flagged right now."}</p>
        </section>

        <section className="emp-tl-callout" aria-labelledby="emp-tl-next-title">
          <h2 id="emp-tl-next-title">Next recommended action</h2>
          {timeline.nextAction ? (
            <>
              <p className="emp-tl-next-skill">
                <strong>{timeline.nextAction.skillName}</strong>
                <span className="emp-tl-levels">
                  L{timeline.nextAction.currentLevel} → L{timeline.nextAction.targetLevel}
                </span>
              </p>
              <p className="emp-tl-next-text">{timeline.nextAction.actionText}</p>
              {timeline.nextAction.missedSubTopics.length > 0 ? (
                <ul className="emp-tl-topics">
                  {timeline.nextAction.missedSubTopics.map((topic) => (
                    <li key={topic}>{topic}</li>
                  ))}
                </ul>
              ) : null}
              {timeline.nextAction.startByDate ? (
                <p className="emp-tl-by-date">Start by {fmtShortDate(timeline.nextAction.startByDate)}</p>
              ) : null}
            </>
          ) : (
            <p className="emp-tl-callout-note">No open action right now.</p>
          )}
        </section>
      </div>

      <div className="emp-tl-bottom">
        <section aria-labelledby="emp-tl-urgent-title">
          <h2 id="emp-tl-urgent-title">Most urgent open skills</h2>
          <ul className="emp-tl-urgent-list">
            {timeline.urgentSkills.length === 0 ? (
              <li className="emp-tl-urgent-empty">No open skills need attention right now.</li>
            ) : (
              timeline.urgentSkills.map((skill) => (
                <li key={skill.skillCode} className="emp-tl-urgent-item">
                  <div className="emp-tl-urgent-hd">
                    <strong>{skill.skillName}</strong>
                    <span className={`emp-tl-badge is-${skill.pendingTrack.replace(/_/g, "-")}`}>
                      {pendingTrackLabel(skill.pendingTrack)}
                    </span>
                  </div>
                  <p className="emp-tl-urgent-meta">
                    Target L{skill.targetLevel}
                    {skill.latestStartDate ? (
                      <>
                        {" "}
                        · Start by {fmtShortDate(skill.latestStartDate)}
                      </>
                    ) : null}
                    {skill.softRetakeStartDate ? (
                      <>
                        {" "}
                        · Soft retake from {fmtShortDate(skill.softRetakeStartDate)}
                      </>
                    ) : null}
                  </p>
                  {skill.missedSubTopics.length > 0 ? (
                    <ul className="emp-tl-topics is-compact">
                      {skill.missedSubTopics.map((topic) => (
                        <li key={topic}>{topic}</li>
                      ))}
                    </ul>
                  ) : null}
                </li>
              ))
            )}
          </ul>
        </section>

        <section className="emp-tl-momentum" aria-labelledby="emp-tl-momentum-title">
          <h2 id="emp-tl-momentum-title">Weekly momentum &amp; buffer</h2>
          <dl className="emp-tl-dl">
            <div>
              <dt>Cleared</dt>
              <dd>
                {weeklyActivity.clearedThisWeek} this week · {weeklyActivity.clearedLastWeek} last week
              </dd>
            </div>
            <div>
              <dt>Attempts</dt>
              <dd>
                {weeklyActivity.attemptsThisWeek} this week · {weeklyActivity.attemptsLastWeek} last week
              </dd>
            </div>
          </dl>
          <p className="emp-tl-open-tracks">
            Open: {weeklyActivity.openByTrack.retakePending} retake ·{" "}
            {weeklyActivity.openByTrack.benchmarkLearning} learning ·{" "}
            {weeklyActivity.openByTrack.assessmentPending} assessment ·{" "}
            {weeklyActivity.openByTrack.notStarted} not started
          </p>
          {bufferForecast.projectedFinishDay != null ? (
            <p className="emp-tl-projected">
              Projected finish around Day {bufferForecast.projectedFinishDay}
              {bufferForecast.projectedFinishDate
                ? ` (${fmtShortDate(bufferForecast.projectedFinishDate)})`
                : ""}
              {bufferForecast.bufferDays != null ? ` · ${bufferForecast.bufferDays} day buffer` : ""}
            </p>
          ) : null}
          <p className="emp-tl-motivation">{bufferForecast.motivationSentence}</p>
          <button type="button" className="employee-screen-btn-primary emp-tl-cta" onClick={onOpenLearningPlan}>
            Open full learning plan
          </button>
        </section>
      </div>
    </div>
  );
}

function KpiCard({
  title,
  primary,
  detail,
  footnote,
  tone = "default",
}: {
  title: string;
  primary: ReactNode;
  detail: string;
  footnote: string;
  tone?: "default" | "warn" | "ok" | "alert";
}) {
  return (
    <article className={`emp-tl-kpi is-${tone}`}>
      <p className="emp-tl-kpi-label">{title}</p>
      <p className="emp-tl-kpi-primary">{primary}</p>
      <p className="emp-tl-kpi-detail">{detail}</p>
      <p className="emp-tl-kpi-foot">{footnote}</p>
    </article>
  );
}

export function HomeTimelineUnassigned({ onMyRole }: { onMyRole: () => void }) {
  return (
    <section className="emp-home-banner is-none" aria-labelledby="emp-home-none-title">
      <div className="ic" aria-hidden="true">
        ○
      </div>
      <div className="txt">
        <h2 id="emp-home-none-title">No role assigned yet</h2>
        <p>Your people manager will assign a job role when you are ready. You can review role details anytime.</p>
      </div>
      <div className="act">
        <button type="button" className="employee-screen-btn-primary" onClick={onMyRole}>
          Go to My role
        </button>
      </div>
    </section>
  );
}