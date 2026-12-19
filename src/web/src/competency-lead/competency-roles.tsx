import { useEffect, useState } from "react";
import { getLeadContext, getLeadRoles } from "../api";
import { useTitle } from "../ui";
import { Drawer } from "./shared";

export function LeadCompetencyRolesPage() {
  useTitle("Competency roles");
  const [competency, setCompetency] = useState("Data & Analytics");
  const [families, setFamilies] = useState<Array<Record<string, unknown>>>([]);
  const [summary, setSummary] = useState<Record<string, number>>({});
  const [detail, setDetail] = useState<Record<string, unknown> | null>(null);

  useEffect(() => {
    void getLeadContext().then((ctx) => setCompetency(ctx.competencyName));
    void getLeadRoles().then((body) => {
      setFamilies(body.families);
      setSummary(body.summary);
    });
  }, []);

  return (
    <section className="cl-wrap" data-screen="competency-roles">
      <h1 className="cl-title">Competency roles <span className="cl-pill">{competency}</span></h1>
      <div className="cl-summary-cards">
        <div className="cl-card"><strong>{summary.activeRoles ?? "—"}</strong><span>Active roles</span></div>
        <div className="cl-card"><strong>{summary.families ?? "—"}</strong><span>role families</span></div>
        <div className="cl-card"><strong>{summary.peopleAssigned ?? "—"}</strong><span>people assigned</span></div>
        <div className="cl-card"><strong>{summary.unassignedRoles ?? "—"}</strong><span>unassigned roles</span></div>
      </div>
      {families.map((family) => {
        const name = String(family.name ?? "Family");
        const roles = (family.roles as Array<Record<string, unknown>> | undefined) ?? [];
        return (
          <article key={name} className="cl-family">
            <header className="cl-family-head"><strong>{name}</strong><span className="cl-sub">{roles.length} roles</span></header>
            <table className="cl-table">
              <thead><tr><th>Role</th><th>People</th><th>Readiness</th><th>Skills</th><th /></tr></thead>
              <tbody>
                {roles.map((role) => (
                  <tr key={String(role.variantId)}>
                    <td><strong>{String(role.title)}</strong><br /><span className="cl-sub">{String(role.subtitle)}</span></td>
                    <td>{String(role.peopleAssigned)} people</td>
                    <td>{role.readinessPercent != null ? `${role.readinessPercent}% at benchmark` : "—"}</td>
                    <td>{String(role.skillCount)} skills</td>
                    <td><button type="button" className="cl-btn-ghost" onClick={() => setDetail(role)}>View role →</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </article>
        );
      })}
      <Drawer open={Boolean(detail)} title={String(detail?.title ?? "Role detail")} onClose={() => setDetail(null)}>
        {detail ? (
          <div>
            <p className="cl-sub">{String(detail.subtitle)}</p>
            <p>{String(detail.peopleAssigned)} people assigned · {String(detail.skillCount)} skills in benchmark (read-only)</p>
          </div>
        ) : null}
      </Drawer>
    </section>
  );
}