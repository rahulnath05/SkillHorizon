import { useEffect, useState } from "react";
import { NavLink, useParams } from "react-router-dom";
import {
  getDocuments,
  getHome,
  getSkillCatalog,
  getSkills,
  getTasks,
  getEmployeeSkillRequest,
  getProfileAssignment,
  acceptProfileAssignment,
  completeSkillRequest,
  removeDeclaredSkill,
  saveDeclaredSkill,
  type ProfileAssignmentView,
  type SkillRequestView,
  type AssignedJobProfile,
  type DeclaredSkill,
  type EmployeeHome as HomeFigures,
  type EvidenceDocument,
  type PersonSkill,
  type PersonSkillsPayload,
  type SkillCatalog,
  type SkillCatalogEntry,
} from "./api";
import { PageHead, PersonaFrame, type RailItem } from "./frame";
import { AssistantPage } from "./assistant";
import { DevelopmentPathPanel } from "./path";
import { Sitting } from "./sitting";
import { TaskPage, TasksPage } from "./tasks";
import { formatAsOf, gapText, levelLabel, useTitle } from "./ui";

const screens: RailItem[] = [
  { id: "assistant", label: "Conversation", icon: "◌" },
  { id: "dashboard", label: "Dashboard", icon: "◫" },
  { id: "skills", label: "My skills", icon: "◇" },
  { id: "path", label: "My path", icon: "↗" },
  { id: "tasks", label: "My tasks", icon: "≡" },
  { id: "assessment", label: "Assessment", icon: "✓" },
  { id: "documents", label: "My documents", icon: "↑" },
];

export function EmployeeHome() {
  const { screen, stepId } = useParams();
  const current = stepId || screen === "tasks" ? "tasks" : screens.some((item) => item.id === screen) ? screen! : "assistant";
  const [openTasks, setOpenTasks] = useState<number | undefined>(undefined);

  useEffect(() => {
    let live = true;
    const refresh = () => {
      void getTasks()
        .then((tasks) => {
          if (live) setOpenTasks(tasks.length);
        })
        .catch(() => {
          if (live) setOpenTasks(undefined);
        });
    };
    refresh();
    window.addEventListener("skillhorizon-tasks", refresh);
    return () => {
      live = false;
      window.removeEventListener("skillhorizon-tasks", refresh);
    };
  }, [current]);

  const items = screens.map((item) => ({
    ...item,
    count: item.id === "tasks" ? openTasks : undefined,
  }));
  const page = stepId ? "Task" : screens.find((item) => item.id === current)?.label ?? "Conversation";

  return (
    <PersonaFrame
      label="Employee"
      page={page}
      items={items}
      currentId={current}
    >
      {current === "skills" ? <SkillsPage /> : null}
      {current === "path" ? <DevelopmentPathPanel /> : null}
      {current === "tasks" && stepId ? <TaskPage /> : null}
      {current === "tasks" && !stepId ? <TasksPage /> : null}
      {current === "assessment" ? <Sitting /> : null}
      {current === "documents" ? <DocumentsPage /> : null}
      {current === "dashboard" ? <DashboardPage /> : null}
      {current === "assistant" ? <AssistantPage /> : null}
    </PersonaFrame>
  );
}

