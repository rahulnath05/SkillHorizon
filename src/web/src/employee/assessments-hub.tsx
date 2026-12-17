import { useEffect, useState, type ReactNode } from "react";
import { Link, useNavigate } from "react-router-dom";
import { getEmployeeRoleMappingPending, getMySkills, type EmployeeMySkillRow, type EmployeeMySkills } from "../api";
import { EmployeeScreenShell } from "./employee-screen-shell";
import { useTitle } from "../ui";

function AssessableRow({ skill, roleLocked }: { skill: EmployeeMySkillRow; roleLocked?: boolean }) {
  const navigate = useNavigate();
  const cool =
    skill.cooldownUntil !== null && new Date(skill.cooldownUntil).getTime() > Date.now();

  let action: ReactNode = null;
  if (roleLocked) {
    action = <span className="employee-cool">Approve role on My skills first</span>;
  } else if (cool && skill.cooldownUntil) {
    action = <span className="employee-cool">On cooldown</span>;
  } else if (skill.status === "gap" || skill.status === "not_tested" || skill.status === "at_target") {
    action = (
      <button
        type="button"
        className="employee-btn-sm"
        onClick={() =>
          navigate(`/workspace/start-assessment?skill=${encodeURIComponent(skill.skillCode)}`)
        }
      >
        {skill.status === "at_target" ? "Reassess" : "Start assessment"}
      </button>
    );
  }

  return (
    <div className="employee-row">
      <div className="employee-row-main" style={{ gridTemplateColumns: "1fr auto auto" }}>
        <div className="employee-skill">
          <span className="name">{skill.name}</span>
          <span className="id">{skill.skillCode}</span>
        </div>
        <h3 className="employee-lvl">{skill.targetLevel ? `Target L${skill.targetLevel}` : null}</h3>
        <div className="employee-act">{action}</div>
      </div>
    </div>
  );
}

export function AssessmentsHubPage() {
  useTitle("Assessments");
  const [data, setData] = useState<EmployeeMySkills | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const [roleLocked, setRoleLocked] = useState(false);

  useEffect(() => {
    let live = true;
    void Promise.all([getMySkills(), getEmployeeRoleMappingPending()])
      .then(([payload, pending]) => {
        if (!live) return;
        setData(payload);
        setRoleLocked(pending !== null);
      })
      .catch((error: unknown) => {
        if (live) setProblem(error instanceof Error ? error.message : "Could not load skills.");
      });
    return () => {
      live = false;
    };
  }, []);

  const rows =
    data === null
      ? []
      : [...data.roleSkills, ...data.addedSkills].filter((skill) => skill.status !== "not_assessable");

  return (
    <EmployeeScreenShell activeSection="assessments">
      <header className="employee-screen-head">
        <div>
          <h1>Assessments</h1>
          <p className="employee-screen-who">
            Pick a skill to start a sitting or reassess. Skill choices come from your role and added skills.
          </p>
        </div>
        <Link className="employee-screen-btn-primary" to="/workspace/skills">
          My skills
        </Link>
      </header>

      {roleLocked ? (
        <p className="emp-role-ntf-inline">
          Role assessments stay locked until you approve the assigned role on{" "}
          <Link to="/workspace/skills#role-proposal">My skills</Link>.
        </p>
      ) : null}

      {problem ? <p className="emp-lp-error">{problem}</p> : null}
      {!problem && data === null ? <p className="employee-screen-who">Loading…</p> : null}
      {data && rows.length === 0 ? (
        <p className="employee-screen-who">No assessable skills on your record yet.</p>
      ) : null}
      {data && rows.length > 0 ? (
        <section className="employee-sec">
          <div className="employee-sec-head">
            <h2>Skills you can assess</h2>
            <span className="cnt">
              {rows.length} skill{rows.length === 1 ? "" : "s"}
            </span>
          </div>
          <div className="employee-card">
            {rows.map((skill) => (
              <AssessableRow key={skill.skillCode} skill={skill} roleLocked={roleLocked} />
            ))}
          </div>
        </section>
      ) : null}
    </EmployeeScreenShell>
  );
}