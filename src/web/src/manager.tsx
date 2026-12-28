import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
  type FormEvent,
  type ReactNode,
} from "react";
import { Link, NavLink, useParams, useSearchParams } from "react-router-dom";
import { PersonaFrame, type RailItem } from "./frame";
import {
  adjustManagerSkill,
  assignManagerRole,
  assignRoleMappingRole,
  changeManagerRole,
  confirmManagerSkill,
  flagMissingRole,
  getManagerGaps,
  getManagerOverview,
  getManagerPerson,
  getManagerRole,
  getManagerRoleChange,
  getManagerRoles,
  getManagerTeam,
  getManagerRoleMappingReportees,
  markManagerNoticeRead,
  markManagerRoleSeen,
  preselectManagerRole,
  previewManagerRole,
  nudgeManagerProfile,
  removeManagerRole,
  useShell,
  type ManagerChoice,
  type ManagerFit,
  type ManagerGaps,
  type ManagerOverview,
  type ManagerPerson,
  type ManagerPersonDetail,
  type ManagerRoleCard,
  type ManagerRoleChange,
  type ManagerRoleDetail,
  type RoleMappingReportee,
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
  return days === 1 ? "yesterday" : `${days} days ago`;
}

function relDay(value: string) {
  const day = new Date(`${value.slice(0, 10)}T00:00:00`);
  const today = new Date();
  today.setHours(0, 0, 0, 0);
  if (Number.isNaN(day.getTime())) return value;
  const diff = Math.round((today.getTime() - day.getTime()) / 86400000);
  return daysLabel(diff);
}

const PROFILE_NUDGE_COOLDOWN_MS = 24 * 60 * 60 * 1000;

function profileNudgeDay(value: string) {
  const at = new Date(value);
  if (Number.isNaN(at.getTime())) return formatDay(value);
  return at.toLocaleDateString("en-IN", { day: "numeric", month: "short", year: "numeric" });
}

function reporteePending(reportee: RoleMappingReportee | undefined) {
  const assignment = reportee?.latestAssignment;
  return assignment?.decisionStatus === "pending_employee" ? assignment : null;
}

function skillProfileState(reportee: RoleMappingReportee | undefined) {
  const built = reportee?.hasCompleteProfile === true;
  const lastRemindedAt = reportee?.lastRemindedAt ?? null;
  if (built) {
    return { built: true as const, label: "Built", lastRemindedAt };
  }
  const label = lastRemindedAt ? `Not built · Nudged on ${profileNudgeDay(lastRemindedAt)}` : "Not built";
  return { built: false as const, label, lastRemindedAt };
}

function formatTodayLine() {
  return new Date().toLocaleDateString("en-IN", { weekday: "short", day: "numeric", month: "short", year: "numeric" });
}

function levelRange(levels: string[]) {
  if (levels.length === 0) return "No levels";
  if (levels.length === 1) return levels[0]!;
  return `${levels[0]} → ${levels[levels.length - 1]} (${levels.length} levels)`;
}

type ManagerMeta = {
  competency: string;
  unread: number;
  refreshMeta: () => Promise<void>;
};

const ManagerMetaContext = createContext<ManagerMeta | null>(null);

function useManagerMeta() {
  const meta = useContext(ManagerMetaContext);
  if (!meta) throw new Error("Manager meta is missing.");
  return meta;
}

const ATTENTION_TILES = [
  { key: "yetToBeMapped" as const, label: "Yet to be mapped", go: "Yet to be mapped", to: "/workspace/unmapped" },
  { key: "profilesPending" as const, label: "Profiles pending", go: "Yet to be mapped", to: "/workspace/unmapped?filter=pending" },
  { key: "overdue" as const, label: "Overdue setup · over 30 days", go: "Yet to be mapped", to: "/workspace/unmapped?filter=overdue" },
  { key: "rolesChanged" as const, label: "Roles changed · need a look", go: "My team", to: "/workspace/team?changed=1" },
  { key: "unread" as const, label: "Unread notifications", go: "Available roles", to: "/workspace/roles" },
];

function ManagerTop({ title, sub, unread }: { title: ReactNode; sub: string; unread?: number }) {
  const { shell } = useShell();
  const { competency } = useManagerMeta();
  const name = shell?.displayName?.trim() || "Signed in";
  const count = unread ?? 0;
  return (
    <header className="mgr-top">
      <div>
        <div className="mgr-top-title">{title}</div>
        <p className="mgr-sub">{sub}</p>
      </div>
      <div className="mgr-who">
        <Link className="mgr-bell" to="/workspace/overview#notifications" aria-label={`Notifications, ${count} unread`}>
          🔔
          {count > 0 ? <span className="mgr-bdg">{count}</span> : null}
        </Link>
        <div className="mgr-usr">
          <b>{name}</b> · People manager
          <div className="mgr-usr-team">{competency || "Your"} competency team</div>
        </div>
      </div>
    </header>
  );
}

