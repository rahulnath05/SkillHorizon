import { useCallback, useEffect, useState } from "react";
import {
  getLeadContext,
  getLeadPeople,
  getLeadPerson,
  type LeadPeopleSummary,
  type LeadPersonDetailView,
  type LeadPersonRow,
  type LeadPersonSkillRow,
} from "../api";
import { useTitle } from "../ui";
import {
  ClAvatar,
  ClClearFilters,
  ClLinkButton,
  ClMeter,
  ClPageHead,
  ClSearchInput,
  ClSelect,
  ClStatCard,
  LeadBrowseDrawer,
  LevelDots,
  agoLabel,
  dateLabel,
  pct,
  personStatusClass,
  personStatusKey,
  personStatusLabel,
  plural,
} from "./browse-shared";

type StatusFilter = "all" | "at" | "below" | "close" | "needs" | "none";
const PAGE_SIZE = 12;

function roleFamilyLabel(subtitle: string) {
  return subtitle.split("·")[0]?.trim() || "—";
}

function skillStatusClass(status: string) {
  if (status === "Met") return "met";
  if (status === "Not assessed") return "faint";
  return "below";
}

function PersonSkillTable({ skills, showTarget }: { skills: LeadPersonSkillRow[]; showTarget: boolean }) {
  if (skills.length === 0) return null;
  return (
    <table className="cl-br-sk">
      <thead>
        <tr>
          <th>Skill</th>
          <th>AI-verified</th>
          {showTarget ? <th>Target</th> : null}
          <th style={{ textAlign: "right" }}>Status</th>
        </tr>
      </thead>
      <tbody>
        {skills.map((skill) => (
          <tr key={skill.code}>
            <td>{skill.name}</td>
            <td className="lv">
              {skill.verifiedLevel > 0
                ? <><LevelDots level={skill.verifiedLevel} /> L{skill.verifiedLevel}</>
                : <span className="faint">—</span>}
            </td>
            {showTarget ? (
              <td className="tg" style={{ color: "var(--muted, #6f7568)" }}>
                {skill.targetLevel ? `L${skill.targetLevel}` : "—"}
              </td>
            ) : null}
            <td className={skillStatusClass(skill.status)} style={{ textAlign: "right" }}>{skill.status}</td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}

function apiStatus(filter: StatusFilter) {
  if (filter === "at") return "benchmark";
  if (filter === "close") return "close";
  if (filter === "needs") return "needs";
  if (filter === "none") return "not";
  return undefined;
}

export function LeadPeoplePage() {
  useTitle("People");
  const [competencyName, setCompetencyName] = useState("");
  const [baselineSummary, setBaselineSummary] = useState<LeadPeopleSummary | null>(null);
  const [familyNames, setFamilyNames] = useState<string[]>([]);
  const [rows, setRows] = useState<LeadPersonRow[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [familyFilter, setFamilyFilter] = useState("all");
  const [statusFilter, setStatusFilter] = useState<StatusFilter>("all");
  const [searchDraft, setSearchDraft] = useState("");
  const [search, setSearch] = useState("");
  const [picked, setPicked] = useState<LeadPersonRow | null>(null);
  const [personDetail, setPersonDetail] = useState<LeadPersonDetailView | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);
  const [roleCount, setRoleCount] = useState(0);
  const [problem, setProblem] = useState<string | null>(null);

  const loadBaseline = useCallback(async () => {
    const [ctx, all] = await Promise.all([
      getLeadContext(),
      getLeadPeople({ page: 1, pageSize: 50 }),
    ]);
    setCompetencyName(ctx.competencyName);
    setBaselineSummary(all.summary);
    const families = [...new Set(all.people.map((row) => row.roleSubtitle.split("·")[0]?.trim() ?? "").filter(Boolean))].sort();
    setFamilyNames(families);
    setRoleCount(new Set(all.people.map((row) => row.roleTitle)).size);
  }, []);

  const loadTable = useCallback(async () => {
    if (statusFilter === "below") {
      const body = await getLeadPeople({
        family: familyFilter === "all" ? undefined : familyFilter,
        q: search || undefined,
        page: 1,
        pageSize: 50,
      });
      const filtered = body.people.filter((row) => {
        const key = personStatusKey(row.status);
        return key === "close" || key === "needs";
      });
      const start = (page - 1) * PAGE_SIZE;
      setRows(filtered.slice(start, start + PAGE_SIZE));
      setTotal(filtered.length);
      return;
    }
    const body = await getLeadPeople({
      family: familyFilter === "all" ? undefined : familyFilter,
      status: apiStatus(statusFilter),
      q: search || undefined,
      page,
      pageSize: PAGE_SIZE,
    });
    setRows(body.people);
    setTotal(body.total);
  }, [familyFilter, page, search, statusFilter]);

  useEffect(() => {
    void loadBaseline().catch((error: unknown) => {
      setProblem(error instanceof Error ? error.message : "People failed to load.");
    });
  }, [loadBaseline]);

  useEffect(() => {
    void loadTable().catch((error: unknown) => {
      setProblem(error instanceof Error ? error.message : "People list failed to load.");
    });
  }, [loadTable]);

  useEffect(() => {
    const handle = window.setTimeout(() => {
      setSearch(searchDraft.trim());
      setPage(1);
    }, 280);
    return () => window.clearTimeout(handle);
  }, [searchDraft]);

  useEffect(() => {
    if (!picked) {
      setPersonDetail(null);
      setDetailLoading(false);
      return;
    }
    setDetailLoading(true);
    void getLeadPerson(picked.employeeId)
      .then(setPersonDetail)
      .catch(() => setPersonDetail(null))
      .finally(() => setDetailLoading(false));
  }, [picked]);

  const filtersActive = familyFilter !== "all" || statusFilter !== "all" || search.length > 0;
  const summary = baselineSummary;
  const pages = Math.max(1, Math.ceil(total / PAGE_SIZE));

  function clearFilters() {
    setFamilyFilter("all");
    setStatusFilter("all");
    setSearchDraft("");
    setSearch("");
    setPage(1);
  }

  function footText() {
    if (total === 0) return `Showing 0 of ${summary?.total ?? 0} people`;
    const start = (page - 1) * PAGE_SIZE + 1;
    const end = Math.min(page * PAGE_SIZE, total);
    const matching = filtersActive && total !== summary?.total;
    const noun = matching ? `${total} matching` : String(summary?.total ?? total);
    if (total <= PAGE_SIZE) return `Showing ${rows.length} of ${noun} people`;
    return `Showing ${start}–${end} of ${noun} people`;
  }

  return (
    <section className="cl-wrap" data-screen="people">
      <ClPageHead
        title="People"
        filters={(
          <>
            {filtersActive ? <ClClearFilters onClick={clearFilters} /> : null}
            <ClSelect value={familyFilter} onChange={(value) => { setFamilyFilter(value); setPage(1); }} label="Filter by role family">
              <option value="all">All families</option>
              {familyNames.map((family) => <option key={family} value={family}>{family}</option>)}
            </ClSelect>
            <ClSelect value={statusFilter} onChange={(value) => { setStatusFilter(value as StatusFilter); setPage(1); }} label="Filter by status">
              <option value="all">All statuses</option>
              <option value="at">At benchmark</option>
              <option value="close">Close</option>
              <option value="needs">Needs development</option>
              <option value="none">Not assessed</option>
            </ClSelect>
            <ClSearchInput value={searchDraft} onChange={setSearchDraft} placeholder="Search name, role, or skill" label="Search name, role, or skill" />
          </>
        )}
      />
      {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}

      <div className="cl-br-stats">
        <ClStatCard
          label="Total people"
          value={summary?.total ?? "—"}
          sub={summary ? `across ${plural(roleCount, "role")}` : undefined}
          onClick={() => { setStatusFilter("all"); setPage(1); }}
          active={statusFilter === "all"}
        />
        <ClStatCard
          label={<><i className="c-at" />At or above benchmark</>}
          value={summary?.atBenchmark ?? "—"}
          sub={summary ? `${pct(summary.atBenchmark, summary.total)}% · click to filter` : undefined}
          onClick={() => { setStatusFilter((f) => (f === "at" ? "all" : "at")); setPage(1); }}
          active={statusFilter === "at"}
        />
        <ClStatCard
          label={<><span className="pair"><i className="c-close" /><i className="c-needs" /></span>Close or needs dev</>}
          value={summary ? summary.close + summary.needsDevelopment : "—"}
          sub={summary ? `${summary.close} close · ${summary.needsDevelopment} needs dev` : undefined}
          onClick={() => { setStatusFilter((f) => (f === "below" ? "all" : "below")); setPage(1); }}
          active={statusFilter === "below"}
        />
        <ClStatCard
          label={<><i className="c-none" />Not yet assessed</>}
          value={summary?.notAssessed ?? "—"}
          sub={summary ? `${pct(summary.notAssessed, summary.total)}% · click to filter` : undefined}
          onClick={() => { setStatusFilter((f) => (f === "none" ? "all" : "none")); setPage(1); }}
          active={statusFilter === "none"}
        />
      </div>

      <section className="cl-card cl-br-pcard" aria-label="People">
        {rows.length === 0 ? (
          <div className="cl-br-empty">No people match these filters.</div>
        ) : (
          <div className="cl-br-ptable-scroll">
            <div className="cl-br-ptable">
              <div className="cl-br-pcols" aria-hidden="true">
                <div>Person</div>
                <div>Assigned role</div>
                <div>Status</div>
                <div>Role skills met</div>
                <div>Last assessed</div>
                <div />
              </div>
              {rows.map((row) => {
                const metPct = row.skillsTotal ? pct(row.skillsMet, row.skillsTotal) : 0;
                return (
                  <div
                    key={row.employeeId}
                    role="button"
                    tabIndex={0}
                    className="cl-br-prow"
                    onClick={() => setPicked(row)}
                    onKeyDown={(e) => {
                      if (e.key === "Enter" || e.key === " ") {
                        e.preventDefault();
                        setPicked(row);
                      }
                    }}
                  >
                    <div className="cl-br-who">
                      <ClAvatar initials={row.initials} />
                      <div className="cl-br-txt">
                        <div className="t">{row.displayName}</div>
                      </div>
                    </div>
                    <div className="cl-br-role" title={row.roleTitle}>
                      <div className="t">{row.roleTitle}</div>
                      <div className="m">{row.roleSubtitle || "—"}</div>
                    </div>
                    <div className="cl-br-status">
                      <span className={personStatusClass(row.status)}>{personStatusLabel(row.status)}</span>
                    </div>
                    {row.skillsTotal ? (
                      <div className="cl-br-met">
                        <span>{row.skillsMet} / {row.skillsTotal}</span>
                        <ClMeter percent={metPct} />
                      </div>
                    ) : (
                      <div className="cl-br-met none">—</div>
                    )}
                    <div className={`cl-br-last${row.lastAssessed ? "" : " none"}`}>{agoLabel(row.lastAssessed)}</div>
                    <div className="cl-br-pact">
                      <ClLinkButton onClick={(e) => { e.stopPropagation(); setPicked(row); }}>View →</ClLinkButton>
                    </div>
                  </div>
                );
              })}
            </div>
          </div>
        )}
        <footer className="cl-br-pfoot">
          <span>{footText()}</span>
          <div className="cl-br-pager">
            <button type="button" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>Previous</button>
            <button type="button" disabled={page >= pages} onClick={() => setPage((p) => p + 1)}>Next</button>
          </div>
        </footer>
      </section>

      <LeadBrowseDrawer
        open={Boolean(picked)}
        onClose={() => setPicked(null)}
        widthClass="wide"
        eyebrow={picked && competencyName
          ? `${competencyName.toUpperCase()} · ${roleFamilyLabel(picked.roleSubtitle).toUpperCase()}`
          : competencyName ? `${competencyName.toUpperCase()} · PERSON` : undefined}
        title={picked ? (
          <div className="cl-br-dwho">
            <ClAvatar initials={picked.initials} large />
            <div>
              <div className="cl-br-dname">{picked.displayName}</div>
              <p className="cl-br-dlede">
                {picked.roleTitle}
                {" · "}
                <span className={personStatusClass(picked.status)}>{personStatusLabel(picked.status)}</span>
              </p>
            </div>
          </div>
        ) : ""}
        footer={<button type="button" className="cl-btn-ghost" onClick={() => setPicked(null)}>Close</button>}
      >
        {picked ? (
          detailLoading ? (
            <p className="cl-br-dempty">Loading profile…</p>
          ) : (
            <>
              <dl className="cl-br-dmeta">
                <div><dt>Competency</dt><dd>{competencyName}</dd></div>
                <div><dt>Role family</dt><dd>{roleFamilyLabel(picked.roleSubtitle)}</dd></div>
                <div><dt>Assigned role</dt><dd>{picked.roleSubtitle || picked.roleTitle}</dd></div>
                <div><dt>Last AI assessment</dt><dd>{dateLabel(picked.lastAssessed)}</dd></div>
              </dl>

              {personDetail?.readiness ? (
                <>
                  <div className="cl-br-pstats four cl-br-dboard">
                    <div className="cl-br-pstat">
                      <div className="v">{Math.round(personDetail.readiness.readinessPercent)}%</div>
                      <div className="k">Role readiness</div>
                    </div>
                    <div className="cl-br-pstat">
                      <div className="v">{personDetail.readiness.skillsMet}</div>
                      <div className="k"><i className="c-at" />At benchmark</div>
                    </div>
                    <div className="cl-br-pstat">
                      <div className="v">{personDetail.readiness.belowBenchmark}</div>
                      <div className="k"><i className="c-needs" />Below target</div>
                    </div>
                    <div className="cl-br-pstat">
                      <div className="v">{personDetail.readiness.notAssessed}</div>
                      <div className="k"><i className="c-none" />Not assessed</div>
                    </div>
                  </div>
                  <div className="cl-br-bsum">
                    <div className="cl-br-bsum-line">
                      <span>
                        {personDetail.readiness.skillsMet} of {personDetail.readiness.skillsTotal} required skills at or above benchmark
                      </span>
                    </div>
                    {personDetail.readiness.skillsTotal > 0 ? (
                      <ClMeter percent={pct(personDetail.readiness.skillsMet, personDetail.readiness.skillsTotal)} tall />
                    ) : null}
                  </div>
                </>
              ) : (
                <div className="cl-br-bsum">
                  <div className="cl-br-bsum-line">
                    <span>No official role assignment — role skill benchmarks are not available yet.</span>
                  </div>
                </div>
              )}

              <p className="cl-br-dsec">Role skills · AI-verified vs target</p>
              {(personDetail?.roleSkills.length ?? 0) > 0 ? (
                <PersonSkillTable skills={personDetail?.roleSkills ?? []} showTarget />
              ) : (
                <p className="cl-br-dempty">No role skills to show. Assign an official role or complete AI assessments to populate this list.</p>
              )}

              {(personDetail?.otherSkills.length ?? 0) > 0 ? (
                <div className="cl-br-ostatus">
                  <p className="cl-br-dsec">Other verified skills</p>
                  <PersonSkillTable skills={personDetail?.otherSkills ?? []} showTarget={false} />
                </div>
              ) : null}

              <p className="cl-br-ainote">Levels are AI-verified from assessments and cannot be edited manually.</p>
            </>
          )
        ) : null}
      </LeadBrowseDrawer>
    </section>
  );
}