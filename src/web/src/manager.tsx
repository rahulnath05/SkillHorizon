import { useCallback, useEffect, useMemo, useRef, useState, type FormEvent } from "react";
import { NavLink, useParams, useSearchParams } from "react-router-dom";
import { PageHead, PersonaFrame, type RailItem } from "./frame";
import {
  adjustManagerSkill,
  assignManagerRole,
  changeManagerRole,
  confirmManagerSkill,
  flagMissingRole,
  getManagerGaps,
  getManagerNotices,
  getManagerOverview,
  getManagerPerson,
  getManagerRole,
  getManagerRoleChange,
  getManagerRoles,
  getManagerTeam,
  markManagerNoticeRead,
  markManagerRoleSeen,
  preselectManagerRole,
  previewManagerRole,
  remindManagerProfile,
  removeManagerRole,
  useShell,
  type ManagerChoice,
  type ManagerFit,
  type ManagerGaps,
  type ManagerNotice,
  type ManagerOverview,
  type ManagerPerson,
  type ManagerPersonDetail,
  type ManagerRoleCard,
  type ManagerRoleChange,
  type ManagerRoleDetail,
} from "./api";
import { useTitle } from "./ui";

const screens: RailItem[] = [
  { id: "overview", label: "Overview", icon: "◫" },
  { id: "unmapped", label: "Yet to be mapped", icon: "○" },
  { id: "team", label: "My team", icon: "≡" },
  { id: "skills", label: "Team skills", icon: "◇" },
  { id: "roles", label: "Available roles", icon: "▣" },
];

function greeting(displayName: string) {
  const hour = new Date().getHours();
  const hello = hour < 12 ? "Good morning" : hour < 17 ? "Good afternoon" : "Good evening";
  const trimmed = displayName.trim();
  const name = trimmed.includes("@") ? trimmed.split("@")[0]! : trimmed.split(/\s+/)[0] ?? trimmed;
  return name ? `${hello}, ${name}` : hello;
}

function formatDay(value: string) {
  const day = new Date(`${value.slice(0, 10)}T00:00:00`);
  if (Number.isNaN(day.getTime())) return value;
  return day.toLocaleDateString("en-IN", { day: "numeric", month: "short", year: "numeric" });
}

function daysLabel(days: number) {
  if (days <= 0) return "today";
  return days === 1 ? "1 day ago" : `${days} days ago`;
}

export function ManagerHome() {
  const { screen } = useParams();
  const current = screens.some((item) => item.id === screen) ? screen! : "overview";
  const page = screens.find((item) => item.id === current)?.label ?? "Overview";
  return (
    <PersonaFrame label="People manager" navLabel="Your team" page={page} items={screens} currentId={current}>
      {current === "unmapped" ? <UnmappedPage /> : null}
      {current === "team" ? <TeamPage /> : null}
      {current === "skills" ? <SkillsPage /> : null}
      {current === "roles" ? <RolesPage /> : null}
      {current === "overview" ? <OverviewPage /> : null}
    </PersonaFrame>
  );
}

