import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { getLeadRequests, type LeadRequestRow } from "../api";
import { useTitle } from "../ui";
import { Drawer } from "./shared";

export function LeadRequestsPage() {
  useTitle("Requests");
  const [items, setItems] = useState<LeadRequestRow[]>([]);
  const [open, setOpen] = useState(0);
  const [detail, setDetail] = useState<LeadRequestRow | null>(null);
  const [kind, setKind] = useState("all");
  const [status, setStatus] = useState("all");
  const [q, setQ] = useState("");

  useEffect(() => {
    void getLeadRequests({ kind, status, q })
      .then((body) => {
        setItems(body.items);
        setOpen(body.open);
      })
      .catch(() => setItems([]));
  }, [kind, status, q]);

  return (
    <section className="cl-wrap" data-screen="requests">
      <h1 className="cl-title">Requests</h1>
      <p className="cl-sub">Add a new job role or technology to your practice — draft it yourself or ask L&amp;D to create it.</p>
      <div className="cl-grid-2">
        <article className="cl-card">
          <h3>New job role</h3>
          <p className="cl-sub">Create a new role or seniority level for your competency.</p>
          <div style={{ display: "flex", gap: 10, marginTop: 12 }}>
            <Link className="cl-btn-primary" to="/workspace/competency-roles?create=role">Draft myself</Link>
            <button type="button" className="cl-btn-ghost">Ask L&amp;D to draft</button>
          </div>
        </article>
        <article className="cl-card">
          <h3>New technology or tool</h3>
          <p className="cl-sub">Add a new platform, framework, or tool to the skill taxonomy.</p>
          <div style={{ display: "flex", gap: 10, marginTop: 12 }}>
            <button type="button" className="cl-btn-primary">Add myself</button>
            <button type="button" className="cl-btn-ghost">Ask L&amp;D to add</button>
          </div>
        </article>
      </div>
      <header style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginTop: 28, flexWrap: "wrap", gap: 12 }}>
        <p><strong>Your requests</strong> {items.length} total · {open} open</p>
        <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
          <select value={kind} onChange={(e) => setKind(e.target.value)}><option value="all">All</option><option value="job">Job roles</option><option value="tech">Technologies</option></select>
          <select value={status} onChange={(e) => setStatus(e.target.value)}><option value="all">All statuses</option><option value="Draft">Draft</option><option value="With L&D">With L&D</option></select>
          <input value={q} onChange={(e) => setQ(e.target.value)} placeholder="Search requests" />
        </div>
      </header>
      <ul className="cl-card" style={{ listStyle: "none", margin: "12px 0 0", padding: 0 }}>
        {items.map((row) => (
          <li key={row.id} style={{ display: "flex", justifyContent: "space-between", gap: 12, padding: "14px 18px", borderBottom: "1px solid var(--line2,#efe9da)" }}>
            <div>
              <strong>{row.title}</strong>
              <p className="cl-sub">{row.kind === "job_role" ? "Job role" : "Technology"} · {row.source} · {row.category} · Updated {new Date(row.updatedAt).toLocaleDateString()}</p>
            </div>
            <button type="button" className="cl-btn-ghost" onClick={() => setDetail(row)}>{row.status} →</button>
          </li>
        ))}
      </ul>
      <Drawer open={Boolean(detail)} title={detail?.title ?? ""} onClose={() => setDetail(null)}>
        {detail ? (
          <>
            <p className="cl-sub">Status: {detail.status}</p>
            <p>{detail.category}</p>
          </>
        ) : null}
      </Drawer>
    </section>
  );
}