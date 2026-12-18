import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { NavLink, useSearchParams } from "react-router-dom";
import {
  createCatalogueProfile,
  getCatalogueBoards,
  getCatalogueHome,
  getStandards,
  openProfileRequest,
  saveBenchmarkDraft,
  saveTaxonomyDraft,
  useShell,
  type BoardProfile,
  type BoardSkill,
  type BoardTaxonomy,
  type CatalogueBoard,
  type LdHomeOverview,
  type Standards,
} from "./api";
import { PageHead } from "./frame";
import { formatAsOf, useTitle } from "./ui";

function greeting(displayName: string) {
  const hour = new Date().getHours();
  const hello = hour < 12 ? "Good morning" : hour < 17 ? "Good afternoon" : "Good evening";
  const trimmed = displayName.trim();
  const name = trimmed.includes("@") ? trimmed.split("@")[0]! : trimmed.split(/\s+/)[0] ?? trimmed;
  return name ? `${hello}, ${name}` : hello;
}

function formatTodayLine(): string {
  return new Date().toLocaleDateString("en-IN", { weekday: "short", day: "numeric", month: "short", year: "numeric" });
}

function formatShortDeadline(value: string | null): string {
  if (!value) return "—";
  const day = new Date(value.slice(0, 10));
  if (Number.isNaN(day.getTime())) return value;
  return day.toLocaleDateString("en-IN", { day: "numeric", month: "short", year: "numeric" });
}

function pct(part: number, total: number): number {
  return total === 0 ? 0 : Math.round((100 * part) / total);
}

const HOME_TILES = [
  { key: "newRequests" as const, label: "New profile requests", page: "Profile requests", to: "/workspace/requests?status=new" },
  { key: "waitingLead" as const, label: "Waiting on lead reply", page: "Profile requests", to: "/workspace/requests?status=waiting" },
  { key: "changesRequested" as const, label: "Changes requested", page: "Job roles", to: "/workspace/roles?stage=Changes%20requested" },
  { key: "readyToActivate" as const, label: "Approved – ready to activate", page: "Activation centre", to: "/workspace/activation" },
  { key: "scheduledThisWeek" as const, label: "Scheduled this week", page: "Activation centre", to: "/workspace/activation" },
  { key: "reviewsOver7" as const, label: "Reviews open > 7 days", page: "Job roles", to: "/workspace/roles?stage=In%20review" },
];

function readyProfile(profile: BoardProfile) {
  return profile.skills.length > 0 && profile.skills.every((skill) => skill.levelSet && skill.rank !== null);
}

function missingLevels(profile: BoardProfile) {
  if (profile.skills.length === 0) return 0;
  return profile.skills.filter((skill) => !skill.levelSet || skill.rank === null).length;
}