function OverviewPage() {
  const { shell } = useShell();
  const [search, setSearch] = useSearchParams();
  const [overview, setOverview] = useState<ManagerOverview | null>(null);
  const [notices, setNotices] = useState<ManagerNotice[]>([]);
  const [problem, setProblem] = useState<string | null>(null);
  const showNotices = search.get("notices") === "1";
  const title = greeting(shell?.displayName ?? "");
  useTitle(title);
  const load = useCallback(async () => {
    const [next, notes] = await Promise.all([getManagerOverview(), getManagerNotices()]);
    setOverview(next);
    setNotices(notes);
    setProblem(null);
  }, []);
  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The overview could not be loaded."));
  }, [load]);
  const attention = overview?.attention;
  return (
    <section>
      <PageHead eyebrow="People manager" title={title} lede="Your direct reports, and the roles active in your competency." />
      {problem ? <Problem text={problem} onRetry={() => void load()} /> : null}
      <h2 className="mgr-h">Needs your attention</h2>
      <div className="stat-row">
        <NavLink to="/workspace/unmapped"><span className="kicker">Yet to be mapped</span><strong>{attention?.yetToBeMapped ?? "—"}</strong><span className="hint">No role yet</span></NavLink>
        <NavLink to="/workspace/unmapped?filter=pending"><span className="kicker">Profiles pending</span><strong>{attention?.profilesPending ?? "—"}</strong><span className="hint">Skill profile not done</span></NavLink>
        <NavLink to="/workspace/unmapped?filter=overdue"><span className="kicker">Overdue</span><strong>{attention?.overdue ?? "—"}</strong><span className="hint">More than 30 days</span></NavLink>
        <NavLink to="/workspace/team?changed=1"><span className="kicker">Roles changed</span><strong>{attention?.rolesChanged ?? "—"}</strong><span className="hint">A new version is live</span></NavLink>
        <button type="button" className="stat-card" onClick={() => setSearch(showNotices ? {} : { notices: "1" })}>
          <span className="kicker">Unread notifications</span><strong>{attention?.unread ?? "—"}</strong><span className="hint">Open the list</span>
        </button>
      </div>
      {showNotices ? (
        <div className="request-stack">
          {notices.length === 0 ? <p className="empty-copy">No notifications.</p> : null}
          {notices.map((notice) => (
            <article key={notice.id} className="request-mini">
              <strong>{notice.message}</strong>
              <span>{formatDay(notice.at)}{notice.unread ? " · Unread" : ""}</span>
              {notice.unread ? <button type="button" className="text-button" onClick={() => void markManagerNoticeRead(notice.id).then(load)}>Mark as read</button> : null}
            </article>
          ))}
        </div>
      ) : null}
      <h2 className="mgr-h">New roles available</h2>
      <div className="request-stack">
        {(overview?.newRoles.length ?? 0) === 0 ? <p className="empty-copy">No new roles waiting.</p> : null}
        {overview?.newRoles.map((role) => (
          <article key={role.noticeId} className="request-mini">
            <strong>{role.role} · v{role.version}</strong>
            <span>{role.note || role.message}</span>
            <button type="button" className="text-button" onClick={() => void markManagerNoticeRead(role.noticeId).then(load)}>Dismiss</button>
          </article>
        ))}
      </div>
      <h2 className="mgr-h">Team summary</h2>
      <div className="stat-row">
        <div className="stat-card"><span className="kicker">Team size</span><strong>{overview?.summary.teamSize ?? "—"}</strong></div>
        <div className="stat-card"><span className="kicker">Mapped</span><strong>{overview?.summary.mapped ?? "—"}</strong></div>
        <div className="stat-card"><span className="kicker">Yet to be mapped</span><strong>{overview?.summary.yetToBeMapped ?? "—"}</strong></div>
        <div className="stat-card"><span className="kicker">Profiles pending</span><strong>{overview?.summary.profilesPending ?? "—"}</strong></div>
        <div className="stat-card"><span className="kicker">Average readiness</span><strong>{overview ? `${overview.summary.averageReadiness}%` : "—"}</strong></div>
      </div>
      <h2 className="mgr-h">Recent changes</h2>
      <div className="request-stack">
        {(overview?.recent.length ?? 0) === 0 ? <p className="empty-copy">Nothing new yet.</p> : null}
        {overview?.recent.map((item, index) => (
          <p key={`${item.at}-${index}`} className="request-mini"><strong>{item.summary}</strong><span>{formatDay(item.at)}</span></p>
        ))}
      </div>
    </section>
  );
}

const unmappedFilters = [
  { id: "all", label: "All" },
  { id: "retired", label: "Role retired" },
  { id: "pending", label: "Profile pending" },
  { id: "overdue", label: "Overdue" },
];

