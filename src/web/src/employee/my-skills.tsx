import { useCallback, useEffect, useState, type ReactNode } from "react";
import { Link, useNavigate } from "react-router-dom";
import {
  getEmployeeRoleMappingPending,
  getMySkillHistory,
  getMySkills,
  type EmployeeMySkillRow,
  type EmployeeMySkills,
  type EmployeeSkillSittingHistory,
} from "../api";
import { EmployeeScreenShell } from "./employee-screen-shell";
import { RoleAssignmentPendingCard } from "./role-assignment-pending";
import { useTitle } from "../ui";

const MONTHS = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

function shortDate(iso: string) {
  const day = iso.slice(0, 10);
  const d = new Date(`${day}T00:00:00`);
  return `${d.getDate()} ${MONTHS[d.getMonth()]}`;
}

function levelLabel(level: number | null) {
  return level === null ? "—" : `L${level}`;
}

const STATUS_LABEL: Record<EmployeeMySkillRow["status"], string> = {
  gap: "Gap",
  at_target: "At target",
  not_tested: "Not tested",
  not_assessable: "Not assessable",
};

const STATUS_CLASS: Record<EmployeeMySkillRow["status"], string> = {
  gap: "gap",
  at_target: "met",
  not_tested: "nt",
  not_assessable: "na",
};

function levelBar(skill: EmployeeMySkillRow) {
  if (skill.status === "not_assessable") {
    return (
      <div className="employee-lbar" aria-hidden="true">
        {Array.from({ length: 5 }, (_, index) => (
          <i key={index} />
        ))}
      </div>
    );
  }
  const verified = skill.verifiedLevel ?? 0;
  return (
    <div
      className="employee-lbar"
      role="img"
      aria-label={`Level ${verified || "not assessed"}, target L${skill.targetLevel}`}
    >
      {[1, 2, 3, 4, 5].map((band) => {
        const on = band <= verified;
        const tgt = !on && band <= skill.targetLevel;
        return <i key={band} className={[on ? "on" : "", tgt ? "tgt" : ""].filter(Boolean).join(" ")} />;
      })}
    </div>
  );
}

function cooldownActive(until: string | null) {
  if (!until) return false;
  return new Date(until).getTime() > Date.now();
}

function SkillHistory({ skill }: { skill: EmployeeMySkillRow }) {
  const [open, setOpen] = useState(false);
  const [rows, setRows] = useState<EmployeeSkillSittingHistory[] | null>(null);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    if (!open || rows !== null) return;
    let live = true;
    setLoading(true);
    void getMySkillHistory(skill.skillCode)
      .then((payload) => {
        if (live) setRows(payload.history);
      })
      .catch(() => {
        if (live) setRows([]);
      })
      .finally(() => {
        if (live) setLoading(false);
      });
    return () => {
      live = false;
    };
  }, [open, rows, skill.skillCode]);

  if (skill.status === "not_assessable") {
    return (
      <div className="employee-hist">
        <span className="none">Assessment not available yet</span>
      </div>
    );
  }

  if (!skill.lastAssessedAt) {
    if (skill.verifiedLevel !== null && skill.status !== "not_tested") {
      const summary = `${levelLabel(skill.verifiedLevel)} verified · ${STATUS_LABEL[skill.status]}`;
      return (
        <div className="employee-hist">
          <span className="none">{summary}</span>
        </div>
      );
    }

    return (
      <div className="employee-hist">
        <span className="none">Not assessed yet</span>
      </div>
    );
  }

  const summary =
    `Last assessed ${shortDate(skill.lastAssessedAt)}` +
    (skill.verifiedLevel !== null ? ` · ${levelLabel(skill.verifiedLevel)} verified` : "");

  return (
    <div className="employee-hist">
      <details
        open={open}
        onToggle={(event) => {
          setOpen((event.target as HTMLDetailsElement).open);
        }}
      >
        <summary>{summary}</summary>
        {loading ? <p className="none">Loading history…</p> : null}
        {rows && rows.length === 0 ? <p className="none">No past sittings</p> : null}
        {rows && rows.length > 0 ? (
          <ul>
            {rows.map((row) => (
              <li key={`${row.date}-${row.level}`}>
                <span>{shortDate(row.date)}</span>
                <span>
                  {row.passed ? (
                    <b>{levelLabel(row.level)} verified</b>
                  ) : (
                    <>{levelLabel(row.level)} not passed</>
                  )}
                </span>
                <span>{row.passed ? "Passed" : "Did not pass"}</span>
              </li>
            ))}
          </ul>
        ) : null}
      </details>
    </div>
  );
}