export function OverviewPage() {
  const { shell } = useShell();
  const [home, setHome] = useState<LdHomeOverview | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const displayName = shell?.displayName?.trim() ?? "";
  const title = displayName ? greeting(displayName) : "Overview";
  useTitle(title);
  const load = useCallback(async () => {
    setHome(await getCatalogueHome());
    setProblem(null);
  }, []);
  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The overview could not be loaded."));
  }, [load]);

  const attentionTotal = home
    ? HOME_TILES.reduce((sum, tile) => sum + (home.attention[tile.key] ?? 0), 0)
    : 0;

  return (
    <section data-screen="overview">
      <header className="ld-home-head">
        <h1 className="ld-home-greeting">{title}</h1>
        <p className="ld-home-sub">
          {formatTodayLine()}
          {home ? ` · ${attentionTotal === 0 ? "Nothing needs you today" : `${attentionTotal} item${attentionTotal === 1 ? "" : "s"} need you today`}` : ""}
        </p>
      </header>
      {problem ? <Problem text={problem} onRetry={() => void load()} /> : null}
      {home ? (
        <>
          <p className="label overview-section-label">Needs your attention</p>
          <div className="overview-attn">
            {HOME_TILES.map((tile) => {
              const count = home.attention[tile.key];
              const ready = home.attention.readyToActivateReady ?? home.attention.readyToActivate;
              const blocked = home.attention.readyToActivateBlocked ?? 0;
              const scheduledItems = home.attention.scheduledThisWeekItems ?? [];
              const quiet =
                tile.key === "readyToActivate"
                  ? ready === 0 && blocked === 0
                  : tile.key === "scheduledThisWeek"
                    ? count === 0
                    : !count;
              return (
                <NavLink key={tile.key} to={tile.to} className={`overview-attn-tile${quiet ? " is-quiet" : ""}`}>
                  {tile.key === "readyToActivate" ? (
                    <strong>{ready} ready{blocked ? `, ${blocked} blocked` : ""}</strong>
                  ) : (
                    <strong>{count}</strong>
                  )}
                  <span>{tile.label}</span>
                  {tile.key === "scheduledThisWeek" && scheduledItems.length > 0 ? (
                    <span className="overview-attn-detail">
                      {scheduledItems.slice(0, 3).map((item) => (
                        <span key={`${item.roleName}-${item.goLiveDate}`}>{item.roleName} · {formatShortDeadline(item.goLiveDate)}</span>
                      ))}
                    </span>
                  ) : null}
                  <span className="overview-attn-go">{tile.page} →</span>
                </NavLink>
              );
            })}
          </div>

          <p className="label overview-section-label">Competencies</p>
          <div className="overview-comp-grid">
            {home.competencies.map((row) => {
              const benchmarked = pct(row.activeRoles, row.rolesLinked);
              return (
                <NavLink
                  key={row.name}
                  to={`/workspace/roles?competency=${encodeURIComponent(row.name)}`}
                  className="surface-card overview-comp-card"
                >
                  <strong>{row.name}</strong>
                  {row.lead ? <span className="card-note">Lead: {row.lead}</span> : null}
                  <div className="overview-comp-meter">
                    <div className="meter-label">
                      <span>Benchmarked</span>
                      <b>{benchmarked}%</b>
                    </div>
                    <div className="meter">
                      <i style={{ width: `${benchmarked}%` }} data-full={benchmarked === 100 ? "true" : "false"} />
                    </div>
                  </div>
                  <div className="overview-comp-stats">
                    <span><b>{row.activeRoles}</b> of {row.rolesLinked} roles active</span>
                    <span><b>{row.inReview}</b> in review</span>
                    <span><b>{row.drafts}</b> draft{row.drafts === 1 ? "" : "s"}</span>
                    <span><b>{row.openRequests}</b> open request{row.openRequests === 1 ? "" : "s"}</span>
                  </div>
                </NavLink>
              );
            })}
          </div>

          <div className="overview-lower">
            <article className="surface-card overview-cycle-card">
              {home.cycle ? (
                <>
                  <div className="overview-cycle-top">
                    <strong>{home.cycle.name} benchmark cycle</strong>
                    <span className="card-note">
                      Deadline {formatShortDeadline(home.cycle.deadline)}
                      {home.cycle.deadline ? ` · ${home.cycle.daysLeft} days left` : ""}
                    </span>
                  </div>
                  <p className="card-note">
                    {home.cycle.done} of {home.cycle.total} variants done · {pct(home.cycle.done, home.cycle.total)}%
                  </p>
                  {home.cycle.competencies.map((row) => {
                    const total = row.confirmed + row.revised + row.pending;
                    return (
                      <div className="overview-cycle-row" key={row.name}>
                        <div className="overview-cycle-row-head">
                          <span>{row.name}</span>
                          <span className="card-note">{row.confirmed + row.revised} of {total}</span>
                        </div>
                        <div className="meter-seg" aria-hidden="true">
                          <i style={{ width: `${pct(row.confirmed, total)}%` }} className="seg-confirmed" />
                          <i style={{ width: `${pct(row.revised, total)}%` }} className="seg-revised" />
                        </div>
                        <p className="overview-cycle-caption">
                          {row.confirmed} confirmed unchanged · {row.revised} revised · {row.pending} pending
                        </p>
                      </div>
                    );
                  })}
                  <div className="overview-cycle-legend">
                    <span><i className="seg-confirmed" aria-hidden="true" /> Confirmed unchanged</span>
                    <span><i className="seg-revised" aria-hidden="true" /> Revised</span>
                    <span><i className="seg-pending" aria-hidden="true" /> Pending</span>
                  </div>
                </>
              ) : (
                <div className="overview-cycle-empty">
                  <p className="empty-note">No cycle running</p>
                  <NavLink className="outline-btn" to="/workspace/roles?startCycle=1">Start cycle</NavLink>
                </div>
              )}
            </article>
          </div>

          <p className="callout overview-readiness-ph">
            Workforce readiness will appear once role assignments are live
          </p>
        </>
      ) : null}
    </section>
  );
}