function ReadinessBar({ pct }: { pct: number }) {
  const value = Math.min(100, Math.max(0, pct));
  return (
    <div className="mgr-rb">
      <div className="mgr-prog" aria-hidden="true">
        <i style={{ width: `${value}%` }} />
      </div>
      <b>{value}%</b>
    </div>
  );
}

export function ManagerHome() {
  const { screen } = useParams();
  const current = screens.some((item) => item.id === screen) ? screen! : "overview";
  const page = screens.find((item) => item.id === current)?.label ?? "Overview";
  const [competency, setCompetency] = useState("");
  const [unread, setUnread] = useState(0);
  const refreshMeta = useCallback(async () => {
    const overview = await getManagerOverview();
    setCompetency(overview.competencyName);
    setUnread(overview.attention.unread);
  }, []);
  useEffect(() => {
    void refreshMeta().catch(() => {
      setCompetency("");
      setUnread(0);
    });
  }, [refreshMeta]);
  const meta = useMemo<ManagerMeta>(() => ({ competency, unread, refreshMeta }), [competency, unread, refreshMeta]);
  return (
    <ManagerMetaContext.Provider value={meta}>
      <PersonaFrame label="People manager" navLabel="SkillHorizon" page={page} items={screens} currentId={current}>
        {current === "unmapped" ? <UnmappedPage /> : null}
        {current === "team" ? <TeamPage /> : null}
        {current === "skills" ? <SkillsPage /> : null}
        {current === "roles" ? <RolesPage /> : null}
        {current === "overview" ? <OverviewPage /> : null}
      </PersonaFrame>
    </ManagerMetaContext.Provider>
  );
}