function DashboardPage() {
  const [home, setHome] = useState<HomeFigures | null>(null);
  const [skillsPayload, setSkillsPayload] = useState<PersonSkillsPayload | null>(null);
  const [skillRequest, setSkillRequest] = useState<SkillRequestView | null>(null);
  const [assignment, setAssignment] = useState<ProfileAssignmentView | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  useTitle("Dashboard");

  useEffect(() => {
    let live = true;
    void Promise.all([getHome(), getSkills(), getEmployeeSkillRequest(), getProfileAssignment()])
      .then(([nextHome, nextSkills, nextRequest, nextAssignment]) => {
        if (!live) return;
        setHome(nextHome);
        setSkillsPayload(nextSkills);
        setSkillRequest(nextRequest);
        setAssignment(nextAssignment);
        setProblem(null);
      })
      .catch((error: unknown) => {
        if (!live) return;
        setProblem(error instanceof Error ? error.message : "The dashboard could not be loaded.");
      });
    return () => {
      live = false;
    };
  }, []);

  const skills = skillsPayload?.skills ?? null;
  const measured = skills?.filter((skill) => skill.currentName).length ?? 0;
  return (
    <section data-screen="dashboard">
      <PageHead
        title="Your progress"
        lede="Skills against the benchmark in force, open path steps, and whether a sitting is still open."
      />
      {problem ? <Problem text={problem} onRetry={() => window.location.reload()} /> : null}
      {skillRequest ? (
        <article className="act-card" role="status">
          <h2>Update your skills</h2>
          <p>{skillRequest.managerDisplayName} asked you to refresh your declared skills.</p>
          <p className="card-note">{skillRequest.managerNote}</p>
          <NavLink className="fill-btn" to="/workspace/skills">Update my skills</NavLink>
          <button
            type="button"
            className="draft-save"
            onClick={() => {
              void completeSkillRequest(skillRequest.requestId, "Ready for review")
                .then(() => setSkillRequest(null))
                .catch((error: unknown) => setProblem(error instanceof Error ? error.message : "Confirmation failed."));
            }}
          >
            Send to my manager
          </button>
        </article>
      ) : null}
      {assignment ? (
        <article className="act-card" role="status">
          <h2>Review your job profile</h2>
          <p>{assignment.managerDisplayName} proposed <strong>{assignment.profileName}</strong> ({assignment.profileBand}).</p>
          <p className="card-note">Respond by {formatAsOf(assignment.expiresAt)} or it is accepted automatically.</p>
          <button
            type="button"
            className="fill-btn"
            onClick={() => {
              void acceptProfileAssignment(assignment.assignmentId, "Accepted")
                .then(() => setAssignment(null))
                .catch((error: unknown) => setProblem(error instanceof Error ? error.message : "Acceptance failed."));
            }}
          >
            Accept profile
          </button>
          <NavLink className="draft-save" to="/workspace/skills">Review on My skills</NavLink>
        </article>
      ) : null}
      <div className="stat-row">
        <NavLink to="/workspace/skills">
          <span className="kicker">At target</span>
          <strong>{home ? home.atTarget : "—"}</strong>
          <span className="hint">Sealed at or above the bar</span>
        </NavLink>
        <NavLink to="/workspace/skills">
          <span className="kicker">Below target</span>
          <strong>{home ? home.belowTarget : "—"}</strong>
          <span className="hint">Sealed short of the bar</span>
        </NavLink>
        <NavLink to="/workspace/path">
          <span className="kicker">Open path steps</span>
          <strong>{home ? home.openSteps : "—"}</strong>
          <span className="hint">Still assigned on your path</span>
        </NavLink>
        <NavLink to="/workspace/assessment" className={home?.sittingOpen ? "ink" : undefined}>
          <span className="kicker">Sitting</span>
          <strong>{home ? (home.sittingOpen ? "Open" : "None") : "—"}</strong>
          <span className="hint">{home?.sittingOpen ? "A sitting is still open" : "No sitting is open"}</span>
        </NavLink>
      </div>
      <div className="split">
        <article className="surface-card">
          <header>
            <div>
              <h2>Your path</h2>
              <p className="card-note">Steps close a gap. They do not move a sealed level.</p>
            </div>
            <NavLink to="/workspace/tasks">Open my tasks</NavLink>
          </header>
          {!home ? <p className="empty-note">The home read has not returned.</p> : null}
          {home && home.openSteps === 0 ? <p className="empty-note">No path step is open.</p> : null}
          {home && home.openSteps > 0 ? (
            <p className="empty-note">{home.openSteps} step{home.openSteps === 1 ? "" : "s"} still assigned. The path lists each one.</p>
          ) : null}
        </article>
        <aside className="surface-card">
          <header>
            <div>
              <h2>Needs you</h2>
              <p className="card-note">From the same reads as the rail</p>
            </div>
          </header>
          <ul className="gap-list">
            <li>
              <b>Assessment</b>
              <span className={home?.sittingOpen ? "chip amber" : "chip quiet"}>{home?.sittingOpen ? "Sitting open" : "No sitting"}</span>
            </li>
            <li>
              <b>Skills sealed</b>
              <span className="chip quiet">{skills ? `${measured} named` : "Not loaded"}</span>
            </li>
          </ul>
        </aside>
      </div>
      <article className="surface-card">
        <header>
          <div>
            <h2>Your skills</h2>
            <p className="card-note">{skills ? `${skills.length} on the benchmark in force` : "Not loaded"}</p>
          </div>
          <NavLink to="/workspace/skills">Open my skills</NavLink>
        </header>
        <SkillSheet skills={skills} />
      </article>
    </section>
  );
}