function UnmappedPage() {
  const [search, setSearch] = useSearchParams();
  const filter = unmappedFilters.some((item) => item.id === search.get("filter")) ? search.get("filter")! : "all";
  const [people, setPeople] = useState<ManagerPerson[]>([]);
  const [roles, setRoles] = useState<ManagerRoleCard[]>([]);
  const [problem, setProblem] = useState<string | null>(null);
  const [choice, setChoice] = useState<{ person: ManagerPerson; mode: "assign" | "preselect" } | null>(null);
  const [flagFor, setFlagFor] = useState<ManagerPerson | null>(null);
  useTitle("Yet to be mapped");
  const load = useCallback(async () => {
    const [next, roleList] = await Promise.all([getManagerTeam(false), getManagerRoles()]);
    setPeople(next);
    setRoles(roleList);
    setProblem(null);
  }, []);
  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The team could not be loaded."));
  }, [load]);
  const shown = people.filter((person) => {
    if (filter === "retired") return person.roleRetired;
    if (filter === "pending") return person.profilePending;
    if (filter === "overdue") return person.overdue;
    return true;
  });
  return (
    <section>
      <PageHead eyebrow="People manager" title="Yet to be mapped" lede="People on your team who do not have a role yet." />
      {problem ? <Problem text={problem} onRetry={() => void load()} /> : null}
      <div className="filter-row" role="toolbar" aria-label="Filters">
        {unmappedFilters.map((item) => (
          <button key={item.id} type="button" className={filter === item.id ? "is-on" : ""} aria-pressed={filter === item.id} onClick={() => setSearch(item.id === "all" ? {} : { filter: item.id })}>{item.label}</button>
        ))}
      </div>
      <div className="request-stack">
        {shown.length === 0 ? <p className="empty-copy">No one in this list.</p> : null}
        {shown.map((person) => (
          <article key={person.employeeId} className="request-mini">
            <strong>{person.name}</strong>
            <span>{person.designation || "No designation"} · Added to your team on {formatDay(person.addedOn)} · {daysLabel(person.daysOnTeam)}</span>
            <span className="pill-row">
              {person.roleRetired ? <em className="pill amber">Role retired</em> : null}
              {person.profilePending ? <em className="pill grey">Profile pending</em> : null}
              {person.overdue ? <em className="pill coral">Overdue</em> : null}
              {person.provisional ? <em className="pill mint">Pre-selected · {person.role} {person.level}</em> : null}
            </span>
            <ol className="mgr-steps">
              <li className="is-done">Tagged to your team</li>
              <li className={person.profilePending ? "" : "is-done"}>Skill profile done</li>
              <li>Role assigned</li>
            </ol>
            <div className="dialog-actions">
              {person.profilePending ? <button type="button" onClick={() => void remindManagerProfile(person.employeeId).then(load)}>Send reminder</button> : null}
              {person.profilePending ? <button type="button" onClick={() => setChoice({ person, mode: "preselect" })}>Pre-select role</button> : null}
              {!person.profilePending ? <button type="button" onClick={() => setChoice({ person, mode: "assign" })}>Assign role</button> : null}
              <button type="button" onClick={() => setFlagFor(person)}>Flag missing role</button>
            </div>
          </article>
        ))}
      </div>
      {choice ? <AssignDialog person={choice.person} mode={choice.mode} roles={roles} onClose={() => setChoice(null)} onSaved={() => { setChoice(null); void load(); }} /> : null}
      {flagFor ? <FlagDialog employeeId={flagFor.employeeId} onClose={() => setFlagFor(null)} /> : null}
    </section>
  );
}

