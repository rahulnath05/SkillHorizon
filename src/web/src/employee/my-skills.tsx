import { useCallback, useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import {
  getMySkills,
  getSkills,
  removeDeclaredSkill,
  type DeclaredSkill,
  type EmployeeMySkillRow,
  type EmployeeMySkills,
} from "../api";
import { AddSkillsDialog } from "./add-skills-dialog";
import { EmployeeScreenShell } from "./employee-screen-shell";
import { RoleSkillRowCells, verifiedText } from "./employee-skill-display";
import { useTitle } from "../ui";

export function MySkillsPage() {
  const [declared, setDeclared] = useState<DeclaredSkill[]>([]);
  const [data, setData] = useState<EmployeeMySkills | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const [pickerOpen, setPickerOpen] = useState(false);
  const [busyCode, setBusyCode] = useState<string | null>(null);
  useTitle("My skills");

  const reload = useCallback(() => {
    void Promise.all([getSkills(), getMySkills()])
      .then(([skillsPayload, mySkills]) => {
        setDeclared(skillsPayload.declared);
        setData(mySkills);
        setProblem(null);
      })
      .catch((error: unknown) => {
        setProblem(error instanceof Error ? error.message : "My skills could not be loaded.");
      });
  }, []);

  useEffect(() => {
    reload();
  }, [reload]);

  const progressByCode = useMemo(() => {
    const map = new Map<string, EmployeeMySkillRow>();
    if (!data) return map;
    for (const row of [...data.roleSkills, ...data.addedSkills]) map.set(row.skillCode, row);
    return map;
  }, [data]);

  const roleCodes = useMemo(() => new Set(data?.roleSkills.map((row) => row.skillCode) ?? []), [data]);

  const selfAdded = useMemo(
    () => declared.filter((row) => !roleCodes.has(row.skillCode)),
    [declared, roleCodes],
  );

  async function remove(skillCode: string) {
    setBusyCode(skillCode);
    try {
      await removeDeclaredSkill(skillCode);
      reload();
    } catch (error: unknown) {
      setProblem(error instanceof Error ? error.message : "That skill could not be removed.");
    } finally {
      setBusyCode(null);
    }
  }

  return (
    <EmployeeScreenShell>
      <header className="employee-screen-head">
        <div>
          <h1>My skills</h1>
          {data ? (
            <p className="employee-screen-who">
              {data.displayName}
              {data.roleTitle ? <span> · {data.roleTitle}</span> : null}
            </p>
          ) : null}
        </div>
        <button type="button" className="employee-screen-btn-primary" onClick={() => setPickerOpen(true)}>
          + Add skills
        </button>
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

      <section className="employee-sec">
        <div className="employee-sec-head">
          <h2>Skills I added</h2>
          <span className="cnt">
            {selfAdded.length} skill{selfAdded.length === 1 ? "" : "s"}
          </span>
        </div>
        <div className="employee-card">
          {selfAdded.length === 0 ? (
            <p className="employee-screen-summary emp-card-empty">No self-added skills yet. Use Add skills to pick from the catalogue.</p>
          ) : (
            <ul className="emp-self-skill-list">
              {selfAdded.map((row) => (
                <li key={row.skillCode}>
                  <div>
                    <span className="name">{row.skillName}</span>
                    <span className="id">{row.skillCode}</span>
                    <span className="emp-self-group">{row.groupName}</span>
                  </div>
                  <div className="emp-self-verified">{verifiedText(progressByCode.get(row.skillCode))}</div>
                  <button
                    type="button"
                    className="employee-btn-sm link"
                    disabled={busyCode === row.skillCode}
                    onClick={() => void remove(row.skillCode)}
                  >
                    Remove
                  </button>
                </li>
              ))}
            </ul>
          )}
        </div>
      </section>

      {data ? (
        <section className="employee-sec">
          <div className="employee-sec-head">
            <h2>Skills from my role</h2>
            <Link className="emp-view-role" to="/workspace/role">
              View my role
            </Link>
          </div>
          {data.roleSkills.length === 0 ? (
            <p className="employee-screen-summary emp-card-empty">Role skills appear when your manager assigns an approved role.</p>
          ) : (
            <>
              <p className="emp-role-skill-summary">
                {data.coreAtTarget} of {data.coreAssessable} skills meet the benchmark
              </p>
              <div className="employee-card">
                <div className="employee-cols" aria-hidden="true">
                  <div>Skill</div>
                  <div>Benchmark</div>
                  <div>Verified</div>
                  <div>Level</div>
                  <div>Status</div>
                  <div />
                </div>
                {data.roleSkills.map((skill) => (
                  <div className="employee-row" key={skill.skillCode}>
                    <div className="employee-row-main">
                      <div className="employee-skill">
                        <span className="name">{skill.name}</span>
                        <span className="id">{skill.skillCode}</span>
                      </div>
                      <RoleSkillRowCells
                        benchmark={skill.targetLevel}
                        verified={skill.verifiedLevel}
                        status={skill.status}
                        showProgress
                      />
                      <div className="employee-row-spacer" aria-hidden="true" />
                      <div className="employee-act" />
                    </div>
                  </div>
                ))}
              </div>
            </>
          )}
        </section>
      ) : null}

      <AddSkillsDialog open={pickerOpen} onClose={() => setPickerOpen(false)} onAdded={reload} />
    </EmployeeScreenShell>
  );
}