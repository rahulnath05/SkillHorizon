import { useEffect, useState } from "react";
import { getLeadReadiness, getLeadTechnology } from "../api";
import { useTitle } from "../ui";

type Tab = "roles" | "technology";

export function LeadReadinessTechnologyPage() {
  const [tab, setTab] = useState<Tab>("roles");
  const [readiness, setReadiness] = useState<{ summary: Record<string, number>; families: Array<Record<string, unknown>> } | null>(null);
  const [technology, setTechnology] = useState<{ summary: Record<string, number>; technologies: Array<Record<string, unknown>> } | null>(null);
  useTitle("Readiness & technology");

  useEffect(() => {
    void getLeadReadiness().then(setReadiness);
    void getLeadTechnology().then(setTechnology);
  }, []);

  return (
    <section className="cl-wrap" data-screen="readiness-technology">
      <h1 className="cl-title">Readiness &amp; technology</h1>
      <div className="cl-tabs" role="tablist">
        <button type="button" role="tab" className={`cl-tab${tab === "roles" ? " is-on" : ""}`} onClick={() => setTab("roles")}>Role benchmarking</button>
        <button type="button" role="tab" className={`cl-tab${tab === "technology" ? " is-on" : ""}`} onClick={() => setTab("technology")}>Technology status</button>
      </div>
      {tab === "roles" ? <RoleTab readiness={readiness} /> : <TechnologyTab technology={technology} />}
    </section>
  );
}

function RoleTab({ readiness }: { readiness: { summary: Record<string, number>; families: Array<Record<string, unknown>> } | null }) {
  return (
    <>
      <ReadinessSummary readiness={readiness?.summary} />
      {(readiness?.families ?? []).map((family) => (
        <article key={String(family.name)} className="cl-family">
          <header className="cl-family-head">
            <strong>{String(family.name)}</strong>
            <span className="cl-sub">{String(family.roleCount)} roles · {String(family.people)} people · {Number(family.benchmarkPercent ?? 0).toFixed(0)}% at benchmark</span>
          </header>
          <table className="cl-table">
            <thead><tr><th>Role</th><th>Distribution</th><th>% at benchmark</th><th>Top skill gap</th></tr></thead>
            <tbody>
              {((family.roles as Array<Record<string, unknown>> | undefined) ?? []).map((role) => (
                <tr key={String(role.title)}>
                  <td><strong>{String(role.title)}</strong><br /><span className="cl-sub">{String(role.subtitle)}</span></td>
                  <td>{String(role.atBenchmark)} · {String(role.close)} · {String(role.needsDevelopment)} · {String(role.notAssessed)}</td>
                  <td>{Number(role.benchmarkPercent ?? 0).toFixed(0)}%</td>
                  <td>{String(role.topGap)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </article>
      ))}
    </>
  );
}

function TechnologyTab({ technology }: { technology: { summary: Record<string, number>; technologies: Array<Record<string, unknown>> } | null }) {
  return (
    <>
      <div className="cl-summary-cards">
        <div className="cl-card"><strong>{technology?.summary.tracked ?? "—"}</strong><span>Technologies tracked</span></div>
        <div className="cl-card"><strong>{technology?.summary.strong ?? "—"}</strong><span>Strong coverage</span></div>
        <div className="cl-card"><strong>{technology?.summary.growing ?? "—"}</strong><span>Growing coverage</span></div>
        <div className="cl-card"><strong>{technology?.summary.thin ?? "—"}</strong><span>Thin coverage</span></div>
      </div>
      <table className="cl-card cl-table" style={{ display: "block", overflowX: "auto" }}>
        <thead><tr><th>Technology</th><th>Verified people</th><th>Level mix L1–2 / L3 / L4–5</th><th>Avg. level</th><th>Roles using it</th><th>Status</th></tr></thead>
        <tbody>
          {(technology?.technologies ?? []).map((row) => (
            <tr key={String(row.name)}>
              <td><strong>{String(row.name)}</strong><br /><span className="cl-sub">{String(row.group)}</span></td>
              <td>{String(row.verifiedPeople)} verified</td>
              <td>{String(row.level12)} / {String(row.level3)} / {String(row.level45)}</td>
              <td>L{Number(row.avgLevel ?? 0).toFixed(1)}</td>
              <td>{String(row.rolesUsing)} roles</td>
              <td>{String(row.coverage)}</td>
            </tr>
          ))}
        </tbody>
      </table>
      <p className="cl-sub">All levels are AI-verified.</p>
    </>
  );
}

function ReadinessSummary({ readiness }: { readiness?: Record<string, number> }) {
  return (
    <div className="cl-summary-cards">
      <div className="cl-card"><strong>{readiness?.atBenchmark ?? "—"}</strong><span>At or above benchmark</span></div>
      <div className="cl-card"><strong>{readiness?.close ?? "—"}</strong><span>Close (1 skill below)</span></div>
      <div className="cl-card"><strong>{readiness?.needsDevelopment ?? "—"}</strong><span>Needs development</span></div>
      <div className="cl-card"><strong>{readiness?.notAssessed ?? "—"}</strong><span>Not yet assessed</span></div>
    </div>
  );
}