function TeamPage() {
  const [search] = useSearchParams();
  const [people, setPeople] = useState<ManagerPerson[]>([]);
  const [query, setQuery] = useState("");
  const [role, setRole] = useState(search.get("changed") === "1" ? "changed" : "all");
  const [problem, setProblem] = useState<string | null>(null);
  const [openId, setOpenId] = useState<string | null>(null);
  const [change, setChange] = useState<ManagerRoleChange | null>(null);
  useTitle("My team");
  const load = useCallback(async () => {
    setPeople(await getManagerTeam(true));
    setProblem(null);
  }, []);
  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The team could not be loaded."));
  }, [load]);
  const roles = useMemo(() => [...new Set(people.map((person) => person.role).filter((name): name is string => !!name))], [people]);
  const shown = people.filter((person) => {
    const haystack = `${person.name} ${person.designation} ${person.role ?? ""}`.toLowerCase();
    if (query && !haystack.includes(query.trim().toLowerCase())) return false;
    if (role === "changed") return person.changed;
    if (role !== "all") return person.role === role;
    return true;
  });
  return (
    <section>
      <PageHead eyebrow="People manager" title="My team" lede="People who already have a role." />
      {problem ? <Problem text={problem} onRetry={() => void load()} /> : null}
      <div className="bar">
        <input className="in" value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Search by name" aria-label="Search the team" />
        <select aria-label="Filter by role" value={role} onChange={(event) => setRole(event.target.value)}>
          <option value="all">All roles</option>
          <option value="changed">Changed</option>
          {roles.map((name) => <option key={name} value={name}>{name}</option>)}
        </select>
      </div>
      <div className="request-stack">
        {shown.length === 0 ? <p className="empty-copy">No one matches.</p> : null}
        {shown.map((person) => (
          <article key={person.employeeId} className="request-mini">
            <button type="button" className="mgr-open" onClick={() => setOpenId(person.employeeId)}>
              <strong>{person.name}</strong>
              <span>{person.designation || "No designation"} · {person.role} · {person.level}{person.track ? ` · ${person.track}` : ""}</span>
            </button>
            <div className="meter" aria-hidden="true"><i data-full={person.readiness === 100 ? "true" : undefined} style={{ width: `${Math.min(100, person.readiness ?? 0)}%` }} /></div>
            <span className="meter-label"><span>Readiness</span><span>{person.readiness ?? 0}%</span></span>
            <span>{person.gaps.length ? `Gaps: ${person.gaps.join(", ")}` : "No gaps in the top skills"}</span>
            {person.changed && person.variantId ? (
              <button type="button" className="pill amber" onClick={() => void getManagerRoleChange(person.variantId!).then(setChange)}>{person.versionLabel ?? "Changed"}</button>
            ) : null}
          </article>
        ))}
      </div>
      {openId ? <PersonPanel employeeId={openId} onClose={() => setOpenId(null)} onChanged={() => void load()} /> : null}
      {change ? <ChangePanel change={change} onClose={() => setChange(null)} onSeen={() => { setChange(null); void load(); }} /> : null}
    </section>
  );
}

function SkillsPage() {
  const [gaps, setGaps] = useState<ManagerGaps | null>(null);
  const [roles, setRoles] = useState<ManagerRoleCard[]>([]);
  const [role, setRole] = useState("");
  const [open, setOpen] = useState<string | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  useTitle("Team skills");
  const load = useCallback(async () => {
    const [next, roleList] = await Promise.all([getManagerGaps(role || undefined), getManagerRoles()]);
    setGaps(next);
    setRoles(roleList);
    setProblem(null);
  }, [role]);
  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "Team skills could not be loaded."));
  }, [load]);
  return (
    <section>
      <PageHead eyebrow="People manager" title="Team skills" lede="Skills ranked by how many people are below the target." action={<span className="pill grey">{gaps?.unconfirmed ?? 0} skills not confirmed</span>} />
      {problem ? <Problem text={problem} onRetry={() => void load()} /> : null}
      <div className="bar">
      <select aria-label="Filter by role" value={role} onChange={(event) => setRole(event.target.value)}>
        <option value="">All roles</option>
        {roles.map((item) => <option key={item.variantId} value={item.variantId}>{item.name}</option>)}
      </select>
      </div>
      <div className="request-stack">
        {(gaps?.skills.length ?? 0) === 0 ? <p className="empty-copy">No role skills to compare yet.</p> : null}
        {gaps?.skills.map((skill) => (
          <div key={skill.code}>
            <button type="button" className="request-mini mgr-open" aria-expanded={open === skill.code} onClick={() => setOpen(skill.code === open ? null : skill.code)}>
              <strong>{skill.name}</strong>
              <span>{skill.below} of {skill.inRole} below target</span>
              <span className="meter" aria-hidden="true"><i style={{ width: `${skill.inRole === 0 ? 0 : Math.round((100 * skill.below) / skill.inRole)}%` }} /></span>
            </button>
            {open === skill.code ? (
              <div className="mgr-skill-people">
                {skill.people.length === 0 ? <p className="empty-copy">Everyone is at the target.</p> : null}
                {skill.people.map((person) => (
                  <p key={person.employeeId}><strong>{person.name}</strong><span>Current {person.current} · Target {person.target}</span></p>
                ))}
              </div>
            ) : null}
          </div>
        ))}
      </div>
    </section>
  );
}