function SkillsPage() {
  const [payload, setPayload] = useState<PersonSkillsPayload | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  useTitle("My skills");

  const reload = () => {
    void getSkills()
      .then((next) => {
        setPayload(next);
        setProblem(null);
      })
      .catch((error: unknown) => {
        setProblem(error instanceof Error ? error.message : "The skills could not be loaded.");
      });
  };

  useEffect(() => {
    let live = true;
    void getSkills()
      .then((next) => {
        if (!live) return;
        setPayload(next);
        setProblem(null);
      })
      .catch((error: unknown) => {
        if (!live) return;
        setProblem(error instanceof Error ? error.message : "The skills could not be loaded.");
      });
    return () => {
      live = false;
    };
  }, []);

  return (
    <section data-screen="skills">
      <PageHead
        title="My skills"
        lede="Add the skills you have and rate where you are today. Your people manager uses this record to assign your job profile."
      />
      {problem ? <Problem text={problem} onRetry={() => window.location.reload()} /> : null}
      <DeclaredSkillsPanel rows={payload?.declared ?? null} onChanged={reload} />
      {payload?.profile ? (
        <JobProfileCard profile={payload.profile} skills={payload.skills} />
      ) : (
        <p className="callout">
          <i aria-hidden="true">i</i>
          <span><b>No job profile is assigned yet.</b> Your people manager assigns it. The targets for that profile will then show here.</span>
        </p>
      )}
    </section>
  );
}

function JobProfileCard({ profile, skills }: { profile: AssignedJobProfile; skills: PersonSkill[] }) {
  return (
    <article className="surface-card">
      <header>
        <div>
          <h2>{profile.profileName}</h2>
          <p className="card-note">
            Assigned job profile · {profile.designationName ?? profile.designationCode ?? "No designation"} · {profile.competencyName}
          </p>
        </div>
      </header>
      <SkillSheet skills={skills} emptyLabel="No benchmark is published for this job profile yet." />
    </article>
  );
}