export function WorkspacePage() {
  const [board, setBoard] = useState<CatalogueBoard | null>(null);
  const [standards, setStandards] = useState<Standards | null>(null);
  const [competencyCode, setCompetencyCode] = useState("");
  const [search, setSearch] = useState("");
  const [filter, setFilter] = useState<"all" | "incomplete" | "ready">("all");
  const [selected, setSelected] = useState<string[]>([]);
  const [edits, setEdits] = useState<Record<string, BoardSkill[]>>({});
  const [dirty, setDirty] = useState<string[]>([]);
  const [modal, setModal] = useState<null | "profile" | "skill" | "taxonomy">(null);
  const [skillFor, setSkillFor] = useState("");
  const [problem, setProblem] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  const [searchParams] = useSearchParams();
  const openedCompetency = useRef("");
  const competencyFromUrl = searchParams.get("competency")?.trim() ?? "";
  useTitle("Benchmark profiles side by side.");
  const load = useCallback(async () => {
    const [next, catalogue] = await Promise.all([getCatalogueBoards(), getStandards()]);
    setBoard(next);
    setStandards(catalogue);
    setCompetencyCode((current) => {
      if (current && next.competencies.some((item) => item.code === current)) return current;
      if (competencyFromUrl && next.competencies.some((item) => item.code === competencyFromUrl)) return competencyFromUrl;
      return next.competencies[0]?.code || "";
    });
    setProblem(null);
  }, [competencyFromUrl]);
  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The workspace could not be loaded."));
  }, [load]);
  useEffect(() => {
    if (searchParams.get("new") === "1") setModal("profile");
  }, [searchParams]);
  useEffect(() => {
    if (!board || !competencyFromUrl) return;
    if (!board.competencies.some((item) => item.code === competencyFromUrl)) return;
    setCompetencyCode((current) => {
      if (current === competencyFromUrl) return current;
      openedCompetency.current = "";
      setSelected([]);
      return competencyFromUrl;
    });
  }, [board, competencyFromUrl]);

  const competency = board?.competencies.find((item) => item.code === competencyCode) ?? board?.competencies[0];
  const profiles = useMemo(() => {
    const source = competency ? board?.profiles.filter((profile) => profile.competencyCode === competency.code) ?? [] : board?.profiles ?? [];
    const query = search.trim().toLowerCase();
    return source.filter((profile) => {
      const match = filter === "all" || (filter === "ready" ? readyProfile(profile) : !readyProfile(profile));
      const text = `${profile.name} ${profile.band} ${profile.family}`.toLowerCase();
      return match && (!query || text.includes(query));
    });
  }, [board, competency, filter, search]);
  const open = (board?.profiles ?? []).filter((profile) => selected.includes(profile.profileId) && (!competency || profile.competencyCode === competency.code));
  const skillsOf = (profile: BoardProfile) => edits[profile.profileId] ?? profile.skills;
  const missing = open.reduce((total, profile) => total + missingLevels({ ...profile, skills: skillsOf(profile) }), 0);

  function toggle(profileId: string) {
    setSelected((current) => {
      if (current.includes(profileId)) return current.filter((id) => id !== profileId);
      if (current.length >= 4) return current;
      return [...current, profileId];
    });
  }

  function setRank(profile: BoardProfile, skillId: string, rank: number | null) {
    const skills = skillsOf(profile).map((skill) => skill.skillId === skillId ? { ...skill, rank, levelSet: rank !== null } : skill);
    setEdits((current) => ({ ...current, [profile.profileId]: skills }));
    setDirty((current) => current.includes(profile.profileId) ? current : [...current, profile.profileId]);
  }

  function addSkill(profile: BoardProfile, skillId: string, rank: number | null = null) {
    const taxonomySkill = board?.taxonomy?.skills.find((skill) => skill.skillId === skillId);
    if (!taxonomySkill) return;
    const skills = [...skillsOf(profile), { skillId, code: taxonomySkill.code, name: taxonomySkill.name, category: taxonomySkill.category, rank, levelSet: rank !== null, suggestedRank: board?.taxonomy?.proficiencies[0]?.rank ?? null }];
    setEdits((current) => ({ ...current, [profile.profileId]: skills }));
    setDirty((current) => current.includes(profile.profileId) ? current : [...current, profile.profileId]);
    setModal(null);
  }

  async function saveAll() {
    if (!board) return;
    setPending(true);
    try {
      for (const profileId of dirty) {
        const profile = board.profiles.find((item) => item.profileId === profileId);
        if (!profile) continue;
        const skills = skillsOf(profile).filter((skill) => skill.rank !== null);
        if (skills.length === 0 || skillsOf(profile).some((skill) => skill.rank === null)) {
          throw new Error(`${profile.name} still has a level to set.`);
        }
        const publishedTaxonomyId = board.taxonomy?.status === "published"
          ? board.taxonomy.taxonomyVersionId
          : standards?.history.find((item) => item.status === "published")?.taxonomyVersionId ?? "";
        const taxonomyVersionId = profile.taxonomyVersionId || publishedTaxonomyId;
        if (!taxonomyVersionId) throw new Error("A benchmark is pinned to a published taxonomy version.");
        await saveBenchmarkDraft({
          jobProfileId: profile.profileId,
          taxonomyVersionId,
          targets: skills.map((skill) => ({ skillId: skill.skillId, proficiencyRank: skill.rank as number })),
        });
      }
      setDirty([]);
      setEdits({});
      await load();
    } catch (error) {
      setProblem(error instanceof Error ? error.message : "The drafts could not be saved.");
    } finally {
      setPending(false);
    }
  }

  const readyCount = (competency?.profiles ?? []).filter(readyProfile).length;
  const totalCount = competency?.profiles.length ?? 0;
  const percent = totalCount === 0 ? 0 : Math.round((readyCount / totalCount) * 100);
  const requestCount = (board?.requests ?? []).filter((request) => request.competencyCode === competency?.code).length;
  useEffect(() => {
    if (!competency || !board || openedCompetency.current === competency.code) return;
    openedCompetency.current = competency.code;
    const ids = board.profiles.filter((profile) => profile.competencyCode === competency.code).slice(0, 2).map((profile) => profile.profileId);
    setSelected(ids);
  }, [board, competency]);

  return (
    <section data-screen="workspace">
      <PageHead
        eyebrow="Multi-profile benchmarking"
        title="Benchmark profiles side by side."
        lede="Select up to four profiles, set skill levels, and save all changes together."
        action={(
          <div className="head-actions">
            <label>
              <span className="sr-only">Competency</span>
              <select
                value={competency?.code ?? ""}
                onChange={(event) => {
                  setCompetencyCode(event.target.value);
                  setSelected([]);
                  openedCompetency.current = "";
                }}
              >
                {(board?.competencies ?? []).map((item) => <option key={item.code} value={item.code}>{item.name}</option>)}
              </select>
            </label>
            <button type="button" className="fill-btn" onClick={() => setModal("profile")}>+ New profile</button>
          </div>
        )}
      />
      {problem ? <Problem text={problem} onRetry={() => void load()} /> : null}
      {competency ? (
        <div className="progress-strip">
          <strong>{competency.name}</strong>
          <span>{readyCount} of {totalCount} profiles benchmarked</span>
          <div className="meter"><i style={{ width: `${percent}%` }} /></div>
          <b>{percent}%</b>
          {requestCount > 0 ? <NavLink className="pill amber" to="/workspace/requests">{requestCount} profile request{requestCount === 1 ? "" : "s"}</NavLink> : null}
        </div>
      ) : null}
      <div className="composer">
        <aside>
          <label>
            <span className="sr-only">Search profiles</span>
            <input value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Search profiles…" />
          </label>
          <div className="filter-row" role="group" aria-label="Profile status filter">
            {(["all", "incomplete", "ready"] as const).map((item) => (
              <button key={item} type="button" className={filter === item ? "is-on" : undefined} onClick={() => setFilter(item)}>{item}</button>
            ))}
          </div>
          <p className="card-note">{profiles.length} profiles · select up to 4</p>
          {profiles.map((profile) => {
            const on = selected.includes(profile.profileId);
            const progress = profile.skills.length;
            const done = profile.skills.filter((skill) => skill.levelSet).length;
            return (
              <button key={profile.profileId} type="button" className={on ? "picker is-on" : "picker"} onClick={() => toggle(profile.profileId)}>
                <span className="tick" aria-hidden="true">{on ? "✓" : ""}</span>
                <span><strong>{profile.name}</strong><small>{done}/{progress} skills</small></span>
                <i data-ready={readyProfile(profile) ? "true" : "false"} />
              </button>
            );
          })}
        </aside>
        <div>
          <header className="composer-bar"><strong>{open.length} profiles open</strong><span>Edit levels directly in each card</span></header>
          <div className="card-row">
            {open.length === 0 ? <p className="empty-note">Select a profile. Choose profiles from the left to work on them together.</p> : null}
            {open.map((profile) => {
              const skills = skillsOf(profile);
              const unsaved = dirty.includes(profile.profileId);
              const band = profile.band || profile.levelName;
              const family = profile.family || profile.frameworkName;
              return (
                <article key={profile.profileId} className={unsaved ? "profile-card is-dirty" : "profile-card"}>
                  <header>
                    <div className="card-title">
                      <span>{[band, family].filter((item) => item.length > 0).join(" · ")}</span>
                      <button type="button" className="close-x" aria-label={`Remove ${profile.name} from workspace`} onClick={() => toggle(profile.profileId)}>×</button>
                    </div>
                    <h2>{profile.name}</h2>
                    <p>{profile.purpose || "No purpose is stored."}</p>
                    <div className="pill-row">
                      <span className={readyProfile({ ...profile, skills }) ? "pill mint" : "pill amber"}>{readyProfile({ ...profile, skills }) ? "Benchmark ready" : `${missingLevels({ ...profile, skills })} levels missing`}</span>
                      {unsaved ? <span className="unsaved">Unsaved</span> : null}
                    </div>
                  </header>
                  {skills.map((skill) => {
                    const showCode = skill.code.toLowerCase() !== skill.name.toLowerCase();
                    return (
                      <label key={skill.skillId} className="level-row">
                        <span>
                          <strong>{showCode ? <span className="code-chip">{skill.code}</span> : null}{skill.name}</strong>
                          <small>{skill.category || "Taxonomy skill"}{skill.rank === null && skill.suggestedRank ? ` · suggested L${skill.suggestedRank}` : ""}</small>
                        </span>
                        <select aria-label={`Target level for ${skill.name}`} value={skill.rank ?? ""} onChange={(event) => setRank(profile, skill.skillId, event.target.value === "" ? null : Number(event.target.value))}>
                          <option value="">Set</option>
                          {(board?.taxonomy?.proficiencies ?? []).map((item) => <option key={item.rank} value={item.rank}>L{item.rank}</option>)}
                        </select>
                      </label>
                    );
                  })}
                  <footer>
                    <button type="button" className="text-link" onClick={() => { setSkillFor(profile.profileId); setModal("skill"); }}>+ Add benchmark skill</button>
                  </footer>
                </article>
              );
            })}
          </div>
          <div className="save-bar">
            <div className="save-copy">
              <strong>{missing === 0 ? "Selected profiles are complete" : `${missing} benchmark levels missing`}</strong>
              <span>{dirty.length} profile{dirty.length === 1 ? "" : "s"} with unsaved changes</span>
            </div>
            <button type="button" className="fill-btn" disabled={pending || dirty.length === 0} onClick={() => void saveAll()}>Save all changes</button>
          </div>
        </div>
      </div>
      {modal === "profile" ? (
        <ProfileDialog
          standards={standards}
          competencies={board?.competencies ?? []}
          skills={board?.taxonomy?.skills ?? []}
          pending={pending}
          onClose={() => setModal(null)}
          onCreate={(body, skillIds) => {
            setPending(true);
            void createCatalogueProfile(body)
              .then(async (profileId) => {
                await load();
                if (profileId && skillIds.length > 0) {
                  const chosen = (board?.taxonomy?.skills ?? []).filter((skill) => skillIds.includes(skill.skillId));
                  setEdits((current) => ({
                    ...current,
                    [profileId]: chosen.map((skill) => ({ skillId: skill.skillId, code: skill.code, name: skill.name, category: skill.category, rank: null, levelSet: false, suggestedRank: board?.taxonomy?.proficiencies[0]?.rank ?? null })),
                  }));
                  setDirty((current) => current.includes(profileId) ? current : [...current, profileId]);
                  setSelected((current) => current.includes(profileId) || current.length >= 4 ? current : [...current, profileId]);
                }
                setModal(null);
              })
              .catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The profile was not created."))
              .finally(() => setPending(false));
          }}
          onTaxonomy={() => setModal("taxonomy")}
        />
      ) : null}
      {modal === "skill" ? (
        <SkillDialog
          skills={(board?.taxonomy?.skills ?? []).filter((skill) => {
            const profile = board?.profiles.find((item) => item.profileId === skillFor);
            return profile ? !skillsOf(profile).some((item) => item.skillId === skill.skillId) : false;
          })}
          levels={board?.taxonomy?.proficiencies ?? []}
          onClose={() => setModal(null)}
          onTaxonomy={() => setModal("taxonomy")}
          onAdd={(skillId, rank) => {
            const profile = board?.profiles.find((item) => item.profileId === skillFor);
            if (profile) addSkill(profile, skillId, rank);
          }}
        />
      ) : null}
      {modal === "taxonomy" && board?.taxonomy ? (
        <TaxonomyDialog
          board={board}
          pending={pending}
          onClose={() => setModal(null)}
          onSave={(body) => {
            setPending(true);
            void saveTaxonomyDraft(body)
              .then(load)
              .then(() => setModal(null))
              .catch((error: unknown) => setProblem(error instanceof Error ? error.message : "That draft was not saved."))
              .finally(() => setPending(false));
          }}
        />
      ) : null}
    </section>
  );
}