function RolesPage() {
  const [roles, setRoles] = useState<ManagerRoleCard[]>([]);
  const [detail, setDetail] = useState<ManagerRoleDetail | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  useTitle("Available roles");
  const load = useCallback(async () => {
    setRoles(await getManagerRoles());
    setProblem(null);
  }, []);
  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "Roles could not be loaded."));
  }, [load]);
  return (
    <section>
      <PageHead eyebrow="People manager" title="Available roles" lede="Active roles in your competency. Assigning someone starts from Yet to be mapped." action={<NavLink to="/workspace/unmapped">Assign to someone</NavLink>} />
      {problem ? <Problem text={problem} onRetry={() => void load()} /> : null}
      <div className="request-stack">
        {roles.length === 0 ? <p className="empty-copy">No active roles in your competency.</p> : null}
        {roles.map((role) => (
          <button key={role.variantId} type="button" className="request-mini mgr-open" onClick={() => void getManagerRole(role.variantId).then(setDetail)}>
            <strong>{role.name}</strong>
            <span>v{role.version}{role.liveOn ? ` · Live ${formatDay(role.liveOn)}` : ""} · {role.holders} on your team</span>
            <span>{role.levels.join(", ") || "No levels"}{role.tracks.length ? ` · ${role.tracks.join(", ")}` : ""}</span>
          </button>
        ))}
      </div>
      {detail ? (
        <article className="request-mini">
          <h2 className="mgr-h">{detail.name}</h2>
          <p>{detail.summary}</p>
          {detail.levels.map((level) => (
            <section key={level}>
              <h3>{level}</h3>
              <ul>
                {detail.skills.filter((skill) => (skill.targets[level] ?? 0) > 0).map((skill) => (
                  <li key={`${level}-${skill.code}`}>{skill.name} · target {skill.targets[level]}{skill.choiceGroup ? ` · pick any 1: ${skill.choiceGroup}` : ""}{skill.track ? ` · ${skill.track}` : ""}</li>
                ))}
              </ul>
            </section>
          ))}
          <button type="button" onClick={() => setDetail(null)}>Close</button>
        </article>
      ) : null}
    </section>
  );
}

function AssignDialog({ person, mode, roles, onClose, onSaved }: { person: ManagerPerson; mode: "assign" | "preselect" | "change"; roles: ManagerRoleCard[]; onClose: () => void; onSaved: () => void }) {
  const ref = useDialog(true);
  const initial = roles[0];
  const [variantId, setVariantId] = useState(person.variantId ?? initial?.variantId ?? "");
  const role = roles.find((item) => item.variantId === variantId) ?? initial;
  const [level, setLevel] = useState(person.level ?? person.suggestedLevel ?? role?.levels[0] ?? "");
  const [track, setTrack] = useState(person.track ?? role?.tracks[0] ?? "");
  const [growthId, setGrowthId] = useState("");
  const [reason, setReason] = useState("");
  const [preview, setPreview] = useState<ManagerFit | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  useEffect(() => {
    if (!role) return;
    if (!role.levels.includes(level)) setLevel(person.suggestedLevel && role.levels.includes(person.suggestedLevel) ? person.suggestedLevel : role.levels[0] ?? "");
    if (role.tracks.length > 0 && !role.tracks.includes(track)) setTrack(role.tracks[0] ?? "");
  }, [role, level, track, person.suggestedLevel]);
  useEffect(() => {
    if (!variantId || !level) return;
    void previewManagerRole(person.employeeId, variantId, level, track).then(setPreview).catch(() => setPreview(null));
  }, [person.employeeId, variantId, level, track]);
  async function submit(event: FormEvent) {
    event.preventDefault();
    const growth = roles.find((item) => item.variantId === growthId);
    const choice: ManagerChoice = {
      variantId,
      level,
      track: track || null,
      growthVariantId: growth?.variantId ?? null,
      growthLevel: growth?.levels[0] ?? null,
      growthTrack: growth?.tracks[0] ?? null,
    };
    try {
      if (mode === "preselect") await preselectManagerRole(person.employeeId, choice);
      else if (mode === "change") await changeManagerRole(person.employeeId, { ...choice, reason });
      else await assignManagerRole(person.employeeId, choice);
      onSaved();
    } catch (error) {
      setProblem(error instanceof Error ? error.message : "The role could not be saved.");
    }
  }
  return (
    <dialog ref={ref} className="mgr-dialog" onClose={onClose}>
      <form onSubmit={(event) => void submit(event)}>
        <h2>{mode === "preselect" ? "Pre-select role" : mode === "change" ? "Change role" : "Assign role"}</h2>
        <p>{person.name}. The level starts from their designation. You can change it.</p>
        {problem ? <p role="alert">{problem}</p> : null}
        <label>Role<select value={variantId} onChange={(event) => setVariantId(event.target.value)}>{roles.map((item) => <option key={item.variantId} value={item.variantId}>{item.name}</option>)}</select></label>
        <label>Level<select value={level} onChange={(event) => setLevel(event.target.value)}>{role?.levels.map((item) => <option key={item} value={item}>{item}</option>)}</select></label>
        {role && role.tracks.length > 0 ? <label>Track<select value={track} onChange={(event) => setTrack(event.target.value)}>{role.tracks.map((item) => <option key={item} value={item}>{item}</option>)}</select></label> : null}
        {mode !== "change" ? (
          <label>Growth role
            <select value={growthId} onChange={(event) => setGrowthId(event.target.value)}>
              <option value="">None</option>
              {roles.map((item) => <option key={item.variantId} value={item.variantId}>{item.name}</option>)}
            </select>
          </label>
        ) : <label>Reason<textarea required value={reason} onChange={(event) => setReason(event.target.value)} /></label>}
        {preview ? (
          <div>
            <p>Expected readiness {preview.readinessPct}%</p>
            <ul>
              {preview.skills.map((skill) => <li key={skill.skillId}>{skill.name}: current {skill.current}, target {skill.target}{skill.gap > 0 ? `, gap ${skill.gap}` : ""}</li>)}
            </ul>
          </div>
        ) : null}
        <div className="dialog-actions">
          <button type="submit">{mode === "preselect" ? "Pre-select" : "Save"}</button>
          <button type="button" onClick={onClose}>Cancel</button>
        </div>
      </form>
    </dialog>
  );
}