function DeclaredSkillsPanel({ rows, onChanged }: { rows: DeclaredSkill[] | null; onChanged: () => void }) {
  const [catalog, setCatalog] = useState<SkillCatalog | null>(null);
  const [skillCode, setSkillCode] = useState("");
  const [rank, setRank] = useState(0);
  const [note, setNote] = useState("");
  const [editing, setEditing] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);
  const [localProblem, setLocalProblem] = useState<string | null>(null);

  useEffect(() => {
    let live = true;
    void getSkillCatalog()
      .then((next) => {
        if (live) setCatalog(next);
      })
      .catch((error: unknown) => {
        if (live) setLocalProblem(error instanceof Error ? error.message : "The skill catalogue could not be loaded.");
      });
    return () => {
      live = false;
    };
  }, []);

  const held = new Set((rows ?? []).map((row) => row.skillCode));
  const available = (catalog?.skills ?? []).filter((skill) => skill.skillCode === editing || !held.has(skill.skillCode));
  const groups = new Map<string, SkillCatalogEntry[]>();
  for (const skill of available) {
    const key = skill.ownCompetency ? `${skill.competencyName} (your competency)` : skill.competencyName;
    groups.set(key, [...(groups.get(key) ?? []), skill]);
  }

  function resetForm() {
    setEditing(null);
    setSkillCode("");
    setRank(0);
    setNote("");
  }

  function startEdit(row: DeclaredSkill) {
    setEditing(row.skillCode);
    setSkillCode(row.skillCode);
    setRank(row.proficiencyRank);
    setNote(row.note ?? "");
    setNotice(null);
    setLocalProblem(null);
  }

  async function save() {
    if (!skillCode || rank < 1) return;
    setPending(true);
    setLocalProblem(null);
    setNotice(null);
    try {
      const saved = await saveDeclaredSkill({ skillCode, proficiencyRank: rank, note });
      setNotice(editing ? `${saved.skillName} updated.` : `${saved.skillName} added.`);
      resetForm();
      onChanged();
    } catch (error: unknown) {
      setLocalProblem(error instanceof Error ? error.message : "That skill could not be saved.");
    } finally {
      setPending(false);
    }
  }

  async function remove(row: DeclaredSkill) {
    if (!window.confirm(`Remove ${row.skillName} from your skills?`)) return;
    setPending(true);
    setLocalProblem(null);
    setNotice(null);
    try {
      await removeDeclaredSkill(row.skillCode);
      if (editing === row.skillCode) resetForm();
      setNotice(`${row.skillName} removed.`);
      onChanged();
    } catch (error: unknown) {
      setLocalProblem(error instanceof Error ? error.message : "That skill could not be removed.");
    } finally {
      setPending(false);
    }
  }

  return (
    <article className="surface-card">
      <header>
        <div>
          <h2>Your skills</h2>
          <p className="card-note">{rows ? `${rows.length} added · rated by you` : "Not loaded"}</p>
        </div>
      </header>
      {localProblem ? <p className="gate-alert" role="alert">{localProblem}</p> : null}
      {notice ? <p className="declared-notice" role="status">{notice}</p> : null}
      {rows && rows.length === 0 ? <p className="empty-note">You have not added any skills yet. Add your first one below.</p> : null}
      {rows && rows.length > 0 ? (
        <div className="skill-sheet declared-sheet">
          <div className="skill-head">
            <span>Skill</span>
            <span>Your level</span>
            <span>Note</span>
            <span><span className="sr-only">Actions</span></span>
          </div>
          {rows.map((row) => (
            <div className="skill-row" key={row.skillCode}>
              <div>
                <b>{row.skillName}</b>
                <span className="ref">{row.competencyName}</span>
              </div>
              <div className="skill-target">{levelLabel(row.proficiencyRank, row.proficiencyName)}</div>
              <div className="declared-note">{row.note ?? "—"}</div>
              <div className="declared-actions">
                <button type="button" className="team-retry" disabled={pending} onClick={() => startEdit(row)} aria-label={`Edit ${row.skillName}`}>Edit</button>
                <button type="button" className="team-retry" disabled={pending} onClick={() => void remove(row)} aria-label={`Remove ${row.skillName}`}>Remove</button>
              </div>
            </div>
          ))}
        </div>
      ) : null}
      <form
        className="supplemental-form"
        onSubmit={(event) => {
          event.preventDefault();
          void save();
        }}
      >
        <h3>{editing ? "Change a skill" : "Add a skill"}</h3>
        <label>
          Skill
          <select value={skillCode} required disabled={Boolean(editing)} onChange={(event) => setSkillCode(event.target.value)}>
            <option value="">Choose a skill</option>
            {[...groups.entries()].map(([group, skills]) => (
              <optgroup key={group} label={group}>
                {skills.map((skill) => (
                  <option key={skill.skillCode} value={skill.skillCode}>{skill.skillName}</option>
                ))}
              </optgroup>
            ))}
          </select>
        </label>
        <fieldset className="level-picker">
          <legend>Your level today</legend>
          {(catalog?.levels ?? []).map((level) => (
            <label key={level.rank} className={rank === level.rank ? "chosen" : undefined}>
              <input type="radio" name="declared-level" value={level.rank} checked={rank === level.rank} onChange={() => setRank(level.rank)} required />
              <span>L{level.rank} {level.name}</span>
            </label>
          ))}
        </fieldset>
        <label>
          Note <span className="ref">optional · where you used it</span>
          <input value={note} maxLength={240} onChange={(event) => setNote(event.target.value)} placeholder="Project, certification, or years of use" />
        </label>
        <div className="declared-buttons">
          <button type="submit" className="fill-btn" disabled={pending || !skillCode || rank < 1}>
            {pending ? "Saving…" : editing ? "Save change" : "Add skill"}
          </button>
          {editing ? <button type="button" className="team-retry" disabled={pending} onClick={resetForm}>Cancel</button> : null}
        </div>
      </form>
    </article>
  );
}

