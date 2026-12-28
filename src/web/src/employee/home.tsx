import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import {
  getEmployeeHomeTimeline,
  getEmployeeRoleMappingPending,
  type EmployeeHomeTimelineResponse,
  type RoleMappingPendingAssignment,
} from "../api";
import { EmployeeScreenShell } from "./employee-screen-shell";
import { HomeTimelineDashboard, HomeTimelineUnassigned } from "./home-timeline-dashboard";
import { useTitle } from "../ui";
import "./employee-home.css";

export function HomePage() {
  const navigate = useNavigate();
  const [timeline, setTimeline] = useState<EmployeeHomeTimelineResponse | null>(null);
  const [pending, setPending] = useState<RoleMappingPendingAssignment | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  useTitle("Home");

  useEffect(() => {
    let live = true;
    void Promise.all([getEmployeeHomeTimeline(), getEmployeeRoleMappingPending()])
      .then(([homeTimeline, pendingRole]) => {
        if (!live) return;
        setTimeline(homeTimeline);
        setPending(pendingRole);
        setProblem(null);
      })
      .catch((error: unknown) => {
        if (!live) return;
        setProblem(error instanceof Error ? error.message : "Home could not be loaded.");
      });
    return () => {
      live = false;
    };
  }, []);

  const subtitle = (() => {
    if (!timeline) return "";
    if (timeline.hasActiveRole && timeline.timeline) return timeline.timeline.role.roleName;
    if (pending) return `${pending.roleName} · waiting for your review`;
    return "No role assigned yet";
  })();

  return (
    <EmployeeScreenShell>
      <header className="emp-home-head">
        <h1>Home</h1>
        <p className="emp-home-sub">{subtitle}</p>
      </header>

      {problem ? (
        <p className="employee-screen-alert" role="alert">
          {problem}
          <button type="button" className="team-retry" onClick={() => window.location.reload()}>
            Try again
          </button>
        </p>
      ) : null}

      {!timeline && !problem ? <p className="employee-screen-summary">Loading…</p> : null}

      {pending && !timeline?.hasActiveRole ? (
        <section className="emp-home-banner is-pending" aria-labelledby="emp-home-pending-title">
          <div className="ic" aria-hidden="true">
            ⏳
          </div>
          <div className="txt">
            <h2 id="emp-home-pending-title">Role assigned for your review</h2>
            <p>
              Your manager assigned <strong>{pending.roleName}</strong>. Review the skills and approve to unlock your
              readiness plan.
            </p>
            {pending.managerComment ? (
              <div className="emp-home-comment">
                <div className="from">Note from {pending.managerDisplayName}</div>
                <p>{pending.managerComment}</p>
              </div>
            ) : null}
          </div>
          <div className="act">
            <button
              type="button"
              className="employee-screen-btn-primary"
              onClick={() => navigate("/workspace/role#role-proposal")}
            >
              Review role
            </button>
          </div>
        </section>
      ) : null}

      {timeline && !timeline.hasActiveRole && !pending ? (
        <HomeTimelineUnassigned onMyRole={() => navigate("/workspace/role")} />
      ) : null}

      {timeline?.hasActiveRole && timeline.timeline ? (
        <HomeTimelineDashboard
          timeline={timeline.timeline}
          onOpenLearningPlan={() => navigate("/workspace/learning-path")}
        />
      ) : null}
    </EmployeeScreenShell>
  );
}