function ProfileDialog({
  standards,
  competencies,
  skills,
  pending,
  onClose,
  onCreate,
  onTaxonomy,
}: {
  standards: Standards | null;
  competencies: CatalogueBoard["competencies"];
  skills: BoardTaxonomy["skills"];
  pending: boolean;
  onClose: () => void;
  onCreate: (body: { profileName: string; frameworkCode: string; levelCode: string; purpose: string; band: string; family: string; competencyCode: string }, skillIds: string[]) => void;
  onTaxonomy: () => void;
}) {
  const [name, setName] = useState("");
  const [frameworkCode, setFrameworkCode] = useState(standards?.frameworks[0]?.code ?? "");
  const framework = standards?.frameworks.find((item) => item.code === frameworkCode) ?? standards?.frameworks[0];
  const [levelCode, setLevelCode] = useState(framework?.levels[0]?.code ?? "");
  const [band, setBand] = useState("");
  const [competencyCode, setCompetencyCode] = useState(competencies[0]?.code ?? "");
  const [picked, setPicked] = useState<string[]>([]);
  return (
    <div className="ld-backdrop" onMouseDown={(event) => { if (event.target === event.currentTarget) onClose(); }}>
      <section className="ld-sheet" role="dialog" aria-modal="true" aria-labelledby="new-profile-title">
        <header>
          <div>
            <p>L&D-known need</p>
            <h2 id="new-profile-title">Add a profile to benchmark</h2>
          </div>
          <button type="button" className="close-x" aria-label="Close" onClick={onClose}>×</button>
        </header>
        <form
          onSubmit={(event) => {
            event.preventDefault();
            onCreate({ profileName: name.trim(), frameworkCode, levelCode, purpose: "", band, family: "", competencyCode }, picked);
          }}
        >
          <label>Competency<select value={competencyCode} onChange={(event) => setCompetencyCode(event.target.value)}>{competencies.map((item) => <option key={item.code} value={item.code}>{item.name}</option>)}</select></label>
          <div className="ld-pair">
            <label>Profile name<input value={name} onChange={(event) => setName(event.target.value)} required placeholder="e.g. AI Product Analyst" /></label>
            <label>Band<input value={band} onChange={(event) => setBand(event.target.value)} required placeholder="e.g. Senior" /></label>
          </div>
          <div className="ld-pair">
            <label>Framework<select value={frameworkCode} onChange={(event) => { setFrameworkCode(event.target.value); const next = standards?.frameworks.find((item) => item.code === event.target.value); setLevelCode(next?.levels[0]?.code ?? ""); }}>{(standards?.frameworks ?? []).map((item) => <option key={item.code} value={item.code}>{item.name}</option>)}</select></label>
            <label>Level<select value={levelCode} onChange={(event) => setLevelCode(event.target.value)}>{(framework?.levels ?? []).map((level) => <option key={level.code} value={level.code}>{level.name}</option>)}</select></label>
          </div>
          <fieldset>
            <legend>Select skills from the taxonomy</legend>
            <div className="skill-pick">
              {skills.map((skill) => (
                <label key={skill.skillId}>
                  <input
                    type="checkbox"
                    checked={picked.includes(skill.skillId)}
                    onChange={(event) => setPicked((current) => event.target.checked ? [...current, skill.skillId] : current.filter((id) => id !== skill.skillId))}
                  />
                  <span><strong>{skill.name}</strong><small>{skill.category || skill.competencyName}</small></span>
                </label>
              ))}
              {skills.length === 0 ? <p className="card-note">No taxonomy skill is stored yet.</p> : null}
            </div>
            <button type="button" className="text-link" onClick={onTaxonomy}>+ Skill not in the taxonomy?</button>
          </fieldset>
          <div className="dialog-actions">
            <button type="button" className="outline-btn" onClick={onClose}>Cancel</button>
            <button type="submit" className="fill-btn" disabled={pending || name.trim().length === 0}>Create benchmark draft</button>
          </div>
        </form>
      </section>
    </div>
  );
}