function DocumentsPage() {
  const [documents, setDocuments] = useState<EvidenceDocument[] | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  useTitle("My documents");

  useEffect(() => {
    let live = true;
    void getDocuments()
      .then((next) => {
        if (!live) return;
        setDocuments(next);
        setProblem(null);
      })
      .catch((error: unknown) => {
        if (!live) return;
        setProblem(error instanceof Error ? error.message : "The documents could not be loaded.");
      });
    return () => {
      live = false;
    };
  }, []);

  return (
    <section data-screen="documents">
      <PageHead
        title="My documents"
        lede="Evidence stored for your path. The file stays in this zone. An upload closes a step. It does not change your sealed proficiency."
      />
      {problem ? <Problem text={problem} onRetry={() => window.location.reload()} /> : null}
      <article className="surface-card">
        <header>
          <div>
            <h2>On the record</h2>
            <p className="card-note">{documents ? `${documents.length} stored` : "Not loaded"}</p>
          </div>
          <NavLink to="/workspace/tasks">Hand in from a task</NavLink>
        </header>
        {documents && documents.length === 0 ? <p className="empty-note">No documents are stored.</p> : null}
        {documents && documents.length > 0 ? (
          <ul className="gap-list">
            {documents.map((document) => (
              <li key={document.evidenceId}>
                <b>{document.fileName}</b>
                <span>{document.stepTitle} · {formatAsOf(document.recordedAt)}</span>
                <a href={`/api/documents/${document.evidenceId}`}>Download</a>
              </li>
            ))}
          </ul>
        ) : null}
      </article>
      <p className="callout"><i aria-hidden="true">i</i><span><b>The file is yours to download.</b> This list does not show the file bytes on the page.</span></p>
    </section>
  );
}

export function SkillSheet({ skills, emptyLabel }: { skills: PersonSkill[] | null; emptyLabel?: string }) {
  if (!skills) return <p className="empty-note">The skills have not been loaded.</p>;
  if (skills.length === 0) return <p className="empty-note">{emptyLabel ?? "No skills are on the bar yet."}</p>;
  return (
    <div className="skill-sheet">
      <div className="skill-head">
        <span>Skill</span>
        <span>Target</span>
        <span>Where you are</span>
        <span>Gap</span>
      </div>
      {skills.map((skill) => {
        const measured = Boolean(skill.currentName);
        const hit = measured && skill.currentRank >= skill.targetRank;
        return (
          <div className="skill-row" key={skill.skillCode}>
            <div>
              <b>{skill.skillName}</b>
              <span className="ref">{skill.skillCode}</span>
            </div>
            <div className="skill-target">{levelLabel(skill.targetRank, skill.targetName)}</div>
            <div
              className={measured ? "skill-bar" : "skill-bar none"}
              role="img"
              aria-label={`${skill.skillName}: ${measured ? skill.currentName : "not measured"}, target ${skill.targetName}`}
            >
              {measured ? <i className={hit ? "ok" : undefined} style={{ width: `${track(skill.currentRank)}%` }} /> : null}
              <span className="mark" style={{ left: `${track(skill.targetRank)}%` }} />
            </div>
            <div className={measured ? (hit ? "gap-ok" : "gap-low") : "gap-none"}>
              {measured ? <small className="skill-now">Now {levelLabel(skill.currentRank, skill.currentName)}</small> : null}
              {gapText(skill.currentRank, skill.targetRank, measured)}
            </div>
          </div>
        );
      })}
    </div>
  );
}

function track(rank: number) {
  if (!Number.isFinite(rank) || rank <= 1) return 0;
  if (rank >= 5) return 100;
  return ((rank - 1) / 4) * 100;
}

function Problem({ text, onRetry }: { text: string; onRetry: () => void }) {
  return (
    <p className="gate-alert" role="alert">
      {text}
      <button type="button" className="team-retry" onClick={onRetry}>Try again</button>
    </p>
  );
}
