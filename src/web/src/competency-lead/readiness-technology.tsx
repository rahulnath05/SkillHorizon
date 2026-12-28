import { useCallback, useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import {
  getLeadContext,
  getLeadReadiness,
  getLeadReadinessRoleDetail,
  getLeadTechnology,
  type LeadPeopleSummary,
  type LeadReadinessFamily,
  type LeadReadinessRole,
  type LeadReadinessRoleDetailView,
  type LeadTechnologyRow,
  type LeadTechnologySummary,
} from "../api";
import { useTitle } from "../ui";
import {
  ChevronDown,
  ClAvatar,
  ClBrEmptyState,
  ClClearFilters,
  ClLinkButton,
  ClPageHead,
  ClSearchInput,
  ClSeg3,
  ClSeg4,
  ClSelect,
  ClStatCard,
  LeadBrowseDrawer,
  LEVEL_ORDER,
  LevelDots,
  pct,
  plural,
  roleLevel,
  rolePeopleAssigned,
} from "./browse-shared";

type Tab = "roles" | "technology";

const STATUS_CATS = [
  ["at", "At benchmark", "c-at"],
  ["close", "Close", "c-close"],
  ["needs", "Needs development", "c-needs"],
  ["none", "Not assessed", "c-none"],
] as const;

function covClass(coverage: string) {
  if (coverage === "Strong") return "c-at";
  if (coverage === "Growing") return "c-close";
  return "c-needs";
}

function roleGapCell(topGap: string, vacant: boolean) {
  if (vacant) return <span className="cl-br-vacant-copy">Assign people to measure gaps</span>;
  if (!topGap || topGap === "—") return <span className="none">—</span>;
  if (topGap.includes("met")) return topGap;
  const split = topGap.indexOf(" · ");
  if (split === -1) return topGap;
  return (
    <>
      {topGap.slice(0, split)}
      <span>{topGap.slice(split)}</span>
    </>
  );
}

function renderRoleRow(
  role: LeadReadinessRole,
  vacant: boolean,
  onOpen: (role: LeadReadinessRole) => void,
) {
  const dist: [number, number, number, number] = [
    role.atBenchmark,
    role.close,
    role.needsDevelopment,
    role.notAssessed,
  ];
  const people = rolePeopleAssigned(role);
  const vacantRow = vacant || people === 0;
  return (
    <div
      key={`${role.variantId}-${role.subtitle}`}
      role="button"
      tabIndex={0}
      className={`cl-br-rrow${vacantRow ? " is-vacant" : ""}`}
      onClick={() => onOpen(role)}
      onKeyDown={(e) => {
        if (e.key === "Enter" || e.key === " ") {
          e.preventDefault();
          onOpen(role);
        }
      }}
    >
      <div className="cl-br-role-cell">
        <div className="t">
          {role.title}
          {vacantRow ? <span className="cl-br-vacant-pill">Vacant</span> : null}
        </div>
        <div className="m">
          {role.subtitle}
          {vacantRow ? " · No one assigned" : ` · ${plural(people, "person", "people")}`}
        </div>
      </div>
      <RoleBenchmarkDistribution values={dist} vacant={vacantRow} />
      <div className="cl-br-pct-cell">
        {vacantRow ? <span className="cl-br-met none">—</span> : <strong>{Math.round(role.benchmarkPercent)}%</strong>}
      </div>
      <div className="cl-br-gap">{roleGapCell(role.topGap, vacantRow)}</div>
      <div className="cl-br-ract">
        <ClLinkButton onClick={(e) => { e.stopPropagation(); onOpen(role); }}>Details →</ClLinkButton>
      </div>
    </div>
  );
}

function RoleBenchmarkDistribution({ values, vacant }: { values: [number, number, number, number]; vacant: boolean }) {
  const total = values[0] + values[1] + values[2] + values[3];
  if (vacant || total === 0) {
    return (
      <div className="cl-br-dist cl-br-dist-vacant">
        <div className="cl-br-seg-placeholder" aria-hidden="true" />
        <span className="cnt">No people assigned</span>
      </div>
    );
  }
  return (
    <div className="cl-br-dist">
      <ClSeg4 values={values} />
      <span className="cnt">{values.join(" · ")}</span>
    </div>
  );
}

export function LeadReadinessTechnologyPage() {
  useTitle("Readiness & technology");
  const [tab, setTab] = useState<Tab>("roles");
  const [competencyName, setCompetencyName] = useState("");
  const [peopleSummary, setPeopleSummary] = useState<LeadPeopleSummary | null>(null);
  const [families, setFamilies] = useState<LeadReadinessFamily[]>([]);
  const [techSummary, setTechSummary] = useState<LeadTechnologySummary | null>(null);
  const [technologies, setTechnologies] = useState<LeadTechnologyRow[]>([]);
  const [levelFilter, setLevelFilter] = useState("all");
  const [roleSearchDraft, setRoleSearchDraft] = useState("");
  const [roleSearch, setRoleSearch] = useState("");
  const [groupFilter, setGroupFilter] = useState("all");
  const [covFilter, setCovFilter] = useState("all");
  const [techSearchDraft, setTechSearchDraft] = useState("");
  const [techSearch, setTechSearch] = useState("");
  const [expanded, setExpanded] = useState<Set<string>>(new Set());
  const [roleDetail, setRoleDetail] = useState<LeadReadinessRole | null>(null);
  const [roleDetailView, setRoleDetailView] = useState<LeadReadinessRoleDetailView | null>(null);
  const [roleDetailLoading, setRoleDetailLoading] = useState(false);
  const [techDetail, setTechDetail] = useState<LeadTechnologyRow | null>(null);
  const [problem, setProblem] = useState<string | null>(null);

  const load = useCallback(async () => {
    const [ctx, readiness, technology] = await Promise.all([
      getLeadContext(),
      getLeadReadiness({
        level: levelFilter === "all" ? undefined : levelFilter,
        q: roleSearch || undefined,
      }),
      getLeadTechnology({
        group: groupFilter === "all" ? undefined : groupFilter,
        coverage: covFilter === "all" ? undefined : covFilter,
        q: techSearch || undefined,
      }),
    ]);
    setCompetencyName(ctx.competencyName);
    setPeopleSummary(readiness.summary);
    setFamilies(readiness.families);
    setTechSummary(technology.summary);
    setTechnologies(technology.technologies);
    setExpanded((current) => {
      if (current.size > 0) return current;
      const first = readiness.families[0];
      return first ? new Set([first.name]) : new Set();
    });
  }, [covFilter, groupFilter, levelFilter, roleSearch, techSearch]);

  useEffect(() => {
    void load().catch((error: unknown) => {
      setProblem(error instanceof Error ? error.message : "Readiness failed to load.");
    });
  }, [load]);

  useEffect(() => {
    const handle = window.setTimeout(() => setRoleSearch(roleSearchDraft.trim()), 280);
    return () => window.clearTimeout(handle);
  }, [roleSearchDraft]);

  useEffect(() => {
    const handle = window.setTimeout(() => setTechSearch(techSearchDraft.trim()), 280);
    return () => window.clearTimeout(handle);
  }, [techSearchDraft]);

  useEffect(() => {
    if (!roleDetail?.variantId) {
      setRoleDetailView(null);
      setRoleDetailLoading(false);
      return;
    }
    let cancelled = false;
    setRoleDetailLoading(true);
    setRoleDetailView(null);
    void getLeadReadinessRoleDetail(roleDetail.variantId)
      .then((detail) => {
        if (!cancelled) setRoleDetailView(detail);
      })
      .catch(() => {
        if (!cancelled) setRoleDetailView(null);
      })
      .finally(() => {
        if (!cancelled) setRoleDetailLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [roleDetail?.variantId]);

  const levels = useMemo(() => {
    const found = new Set<string>();
    families.forEach((family) => family.roles.forEach((role) => {
      const level = roleLevel(role.subtitle);
      if (level) found.add(level);
    }));
    return LEVEL_ORDER.filter((level) => found.has(level));
  }, [families]);

  const techGroups = useMemo(() => [...new Set(technologies.map((row) => row.group))].sort(), [technologies]);

  const roleFiltersActive = levelFilter !== "all" || roleSearch.length > 0;
  const techFiltersActive = groupFilter !== "all" || covFilter !== "all" || techSearch.length > 0;

  const peopleTotal = peopleSummary?.total ?? 0;
  const benchStats: [number, number, number, number] = peopleSummary
    ? [peopleSummary.atBenchmark, peopleSummary.close, peopleSummary.needsDevelopment, peopleSummary.notAssessed]
    : [0, 0, 0, 0];

  function toggleFamily(name: string) {
    setExpanded((current) => {
      const next = new Set(current);
      if (next.has(name)) next.delete(name);
      else next.add(name);
      return next;
    });
  }

  return (
    <section className="cl-wrap" data-screen="readiness-technology">
      <ClPageHead
        title="Readiness & technology"
        lede={tab === "roles"
          ? "Benchmark readiness by role across your practice. Roles with no assignments stay vacant until people are mapped in People."
          : "AI-verified technology levels across your competency. Coverage appears once assessments are verified."}
        tabs={(
          <div className="cl-br-tabs" role="tablist" aria-label="Readiness view">
            <button type="button" role="tab" aria-selected={tab === "roles"} onClick={() => setTab("roles")}>Role benchmarking</button>
            <button type="button" role="tab" aria-selected={tab === "technology"} onClick={() => setTab("technology")}>Technology status</button>
          </div>
        )}
      />
      {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}

      {tab === "roles" ? (
        <>
          <div className="cl-br-stats">
            {[
              ["At or above benchmark", "c-at", benchStats[0]],
              ["Close (1 skill below)", "c-close", benchStats[1]],
              ["Needs development (2+ below)", "c-needs", benchStats[2]],
              ["Not yet assessed", "c-none", benchStats[3]],
            ].map(([label, cls, value], index) => (
              <ClStatCard
                key={label}
                label={<><i className={String(cls)} />{label}</>}
                value={peopleSummary ? value : "—"}
                sub={peopleSummary
                  ? peopleTotal === 0
                    ? "Assign roles in People to begin"
                    : index === 0
                      ? `${pct(Number(value), peopleTotal)}% of ${peopleTotal} people`
                      : `${pct(Number(value), peopleTotal)}%`
                  : undefined}
              />
            ))}
          </div>

          <div className="cl-br-fline">
            <div className="cl-br-legend">
              {STATUS_CATS.map(([, label, cls]) => (
                <span key={cls}><i className={cls} />{label}</span>
              ))}
            </div>
            <div className="cl-br-filters">
              {roleFiltersActive ? (
                <ClClearFilters onClick={() => { setLevelFilter("all"); setRoleSearchDraft(""); setRoleSearch(""); if (families[0]) setExpanded(new Set([families[0].name])); }} />
              ) : null}
              <ClSelect value={levelFilter} onChange={setLevelFilter} label="Filter by level">
                <option value="all">All levels</option>
                {levels.map((level) => <option key={level} value={level}>{level}</option>)}
              </ClSelect>
              <ClSearchInput value={roleSearchDraft} onChange={setRoleSearchDraft} placeholder="Search role" label="Search role" />
            </div>
          </div>

          {peopleTotal === 0 && families.length > 0 ? (
            <ClBrEmptyState
              compact
              icon="people"
              title="No benchmark data yet"
              description="People in your competency need a primary role assignment before role-level readiness can be measured."
              action={<Link className="cl-btn-primary" to="/workspace/people">Open People</Link>}
            />
          ) : null}

          <div className="cl-br-families">
            {families.length === 0 ? (
              <section className="cl-card">
                <ClBrEmptyState
                  icon="filter"
                  title="No roles match these filters"
                  description="Try a different level or search term, or clear filters to see every role family again."
                  action={roleFiltersActive ? (
                    <button
                      type="button"
                      className="cl-btn-ghost"
                      onClick={() => { setLevelFilter("all"); setRoleSearchDraft(""); setRoleSearch(""); setExpanded(new Set()); }}
                    >
                      Clear filters
                    </button>
                  ) : null}
                />
              </section>
            ) : families.map((family) => {
              const fd: [number, number, number, number] = family.roles.reduce(
                (acc, role) => {
                  acc[0] += role.atBenchmark;
                  acc[1] += role.close;
                  acc[2] += role.needsDevelopment;
                  acc[3] += role.notAssessed;
                  return acc;
                },
                [0, 0, 0, 0],
              );
              const fp = fd[0] + fd[1] + fd[2] + fd[3];
              const open = expanded.has(family.name);
              const roles = [...family.roles].sort(
                (a, b) => LEVEL_ORDER.indexOf(roleLevel(a.subtitle) as (typeof LEVEL_ORDER)[number])
                  - LEVEL_ORDER.indexOf(roleLevel(b.subtitle) as (typeof LEVEL_ORDER)[number]),
              );
              const assignedRoles = roles.filter((role) => rolePeopleAssigned(role) > 0);
              const vacantRoles = roles.filter((role) => rolePeopleAssigned(role) === 0);
              const familyVacant = fp === 0 && roles.length > 0;
              return (
                <section key={family.familyId} className={`cl-card cl-br-fam${open ? " is-open" : ""}${familyVacant ? " is-family-vacant" : ""}`}>
                  <div className="cl-br-fhead grid">
                    <button type="button" className="cl-br-finfo" onClick={() => toggleFamily(family.name)}>
                      <h2>{family.name}</h2>
                      <p className="cl-br-fmeta">
                        {plural(family.roleCount, "role")}
                        {" · "}
                        {family.people > 0
                          ? plural(family.people, "person", "people")
                          : vacantRoles.length === roles.length
                            ? "No one assigned yet"
                            : `${plural(vacantRoles.length, "vacant role")}`}
                      </p>
                    </button>
                    <div>{familyVacant ? <div className="cl-br-seg-placeholder" aria-hidden="true" /> : <ClSeg4 values={fd} />}</div>
                    <div className="cl-br-fpct">
                      {fp ? <>{pct(fd[0], fp)}% <span>at benchmark</span></> : <span className="cl-br-fpct-vacant">— <span>awaiting assignments</span></span>}
                    </div>
                    <button type="button" className="cl-br-toggle" aria-expanded={open} onClick={() => toggleFamily(family.name)}>
                      {open ? "Hide roles" : `View ${plural(roles.length, "role")}`} <ChevronDown />
                    </button>
                  </div>
                  {open ? (
                    <div className="cl-br-fbody">
                      {familyVacant ? (
                        <div className="cl-br-family-vacant-note">
                          <p>No one is assigned to roles in this family yet. Map primary roles in <Link to="/workspace/people">People</Link> to start measuring readiness.</p>
                        </div>
                      ) : null}
                      <div className="cl-br-rscroll">
                        <div className="cl-br-rtable">
                          <div className="cl-br-rcols" aria-hidden="true">
                            <span>Role</span>
                            <span>Benchmark distribution</span>
                            <span>% at benchmark</span>
                            <span>Top skill gap</span>
                            <span />
                          </div>
                          {assignedRoles.map((role) => renderRoleRow(role, false, setRoleDetail))}
                          {vacantRoles.length > 0 && assignedRoles.length > 0 ? (
                            <div className="cl-br-vacant-divider" role="presentation">
                              <span>{plural(vacantRoles.length, "role")} with no assignments</span>
                            </div>
                          ) : null}
                          {vacantRoles.map((role) => renderRoleRow(role, true, setRoleDetail))}
                        </div>
                      </div>
                    </div>
                  ) : null}
                </section>
              );
            })}
          </div>
        </>
      ) : (
        <>
          <div className="cl-br-stats">
            <ClStatCard label="Technologies tracked" value={techSummary?.tracked ?? "—"} sub={techSummary ? `across ${plural(techSummary.groups, "skill group")}` : undefined} />
            <ClStatCard label={<><i className="c-at" />Strong coverage</>} value={techSummary?.strong ?? "—"} sub="≥75% at L3+" />
            <ClStatCard label={<><i className="c-close" />Growing coverage</>} value={techSummary?.growing ?? "—"} sub="40–74% at L3+" />
            <ClStatCard
              label={<><i className="c-needs" />Thin coverage</>}
              value={techSummary?.thin ?? "—"}
              sub="<40% at L3+ · click to filter"
              onClick={() => setCovFilter((f) => (f === "Thin" ? "all" : "Thin"))}
              active={covFilter === "Thin"}
            />
          </div>

          <div className="cl-br-fline">
            <div />
            <div className="cl-br-filters">
              {techFiltersActive ? (
                <ClClearFilters onClick={() => { setGroupFilter("all"); setCovFilter("all"); setTechSearchDraft(""); setTechSearch(""); }} />
              ) : null}
              <ClSelect value={groupFilter} onChange={setGroupFilter} label="Filter by skill group">
                <option value="all">All groups</option>
                {techGroups.map((group) => <option key={group} value={group}>{group}</option>)}
              </ClSelect>
              <ClSelect value={covFilter} onChange={setCovFilter} label="Filter by coverage">
                <option value="all">All coverage</option>
                <option value="Strong">Strong</option>
                <option value="Growing">Growing</option>
                <option value="Thin">Thin</option>
              </ClSelect>
              <ClSearchInput value={techSearchDraft} onChange={setTechSearchDraft} placeholder="Search technology" label="Search technology" />
            </div>
          </div>

          {techSummary && techSummary.tracked > 0 && technologies.every((row) => row.verifiedPeople === 0) && !techFiltersActive ? (
            <ClBrEmptyState
              compact
              icon="tech"
              title="No verified technology levels yet"
              description="Once people complete AI assessments, level mix and coverage will appear here."
            />
          ) : null}

          <section className="cl-card cl-br-tcard" aria-label="Technologies">
            {technologies.length === 0 ? (
              <ClBrEmptyState
                icon="filter"
                title="No technologies match these filters"
                description="Try another skill group, coverage band, or search term."
                action={techFiltersActive ? (
                  <button type="button" className="cl-btn-ghost" onClick={() => { setGroupFilter("all"); setCovFilter("all"); setTechSearchDraft(""); setTechSearch(""); }}>
                    Clear filters
                  </button>
                ) : null}
              />
            ) : (
              <div className="cl-br-ttable-scroll">
                <div className="cl-br-ttable">
                  <div className="cl-br-tcols" aria-hidden="true">
                    <span>Technology</span>
                    <span>Verified people</span>
                    <span>AI-verified level mix</span>
                    <span>Avg. level</span>
                    <span>Roles using it</span>
                    <span>Status</span>
                  </div>
                  {technologies.map((row) => {
                    const mix: [number, number, number] = [row.level12, row.level3, row.level45];
                    const unverified = row.verifiedPeople === 0;
                    return (
                      <div
                        key={row.skillId}
                        role="button"
                        tabIndex={0}
                        className={`cl-br-trow${unverified ? " is-unverified" : ""}`}
                        onClick={() => setTechDetail(row)}
                        onKeyDown={(e) => {
                          if (e.key === "Enter" || e.key === " ") {
                            e.preventDefault();
                            setTechDetail(row);
                          }
                        }}
                      >
                        <div className="cl-br-tech-name">
                          <div className="t">{row.name}</div>
                          <div className="m">{row.group}</div>
                        </div>
                        <div className="cl-br-tnum">
                          {unverified ? <span className="cl-br-met none">None yet</span> : <>{row.verifiedPeople} <span>verified</span></>}
                        </div>
                        <div className="cl-br-mix">
                          {unverified ? (
                            <>
                              <div className="cl-br-seg-placeholder thin" aria-hidden="true" />
                              <span className="cnt">Awaiting assessments</span>
                            </>
                          ) : (
                            <>
                              <ClSeg3 values={mix} />
                              <span className="cnt">{mix.join(" / ")}</span>
                            </>
                          )}
                        </div>
                        <div className="cl-br-tnum">{unverified ? <span className="cl-br-met none">—</span> : <>L{row.avgLevel.toFixed(1)}</>}</div>
                        <div className="cl-br-tnum">{plural(row.rolesUsing, "role")}</div>
                        <div><span className={`cl-br-cov ${covClass(row.coverage)}`}>{row.coverage}</span></div>
                      </div>
                    );
                  })}
                </div>
              </div>
            )}
          </section>
          <p className="cl-br-ainote">Level mix shows people at L1–L2 / L3 / L4–L5. All levels are AI-verified.</p>
        </>
      )}

      <LeadBrowseDrawer
        open={Boolean(roleDetail)}
        onClose={() => setRoleDetail(null)}
        widthClass="wide"
        eyebrow={roleDetailView
          ? `${roleDetailView.competencyName.toUpperCase()} · ${roleDetailView.familyName.toUpperCase()}`
          : competencyName && roleDetail
            ? `${competencyName.toUpperCase()} · READINESS`
            : undefined}
        title={roleDetailView?.title ?? roleDetail?.title ?? ""}
        lede={roleDetailView || roleDetail
          ? <>{roleDetailView?.subtitle ?? roleDetail?.subtitle} · Role readiness</>
          : null}
        footer={<button type="button" className="cl-btn-ghost" onClick={() => setRoleDetail(null)}>Close</button>}
      >
        {roleDetail ? (
          roleDetailLoading ? (
            <p className="cl-br-dempty">Loading role readiness…</p>
          ) : roleDetailView ? (
            <>
              {roleDetail && rolePeopleAssigned(roleDetail) === 0 ? (
                <ClBrEmptyState
                  compact
                  icon="people"
                  title="This role has no assignments"
                  description="Assign a primary role in People to see benchmark distribution and skill gaps for this profile."
                  action={<Link className="cl-btn-primary" to="/workspace/people">Open People</Link>}
                />
              ) : null}
              {roleDetail && rolePeopleAssigned(roleDetail) > 0 ? (
                <div className="cl-br-pstats four cl-br-dboard">
                  {[
                    [roleDetailView.atBenchmark, "At benchmark", "c-at"],
                    [roleDetailView.close, "Close", "c-close"],
                    [roleDetailView.needsDevelopment, "Needs development", "c-needs"],
                    [roleDetailView.notAssessed, "Not assessed", "c-none"],
                  ].map(([value, label, cls]) => (
                    <div key={String(label)} className="cl-br-pstat">
                      <div className="v">{value}</div>
                      <div className="k"><i className={String(cls)} />{label}</div>
                    </div>
                  ))}
                </div>
              ) : null}

              <p className="cl-br-dsec">Skills & benchmark attainment</p>
              {roleDetailView.skills.length > 0 ? (
                <table className="cl-br-sk cl-br-sk-role">
                  <thead>
                    <tr>
                      <th>Skill</th>
                      <th>Target</th>
                      <th className="num">At target</th>
                      <th className="att">Share at target</th>
                    </tr>
                  </thead>
                  <tbody>
                    {roleDetailView.skills.map((skill) => (
                      <tr key={skill.name}>
                        <td className="skill">{skill.name}</td>
                        <td className="lv">
                          <span className="cl-br-bm">
                            <LevelDots level={skill.targetLevel} />
                            <span>L{skill.targetLevel}</span>
                          </span>
                        </td>
                        <td className="num">
                          {skill.assessedPeople > 0
                            ? `${skill.atTarget} / ${skill.assessedPeople}`
                            : <span className="faint">—</span>}
                        </td>
                        <td className="att">
                          {skill.assessedPeople > 0 ? (
                            <div className="cl-br-share">
                              <i className="l-high" style={{ width: `${pct(skill.atTarget, skill.assessedPeople)}%` }} />
                            </div>
                          ) : (
                            <span className="faint">—</span>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              ) : (
                <div className="cl-br-note">Benchmark skills are not available for this role yet.</div>
              )}

              {roleDetailView.people.length > 0 ? (
                <>
                  <p className="cl-br-dsec cl-br-dsec-spaced">People in this role</p>
                  <div className="cl-br-dplist">
                    {roleDetailView.people.map((person) => (
                      <div key={person.employeeId} className="cl-br-dprow">
                        <ClAvatar initials={person.initials} />
                        <span>{person.displayName}</span>
                        <span className={`cl-br-dpst${person.atBenchmark ? " ok" : ""}`}>{person.statusLabel}</span>
                      </div>
                    ))}
                    <p className="cl-br-dpmore">
                      {roleDetailView.assessedPeople > roleDetailView.peopleShown
                        ? `Showing ${roleDetailView.peopleShown} of ${roleDetailView.assessedPeople} assessed people · `
                        : ""}
                      Read-only · AI-verified
                    </p>
                  </div>
                </>
              ) : null}

              <p className="cl-br-ainote">All levels are AI-verified. Nothing on this screen can be edited.</p>
            </>
          ) : (
            <p className="cl-br-dempty">This role detail could not be loaded.</p>
          )
        ) : null}
      </LeadBrowseDrawer>

      <LeadBrowseDrawer
        open={Boolean(techDetail)}
        onClose={() => setTechDetail(null)}
        widthClass="wide"
        eyebrow={competencyName && techDetail ? `${competencyName.toUpperCase()} · ${techDetail.group.toUpperCase()}` : undefined}
        title={techDetail?.name ?? ""}
        lede={techDetail ? (
          <>
            <span className={`cl-br-cov ${covClass(techDetail.coverage)}`}>{techDetail.coverage} coverage</span>
            {" · "}
            {pct(techDetail.level3 + techDetail.level45, techDetail.verifiedPeople)}% at L3 or above · Avg. L{techDetail.avgLevel.toFixed(1)}
          </>
        ) : null}
        footer={<button type="button" className="cl-btn-ghost" onClick={() => setTechDetail(null)}>Close</button>}
      >
        {techDetail ? (
          <>
            {techDetail.verifiedPeople === 0 ? (
              <ClBrEmptyState
                compact
                icon="tech"
                title="No verified assessments"
                description="Level mix and averages appear after AI assessments are verified for this technology."
              />
            ) : null}
            <div className="cl-br-pstats">
              <div className="cl-br-pstat"><div className="v">{techDetail.verifiedPeople}</div><div className="k">Verified people</div></div>
              <div className="cl-br-pstat"><div className="v">L{techDetail.avgLevel.toFixed(1)}</div><div className="k">Average level</div></div>
              <div className="cl-br-pstat"><div className="v">{techDetail.rolesUsing}</div><div className="k">Roles using it</div></div>
            </div>
            <p className="cl-br-dsec">AI-verified level mix (L1–L2 / L3 / L4–L5)</p>
            <div className="cl-br-mix" style={{ marginBottom: 16 }}>
              <ClSeg3 values={[techDetail.level12, techDetail.level3, techDetail.level45]} />
              <span className="cnt">{techDetail.level12} / {techDetail.level3} / {techDetail.level45}</span>
            </div>
            <p className="cl-br-ainote">All levels are AI-verified. Nothing on this screen can be edited.</p>
          </>
        ) : null}
      </LeadBrowseDrawer>
    </section>
  );
}