function OverviewPage() {
  const { shell } = useShell();
  const { competency, unread, refreshMeta } = useManagerMeta();
  const [overview, setOverview] = useState<ManagerOverview | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const title = greeting(shell?.displayName ?? "");
  useTitle(title);
  const load = useCallback(async () => {
    setOverview(await getManagerOverview());
    await refreshMeta();
    setProblem(null);
  }, [refreshMeta]);
  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The overview could not be loaded."));
  }, [load]);
  useEffect(() => {
    if (window.location.hash !== "#notifications") return;
    const node = document.getElementById("notifications");
    node?.scrollIntoView({ behavior: "smooth", block: "start" });
  }, [overview]);
  const attention = overview?.attention;
  const sub = `${formatTodayLine()} · ${competency || overview?.competencyName || "Your competency"}`;
  const dismissRole = (noticeId: string) => {
    void markManagerNoticeRead(noticeId).then(load);
  };
  return (
    <section className="mgr-screen" data-screen="overview">
      <ManagerTop title={<span className="mgr-hello">{title}</span>} sub={sub} unread={unread} />
      {problem ? <Problem text={problem} onRetry={() => void load()} /> : null}
      <span className="mgr-label">Needs your attention</span>
      <div className="mgr-counts">
        {ATTENTION_TILES.map((tile) => {
          const count = attention?.[tile.key] ?? 0;
          return (
            <NavLink key={tile.key} to={tile.to} className={`mgr-count mgr-card${count ? "" : " is-zero"}`}>
              <b>{count}</b>
              <span>{tile.label}</span>
              <span className="mgr-go">{tile.go} →</span>
            </NavLink>
          );
        })}
      </div>
      <div className="mgr-card mgr-nts" id="notifications">
        <span className="mgr-label">New roles available</span>
        {(overview?.newRoles.length ?? 0) === 0 ? <p className="mgr-empty mgr-fs">Nothing new.</p> : null}
        {overview?.newRoles.map((role) => (
          <div key={role.noticeId} className="mgr-nt">
            <div className="mgr-nt-body">
              <b>{role.role}</b> v{role.version}{" "}
              <span className={`mgr-tag ${role.version > 1 ? "mgr-tag-cyc" : "mgr-tag-ok"}`}>
                {role.version > 1 ? "New version live" : "New role"}
              </span>
              <div className="mgr-fs mgr-muted">
                Live {formatDay(role.at)} · from L&amp;D
              </div>
              {role.note ? <div className="mgr-fs" style={{ marginTop: 3 }}>“{role.note}”</div> : null}
            </div>
            <NavLink className="mgr-link" to={`/workspace/roles${role.variantId ? `?role=${role.variantId}` : ""}`}>
              View in Available roles
            </NavLink>
            <button type="button" className="mgr-link" onClick={() => dismissRole(role.noticeId)} aria-label="Dismiss">
              ✕
            </button>
          </div>
        ))}
        <div style={{ marginTop: 6 }}>
          <NavLink className="mgr-link" to="/workspace/roles">See all available roles →</NavLink>
        </div>
      </div>
      <div className="mgr-counts">
        <div className="mgr-count mgr-card">
          <b>{overview?.summary.teamSize ?? "—"}</b>
          <span>Team size</span>
        </div>
        <div className="mgr-count mgr-card">
          <b>{overview?.summary.mapped ?? "—"}</b>
          <span>Mapped</span>
        </div>
        <div className="mgr-count mgr-card">
          <b>{overview?.summary.yetToBeMapped ?? "—"}</b>
          <span>Yet to be mapped</span>
        </div>
        <div className="mgr-count mgr-card">
          <b>{overview?.summary.profilesPending ?? "—"}</b>
          <span>Profiles pending</span>
        </div>
        <div className="mgr-count mgr-card">
          <b>{overview ? `${overview.summary.averageReadiness}%` : "—"}</b>
          <span>Average team readiness</span>
          {overview ? (
            <div className="mgr-prog" aria-hidden="true">
              <i style={{ width: `${overview.summary.averageReadiness}%` }} />
            </div>
          ) : null}
        </div>
      </div>
      <div className="mgr-card" style={{ padding: "12px 14px", marginTop: 10 }}>
        <b className="mgr-h">Recent changes</b>
        <div style={{ marginTop: 6 }}>
          {(overview?.recent.length ?? 0) === 0 ? <p className="mgr-empty">Nothing new yet.</p> : null}
          {overview?.recent.map((item, index) => (
            <div key={`${item.at}-${index}`} className="mgr-act" data-kind={item.kind}>
              <span className={`mgr-dot ${item.kind}`} aria-hidden="true" />
              <span style={{ flex: "1 1 0", minWidth: 0 }}>{item.summary}</span>
              <span className="mgr-when">{relDay(item.at)}</span>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}

const unmappedFilters = [
  { id: "all", label: "All" },
  { id: "retired", label: "Role retired" },
  { id: "pending", label: "Profile pending" },
  { id: "overdue", label: "Overdue > 30 days" },
];

function UnmappedPage() {
  const { competency, unread } = useManagerMeta();
  const [search, setSearch] = useSearchParams();
  const filter = unmappedFilters.some((item) => item.id === search.get("filter")) ? search.get("filter")! : "all";
  const [people, setPeople] = useState<ManagerPerson[]>([]);
  const [roles, setRoles] = useState<ManagerRoleCard[]>([]);
  const [problem, setProblem] = useState<string | null>(null);
  const [choice, setChoice] = useState<{ person: ManagerPerson; mode: "assign" | "preselect" } | null>(null);
  const [flagFor, setFlagFor] = useState<ManagerPerson | null>(null);
  const [profiles, setProfiles] = useState<Record<string, RoleMappingReportee>>({});
  const [nudgeHints, setNudgeHints] = useState<Record<string, string>>({});
  const [openId, setOpenId] = useState<string | null>(null);
  useTitle("Yet to be mapped");
  const load = useCallback(async () => {
    const [next, roleList, reportees] = await Promise.all([
      getManagerTeam(false),
      getManagerRoles(),
      getManagerRoleMappingReportees(),
    ]);
    setPeople(next);
    setRoles(roleList);
    setProfiles(Object.fromEntries(reportees.map((row) => [row.employeeId, row])));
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
  const sub = `${competency} · ${people.length} ${people.length === 1 ? "person" : "people"} without a role`;
  return (
    <section className="mgr-screen" data-screen="unmapped">
      <ManagerTop title="Yet to be mapped" sub={sub} unread={unread} />
      {problem ? <Problem text={problem} onRetry={() => void load()} /> : null}
      <div className="mgr-frow" role="toolbar" aria-label="Filters">
        {unmappedFilters.map((item) => (
          <button
            key={item.id}
            type="button"
            className={`mgr-chip${filter === item.id ? " is-on" : ""}`}
            aria-pressed={filter === item.id}
            onClick={() => setSearch(item.id === "all" ? {} : { filter: item.id })}
          >
            {item.label}
          </button>
        ))}
      </div>
      <div className="mgr-card mgr-card-flush">
        <div className="mgr-ch">
          <b>Yet to be mapped</b>
          <span className="mgr-muted mgr-fs">
            {shown.length}
            {shown.length !== people.length ? ` of ${people.length}` : ""} · everyone without a role
          </span>
        </div>
        {shown.length === 0 ? (
          <p className="mgr-empty">{people.length ? "No one matches this filter." : "Everyone on your team has a role."}</p>
        ) : null}
        {shown.map((person) => {
          const reportee = profiles[person.employeeId];
          const profile = skillProfileState(reportee);
          const pending = reporteePending(reportee);
          const profileDone = profile.built;
          const progressLabels = ["Tagged to your team", "Skill profile done", pending ? "Waiting for employee" : "Role assigned"];
          const steps = !profileDone ? ["done", "cur", "todo"] : ["done", "done", "cur"];
          const nudgeHint = nudgeHints[person.employeeId];
          const assignHint = "Available once the skill profile is built";
          return (
            <div key={person.employeeId} className="mgr-um">
              <div className="mgr-um-main">
                <button type="button" className="mgr-link nm mgr-open" onClick={() => setOpenId(person.employeeId)}>
                  {person.name}
                </button>{" "}
                <span className="mgr-muted mgr-fs">{person.designation || "No designation"}</span>{" "}
                {person.roleRetired ? <span className="mgr-tag mgr-tag-rs">Role retired</span> : null}
                {person.profilePending ? <span className="mgr-tag mgr-tag-warn">Profile pending</span> : null}
                {person.overdue ? <span className="mgr-tag mgr-tag-bad">Overdue · {person.daysOnTeam} days</span> : null}
                <div className="mgr-fs mgr-muted" style={{ marginTop: 2 }}>
                  Added to your team on {formatDay(person.addedOn)} · {person.daysOnTeam} days on your team
                </div>
                <div className="mgr-trk" aria-label="Progress">
                  {progressLabels.map((label, index) => (
                    <span key={`${person.employeeId}-${label}`}>
                      {index > 0 ? <span className="ar" aria-hidden="true"> → </span> : null}
                      <span className={`st ${steps[index]}${pending && index === 2 ? " is-wait" : ""}`}>
                        {steps[index] === "done" ? "✓ " : ""}
                        {label}
                      </span>
                    </span>
                  ))}
                </div>
                {person.provisional && person.role ? (
                  <div className="mgr-prov">
                    Provisional: <b>{person.role} · {person.level}</b> · becomes official when the profile is done
                  </div>
                ) : null}
              </div>
              <div className="mgr-um-right">
                <div className="mgr-prof" aria-label="Skill profile status">
                  <span className="mgr-prof-lbl">Skill profile</span>
                  <span className={`mgr-prof-st${profile.built ? " is-built" : ""}`}>{profile.label}</span>
                  {nudgeHint ? <p className="mgr-prof-quiet">{nudgeHint}</p> : null}
                </div>
                <div className="mgr-um-acts">
                  <div className="mgr-um-acts-row">
                    {pending ? null : (
                      <button
                        type="button"
                        className="mgr-btn p sm"
                        disabled={!profileDone}
                        title={!profileDone ? assignHint : undefined}
                        onClick={() => profileDone && setChoice({ person, mode: "assign" })}
                      >
                        Assign role
                      </button>
                    )}
                    {!profileDone ? (
                      <button
                        type="button"
                        className="mgr-btn p sm"
                        onClick={() => {
                      const last = profile.lastRemindedAt;
                      if (last && Date.now() - new Date(last).getTime() < PROFILE_NUDGE_COOLDOWN_MS) {
                        setNudgeHints((prev) => ({
                          ...prev,
                          [person.employeeId]: `Already nudged on ${profileNudgeDay(last)}. You can nudge again after 24 hours.`,
                        }));
                        return;
                      }
                      void nudgeManagerProfile(person.employeeId)
                        .then(() => {
                          setNudgeHints((prev) => {
                            const next = { ...prev };
                            delete next[person.employeeId];
                            return next;
                          });
                          return load();
                        })
                        .catch((error: unknown) => {
                          const message = error instanceof Error ? error.message : "The nudge could not be sent.";
                          setNudgeHints((prev) => ({ ...prev, [person.employeeId]: message }));
                        });
                        }}
                      >
                        Nudge
                      </button>
                    ) : null}
                    {!pending ? (
                      <button type="button" className="mgr-btn sm" onClick={() => setChoice({ person, mode: "preselect" })}>
                        {person.provisional ? "Edit pre-selection" : "Pre-select role"}
                      </button>
                    ) : null}
                    <button type="button" className="mgr-link" onClick={() => setFlagFor(person)}>
                      Flag missing role
                    </button>
                  </div>
                  {!pending && !profileDone ? <p className="mgr-assign-hint">{assignHint}</p> : null}
                </div>
              </div>
            </div>
          );
        })}
      </div>
      {choice ? (
        <AssignDialog
          person={choice.person}
          mode={choice.mode}
          roles={roles}
          pendingApproval={choice.mode === "assign"}
          onClose={() => setChoice(null)}
          onSaved={() => {
            setChoice(null);
            void load();
          }}
        />
      ) : null}
      {flagFor ? <FlagDialog employeeId={flagFor.employeeId} onClose={() => setFlagFor(null)} /> : null}
      {openId ? <PersonPanel employeeId={openId} onClose={() => setOpenId(null)} onChanged={() => void load()} /> : null}
    </section>
  );
}

function TeamPage() {
  const { competency, unread } = useManagerMeta();
  const [search] = useSearchParams();
  const [people, setPeople] = useState<ManagerPerson[]>([]);
  const [roleCards, setRoleCards] = useState<ManagerRoleCard[]>([]);
  const [query, setQuery] = useState("");
  const [role, setRole] = useState("all");
  const [changedOnly, setChangedOnly] = useState(search.get("changed") === "1");
  const [problem, setProblem] = useState<string | null>(null);
  const [openId, setOpenId] = useState<string | null>(null);
  const [change, setChange] = useState<ManagerRoleChange | null>(null);
  useTitle("My team");
  const load = useCallback(async () => {
    const [next, roles] = await Promise.all([getManagerTeam(true), getManagerRoles()]);
    setPeople(next);
    setRoleCards(roles);
    setProblem(null);
  }, []);
  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The team could not be loaded."));
  }, [load]);
  const versionByVariant = useMemo(() => new Map(roleCards.map((card) => [card.variantId, card.version])), [roleCards]);
  const roleNames = useMemo(() => [...new Set(people.map((person) => person.role).filter((name): name is string => !!name))], [people]);
  const changedCount = people.filter((person) => person.changed).length;
  const shown = people.filter((person) => {
    const haystack = `${person.name} ${person.designation} ${person.role ?? ""} ${person.level ?? ""}`.toLowerCase();
    if (query && !haystack.includes(query.trim().toLowerCase())) return false;
    if (changedOnly) return person.changed;
    if (role !== "all") return person.role === role;
    return true;
  });
  const sub = `${competency} · ${people.length} mapped`;
  return (
    <section className="mgr-screen" data-screen="team">
      <ManagerTop title="My team" sub={sub} unread={unread} />
      {problem ? <Problem text={problem} onRetry={() => void load()} /> : null}
      <div className="mgr-card mgr-card-flush">
        <div className="mgr-ch">
          <b>Team</b>
          <span className="mgr-muted mgr-fs">
            {shown.length}
            {shown.length !== people.length ? ` of ${people.length}` : ""} mapped
          </span>
        </div>
        <div style={{ padding: "10px 14px 4px" }}>
          <input
            className="mgr-in"
            value={query}
            onChange={(event) => setQuery(event.target.value)}
            placeholder="Search name, designation or role…"
            aria-label="Search team"
          />
          <div className="mgr-frow" style={{ marginTop: 8 }}>
            <span className="mgr-fl">Role</span>
            <button type="button" className={`mgr-chip${role === "all" && !changedOnly ? " is-on" : ""}`} onClick={() => { setRole("all"); setChangedOnly(false); }}>
              All
            </button>
            {roleNames.map((name) => (
              <button
                key={name}
                type="button"
                className={`mgr-chip${role === name && !changedOnly ? " is-on" : ""}`}
                onClick={() => { setRole(name); setChangedOnly(false); }}
              >
                {name}
              </button>
            ))}
            <button
              type="button"
              className={`mgr-chip${changedOnly ? " is-on" : ""}`}
              style={{ marginLeft: 8 }}
              onClick={() => { setChangedOnly((value) => !value); setRole("all"); }}
            >
              Changed — need a look · {changedCount}
            </button>
          </div>
        </div>
        {shown.length === 0 ? <p className="mgr-empty">No one matches.</p> : null}
        {shown.map((person) => {
          const version = person.variantId ? versionByVariant.get(person.variantId) : null;
          const assignment = [person.role, person.level].filter(Boolean).join(" · ") + (person.track ? ` · ${person.track}` : "");
          return (
            <div key={person.employeeId} className="mgr-tm">
              <div className="c1">
                <button type="button" className="mgr-link nm mgr-open" onClick={() => setOpenId(person.employeeId)}>
                  {person.name}
                </button>
                <div className="mgr-fs mgr-muted">{person.designation || "No designation"}</div>
              </div>
              <div className="c2">
                {assignment}
                <div className="mgr-fs mgr-muted">v{version ?? "—"}</div>
                {person.roleReadiness ? (
                  <div className="mgr-readiness-tl" aria-label="Role readiness window">
                    <span>
                      Day {person.roleReadiness.dayCount} of {person.roleReadiness.windowDays}
                    </span>
                    <span>
                      {person.roleReadiness.clearedCount} / {person.roleReadiness.totalSkills} cleared
                    </span>
                    {person.roleReadiness.retakePendingCount > 0 ? (
                      <span className="mgr-tag mgr-tag-sug">{person.roleReadiness.retakePendingCount} retake pending</span>
                    ) : null}
                    {person.roleReadiness.isOverdue ? <span className="mgr-tag mgr-tag-overdue">Overdue</span> : null}
                  </div>
                ) : null}
                {person.changed && person.variantId ? (
                  <button
                    type="button"
                    className="mgr-tag mgr-tag-cyc mgr-tag-click"
                    onClick={() => void getManagerRoleChange(person.variantId!).then(setChange)}
                  >
                    Changed: v{version} live
                  </button>
                ) : null}
              </div>
              <div className="c3">
                <ReadinessBar pct={person.readiness ?? 0} />
              </div>
              <div className="c4">
                {person.gaps.length === 0 ? <span className="mgr-tag mgr-tag-ok">No gaps</span> : null}
                {person.gaps.map((gap) => (
                  <span key={gap} className="mgr-tag mgr-tag-sug">{gap}</span>
                ))}
              </div>
            </div>
          );
        })}
      </div>
      {openId ? <PersonPanel employeeId={openId} onClose={() => setOpenId(null)} onChanged={() => void load()} /> : null}
      {change ? <ChangePanel change={change} onClose={() => setChange(null)} onSeen={() => { setChange(null); void load(); }} /> : null}
    </section>
  );
}

function SkillsPage() {
  const { competency, unread } = useManagerMeta();
  const [gaps, setGaps] = useState<ManagerGaps | null>(null);
  const [roles, setRoles] = useState<ManagerRoleCard[]>([]);
  const [mappedCount, setMappedCount] = useState(0);
  const [roleFilter, setRoleFilter] = useState("All");
  const [open, setOpen] = useState<string | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const variantId = roleFilter === "All" ? undefined : roles.find((card) => card.name === roleFilter)?.variantId;
  useTitle("Team skills");
  const load = useCallback(async () => {
    const [next, roleList, team] = await Promise.all([
      getManagerGaps(variantId),
      getManagerRoles(),
      getManagerTeam(true),
    ]);
    setGaps(next);
    setRoles(roleList);
    setMappedCount(team.length);
    setProblem(null);
  }, [variantId]);
  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "Team skills could not be loaded."));
  }, [load]);
  const roleNames = roles.map((card) => card.name);
  const sub = `${competency} · ${mappedCount} mapped people`;
  return (
    <section className="mgr-screen" data-screen="skills">
      <ManagerTop title="Team skills" sub={sub} unread={unread} />
      {problem ? <Problem text={problem} onRetry={() => void load()} /> : null}
      <div className="mgr-frow">
        <span className="mgr-fl">Role</span>
        <button type="button" className={`mgr-chip${roleFilter === "All" ? " is-on" : ""}`} onClick={() => { setRoleFilter("All"); setOpen(null); }}>
          All roles
        </button>
        {roleNames.map((name) => (
          <button
            key={name}
            type="button"
            className={`mgr-chip${roleFilter === name ? " is-on" : ""}`}
            onClick={() => { setRoleFilter(name); setOpen(null); }}
          >
            {name}
          </button>
        ))}
      </div>
      <div className="mgr-card mgr-unconf">
        <b>{gaps?.unconfirmed ?? 0}</b>
        <span>skills not confirmed by you yet</span>
      </div>
      <div className="mgr-card mgr-card-flush">
        <div className="mgr-ch">
          <b>Skills below target</b>
          <span className="mgr-muted mgr-fs">{gaps?.skills.length ?? 0} skills · ranked by people below target</span>
        </div>
        {(gaps?.skills.length ?? 0) === 0 ? <p className="mgr-empty">No one is below target.</p> : null}
        {gaps?.skills.map((skill) => {
          const expanded = open === skill.code;
          const bar = skill.inRole === 0 ? 0 : Math.round((100 * skill.below) / skill.inRole);
          return (
            <div key={skill.code}>
              <button type="button" className="mgr-sgh" aria-expanded={expanded} onClick={() => setOpen(expanded ? null : skill.code)}>
                <span className="n">{skill.name}</span>
                <span className="mgr-prog" aria-hidden="true">
                  <i style={{ width: `${bar}%` }} />
                </span>
                <span className="c">{skill.below} of {skill.inRole} below</span>
                <span className="mgr-muted" aria-hidden="true">{expanded ? "▴" : "▾"}</span>
              </button>
              {expanded ? (
                <div className="mgr-sgl">
                  {skill.people.map((person) => (
                    <div key={person.employeeId} className="mgr-sgr">
                      <NavLink className="mgr-link" to={`/workspace/team`}>{person.name}</NavLink>
                      <span className="mgr-fs mgr-muted">L{person.current} → L{person.target}</span>
                    </div>
                  ))}
                </div>
              ) : null}
            </div>
          );
        })}
      </div>
    </section>
  );
}

