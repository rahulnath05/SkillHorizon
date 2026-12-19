import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { getLeadHome, type LeadHomeView } from "../api";
import { useShell } from "../api";
import { useTitle } from "../ui";
import { greeting } from "./shared";

export function LeadHomePage() {
  const { shell } = useShell();
  const name = shell?.displayName?.trim() || "Competency lead";
  useTitle(greeting(name));
  const [home, setHome] = useState<LeadHomeView | null>(null);
  const [problem, setProblem] = useState<string | null>(null);

  useEffect(() => {
    void getLeadHome()
      .then(setHome)
      .catch((error: unknown) => setProblem(error instanceof Error ? error.message : "Home could not be loaded."));
  }, []);

  const pending = home?.pendingApprovals;

  return (
    <section className="cl-wrap" data-screen="home">
      <p className="cl-eyebrow">Your practice</p>
      <h1 className="cl-title">{greeting(name)}</h1>
      <p className="cl-sub">Your pending role approvals, practice staffing, and technology readiness at a glance.</p>
      {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}
      <div className="cl-grid-2">
        <article className="cl-card cl-hero">
          <div style={{ display: "flex", justifyContent: "space-between", gap: 12 }}>
            <p className="cl-eyebrow" style={{ margin: 0 }}>Pending approvals</p>
            {pending ? <span className="cl-pill">{pending.total} roles waiting</span> : null}
          </div>
          <h2 style={{ marginTop: 14 }}>
            {pending ? (
              <>
                <span style={{ color: "#8a5a12" }}>{pending.needsJudgement} roles</span> need your judgement.{" "}
                {pending.routine} are ready to bulk approve.
              </>
            ) : "Loading pending approvals…"}
          </h2>
          {pending ? (
            <>
              <div style={{ marginTop: 20, display: "grid", gap: 10 }}>
                {pending.judgementExamples.map((example) => (
                  <span key={example} className="cl-pill">{example}</span>
                ))}
              </div>
              <PendingMeta pending={pending} />
              <div style={{ display: "flex", flexWrap: "wrap", gap: 10, marginTop: 22 }}>
                <Link className="cl-btn-primary" to="/workspace/approval-queue">Review &amp; approve ({pending.total})</Link>
                {pending.routine > 0 ? (
                  <Link className="cl-btn-ghost" to="/workspace/approval-queue?bulk=routine">Bulk approve {pending.routine} routine</Link>
                ) : null}
              </div>
            </>
          ) : null}
        </article>
        <aside className="cl-stat-list">
          <div className="cl-card"><strong>{home?.glance.activeRoles ?? "—"}</strong><span>active roles in your competency</span></div>
          <div className="cl-card">
            <strong>{home ? `${home.glance.peopleAssigned} / ${home.glance.peopleTotal}` : "—"}</strong>
            <span>people assigned to a role ({home?.glance.unmapped ?? 0} unmapped)</span>
          </div>
          <div className="cl-card">
            <strong>{home ? `${home.glance.benchmarkReadinessPercent}%` : "—"}</strong>
            <span>overall benchmark readiness (AI-verified)</span>
          </div>
          <div className="cl-card"><strong>{home?.glance.openRequests ?? "—"}</strong><span>open requests</span></div>
        </aside>
      </div>
      <ListSection title="Strongest technologies" rows={home?.strongestTechnologies.map((row) => `${row.name} · ${row.verified} verified · ${row.percentAtOrAboveTarget}% at or above target`) ?? []} />
      <ListSection title="Biggest skill gaps" rows={home?.biggestGaps.map((row) => `${row.name} — ${row.detail}`) ?? []} link="/workspace/readiness-technology" />
    </section>
  );
}

function PendingMeta({ pending }: { pending: LeadHomeView["pendingApprovals"] }) {
  return (
    <div className="cl-summary-cards" style={{ gridTemplateColumns: "repeat(4,minmax(0,1fr))", marginTop: 18 }}>
      <MetaCell label="Submitted by" value={pending.submittedBy} />
      <MetaCell label="Affected people" value={`${pending.affectedPeople} employees`} />
      <MetaCell label="Open requests" value={`${pending.openRequests} with L&D`} />
      <MetaCell label="Last updated" value={pending.lastUpdated ? new Date(pending.lastUpdated).toLocaleString() : "Today"} />
    </div>
  );
}

function MetaCell({ label, value }: { label: string; value: string }) {
  return (
    <div>
      <small className="cl-eyebrow" style={{ marginBottom: 4 }}>{label}</small>
      <div style={{ fontWeight: 500 }}>{value}</div>
    </div>
  );
}

function ListSection({ title, rows, link }: { title: string; rows: string[]; link?: string }) {
  return (
    <article className="cl-card" style={{ marginTop: 24 }}>
      <header style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
        <h3 style={{ margin: 0 }}>{title}</h3>
        {link ? <Link to={link}>View all in Readiness &amp; technology →</Link> : null}
      </header>
      <ul style={{ margin: "12px 0 0", paddingLeft: 18 }}>
        {rows.length === 0 ? <li>Nothing to show yet.</li> : rows.map((row) => <li key={row}>{row}</li>)}
      </ul>
    </article>
  );
}