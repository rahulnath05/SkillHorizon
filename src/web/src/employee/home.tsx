import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { getEmployeeHomeScreen, type EmployeeHomeScreen } from "../api";
import { EmployeeScreenShell } from "./employee-screen-shell";
import { useTitle } from "../ui";
import "./employee-home.css";

const MONTHS = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

function fmtDay(iso: string | null) {
  if (!iso) return "—";
  const [y, m, d] = iso.split("-").map(Number);
  if (!y || !m || !d) return iso;
  return `${d} ${MONTHS[m - 1]}`;
}

function tagClass(kind: string) {
  if (kind === "retake") return "emp-home-tag is-ok";
  if (kind === "review") return "emp-home-tag is-amber";
  return "emp-home-tag";
}

export function HomePage() {
  const navigate = useNavigate();
  const [data, setData] = useState<EmployeeHomeScreen | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  useTitle("Home");

  useEffect(() => {
    let live = true;
    void getEmployeeHomeScreen()
      .then((screen) => {
        if (!live) return;
        setData(screen);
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
    if (!data) return "";
    if (data.state === "none") return `${data.displayName} · No role assigned yet`;
    const role = data.roleTitle ?? "Role";
    const suffix = data.state === "pending" ? " · waiting for your review" : "";
    return `${data.displayName} · ${role}${suffix}`;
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
        </p>
      ) : null}

      {!data && !problem ? <p className="employee-screen-summary">Loading…</p> : null}

      {data?.state === "pending" && data.pending ? (
        <section className="emp-home-banner is-pending" aria-labelledby="emp-home-pending-title">
          <div className="ic" aria-hidden="true">
            &#9203;
          </div>
          <div className="txt">
            <h2 id="emp-home-pending-title">Role assigned for your review</h2>
            <p>
              Your manager assigned <strong>{data.pending.assignedRoleTitle}</strong>. Review the skills and approve to
              unlock assessments.
            </p>
            {data.pending.managerComment ? (
              <div className="emp-home-comment">
                <div className="from">Note from {data.pending.managerDisplayName}</div>
                <p>{data.pending.managerComment}</p>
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

      {data?.state === "none" ? (
        <section className="emp-home-banner is-none" aria-labelledby="emp-home-none-title">
          <div className="ic" aria-hidden="true">
            &#9675;
          </div>
          <div className="txt">
            <h2 id="emp-home-none-title">No role assigned yet</h2>
            <p>
              Your people manager will assign a job role to you soon. You can add skills you already have in the
              meantime.
            </p>
          </div>
          <div className="act">
            <button type="button" className="emp-home-btn-ghost" onClick={() => navigate("/workspace/skills")}>
              Add skills
            </button>
          </div>
        </section>
      ) : null}

      {data ? <SummaryCards data={data} onNavigate={(path) => navigate(path)} /> : null}

      {data ? (
        <div className="emp-home-cols">
          <section>
            <div className="emp-home-col-head">
              <h2>Up next</h2>
              <span className="hint">{data.state === "pursuing" ? "In suggested order" : ""}</span>
            </div>
            <div className="emp-home-stack">
              {data.upNext.length === 0 ? (
                <div className="emp-home-empty-next">Nothing to do right now.</div>
              ) : (
                data.upNext.map((item) => (
                  <article className="emp-home-act-card" key={`${item.kind}-${item.title}-${item.meta}`}>
                    <div className="body">
                      <span className={tagClass(item.kind)}>{item.tag}</span>
                      <h3>
                        {item.title} <span className="lvl">· {item.meta}</span>
                      </h3>
                      <p className="meta">{item.detail}</p>
                    </div>
                    <button
                      type="button"
                      className={item.primary ? "employee-screen-btn-primary" : "emp-home-btn-ghost"}
                      onClick={() => navigate(item.navigate)}
                    >
                      {item.actionLabel}
                    </button>
                  </article>
                ))
              )}
            </div>
          </section>

          <aside>
            <div className="emp-home-col-head">
              <h2>Your plan</h2>
            </div>
            <section className="emp-home-side-card emp-home-pace">
              <div className="hd">
                <h2>Study pace</h2>
                <Link className="emp-home-link" to="/workspace/learning-path">
                  Change plan
                </Link>
              </div>
              {data.state === "pursuing" ? (
                <>
                  <div className="big">
                    {data.studyPace.hoursPerWeek} hr <span>/ week</span>
                  </div>
                  <div className="est">
                    Est. finish <b>{fmtDay(data.studyPace.estFinishDate)}</b>
                  </div>
                  <div className="note">
                    Based on {data.learningPath.hoursLeft} hrs of reading left on your path.
                  </div>
                </>
              ) : (
                <>
                  <div className="big">
                    {data.studyPace.hoursPerWeek} hr <span>/ week</span>
                  </div>
                  <div className="est">
                    {data.state === "pending"
                      ? "Finish date appears once your path is built."
                      : "Finish date appears once you have a learning path."}
                  </div>
                </>
              )}
            </section>

            <section className="emp-home-side-card">
              <div className="hd">
                <h2>My skills</h2>
                <Link className="emp-home-link" to="/workspace/skills">
                  Manage skills
                </Link>
              </div>
              <div className="emp-home-sk-row">
                <div className="n">{data.skills.addedByYou}</div>
                <div className="d">skills added by you</div>
              </div>
              {data.state === "none" ? (
                <div className="emp-home-sk-row">
                  <div className="n">0</div>
                  <div className="d">
                    skills from your role
                    <small>No role assigned yet</small>
                  </div>
                </div>
              ) : data.state === "pending" ? (
                <div className="emp-home-sk-row">
                  <div className="n">{data.skills.fromRole}</div>
                  <div className="d">
                    skills from your role
                    <small>Waiting for your review</small>
                  </div>
                </div>
              ) : (
                <div className="emp-home-sk-row">
                  <div className="n">{data.skills.fromRole}</div>
                  <div className="d">
                    skills from your role
                    <small>
                      {data.readiness.met} met · {data.readiness.gaps} gaps · {data.readiness.notAssessed} not assessed
                    </small>
                  </div>
                </div>
              )}
            </section>
          </aside>
        </div>
      ) : null}
    </EmployeeScreenShell>
  );
}

function SummaryCards({ data, onNavigate }: { data: EmployeeHomeScreen; onNavigate: (path: string) => void }) {
  const r = data.readiness;
  const a = data.assessments;
  const p = data.learningPath;
  const roleLabel = data.roleTitle ?? "your role";

  if (data.state === "pursuing") {
    const pct = r.total ? Math.round((100 * r.met) / r.total) : 0;
    return (
      <div className="emp-home-summary">
        <button type="button" className="emp-home-sum" onClick={() => onNavigate("/workspace/role")}>
          <div className="k">
            <span>Role readiness</span>
          </div>
          <div className="big">
            <b>
              {r.met} / {r.total}
            </b>
            <span>skills at benchmark</span>
          </div>
          <div className="bar" role="progressbar" aria-valuenow={pct} aria-valuemin={0} aria-valuemax={100}>
            <i style={{ width: `${pct}%` }} />
          </div>
          <div className="pct">{pct}% ready</div>
          <div className="meta">
            {r.gaps} gaps · {r.notAssessed} not assessed yet
          </div>
          <div className="go">
            View my role <span aria-hidden="true">→</span>
          </div>
        </button>
        <button type="button" className="emp-home-sum" onClick={() => onNavigate("/workspace/assessments")}>
          <div className="k">
            <span>Assessments</span>
          </div>
          <div className="big">
            <b>{a.readyNow}</b>
            <span>ready now</span>
          </div>
          <div className="meta">
            {a.readyForRetake} ready for retake · {a.onCooldown} on cooldown
          </div>
          <div className="go">
            Open assessments <span aria-hidden="true">→</span>
          </div>
        </button>
        <button type="button" className="emp-home-sum" onClick={() => onNavigate("/workspace/learning-path")}>
          <div className="k">
            <span>Learning path</span>
          </div>
          <div className="big">
            <b>
              {p.stepsPassed} / {p.stepsTotal}
            </b>
            <span>steps passed</span>
          </div>
          <div className="meta">
            {p.hoursLeft} hrs reading left · Est. {fmtDay(p.estFinishDate)}
          </div>
          <div className="go">
            Open learning path <span aria-hidden="true">→</span>
          </div>
        </button>
      </div>
    );
  }

  if (data.state === "pending") {
    return (
      <div className="emp-home-summary">
        <button type="button" className="emp-home-sum" onClick={() => onNavigate("/workspace/role#role-proposal")}>
          <div className="k">
            <span>Role readiness</span>
          </div>
          <div className="big">
            <b className="empty">{r.total} skills</b>
            <span>in {roleLabel}</span>
          </div>
          <div className="meta">Review the role to see benchmarks</div>
          <div className="go">
            Review role <span aria-hidden="true">→</span>
          </div>
        </button>
        <button type="button" className="emp-home-sum is-muted" disabled>
          <div className="k">
            <span>Assessments</span>
          </div>
          <div className="big">
            <b className="locked">Locked until role approved</b>
          </div>
          <div className="meta">Assessments open once you approve your role</div>
          <div className="go">Waiting for approval</div>
        </button>
        <button type="button" className="emp-home-sum is-muted" disabled>
          <div className="k">
            <span>Learning path</span>
          </div>
          <div className="big">
            <b className="empty">Not started</b>
          </div>
          <div className="meta">Your path is built after your first assessments</div>
          <div className="go">Opens after approval</div>
        </button>
      </div>
    );
  }

  return (
    <div className="emp-home-summary">
      <button type="button" className="emp-home-sum is-muted" onClick={() => onNavigate("/workspace/role")}>
        <div className="k">
          <span>Role readiness</span>
        </div>
        <div className="big">
          <b className="empty">No role yet</b>
        </div>
        <div className="meta">Readiness appears once a role is assigned</div>
        <div className="go">
          View my role <span aria-hidden="true">→</span>
        </div>
      </button>
      <button type="button" className="emp-home-sum" onClick={() => onNavigate("/workspace/assessments")}>
        <div className="k">
          <span>Assessments</span>
        </div>
        <div className="big">
          <b>{a.readyNow}</b>
          <span>skills you can assess</span>
        </div>
        <div className="meta">Skills you added yourself</div>
        <div className="go">
          Open assessments <span aria-hidden="true">→</span>
        </div>
      </button>
      <button type="button" className="emp-home-sum is-muted" onClick={() => onNavigate("/workspace/learning-path")}>
        <div className="k">
          <span>Learning path</span>
        </div>
        <div className="big">
          <b>0</b>
          <span>steps</span>
        </div>
        <div className="meta">Steps appear after your assessments</div>
        <div className="go">
          Open learning path <span aria-hidden="true">→</span>
        </div>
      </button>
    </div>
  );
}