function RolesPage() {
  const { competency, unread } = useManagerMeta();
  const [search] = useSearchParams();
  const [roles, setRoles] = useState<ManagerRoleCard[]>([]);
  const [detail, setDetail] = useState<ManagerRoleDetail | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  useTitle(detail ? detail.name : "Available roles");
  const load = useCallback(async () => {
    setRoles(await getManagerRoles());
    setProblem(null);
  }, []);
  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "Roles could not be loaded."));
  }, [load]);
  useEffect(() => {
    const roleId = search.get("role");
    if (!roleId) return;
    void getManagerRole(roleId).then(setDetail).catch(() => setDetail(null));
  }, [search]);
  const sub = detail
    ? `v${detail.version}${detail.liveOn ? ` · live ${formatDay(detail.liveOn)}` : ""} · ${competency}`
    : `${competency} · ${roles.length} active roles · read-only`;
  return (
    <section className="mgr-screen" data-screen="roles">
      <ManagerTop title={detail ? detail.name : "Available roles"} sub={sub} unread={unread} />
      {problem ? <Problem text={problem} onRetry={() => void load()} /> : null}
      {detail ? (
        <>
          <div className="mgr-frow">
            <button type="button" className="mgr-btn sm" onClick={() => setDetail(null)}>← All roles</button>
            <NavLink className="mgr-btn p sm" to="/workspace/unmapped">Assign to someone</NavLink>
          </div>
          <div className="mgr-card" style={{ padding: 12 }}>
            <p style={{ margin: 0, fontSize: 12.5, lineHeight: 1.5 }}>{detail.summary}</p>
            <div className="mgr-fs mgr-muted" style={{ marginTop: 8 }}>
              Levels: {levelRange(detail.levels)}
              {detail.tracks.length ? ` · Tracks: ${detail.tracks.join(", ")}` : " · No tracks"}
              {" · "}
              {detail.holders} on your team
            </div>
          </div>
          <span className="mgr-label">Levels × skills · targets</span>
          {detail.levels.map((level) => (
            <div key={level} className="mgr-card" style={{ padding: "10px 12px", marginBottom: 8 }}>
              <b className="mgr-h">{level}</b>
              <ul style={{ margin: "6px 0 0", paddingLeft: 18, fontSize: 12 }}>
                {detail.skills.filter((skill) => (skill.targets[level] ?? 0) > 0).map((skill) => (
                  <li key={`${level}-${skill.code}`}>
                    {skill.name} · L{skill.targets[level]}
                    {skill.choiceGroup ? ` · pick any 1: ${skill.choiceGroup}` : ""}
                    {skill.track ? ` · ${skill.track}` : ""}
                  </li>
                ))}
              </ul>
            </div>
          ))}
        </>
      ) : (
        <div className="mgr-card mgr-card-flush">
          <div className="mgr-ch">
            <b>Active roles</b>
            <span className="mgr-muted mgr-fs">only versions that are live for {competency}</span>
          </div>
          {roles.length === 0 ? <p className="mgr-empty">No active roles in your competency.</p> : null}
          {roles.map((role) => (
            <div key={role.variantId} className="mgr-rl">
              <div className="c1">
                <button type="button" className="mgr-link nm mgr-open" onClick={() => void getManagerRole(role.variantId).then(setDetail)}>
                  {role.name}
                </button>
                <div className="mgr-fs mgr-muted">{role.code}</div>
              </div>
              <div className="c2">
                v{role.version}
                <div className="mgr-fs mgr-muted">{role.liveOn ? `Live ${formatDay(role.liveOn)}` : ""}</div>
              </div>
              <div className="c3">
                {levelRange(role.levels)}
                <div className="mgr-fs mgr-muted">{role.levels.length} levels</div>
              </div>
              <div className="c4">
                {role.tracks.length === 0 ? <span className="mgr-fs mgr-muted">No tracks</span> : null}
                {role.tracks.map((track) => (
                  <span key={track} className="mgr-tag">{track}</span>
                ))}
              </div>
              <div className="c5">
                <b>{role.holders}</b> <span className="mgr-fs mgr-muted">on your team</span>
              </div>
            </div>
          ))}
        </div>
      )}
    </section>
  );
}