function SkillDialog({
  skills,
  levels,
  onClose,
  onTaxonomy,
  onAdd,
}: {
  skills: BoardTaxonomy["skills"];
  levels: BoardTaxonomy["proficiencies"];
  onClose: () => void;
  onTaxonomy: () => void;
  onAdd: (skillId: string, rank: number | null) => void;
}) {
  const [skillId, setSkillId] = useState("");
  const [rank, setRank] = useState("");
  return (
    <div className="ld-backdrop" onMouseDown={(event) => { if (event.target === event.currentTarget) onClose(); }}>
      <section className="ld-sheet" role="dialog" aria-modal="true" aria-labelledby="add-skill-title">
        <header>
          <div>
            <p>Benchmark skill</p>
            <h2 id="add-skill-title">Add benchmark skill</h2>
          </div>
          <button type="button" className="close-x" aria-label="Close" onClick={onClose}>×</button>
        </header>
        <form onSubmit={(event) => { event.preventDefault(); onAdd(skillId, rank === "" ? null : Number(rank)); }}>
          <label>Taxonomy skill
            <select value={skillId} required onChange={(event) => setSkillId(event.target.value)}>
              <option value="">Choose a shared skill</option>
              {skills.map((skill) => <option key={skill.skillId} value={skill.skillId}>{skill.name} · {skill.category || skill.competencyName}</option>)}
            </select>
          </label>
          <label>Target level
            <select value={rank} onChange={(event) => setRank(event.target.value)}>
              <option value="">Set later</option>
              {levels.map((level) => <option key={level.rank} value={level.rank}>L{level.rank}</option>)}
            </select>
          </label>
          <p className="card-note">The skill name and proficiency meaning come from the taxonomy. This profile sets only the target level.</p>
          <button type="button" className="text-link" onClick={onTaxonomy}>+ Skill not in the taxonomy?</button>
          <div className="dialog-actions">
            <button type="button" className="outline-btn" onClick={onClose}>Cancel</button>
            <button type="submit" className="fill-btn" disabled={skills.length === 0}>Add skill</button>
          </div>
        </form>
      </section>
    </div>
  );
}