function SkillRow({ skill, roleLocked }: { skill: EmployeeMySkillRow; roleLocked?: boolean }) {
  const navigate = useNavigate();
  const na = skill.status === "not_assessable";
  const cool = cooldownActive(skill.cooldownUntil);

  let action: ReactNode = null;
  if (!na) {
    if (roleLocked) {
      action = <span className="employee-cool">Approve your assigned role first</span>;
    } else if (cool && skill.cooldownUntil) {
      action = <span className="employee-cool">Retake available on {shortDate(skill.cooldownUntil)}</span>;
    } else if (skill.status === "gap") {
      action = (
        <Link
          className="employee-btn-sm"
          to={`/workspace/learning-path?skill=${encodeURIComponent(skill.skillCode)}`}
        >
          Start learning
        </Link>
      );
    } else if (skill.status === "not_tested") {
      action = (
        <button
          type="button"
          className="employee-btn-sm"
          onClick={() =>
            navigate(`/workspace/start-assessment?skill=${encodeURIComponent(skill.skillCode)}`)
          }
        >
          Take assessment
        </button>
      );
    } else if (skill.status === "at_target") {
      action = (
        <button
          type="button"
          className="employee-btn-sm link"
          onClick={() =>
            navigate(`/workspace/start-assessment?skill=${encodeURIComponent(skill.skillCode)}`)
          }
        >
          Reassess
        </button>
      );
    }
  }

  return (
    <div className={`employee-row${na ? " is-na" : ""}`}>
      <div className="employee-row-main">
        <div className="employee-skill">
          <span className="name">{skill.name}</span>
          <span className="id">{skill.skillCode}</span>
        </div>
        <div>
          <span className={`employee-tag${skill.isCore ? "" : " is-other"}`}>
            {skill.isCore ? "Core" : "Other"}
          </span>
        </div>
        <div className="employee-lvl">{levelLabel(skill.targetLevel)}</div>
        <div className={`employee-lvl${skill.verifiedLevel === null ? " is-none" : ""}`}>
          {na ? "—" : levelLabel(skill.verifiedLevel)}
        </div>
        <div>{levelBar(skill)}</div>
        <div>
          <span className={`employee-st ${STATUS_CLASS[skill.status]}`}>{STATUS_LABEL[skill.status]}</span>
        </div>
        <div className="employee-act">{action}</div>
      </div>
      <SkillHistory skill={skill} />
    </div>
  );
}

function BenchmarkCard({ data }: { data: EmployeeMySkills }) {
  const left = data.coreAssessable - data.coreAtTarget;
  const pct = data.coreAssessable ? Math.round((100 * data.coreAtTarget) / data.coreAssessable) : 0;
  const empty = data.coreAssessable === 0;
  const achieved = !empty && data.benchmarkAchieved;
  return (
    <section className={`employee-bench${achieved ? " is-achieved" : ""}`}>
      <div className="icon" aria-hidden="true">
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
          <circle cx="12" cy="9" r="5.5" />
          <path d="M8.5 13.5 7 21l5-2.5 5 2.5-1.5-7.5" />
        </svg>
      </div>
      <div className="txt">
        <div className="title">Benchmark {achieved ? "achieved" : "not yet achieved"}</div>
        <div className="sub">
          {empty
            ? "No assessable core skills on your record yet. They appear when a job role is assigned."
            : achieved
              ? "Every core skill is at its target level."
              : `${left} more core skill${left === 1 ? "" : "s"} to reach target. It turns on automatically when every core skill is at target.`}
        </div>
      </div>
      <div className="prog">
        <div className="lbl">
          <span>Core skills at target</span>
          <span>
            {data.coreAtTarget} of {data.coreAssessable}
          </span>
        </div>
        <div className="employee-bar">
          <i style={{ width: `${pct}%` }} />
        </div>
      </div>
    </section>
  );
}

