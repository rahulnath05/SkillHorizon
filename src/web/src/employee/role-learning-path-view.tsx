import { Link } from "react-router-dom";
import type { EmployeeRoleLearningPathPayload, LearningPathScreen } from "../api";
import { fmtShortDate } from "./home-timeline-utils";
import {
  primaryLessonStepId,
  SKILL_FILTERS,
  skillMatchesFilter,
  workTypeLabel,
  type SkillStatusFilter,
} from "./role-learning-path-utils";

type Props = {
  learningPath: EmployeeRoleLearningPathPayload;
  lessonScreen: LearningPathScreen | null;
  activeFilter: SkillStatusFilter;
  onFilterChange: (filter: SkillStatusFilter) => void;
};

export function RoleLearningPathUnassigned() {
  return (
    <section className="emp-rl-empty" aria-labelledby="emp-rl-empty-title">
      <h2 id="emp-rl-empty-title">No role assigned yet</h2>
      <p>Your readiness learning plan appears here once a job role is approved. Review role details anytime.</p>
      <Link className="emp-lp-btn-sm primary" to="/workspace/role">
        Go to My role
      </Link>
    </section>
  );
}

export function RoleLearningPathView({ learningPath, lessonScreen, activeFilter, onFilterChange }: Props) {
  const { role, skills, filterCounts, alerts } = learningPath;
  const visible = skills.filter((s) => skillMatchesFilter(s, activeFilter));

  return (
    <div className="emp-rl">
      <header className="emp-rl-header">
        <div className="emp-rl-header-main">
          <p className="emp-rl-eyebrow">Role readiness plan</p>
          <h2 className="emp-rl-role-name">{role.roleName}</h2>
          <p className="emp-rl-window">
            Day {role.dayCount} of {role.windowDays}
            <span aria-hidden="true"> · </span>
            {role.pctWindowUsed}% consumed
            <span aria-hidden="true"> · </span>
            Due <time dateTime={role.dueAt}>{fmtShortDate(role.dueAt.slice(0, 10))}</time>
          </p>
        </div>
        <div className="emp-rl-header-meta">
          {role.isOverdue ? <span className="emp-rl-overdue">Overdue</span> : null}
          <p className="emp-rl-retake">
            Retakes: <strong>No cool-down</strong> · review recommended
          </p>
        </div>
      </header>

      {alerts.length > 0 ? (
        <section className="emp-rl-alerts" aria-label="Slippage and retake alerts">
          <ul>
            {alerts.map((alert) => (
              <li key={`${alert.skillCode}-${alert.alertKind}`}>
                <strong>{alert.skillName}</strong>
                <span>{alert.message}</span>
              </li>
            ))}
          </ul>
        </section>
      ) : null}

      <div className="emp-rl-filters" role="tablist" aria-label="Skill status filters">
        {SKILL_FILTERS.map((pill) => (
          <button
            key={pill.id}
            type="button"
            role="tab"
            aria-selected={activeFilter === pill.id}
            className={`emp-rl-pill${activeFilter === pill.id ? " is-active" : ""}`}
            onClick={() => onFilterChange(pill.id)}
          >
            {pill.label}
            <span className="emp-rl-pill-count">{filterCounts[pill.countKey]}</span>
          </button>
        ))}
      </div>

      <section className="emp-rl-list" aria-label="Role skills">
        {visible.length === 0 ? (
          <p className="emp-rl-list-empty">No skills in this filter.</p>
        ) : (
          <ul>
            {visible.map((skill) => (
              <SkillRow key={skill.skillCode} skill={skill} lessonScreen={lessonScreen} />
            ))}
          </ul>
        )}
      </section>
    </div>
  );
}

function SkillRow({
  skill,
  lessonScreen,
}: {
  skill: EmployeeRoleLearningPathPayload["skills"][number];
  lessonScreen: LearningPathScreen | null;
}) {
  const stepId = primaryLessonStepId(lessonScreen, skill.skillCode);
  const lessonHref = stepId
    ? `/workspace/learning-path-step?step=${encodeURIComponent(stepId)}`
    : null;
  const assessHref = `/workspace/start-assessment?skill=${encodeURIComponent(skill.skillCode)}`;

  const deadline =
    skill.status === "retake_pending" && skill.softRetakeStartDate
      ? `Soft retake from ${fmtShortDate(skill.softRetakeStartDate)}`
      : skill.latestStartDate
        ? `Start by ${fmtShortDate(skill.latestStartDate)}`
        : null;

  return (
    <li
      className={`emp-rl-skill${skill.isSlipping ? " is-slipping" : ""}`}
      data-skill-code={skill.skillCode}
      data-status={skill.status}
    >
      <div className="emp-rl-skill-main">
        <div className="emp-rl-skill-hd">
          <h3>{skill.skillName}</h3>
          <span className="emp-rl-code">{skill.skillCode}</span>
        </div>
        <p className="emp-rl-levels">
          L{skill.currentLevel} → L{skill.targetLevel}
          <span className="emp-rl-work">{workTypeLabel(skill.workType)}</span>
        </p>
        {deadline ? <p className="emp-rl-deadline">{deadline}</p> : null}
        {skill.status === "retake_pending" && skill.missedSubTopics.length > 0 ? (
          <div className="emp-rl-missed">
            <p className="emp-rl-missed-title">Missed topics to review</p>
            <ul>
              {skill.missedSubTopics.map((topic) => (
                <li key={topic}>{topic}</li>
              ))}
            </ul>
          </div>
        ) : null}
      </div>
      <div className="emp-rl-skill-side">
        <StatusBadge status={skill.status} label={skill.statusLabel} />
        <SkillActions skill={skill} lessonHref={lessonHref} assessHref={assessHref} />
      </div>
    </li>
  );
}

function StatusBadge({ status, label }: { status: string; label: string }) {
  const slug = status.replace(/_/g, "-");
  return <span className={`emp-rl-status is-${slug}`}>{label}</span>;
}

function SkillActions({
  skill,
  lessonHref,
  assessHref,
}: {
  skill: EmployeeRoleLearningPathPayload["skills"][number];
  lessonHref: string | null;
  assessHref: string;
}) {
  if (skill.status === "cleared") {
    return <p className="emp-rl-done-note">Cleared at target level</p>;
  }

  if (skill.status === "retake_pending") {
    return (
      <div className="emp-rl-actions">
        {lessonHref ? (
          <Link className="emp-lp-btn-sm" to={lessonHref}>
            Review materials
          </Link>
        ) : null}
        <Link className="emp-lp-btn-sm primary" to={assessHref}>
          Retake assessment
        </Link>
        <span className="emp-rl-unlocked">Ready now — no cool-down</span>
      </div>
    );
  }

  if (skill.status === "assessment_pending") {
    return (
      <div className="emp-rl-actions">
        <Link className="emp-lp-btn-sm primary" to={assessHref}>
          Start assessment
        </Link>
      </div>
    );
  }

  return (
    <div className="emp-rl-actions">
      {lessonHref ? (
        <Link className="emp-lp-btn-sm primary" to={lessonHref}>
          {skill.status === "benchmark_learning" || skill.status === "not_started" ? "Continue lessons" : "Open lesson"}
        </Link>
      ) : (
        <Link className="emp-lp-btn-sm" to={assessHref}>
          Take assessment
        </Link>
      )}
    </div>
  );
}