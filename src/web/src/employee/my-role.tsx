import { useCallback, useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { getEmployeeRolePage, type EmployeeRolePage } from "../api";
import { EmployeeScreenShell } from "./employee-screen-shell";
import { RoleSkillRowCells } from "./employee-skill-display";
import { RoleAssignmentPendingCard } from "./role-assignment-pending";
import { useTitle } from "../ui";

export function MyRolePage() {
  const navigate = useNavigate();
  const [page, setPage] = useState<EmployeeRolePage | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  useTitle("My role");

  const reload = useCallback(() => {
    void getEmployeeRolePage()
      .then((next) => {
        setPage(next);
        setProblem(null);
      })
      .catch((error: unknown) => {
        setProblem(error instanceof Error ? error.message : "My role could not be loaded.");
      });
  }, []);

  useEffect(() => {
    reload();
  }, [reload]);

  useEffect(() => {
    if (window.location.hash !== "#role-proposal" || !page?.pending) return;
    document.getElementById("role-proposal")?.scrollIntoView({ behavior: "smooth", block: "start" });
  }, [page]);

  const showProgress = page?.lifecycle === "pursuing" || page?.lifecycle === "active";

  return (
    <EmployeeScreenShell activeSection="role">
      <header className="employee-screen-head">
        <div>
          <h1>My role</h1>
          <p className="employee-screen-who">Your assigned job role and skill benchmarks.</p>
        </div>
      </header>

      {problem ? (
        <p className="employee-screen-alert" role="alert">
          {problem}{" "}
          <button type="button" className="employee-btn-sm link" onClick={reload}>
            Try again
          </button>
        </p>
      ) : null}

      {!page && !problem ? <p className="employee-screen-summary">Loading…</p> : null}

      {page?.lifecycle === "none" ? (
        <article className="emp-role-empty-card">
          <p>Your people manager will assign a job role to you soon.</p>
        </article>
      ) : null}

      {page && page.lifecycle !== "none" ? (
        <>
          {page.banner ? (
            <section className={`emp-role-lifecycle${page.benchmarkAchieved ? " is-active" : ""}`}>
              <div>
                <h2 className="emp-role-lifecycle-title">{page.banner.title}</h2>
                <p>{page.banner.detail}</p>
              </div>
              {page.coreAssessable > 0 ? (
                <div className="emp-role-lifecycle-bar" aria-hidden="true">
                  <i style={{ width: `${Math.round((100 * page.coreAtTarget) / page.coreAssessable)}%` }} />
                </div>
              ) : null}
            </section>
          ) : null}

          {page.lifecycle === "pending" ? (
            <RoleAssignmentPendingCard
              onResolved={() => {
                reload();
                navigate("/workspace/assessments");
              }}
            />
          ) : null}

          {page.header ? (
            <article className="emp-role-detail-head">
              <div>
                <h2>
                  {page.header.roleName} · {page.header.levelCode}
                </h2>
                <p>{page.header.summary}</p>
                <div className="emp-role-chips">
                  {page.header.showTracks && page.header.trackName ? (
                    <span className="emp-role-chip">
                      Track <strong>{page.header.trackName}</strong>
                    </span>
                  ) : null}
                  {page.header.chips.map((chip) => (
                    <span key={`${chip.label}-${chip.value}`} className="emp-role-chip">
                      {chip.label} <strong>{chip.value}</strong>
                    </span>
                  ))}
                </div>
              </div>
            </article>
          ) : null}

          {page.sections.map((section) => (
            <section className="employee-sec" key={section.title}>
              <div className="employee-sec-head">
                <h2>{section.title}</h2>
                {section.hint ? <span className="cnt">{section.hint}</span> : null}
              </div>
              <div className="employee-card">
                <div className="employee-cols" aria-hidden="true">
                  <div>Skill</div>
                  <div>Benchmark</div>
                  {page.lifecycle === "pending" ? null : (
                    <>
                      <div>Verified</div>
                      <div>Level</div>
                      <div>Status</div>
                    </>
                  )}
                  <div />
                </div>
                {section.skills.map((skill) => (
                  <div className="employee-row" key={skill.skillCode}>
                    <div className="employee-row-main">
                      <div className="employee-skill">
                        <span className="name">{skill.name}</span>
                        <span className="id">{skill.skillCode}</span>
                      </div>
                      <RoleSkillRowCells
                        benchmark={skill.benchmark}
                        verified={skill.verifiedLevel}
                        status={skill.status}
                        showProgress={showProgress}
                      />
                      <div className="employee-act" />
                    </div>
                  </div>
                ))}
              </div>
            </section>
          ))}
        </>
      ) : null}
    </EmployeeScreenShell>
  );
}