import { useCallback, useEffect, useMemo, useState } from "react";
import {
  getLeadContext,
  getLeadRoles,
  type LeadRoleCatalogRow,
  type LeadRoleFamilyCard,
  type LeadRolesSummary,
} from "../api";
import { useTitle } from "../ui";
import {
  ChevronDown,
  ClClearFilters,
  ClLinkButton,
  ClPageHead,
  ClSearchInput,
  ClSelect,
  ClStatCard,
  LeadBrowseDrawer,
  LEVEL_ORDER,
  plural,
  roleLevel,
} from "./browse-shared";

type AssignFilter = "all" | "has" | "none";

export function LeadCompetencyRolesPage() {
  useTitle("Competency roles");
  const [competencyName, setCompetencyName] = useState("");
  const [summary, setSummary] = useState<LeadRolesSummary | null>(null);
  const [families, setFamilies] = useState<LeadRoleFamilyCard[]>([]);
  const [levelFilter, setLevelFilter] = useState("all");
  const [assignFilter, setAssignFilter] = useState<AssignFilter>("all");
  const [searchDraft, setSearchDraft] = useState("");
  const [search, setSearch] = useState("");
  const [expanded, setExpanded] = useState<Set<string>>(new Set());
  const [detail, setDetail] = useState<LeadRoleCatalogRow | null>(null);
  const [problem, setProblem] = useState<string | null>(null);

  const load = useCallback(async () => {
    const [ctx, body] = await Promise.all([
      getLeadContext(),
      getLeadRoles({ level: levelFilter === "all" ? undefined : levelFilter, q: search || undefined }),
    ]);
    setCompetencyName(ctx.competencyName);
    setSummary(body.summary);
    setFamilies(body.families);
    setExpanded((current) => {
      if (current.size > 0) return current;
      const first = body.families[0];
      return first ? new Set([first.name]) : new Set();
    });
  }, [levelFilter, search]);

  useEffect(() => {
    void load().catch((error: unknown) => {
      setProblem(error instanceof Error ? error.message : "Competency roles failed to load.");
    });
  }, [load]);

  useEffect(() => {
    const handle = window.setTimeout(() => setSearch(searchDraft.trim()), 280);
    return () => window.clearTimeout(handle);
  }, [searchDraft]);

  const filtersActive = levelFilter !== "all" || assignFilter !== "all" || search.length > 0;

  const visibleRoles = useMemo(() => {
    const q = search.toLowerCase();
    return families.flatMap((family) =>
      family.roles
        .filter((role) => {
          if (assignFilter === "has" && role.peopleAssigned === 0) return false;
          if (assignFilter === "none" && role.peopleAssigned > 0) return false;
          if (levelFilter !== "all" && roleLevel(role.subtitle) !== levelFilter) return false;
          if (!q) return true;
          return (
            role.title.toLowerCase().includes(q)
            || role.subtitle.toLowerCase().includes(q)
          );
        })
        .map((role) => ({ family, role })),
    );
  }, [assignFilter, families, levelFilter, search]);

  const levels = useMemo(() => {
    const found = new Set<string>();
    families.forEach((family) => family.roles.forEach((role) => {
      const level = roleLevel(role.subtitle);
      if (level) found.add(level);
    }));
    return LEVEL_ORDER.filter((level) => found.has(level));
  }, [families]);

  const totalPeople = summary?.peopleAssigned ?? 0;

  function clearFilters() {
    setLevelFilter("all");
    setAssignFilter("all");
    setSearchDraft("");
    setSearch("");
    if (families[0]) setExpanded(new Set([families[0].name]));
  }

  function toggleFamily(name: string) {
    setExpanded((current) => {
      const next = new Set(current);
      if (next.has(name)) next.delete(name);
      else next.add(name);
      return next;
    });
  }

  function toggleUnassignedCard() {
    setAssignFilter((current) => {
      const next = current === "none" ? "all" : "none";
      if (next === "none") {
        setExpanded(new Set(visibleRoles.map(({ family }) => family.name)));
      } else if (!filtersActive && families[0]) {
        setExpanded(new Set([families[0].name]));
      }
      return next;
    });
  }

  const visibleFamilies = useMemo(() => {
    const names = new Set(visibleRoles.map(({ family }) => family.name));
    return families.filter((family) => names.has(family.name));
  }, [families, visibleRoles]);

  return (
    <section className="cl-wrap" data-screen="competency-roles">
      <ClPageHead
        title="Competency roles"
        filters={(
          <>
            {filtersActive ? <ClClearFilters onClick={clearFilters} /> : null}
            <ClSelect value={levelFilter} onChange={setLevelFilter} label="Filter by level">
              <option value="all">All levels</option>
              {levels.map((level) => <option key={level} value={level}>{level}</option>)}
            </ClSelect>
            <ClSelect value={assignFilter} onChange={(value) => setAssignFilter(value as AssignFilter)} label="Filter by assignment">
              <option value="all">All roles</option>
              <option value="has">Has people</option>
              <option value="none">Unassigned</option>
            </ClSelect>
            <ClSearchInput value={searchDraft} onChange={setSearchDraft} placeholder="Search role or skill" label="Search role or skill" />
          </>
        )}
      />
      {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}

      <div className="cl-br-stats" aria-label="Summary">
        <ClStatCard
          label="Active roles"
          value={summary?.activeRoles ?? "—"}
          sub={summary ? plural(summary.families, "role family", "role families") : undefined}
        />
        <ClStatCard
          label="People assigned"
          value={summary?.peopleAssigned ?? "—"}
          sub={summary ? `across ${plural(summary.rolesWithPeople, "role")}` : undefined}
        />
        <ClStatCard
          label="Unassigned roles"
          value={summary?.unassignedRoles ?? "—"}
          sub="0 people assigned · click to filter"
          onClick={toggleUnassignedCard}
          active={assignFilter === "none"}
        />
        <ClStatCard
          label="Avg. role readiness"
          value={summary ? `${Math.round(summary.avgReadinessPercent)}%` : "—"}
          sub="AI-verified vs benchmark"
        />
      </div>

      <div className="cl-br-families">
        {visibleFamilies.length === 0 ? (
          <section className="cl-card cl-br-empty">No roles match these filters.</section>
        ) : visibleFamilies.map((family) => {
          const roles = visibleRoles
            .filter(({ family: f }) => f.name === family.name)
            .map(({ role }) => role)
            .sort((a, b) => LEVEL_ORDER.indexOf(roleLevel(a.subtitle) as (typeof LEVEL_ORDER)[number])
              - LEVEL_ORDER.indexOf(roleLevel(b.subtitle) as (typeof LEVEL_ORDER)[number]));
          const people = roles.reduce((sum, role) => sum + role.peopleAssigned, 0);
          const share = totalPeople ? Math.round((people / totalPeople) * 100) : 0;
          const open = expanded.has(family.name);
          return (
            <section key={family.familyId} className={`cl-card cl-br-fam${open ? " is-open" : ""}`}>
              <div className="cl-br-fhead">
                <button type="button" className="cl-br-finfo" onClick={() => toggleFamily(family.name)}>
                  <h2>{family.name}</h2>
                  <p className="cl-br-fmeta">
                    {plural(roles.length, "role")} · {plural(people, "person", "people")} assigned
                    {competencyName ? ` · ${share}% of ${competencyName}` : ""}
                  </p>
                  <div className="cl-br-share" aria-hidden="true">
                    <i style={{ width: `${share}%` }} />
                  </div>
                </button>
                <button type="button" className="cl-br-toggle" aria-expanded={open} onClick={() => toggleFamily(family.name)}>
                  {open ? "Hide roles" : `View ${plural(roles.length, "role")}`} <ChevronDown />
                </button>
              </div>
              {open ? (
                <div className="cl-br-fbody">
                  <div className="cl-br-cols">
                    <span>Role</span>
                    <span>People assigned</span>
                    <span>Readiness</span>
                    <span>Skills</span>
                    <span />
                  </div>
                  {roles.map((role) => (
                    <button key={role.variantId} type="button" className="cl-br-role" onClick={() => setDetail(role)}>
                      <div>
                        <div className="t">{role.title}</div>
                        <div className="m">{role.subtitle}</div>
                      </div>
                      <div>
                        {role.peopleAssigned > 0 ? (
                          <span style={{ fontWeight: 600 }}>{plural(role.peopleAssigned, "person", "people")}</span>
                        ) : (
                          <span className="cl-br-met none">0 people · Unassigned</span>
                        )}
                      </div>
                      <div>
                        {role.readinessPercent != null ? (
                          <span>{Math.round(role.readinessPercent)}% <span style={{ color: "var(--muted, #6f7568)" }}>at benchmark</span></span>
                        ) : (
                          <span className="cl-br-met none">—</span>
                        )}
                      </div>
                      <div style={{ color: "var(--muted, #6f7568)", fontSize: 14 }}>{plural(role.skillCount, "skill")}</div>
                      <div style={{ textAlign: "right" }}>
                        <ClLinkButton onClick={(e) => { e.stopPropagation(); setDetail(role); }}>View role →</ClLinkButton>
                      </div>
                    </button>
                  ))}
                </div>
              ) : null}
            </section>
          );
        })}
      </div>

      <LeadBrowseDrawer
        open={Boolean(detail)}
        onClose={() => setDetail(null)}
        eyebrow={competencyName ? `${competencyName.toUpperCase()} · ROLE` : undefined}
        title={detail?.title ?? ""}
        lede={detail ? <>{detail.subtitle} · <span style={{ color: "var(--green2, #2e5442)", fontWeight: 600 }}>Active</span></> : null}
        footer={<button type="button" className="cl-btn-ghost" onClick={() => setDetail(null)}>Close</button>}
      >
        {detail ? (
          <>
            <div className="cl-br-pstats">
              <div className="cl-br-pstat">
                <div className="v">{detail.peopleAssigned}</div>
                <div className="k">Total assigned</div>
              </div>
              <div className="cl-br-pstat">
                <div className="v">{detail.readinessPercent != null ? Math.round(detail.readinessPercent) : "—"}</div>
                <div className="k">Readiness %</div>
              </div>
              <div className="cl-br-pstat">
                <div className="v">{detail.skillCount}</div>
                <div className="k">Skills in benchmark</div>
              </div>
            </div>
            {detail.peopleAssigned === 0 ? (
              <div className="cl-br-note">No one is assigned to this role yet.</div>
            ) : (
              <p className="cl-br-dsec">Assignment & readiness are AI-verified from assessments (read-only).</p>
            )}
            <p className="cl-br-ainote">Benchmark skills for this role are maintained with L&amp;D. Request changes from Requests if the bar needs to move.</p>
          </>
        ) : null}
      </LeadBrowseDrawer>
    </section>
  );
}