function PersonPanel({ employeeId, onClose, onChanged }: { employeeId: string; onClose: () => void; onChanged: () => void }) {
  const ref = useDialog(true);
  const [detail, setDetail] = useState<ManagerPersonDetail | null>(null);
  const [roles, setRoles] = useState<ManagerRoleCard[]>([]);
  const [problem, setProblem] = useState<string | null>(null);
  const [adjusting, setAdjusting] = useState<string | null>(null);
  const [reason, setReason] = useState("");
  const [level, setLevel] = useState(3);
  const [changing, setChanging] = useState(false);
  const [flagging, setFlagging] = useState(false);
  const load = useCallback(async () => {
    const [next, roleList] = await Promise.all([getManagerPerson(employeeId), getManagerRoles()]);
    setDetail(next);
    setRoles(roleList);
    setProblem(null);
  }, [employeeId]);
  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "This person could not be opened."));
  }, [load]);
  const person = detail?.person;
  return (
    <dialog ref={ref} className="mgr-dialog mgr-sheet" onClose={onClose}>
      <h2>{person?.name ?? "Person"}</h2>
      {problem ? <p role="alert">{problem}</p> : null}
      <h3>Profile skills</h3>
      <ul>
        {detail?.profileSkills.map((skill) => (
          <li key={skill.skillId}>
            {skill.name}: self {skill.selfLevel}{skill.managerLevel !== null ? `, manager ${skill.managerLevel}` : ""}
            {skill.status === "adjusted" ? " · Adjusted by manager" : skill.status === "confirmed" ? " · Confirmed" : " · Unconfirmed"}
            {skill.reason ? ` · ${skill.reason}` : ""}
            <button type="button" onClick={() => void confirmManagerSkill(employeeId, skill.skillId).then(load).then(onChanged)}>Confirm</button>
            <button type="button" onClick={() => { setAdjusting(skill.skillId); setLevel(skill.managerLevel ?? skill.selfLevel); setReason(""); }}>Adjust</button>
          </li>
        ))}
      </ul>
      {adjusting ? (
        <form onSubmit={(event) => {
          event.preventDefault();
          void adjustManagerSkill(employeeId, adjusting, level, reason).then(() => { setAdjusting(null); void load(); onChanged(); }).catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The level could not be adjusted."));
        }}>
          <label>Level<input type="number" min={0} max={5} value={level} onChange={(event) => setLevel(Number(event.target.value))} /></label>
          <label>Reason<textarea required value={reason} onChange={(event) => setReason(event.target.value)} /></label>
          <button type="submit">Save adjustment</button>
        </form>
      ) : null}
      <h3>Role skills</h3>
      {detail?.roleFit ? <p>Readiness {detail.roleFit.readinessPct}%</p> : <p>No role is assigned.</p>}
      <ul>
        {detail?.roleFit?.skills.map((skill) => (
          <li key={skill.skillId}>{skill.name}: current {skill.current}, target {skill.target}{skill.gap > 0 ? ` · gap ${skill.gap}` : ""}</li>
        ))}
      </ul>
      <h3>Assignment history</h3>
      <ul>
        {detail?.history.map((row, index) => (
          <li key={`${row.from}-${index}`}>{row.role} · {row.level}{row.track ? ` · ${row.track}` : ""} · {formatDay(row.from)}{row.to ? ` to ${formatDay(row.to)}` : ""}{row.reason ? ` · ${row.reason}` : ""}{row.endReason ? ` · ${row.endReason}` : ""}</li>
        ))}
      </ul>
      <div className="dialog-actions">
        <button type="button" onClick={() => setChanging(true)}>Change role</button>
        <button type="button" onClick={() => void removeManagerRole(employeeId).then(() => { onChanged(); onClose(); })}>Remove assignment</button>
        <button type="button" onClick={() => setFlagging(true)}>Flag missing role</button>
        <button type="button" onClick={onClose}>Close</button>
      </div>
      {changing && person ? <AssignDialog person={person} mode="change" roles={roles} onClose={() => setChanging(false)} onSaved={() => { setChanging(false); void load(); onChanged(); }} /> : null}
      {flagging ? <FlagDialog employeeId={employeeId} onClose={() => setFlagging(false)} /> : null}
    </dialog>
  );
}