function AssignDialog({
  person,
  mode,
  roles,
  pendingApproval,
  onClose,
  onSaved,
}: {
  person: ManagerPerson;
  mode: "assign" | "preselect" | "change";
  roles: ManagerRoleCard[];
  pendingApproval?: boolean;
  onClose: () => void;
  onSaved: () => void;
}) {
  const ref = useDialog(true);
  const initial = roles[0];
  const [variantId, setVariantId] = useState(person.variantId ?? initial?.variantId ?? "");
  const role = roles.find((item) => item.variantId === variantId) ?? initial;
  const [level, setLevel] = useState(() =>
    pendingApproval && mode === "assign" ? "" : person.level ?? person.suggestedLevel ?? role?.levels[0] ?? "",
  );
  const [track, setTrack] = useState(person.track ?? role?.tracks[0] ?? "");
  const [growthId, setGrowthId] = useState("");
  const [reason, setReason] = useState("");
  const [managerComment, setManagerComment] = useState("");
  const [preview, setPreview] = useState<ManagerFit | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  useEffect(() => {
    if (!role) return;
    if (pendingApproval && mode === "assign") {
      if (level && !role.levels.includes(level)) setLevel("");
      if (role.tracks.length > 0 && !role.tracks.includes(track)) setTrack(role.tracks[0] ?? "");
      return;
    }
    if (!role.levels.includes(level)) setLevel(person.suggestedLevel && role.levels.includes(person.suggestedLevel) ? person.suggestedLevel : role.levels[0] ?? "");
    if (role.tracks.length > 0 && !role.tracks.includes(track)) setTrack(role.tracks[0] ?? "");
  }, [role, level, track, person.suggestedLevel, pendingApproval, mode]);
  useEffect(() => {
    if (!variantId || !level) return;
    void previewManagerRole(person.employeeId, variantId, level, track).then(setPreview).catch(() => setPreview(null));
  }, [person.employeeId, variantId, level, track]);
  async function submit(event: FormEvent) {
    event.preventDefault();
    if (pendingApproval && mode === "assign" && !level) {
      setProblem("Choose a level for this role.");
      return;
    }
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
      else if (pendingApproval) {
        const comment = managerComment.trim();
        await assignRoleMappingRole(person.employeeId, {
          variantId,
          level,
          track: track || null,
          managerComment: comment.length > 0 ? comment : null,
        });
      } else await assignManagerRole(person.employeeId, choice);
      onSaved();
    } catch (error) {
      const raw = error instanceof Error ? error.message : "The role could not be saved.";
      if (/pending role assignment/i.test(raw)) {
        setProblem(`Already waiting for ${person.name} to respond`);
      } else {
        setProblem(raw);
      }
    }
  }
  return (
    <dialog ref={ref} className="mgr-dialog" onClose={onClose}>
      <form onSubmit={(event) => void submit(event)}>
        <h2>{mode === "preselect" ? "Pre-select role" : mode === "change" ? "Change role" : "Assign role"}</h2>
        <p>
          {person.name}.
          {pendingApproval && mode === "assign"
            ? " Choose a role and level. The employee will approve or reject your proposal."
            : " The level starts from their designation. You can change it."}
        </p>
        {problem ? <p role="alert" className="mgr-problem">{problem}</p> : null}
        <label>Role<select value={variantId} onChange={(event) => setVariantId(event.target.value)}>{roles.map((item) => <option key={item.variantId} value={item.variantId}>{item.name}</option>)}</select></label>
        <label>
          Level
          <select value={level} onChange={(event) => setLevel(event.target.value)} required={pendingApproval && mode === "assign"}>
            {pendingApproval && mode === "assign" ? <option value="">Select level</option> : null}
            {role?.levels.map((item) => <option key={item} value={item}>{item}</option>)}
          </select>
        </label>
        {role && role.tracks.length > 0 ? <label>Track<select value={track} onChange={(event) => setTrack(event.target.value)}>{role.tracks.map((item) => <option key={item} value={item}>{item}</option>)}</select></label> : null}
        {pendingApproval && mode === "assign" ? (
          <label>
            Manager comment <span className="mgr-muted">(optional, shown to the employee)</span>
            <textarea value={managerComment} onChange={(event) => setManagerComment(event.target.value)} rows={3} />
          </label>
        ) : null}
        {mode !== "change" && !(pendingApproval && mode === "assign") ? (
          <label>Growth role
            <select value={growthId} onChange={(event) => setGrowthId(event.target.value)}>
              <option value="">None</option>
              {roles.map((item) => <option key={item.variantId} value={item.variantId}>{item.name}</option>)}
            </select>
          </label>
        ) : mode === "change" ? <label>Reason<textarea required value={reason} onChange={(event) => setReason(event.target.value)} /></label> : null}
        {preview ? (
          <div>
            <p>Expected readiness {preview.readinessPct}%</p>
            <ul>
              {preview.skills.map((skill) => <li key={skill.skillId}>{skill.name}: current {skill.current}, target {skill.target}{skill.gap > 0 ? `, gap ${skill.gap}` : ""}</li>)}
            </ul>
          </div>
        ) : null}
        <div className="dialog-actions">
          <button type="submit">{mode === "preselect" ? "Pre-select" : pendingApproval && mode === "assign" ? "Send for approval" : "Save"}</button>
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
    <p role="alert" className="mgr-problem">
      {text}{" "}
      <button type="button" className="mgr-link" onClick={onRetry}>
        Try again
      </button>
    </p>
  );
}
