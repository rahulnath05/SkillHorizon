import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { getLeadHome, type LeadHomeView, useShell } from "../api";
import { useTitle } from "../ui";
import { formatLeadTimestamp, greeting } from "./shared";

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
  const pendingTotal = pending?.total ?? 0;
  const examples = pending?.judgementExamples ?? [];
  const extraPending = pendingTotal > examples.length ? pendingTotal - examples.length : 0;

  return (
    <section className="cl-wrap" data-screen="home">
      <p className="cl-eyebrow">Your practice</p>
      <h1 className="cl-title">{greeting(name)}</h1>
      <p className="cl-sub">Your pending role approvals, practice staffing, and technology readiness at a glance.</p>
      {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}
      <div className="cl-grid-2">
        <article className="cl-card cl-hero">
          <div className="cl-hero-top">
            <p className="cl-eyebrow" style={{ margin: 0 }}>Pending approvals</p>
            {pending && pendingTotal > 0 ? (
              <span className="cl-pill">{pendingTotal} roles waiting</span>
            ) : pending ? (
              <span className="cl-pill cl-pill-done">All caught up</span>
            ) : null}
          </div>
          {!pending ? (
            <p className="cl-hero-lead">Loading pending approvals…</p>
          ) : pendingTotal === 0 ? (
            <>
              <p className="cl-hero-lead">You&apos;re all caught up — no roles waiting for your approval right now.</p>
              <div className="cl-hero-actions">
                <Link className="cl-btn-primary" to="/workspace/competency-roles">View competency roles</Link>
                <Link className="cl-btn-ghost" to="/workspace/requests">Open requests</Link>
              </div>
            </>
          ) : (
            <>
              <p className="cl-hero-lead">
                {pendingTotal} {pendingTotal === 1 ? "role is" : "roles are"} waiting for your review.
              </p>
              <div className="cl-chip-row">
                {examples.map((example) => (
                  <span key={example} className="cl-chip">{example}</span>
                ))}
                {extraPending > 0 ? <span className="cl-chip cl-chip-muted">+{extraPending} more</span> : null}
              </div>
              <PendingMeta pending={pending} />
              <div className="cl-hero-actions">
                <Link className="cl-btn-primary" to="/workspace/approval-queue">
                  Review {pendingTotal} approval{pendingTotal === 1 ? "" : "s"} →
                </Link>
              </div>
            </>
          )}
        </article>
        <aside className="cl-glance">
          <h2 className="cl-glance-title">At a glance</h2>
          <div className="cl-stat">
            <span className="cl-stat-n">{home?.glance.activeRoles ?? "—"}</span>
            <span className="cl-stat-d">active roles in your competency</span>
          </div>
          <div className="cl-stat">
            <span className="cl-stat-n">
              {home ? (
                <>
                  {home.glance.peopleAssigned}
                  <small> / {home.glance.peopleTotal}</small>
                </>
              ) : "—"}
            </span>
            <span className="cl-stat-d">people assigned to a role ({home?.glance.unmapped ?? 0} unmapped)</span>
          </div>
          <div className="cl-stat">
            <span className="cl-stat-n">
              {home ? <>{home.glance.benchmarkReadinessPercent.toFixed(1)}%</> : "—"}
            </span>
            <span className="cl-stat-d">overall benchmark readiness (AI-verified)</span>
          </div>
          <div className="cl-stat">
            <span className="cl-stat-n">{home?.glance.openRequests ?? "—"}</span>
            <span className="cl-stat-d">open requests</span>
          </div>
        </aside>
      </div>
      <header className="cl-section-head">
        <h2>Technology health</h2>
        <span className="cl-section-hint">AI-verified levels across your practice</span>
      </header>
      <div className="cl-tech-grid">
        <TechStrengthsCard rows={home?.strongestTechnologies ?? []} />
        <TechGapsCard rows={home?.biggestGaps ?? []} />
      </div>
    </section>
  );
}

function PendingMeta({ pending }: { pending: LeadHomeView["pendingApprovals"] }) {
  return (
    <div className="cl-meta">
      <MetaCell label="Submitted by" value={pending.submittedBy} />
      <MetaCell label="Affected people" value={`${pending.affectedPeople} employees`} />
      <MetaCell label="Open requests" value={`${pending.openRequests} with L&D`} />
      <MetaCell label="Last updated" value={formatLeadTimestamp(pending.lastUpdated)} />
    </div>
  );
}

function MetaCell({ label, value }: { label: string; value: string }) {
  return (
    <div>
      <span className="cl-meta-k">{label}</span>
      <div className="cl-meta-v">{value}</div>
    </div>
  );
}

function TechStrengthsCard({ rows }: { rows: LeadHomeView["strongestTechnologies"] }) {
  const hasVerified = rows.some((row) => row.verified > 0);
  return (
    <article className="cl-card cl-tcard">
      <h3>Strongest technologies</h3>
      {rows.length === 0 || !hasVerified ? (
        <p className="cl-empty-note">
          No verified technology strengths yet. They&apos;ll appear here as employees complete AI assessments in your competency.
        </p>
      ) : (
        rows.map((row) => (
          <div className="cl-trow" key={row.name}>
            <div>
              <div className="cl-trow-name">{row.name}</div>
              <div className="cl-trow-det">{row.verified} verified · {Math.round(row.percentAtOrAboveTarget)}% at or above target</div>
            </div>
            <div className="cl-meter" aria-hidden>
              <i style={{ width: `${Math.min(100, Math.max(0, row.percentAtOrAboveTarget))}%` }} />
            </div>
          </div>
        ))
      )}
    </article>
  );
}

function TechGapsCard({ rows }: { rows: LeadHomeView["biggestGaps"] }) {
  const noVerified = rows.length === 0 || rows.every((row) => row.detail.includes("0 verified"));
  return (
    <article className="cl-card cl-tcard cl-tcard-gaps">
      <div className="cl-tcard-hd">
        <h3>Biggest skill gaps</h3>
        <Link className="cl-text-link" to="/workspace/readiness-technology">View all in Readiness &amp; technology →</Link>
      </div>
      {noVerified ? (
        <p className="cl-empty-note">
          No AI-verified skill gaps to show yet. Once assessments are verified for people in your competency, the largest gaps will appear here.
        </p>
      ) : (
        rows.map((row) => (
          <div className="cl-trow cl-trow-gap" key={row.name}>
            <div className="cl-gapline">
              <span className="cl-gap-dot" aria-hidden />
              <div>
                <div className="cl-trow-name">{row.name}</div>
                <div className="cl-trow-det">{row.detail.replace(/\s*avg L0\b/i, "").trim() || row.detail}</div>
              </div>
            </div>
          </div>
        ))
      )}
    </article>
  );
}