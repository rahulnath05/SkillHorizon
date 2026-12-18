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

  function lifecycleBadge(lifecycle: EmployeeRolePage["lifecycle"]) {
    if (lifecycle === "pending") return "Pending approval";
    if (lifecycle === "active") return "Active in role";
    if (lifecycle === "pursuing") return "Pursuing role";
    return "Role";
  }

  return (
    <EmployeeScreenShell>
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
            <section
              className={`emp-role-lifecycle is-${page.lifecycle}`}
              aria-labelledby="emp-role-lifecycle-title"
            >
              <div className="emp-role-lifecycle-top">
                <span className="emp-role-lifecycle-badge">{lifecycleBadge(page.lifecycle)}</span>
                <h2 id="emp-role-lifecycle-title" className="emp-role-lifecycle-title">
                  {page.banner.title}
                </h2>
              </div>
              {page.coreAssessable > 0 && showProgress ? (
                <div className="emp-role-lifecycle-body">
                  <div className="emp-role-lifecycle-metric" aria-hidden="true">
                    <span className="emp-role-lifecycle-count">
                      <strong>{page.coreAtTarget}</strong>
                      <span className="emp-role-lifecycle-count-sep">/</span>
                      {page.coreAssessable}
                    </span>
                    <span className="emp-role-lifecycle-count-label">at benchmark</span>
                  </div>
                  <div className="emp-role-lifecycle-track-wrap">
                    <div className="emp-role-lifecycle-bar-meta">
                      <p className="emp-role-lifecycle-detail">{page.banner.detail}</p>
                      <span className="emp-role-lifecycle-pct">
                        {Math.round((100 * page.coreAtTarget) / page.coreAssessable)}%
                      </span>
                    </div>
                    <div
                      className="emp-role-lifecycle-bar"
                      role="progressbar"
                      aria-valuenow={page.coreAtTarget}
                      aria-valuemin={0}
                      aria-valuemax={page.coreAssessable}
                      aria-label={page.banner.detail}
                    >
                      <i style={{ width: `${Math.round((100 * page.coreAtTarget) / page.coreAssessable)}%` }} />
                    </div>
                  </div>
                </div>
              ) : (
                <p className="emp-role-lifecycle-detail emp-role-lifecycle-detail--solo">{page.banner.detail}</p>
              )}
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