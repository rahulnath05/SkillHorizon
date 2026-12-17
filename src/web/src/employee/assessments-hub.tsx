import { useEffect, useMemo, useState, type ReactNode } from "react";
import { Link, useNavigate } from "react-router-dom";
import { getEmployeeRoleMappingPending, getMySkills, type EmployeeMySkillRow, type EmployeeMySkills } from "../api";
import { EmployeeScreenShell } from "./employee-screen-shell";
import { RoleSkillRowCells } from "./employee-skill-display";
import { formatAsOf, useTitle } from "../ui";

function isOnCooldown(skill: EmployeeMySkillRow) {
  return skill.cooldownUntil !== null && new Date(skill.cooldownUntil).getTime() > Date.now();
}

function AssessAction({
  skill,
  roleLocked,
}: {
  skill: EmployeeMySkillRow;
  roleLocked: boolean;
}) {
  const navigate = useNavigate();
  const cool = isOnCooldown(skill);

  if (roleLocked) {
    return <span className="employee-cool">Locked until role approved</span>;
  }
  if (cool && skill.cooldownUntil) {
    return (
      <span className="employee-cool" title={formatAsOf(skill.cooldownUntil)}>
        Retake from {formatAsOf(skill.cooldownUntil)}
      </span>
    );
  }
  if (skill.status === "gap" || skill.status === "not_tested" || skill.status === "at_target") {
    const label =
      skill.status === "at_target" ? "Reassess" : skill.status === "not_tested" ? "Start assessment" : "Close gap";
    return (
      <button
        type="button"
        className="employee-btn-sm is-primary"
        onClick={() => navigate(`/workspace/start-assessment?skill=${encodeURIComponent(skill.skillCode)}`)}
      >
        {label}
      </button>
    );
  }
  return <span className="employee-cool">—</span>;
}

function AssessmentTable({
  skills,
  roleLocked,
  empty,
}: {
  skills: EmployeeMySkillRow[];
  roleLocked: boolean;
  empty?: ReactNode;
}) {
  if (skills.length === 0) {
    return empty ? <div className="employee-card emp-assess-empty">{empty}</div> : null;
  }
  return (
    <div className="employee-card">
      <div className="employee-cols" aria-hidden="true">
        <div>Skill</div>
        <div>Benchmark</div>
        <div>Verified</div>
        <div>Level</div>
        <div>Status</div>
        <div />
        <div>Action</div>
      </div>
      {skills.map((skill) => (
        <div className="employee-row" key={skill.skillCode}>
          <div className="employee-row-main">
            <div className="employee-skill">
              <span className="name">{skill.name}</span>
              <span className="id">{skill.skillCode}</span>
              {skill.isCore ? <span className="employee-tag">Core</span> : null}
            </div>
            <RoleSkillRowCells
              benchmark={skill.targetLevel}
              verified={skill.verifiedLevel}
              status={skill.status}
              showProgress
            />
            <div className="employee-row-spacer" aria-hidden="true" />
            <div className="employee-act">
              <AssessAction skill={skill} roleLocked={roleLocked} />
            </div>
          </div>
        </div>
      ))}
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
    void getMySkills()
      .then((payload) => {
        if (!live) return;
        setData(payload);
        setProblem(null);
      })
      .catch((error: unknown) => {
        if (live) setProblem(error instanceof Error ? error.message : "Could not load skills.");
      });
    void getEmployeeRoleMappingPending()
      .then((pending) => {
        if (live) setRoleLocked(pending !== null);
      })
      .catch(() => {
        if (live) setRoleLocked(false);
      });
    return () => {
      live = false;
    };
  }, []);

  const assessable = useMemo(
    () => (data ? [...data.roleSkills, ...data.addedSkills].filter((skill) => skill.status !== "not_assessable") : []),
    [data],
  );

  const roleRows = useMemo(
    () => (data ? data.roleSkills.filter((skill) => skill.status !== "not_assessable") : []),
    [data],
  );

  const addedRows = useMemo(
    () => (data ? data.addedSkills.filter((skill) => skill.status !== "not_assessable") : []),
    [data],
  );

  const readyCount = useMemo(
    () => assessable.filter((skill) => !roleLocked && !isOnCooldown(skill)).length,
    [assessable, roleLocked],
  );

  const gapCount = useMemo(
    () => assessable.filter((skill) => skill.status === "gap").length,
    [assessable],
  );

  return (
    <EmployeeScreenShell>
      <header className="employee-screen-head emp-assess-head">
        <div>
          <h1>Assessments</h1>
          {data ? (
            <p className="employee-screen-who">
              {data.displayName}
              {data.roleTitle ? <span> · {data.roleTitle}</span> : null}
            </p>
          ) : (
            <p className="employee-screen-who">Choose a skill to start a sitting or reassess.</p>
          )}
        </div>
        <Link className="employee-btn-sm emp-assess-path-link" to="/workspace/learning-path">
          My learning path
        </Link>
      </header>

      {data && assessable.length > 0 ? (
        <p className="employee-screen-summary emp-assess-lede">
          Assessments update your verified level. Skills below your benchmark become lessons on{" "}
          <Link to="/workspace/learning-path">My learning path</Link>.{" "}
          {readyCount} skill{readyCount === 1 ? "" : "s"} ready now
          {assessable.length > readyCount
            ? ` · ${assessable.length - readyCount} waiting on cooldown or role approval`
            : null}
        </p>
      ) : null}

      {data && gapCount > 0 && !roleLocked ? (
        <p className="emp-assess-gap-nudge" role="status">
          You have {gapCount} skill{gapCount === 1 ? "" : "s"} with a gap to close. Open{" "}
          <Link to="/workspace/learning-path">My learning path</Link> to start or continue lessons.
        </p>
      ) : null}

      {roleLocked ? (
        <p className="emp-role-ntf-inline" role="status">
          Role assessments stay locked until you approve the assigned role on{" "}
          <Link to="/workspace/role#role-proposal">My role</Link>.
        </p>
      ) : null}

      {problem ? (
        <p className="employee-screen-alert" role="alert">
          {problem}
        </p>
      ) : null}

      {!problem && data === null ? <p className="employee-screen-summary">Loading…</p> : null}

      {data && assessable.length === 0 ? (
        <p className="employee-screen-summary emp-card-empty">
          No assessable skills on your record yet. Add skills on{" "}
          <Link to="/workspace/skills">My skills</Link> or wait for your manager to assign a role.
        </p>
      ) : null}

      {data && roleRows.length > 0 ? (
        <section className="employee-sec">
          <div className="employee-sec-head">
            <h2>From my role</h2>
            <span className="cnt">
              {roleRows.length} skill{roleRows.length === 1 ? "" : "s"}
            </span>
          </div>
          <AssessmentTable
            skills={roleRows}
            roleLocked={roleLocked}
            empty={<p className="employee-screen-summary">No role skills to assess yet.</p>}
          />
        </section>
      ) : null}

      {data && addedRows.length > 0 ? (
        <section className="employee-sec is-other">
          <div className="employee-sec-head">
            <h2>Skills I added</h2>
            <span className="cnt">
              {addedRows.length} skill{addedRows.length === 1 ? "" : "s"}
            </span>
          </div>
          <AssessmentTable skills={addedRows} roleLocked={false} />
        </section>
      ) : null}

      {data && assessable.length > 0 ? (
        <p className="employee-screen-summary emp-assess-foot">
          Sitting rules and time limits are shown before each assessment starts. Sealed results stay on{" "}
          <Link to="/workspace/skills">My skills</Link>.
        </p>
      ) : null}
    </EmployeeScreenShell>
  );
}