function TaxonomyDialog({
  board,
  pending,
  onClose,
  onSave,
}: {
  board: CatalogueBoard;
  pending: boolean;
  onClose: () => void;
  onSave: (body: { practices: { code: string; name: string; competencies: { code: string; name: string; skills: { code: string; name: string }[] }[] }[]; proficiencies: { code: string; name: string; rank: number }[] }) => void;
}) {
  const [code, setCode] = useState("");
  const [name, setName] = useState("");
  const competencies = board.competencies ?? [];
  const [competencyCode, setCompetencyCode] = useState(competencies[0]?.code ?? "");
  return (
    <div className="ld-backdrop" onMouseDown={(event) => { if (event.target === event.currentTarget) onClose(); }}>
      <section className="ld-sheet" role="dialog" aria-modal="true" aria-labelledby="new-taxonomy-skill-title">
        <header>
          <div>
            <p>Shared taxonomy</p>
            <h2 id="new-taxonomy-skill-title">Create a taxonomy skill</h2>
          </div>
          <button type="button" className="close-x" aria-label="Close" onClick={onClose}>×</button>
        </header>
        <form
          onSubmit={(event) => {
            event.preventDefault();
            const taxonomy = board.taxonomy;
            if (!taxonomy) return;
            const practices = new Map<string, { code: string; name: string; competencies: Map<string, { code: string; name: string; skills: { code: string; name: string }[] }> }>();
            for (const skill of taxonomy.skills) {
              const practice = practices.get(skill.practiceCode) ?? { code: skill.practiceCode, name: skill.practiceName, competencies: new Map() };
              const competency = practice.competencies.get(skill.competencyCode) ?? { code: skill.competencyCode, name: skill.competencyName, skills: [] };
              competency.skills.push({ code: skill.code, name: skill.name });
              practice.competencies.set(skill.competencyCode, competency);
              practices.set(skill.practiceCode, practice);
            }
            const chosenCode = competencyCode.trim();
            if (chosenCode.length === 0) return;
            let targetPractice = [...practices.values()].find((item) => [...item.competencies.values()].some((row) => row.code === chosenCode));
            let targetCompetency = targetPractice?.competencies.get(chosenCode);
            if (!targetPractice || !targetCompetency) {
              const meta = competencies.find((item) => item.code === chosenCode);
              if (!meta) return;
              targetPractice = { code: "organization", name: "Organization", competencies: new Map() };
              targetCompetency = { code: meta.code, name: meta.name, skills: [] };
              targetPractice.competencies.set(meta.code, targetCompetency);
              practices.set(targetPractice.code, targetPractice);
            }
            targetCompetency.skills.push({ code: code.trim(), name: name.trim() });
            onSave({
              practices: [...practices.values()].map((item) => ({ code: item.code, name: item.name, competencies: [...item.competencies.values()] })),
              proficiencies: taxonomy.proficiencies.map((item) => ({ code: item.code, name: item.name, rank: item.rank })),
            });
          }}
        >
          <p className="card-note">Create the shared definition first. Profiles will reference it and set only the target level.</p>
          <label>
            Competency
            <select value={competencyCode} required onChange={(event) => setCompetencyCode(event.target.value)}>
              <option value="" disabled>Choose a competency</option>
              {competencies.map((item) => <option key={item.code} value={item.code}>{item.name}</option>)}
            </select>
          </label>
          <label>Skill name<input value={name} onChange={(event) => { setName(event.target.value); setCode(event.target.value.toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "")); }} required placeholder="e.g. Semantic layer design" /></label>
          <label>Skill code<input value={code} onChange={(event) => setCode(event.target.value)} required /></label>
          <p className="ld-note"><strong>Proficiency model:</strong> the new skill joins the shared scale already stored for this taxonomy. A profile chooses the target level when it maps this skill.</p>
          <div className="dialog-actions">
            <button type="button" className="outline-btn" onClick={onClose}>Cancel</button>
            <button type="submit" className="fill-btn" disabled={pending || competencyCode.trim().length === 0 || name.trim().length === 0 || code.trim().length === 0}>Create taxonomy skill</button>
          </div>
        </form>
      </section>
    </div>
  );
}