function ChangePanel({ change, onClose, onSeen }: { change: ManagerRoleChange; onClose: () => void; onSeen: () => void }) {
  const ref = useDialog(true);
  return (
    <dialog ref={ref} className="mgr-dialog" onClose={onClose}>
      <h2>{change.role} · v{change.version}</h2>
      <ul>{change.changes.map((line) => <li key={line}>{line}</li>)}</ul>
      <ul>
        {change.people.map((person) => (
          <li key={person.employeeId}>{person.name}: {person.readinessBefore === null ? "—" : `${person.readinessBefore}%`} before, {person.readinessAfter}% after</li>
        ))}
      </ul>
      <div className="dialog-actions">
        <button type="button" onClick={() => void markManagerRoleSeen(change.variantId).then(onSeen)}>Got it</button>
        <button type="button" onClick={onClose}>Close</button>
      </div>
    </dialog>
  );
}

function FlagDialog({ employeeId, onClose }: { employeeId: string | null; onClose: () => void }) {
  const ref = useDialog(true);
  const [note, setNote] = useState("");
  const [problem, setProblem] = useState<string | null>(null);
  return (
    <dialog ref={ref} className="mgr-dialog" onClose={onClose}>
      <form onSubmit={(event) => {
        event.preventDefault();
        void flagMissingRole(employeeId, note).then(onClose).catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The note could not be sent."));
      }}>
        <h2>Flag missing role</h2>
        <p>This note goes to the competency lead.</p>
        {problem ? <p role="alert">{problem}</p> : null}
        <label>Note<textarea required value={note} onChange={(event) => setNote(event.target.value)} /></label>
        <div className="dialog-actions">
          <button type="submit">Send</button>
          <button type="button" onClick={onClose}>Cancel</button>
        </div>
      </form>
    </dialog>
  );
}

function useDialog(open: boolean) {
  const ref = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    const dialog = ref.current;
    if (!dialog) return;
    if (open && !dialog.open) dialog.showModal();
    if (!open && dialog.open) dialog.close();
  }, [open]);
  return ref;
}

function Problem({ text, onRetry }: { text: string; onRetry: () => void }) {
  return (
    <p role="alert" className="request-mini">
      {text} <button type="button" onClick={onRetry}>Try again</button>
    </p>
  );
}