function SkillTable({
  title,
  other,
  rows,
  roleLocked,
}: {
  title: string;
  other?: boolean;
  rows: EmployeeMySkillRow[];
  roleLocked?: boolean;
}) {
  if (rows.length === 0) return null;
  return (
    <section className={`employee-sec${other ? " is-other" : ""}`}>
      <div className="employee-sec-head">
        <h2>{title}</h2>
        <span className="cnt">
          {rows.length} skill{rows.length === 1 ? "" : "s"}
        </span>
      </div>
      <div className="employee-card">
        <div className="employee-cols" aria-hidden="true">
          <div>Skill</div>
          <div>Type</div>
          <div>Target</div>
          <div>Verified</div>
          <div>Level</div>
          <div>Status</div>
          <div />
        </div>
        {rows.map((skill) => (
          <SkillRow key={skill.skillCode} skill={skill} roleLocked={roleLocked} />
        ))}
      </div>
    </section>
  );
}

export function MySkillsPage() {
  const [data, setData] = useState<EmployeeMySkills | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const [roleLocked, setRoleLocked] = useState(false);
  useTitle("My skills");

  const syncRolePending = useCallback(() => {
    void getEmployeeRoleMappingPending()
      .then((row) => setRoleLocked(row !== null))
      .catch(() => setRoleLocked(false));
  }, []);

  const reload = useCallback(() => {
    void getMySkills()
      .then((next) => {
        setData(next);
        setProblem(null);
      })
      .catch((error: unknown) => {
        setProblem(error instanceof Error ? error.message : "My skills could not be loaded.");
      });
    syncRolePending();
  }, [syncRolePending]);

  useEffect(() => {
    reload();
  }, [reload]);

  return (
    <EmployeeScreenShell>
      <header className="employee-screen-head">
        <div>
          <h1>My skills</h1>
          {data ? (
            <>
              <p className="employee-screen-who">
                {data.displayName}
                {data.roleTitle ? (
                  <>
                    {" "}
                    <span>· {data.roleTitle}</span>
                  </>
                ) : null}
              </p>
              <p className="employee-screen-summary">
                {data.coreAtTarget} of {data.coreAssessable} core skills at target
              </p>
            </>
          ) : null}
        </div>
        <Link className="employee-screen-btn-primary" to="/workspace/learning-path">
          View my learning path
        </Link>
      </header>

      {problem ? (
        <p className="employee-screen-alert" role="alert">
          {problem}{" "}
          <button type="button" className="employee-btn-sm link" onClick={reload}>
            Try again
          </button>
        </p>
      ) : null}

      {!data && !problem ? <p className="employee-screen-summary">Loading…</p> : null}

      {data ? (
        <>
          <RoleAssignmentPendingCard
            onResolved={() => {
              syncRolePending();
              void getMySkills()
                .then((next) => {
                  setData(next);
                  setProblem(null);
                })
                .catch((error: unknown) => {
                  setProblem(error instanceof Error ? error.message : "My skills could not be loaded.");
                });
            }}
          />
          <BenchmarkCard data={data} />
          {data.roleSkills.length === 0 && data.addedSkills.length === 0 ? (
            <p className="employee-screen-summary">No skills are on your record yet.</p>
          ) : null}
          <SkillTable title="Role skills" rows={data.roleSkills} roleLocked={roleLocked} />
          <SkillTable title="Other skills I added" other rows={data.addedSkills} roleLocked={roleLocked} />
        </>
      ) : null}
    </EmployeeScreenShell>
  );
}