export function RequestsPage() {
  const [board, setBoard] = useState<CatalogueBoard | null>(null);
  const [standards, setStandards] = useState<Standards | null>(null);
  const [openingId, setOpeningId] = useState("");
  const [profileName, setProfileName] = useState("");
  const [frameworkCode, setFrameworkCode] = useState("");
  const [levelCode, setLevelCode] = useState("");
  const [problem, setProblem] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  useTitle("New profile requests in one place.");
  const load = useCallback(async () => {
    const [next, catalogue] = await Promise.all([getCatalogueBoards(), getStandards()]);
    setBoard(next);
    setStandards(catalogue);
    setFrameworkCode((current) => current || catalogue.frameworks[0]?.code || "");
    setLevelCode((current) => current || catalogue.frameworks[0]?.levels[0]?.code || "");
    setProblem(null);
  }, []);
  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "Requests could not be loaded."));
  }, [load]);
  const framework = standards?.frameworks.find((item) => item.code === frameworkCode) ?? standards?.frameworks[0];
  const [requestParams] = useSearchParams();
  const statusFilter = requestParams.get("status");
  const requests = (board?.requests ?? []).filter((request) => {
    if (statusFilter === "new") return request.requestStatus === "new";
    if (statusFilter === "waiting") return request.requestStatus === "waiting" || request.requestStatus === "needs-context";
    return true;
  });
  return (
    <section data-screen="requests">
      <PageHead
        eyebrow="Requests from competencies"
        title="New profile requests in one place."
        lede="Review the context, then open or create the benchmark directly in the shared workspace."
        action={<NavLink className="fill-btn" to="/workspace/roles">+ New job role</NavLink>}
      />
      {problem ? <Problem text={problem} onRetry={() => void load()} /> : null}
      {requests.length === 0 ? <p className="empty-note">No profile request is waiting.</p> : null}
      <div className="request-list">
      {requests.map((request) => {
        const profile = board?.profiles.find((item) => item.profileId === request.profileId) ?? null;
        const done = profile ? profile.skills.filter((skill) => skill.levelSet).length : 0;
        const total = profile?.skills.length ?? 0;
        const needsContext = !profile && request.requestStatus === "needs-context";
        const label = profile ? (readyProfile(profile) ? "Benchmark ready" : "Benchmark in progress") : needsContext ? "Needs context" : request.requestStatus === "waiting" ? "Waiting on com-lead" : "New request";
        const action = profile ? (readyProfile(profile) ? "View benchmark" : "Continue benchmark") : needsContext ? "Request context" : "Start benchmark";
        return (
          <article key={request.requestId} className="request-card">
            <div>
              <span className={label === "Benchmark ready" ? "pill mint" : label === "New request" || label === "Benchmark in progress" ? "pill amber" : "pill grey"}>{label}</span>
              <h2>{request.title || request.note}</h2>
              <p>{request.competencyName || "Competency"} · {formatAsOf(request.recordedAt)}</p>
            </div>
            <div className="request-note">
              <p>{request.note}</p>
              {request.evidence ? <p className="evidence">{request.evidence}</p> : null}
              <p>{request.profileName ? `Profile opened: ${request.profileName}` : "Not started."}</p>
              {profile && profile.skills.length > 0 ? (
                <ul className="request-skills">
                  {profile.skills.map((skill) => (
                    <li key={skill.skillId}><b>{skill.name}</b><span>{skill.levelSet && skill.rank !== null ? `L${skill.rank}` : "Set later"}</span></li>
                  ))}
                </ul>
              ) : null}
            </div>
            <div className="request-action">
              {profile ? <p>{done} of {total} skill levels set</p> : null}
              {profile ? <NavLink className="fill-btn" to="/workspace/roles">{action}</NavLink> : (
                <button type="button" className={needsContext ? "outline-btn" : "fill-btn"} onClick={() => { setOpeningId(request.requestId); setProfileName(request.title || request.note); }}>{action}</button>
              )}
            </div>
          </article>
        );
      })}
      </div>
      {openingId ? (
        <div className="ld-backdrop" onMouseDown={(event) => { if (event.target === event.currentTarget) setOpeningId(""); }}>
          <section className="ld-sheet" role="dialog" aria-modal="true" aria-labelledby="open-draft-title">
            <header>
              <div>
                <p>Requests from competencies</p>
                <h2 id="open-draft-title">Open as a draft profile</h2>
              </div>
              <button type="button" className="close-x" aria-label="Close" onClick={() => setOpeningId("")}>×</button>
            </header>
            <form onSubmit={(event) => {
              event.preventDefault();
              setPending(true);
              void openProfileRequest(openingId, { profileName, frameworkCode, levelCode })
                .then(() => { setProfileName(""); setOpeningId(""); return load(); })
                .catch((error: unknown) => setProblem(error instanceof Error ? error.message : "That request was not opened."))
                .finally(() => setPending(false));
            }}>
              <label>Profile name<input value={profileName} onChange={(event) => setProfileName(event.target.value)} required /></label>
              <div className="ld-pair">
                <label>Framework<select value={frameworkCode} onChange={(event) => { setFrameworkCode(event.target.value); const next = standards?.frameworks.find((item) => item.code === event.target.value); setLevelCode(next?.levels[0]?.code || ""); }}>{(standards?.frameworks ?? []).map((item) => <option key={item.code} value={item.code}>{item.name}</option>)}</select></label>
                <label>Level<select value={levelCode} onChange={(event) => setLevelCode(event.target.value)}>{(framework?.levels ?? []).map((level) => <option key={level.code} value={level.code}>{level.name}</option>)}</select></label>
              </div>
              <div className="dialog-actions">
                <button type="button" className="outline-btn" onClick={() => setOpeningId("")}>Cancel</button>
                <button type="submit" className="fill-btn" disabled={pending || profileName.trim().length === 0}>Open draft</button>
              </div>
            </form>
          </section>
        </div>
      ) : null}
    </section>
  );
}

export { ActivationPage } from "./activation-centre";

function Problem({ text, onRetry }: { text: string; onRetry: () => void }) {
  return (
    <p className="gate-alert" role="alert">
      {text}
      <button type="button" className="team-retry" onClick={onRetry}>Try again</button>
    </p>
  );
}
