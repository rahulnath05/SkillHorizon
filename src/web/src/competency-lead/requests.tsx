import { useCallback, useEffect, useMemo, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import {
  createLeadCatalogRequest,
  getLeadRequests,
  updateLeadCatalogRequest,
  type LeadRequestRow,
} from "../api";
import { useTitle } from "../ui";
import { SkillDots } from "./shared";

const FAMILIES = ["Data Engineering", "Analytics & BI", "AI & ML", "Architecture"];
const LEVELS = ["Junior", "Mid", "Senior", "Lead", "Principal"];
const GROUPS = ["Data platforms", "BI & visualization", "AI & ML frameworks", "Cloud & orchestration"];
const BENCH = [
  ["L1", "Foundational"],
  ["L2", "Developing"],
  ["L3", "Intermediate"],
  ["L4", "Advanced"],
  ["L5", "Expert"],
] as const;

type FlowKey = "role-self" | "role-ld" | "tech-self" | "tech-ld";
type TypeFilter = "all" | "role" | "tech";
type SkillRow = { skill: string; level: string };

function isRoleFlow(flow: FlowKey): boolean {
  return flow === "role-self" || flow === "role-ld";
}

function isTechFlow(flow: FlowKey): boolean {
  return flow === "tech-self" || flow === "tech-ld";
}

function statusClass(status: string) {
  if (status === "With L&D") return "withld";
  if (status === "Ready to review") return "review";
  if (status === "Draft") return "draft";
  if (status === "Added") return "added";
  return "";
}

function actionLabel(status: string) {
  if (status === "Ready to review") return "Review";
  if (status === "Draft") return "Continue draft";
  return "View";
}

function metaLine(row: LeadRequestRow) {
  const parts = [
    row.kind === "job_role" ? "Job role" : "Technology",
    row.source.includes("ld") ? "Requested from L&D" : "Drafted by you",
  ];
  if (row.kind === "job_role") {
    const band = [row.family, row.level].filter(Boolean).join(" · ");
    if (band) parts.push(band);
    else if (row.category) parts.push(row.category);
  } else if (row.group || row.category) {
    parts.push(row.group || row.category);
  }
  parts.push(formatUpdated(row.updatedAt));
  return parts.join(" · ");
}

function formatUpdated(iso: string) {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return "Recently";
  const now = Date.now();
  const diff = now - date.getTime();
  const days = Math.floor(diff / 86400000);
  if (days === 0) return "Updated today";
  if (days === 1) return "Updated yesterday";
  if (days < 7) return `Updated ${days} days ago`;
  return `Updated ${date.toLocaleDateString()}`;
}

export function LeadRequestsPage() {
  useTitle("Requests");
  const [params, setParams] = useSearchParams();
  const [items, setItems] = useState<LeadRequestRow[]>([]);
  const [open, setOpen] = useState(0);
  const [typeFilter, setTypeFilter] = useState<TypeFilter>("all");
  const [statusFilter, setStatusFilter] = useState("all");
  const [searchDraft, setSearchDraft] = useState("");
  const [search, setSearch] = useState("");
  const [flow, setFlow] = useState<FlowKey | null>(null);
  const [detail, setDetail] = useState<LeadRequestRow | null>(null);
  const [toast, setToast] = useState<{ text: string } | null>(null);
  const [pending, setPending] = useState(false);

  const reload = useCallback(() => {
    const kind = typeFilter === "role" ? "job" : typeFilter === "tech" ? "tech" : "all";
    void getLeadRequests({ kind, status: statusFilter, q: search })
      .then((body) => {
        setItems(body.items);
        setOpen(body.open);
        window.dispatchEvent(new Event("skillhorizon-lead-nav"));
      })
      .catch(() => setItems([]));
  }, [search, statusFilter, typeFilter]);

  useEffect(() => { reload(); }, [reload]);

  useEffect(() => {
    const handle = window.setTimeout(() => setSearch(searchDraft.trim()), 280);
    return () => window.clearTimeout(handle);
  }, [searchDraft]);

  useEffect(() => {
    const key = params.get("flow") as FlowKey | null;
    if (key === "role-self" || key === "role-ld" || key === "tech-self" || key === "tech-ld") {
      setFlow(key);
      params.delete("flow");
      setParams(params, { replace: true });
    }
  }, [params, setParams]);

  const visible = useMemo(() => items, [items]);

  function closeDrawer() {
    setFlow(null);
    setDetail(null);
  }

  function openDetail(row: LeadRequestRow) {
    if (row.status === "Draft") {
      setFlow(row.kind === "job_role" ? "role-self" : "tech-self");
      setDetail(row);
      return;
    }
    setDetail(row);
    setFlow(null);
  }

  function showToast(text: string) {
    setToast({ text });
    window.setTimeout(() => setToast(null), 6000);
  }

  return (
    <section className="cl-wrap" data-screen="requests">
      <header className="cl-req-lhead" style={{ marginBottom: 24, alignItems: "flex-start" }}>
        <div>
          <h1 className="cl-title" style={{ margin: 0 }}>Requests</h1>
          <p className="cl-sub">Add a new job role or technology to your practice — draft it yourself or ask L&amp;D to create it.</p>
        </div>
      </header>

      <div className="cl-req-create">
        <article className="cl-card cl-req-ccard">
          <h2>New job role</h2>
          <p>Create a new role or seniority level for your competency.</p>
          <div className="cl-hero-actions">
            <Link className="cl-btn-primary" to="/workspace/competency-roles?create=role">Draft myself</Link>
            <button type="button" className="cl-btn-ghost" onClick={() => { setDetail(null); setFlow("role-ld"); }}>Ask L&amp;D to draft</button>
          </div>
        </article>
        <article className="cl-card cl-req-ccard">
          <h2>New technology or tool</h2>
          <p>Add a new platform, framework, or tool to the skill taxonomy.</p>
          <div className="cl-hero-actions">
            <button type="button" className="cl-btn-primary" onClick={() => { setDetail(null); setFlow("tech-self"); }}>Add myself</button>
            <button type="button" className="cl-btn-ghost" onClick={() => { setDetail(null); setFlow("tech-ld"); }}>Ask L&amp;D to add</button>
          </div>
        </article>
      </div>

      <div className="cl-req-lhead">
        <h2>Your requests <span>{items.length} total · {open} open</span></h2>
        <div className="cl-req-filters">
          <div className="cl-req-seg" role="group" aria-label="Filter by type">
            {(["all", "role", "tech"] as const).map((value) => (
              <button
                key={value}
                type="button"
                aria-pressed={typeFilter === value}
                onClick={() => setTypeFilter(value)}
              >
                {value === "all" ? "All" : value === "role" ? "Job roles" : "Technologies"}
              </button>
            ))}
          </div>
          <select className="table-field" value={statusFilter} aria-label="Filter by status" onChange={(e) => setStatusFilter(e.target.value)}>
            <option value="all">All statuses</option>
            <option value="open">Open</option>
            <option value="draft">Draft</option>
            <option value="completed">Completed</option>
          </select>
          <div className="cl-req-search">
            <svg viewBox="0 0 16 16" fill="none" aria-hidden="true"><circle cx="7" cy="7" r="4.5" stroke="currentColor" strokeWidth="1.5" /><path d="M10.5 10.5L14 14" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" /></svg>
            <input type="search" placeholder="Search requests" aria-label="Search requests" value={searchDraft} onChange={(e) => setSearchDraft(e.target.value)} />
          </div>
        </div>
      </div>

      <section className="cl-card cl-req-list" aria-label="Your requests">
        {visible.length === 0 ? <p className="cl-req-empty">No requests match these filters.</p> : null}
        {visible.map((row) => (
          <button key={row.id} type="button" className="cl-req-row" onClick={() => openDetail(row)}>
            <div>
              <strong>{row.title}</strong>
              <p className="cl-req-meta">{metaLine(row)}</p>
            </div>
            <span className={`cl-req-st ${statusClass(row.status)}`}>{row.status}</span>
            <span className="cl-req-link">{actionLabel(row.status)} →</span>
          </button>
        ))}
      </section>

      <RequestDrawer
        flow={flow}
        detail={detail}
        pending={pending}
        onClose={closeDrawer}
        onSaved={() => { closeDrawer(); reload(); }}
        showToast={showToast}
        setPending={setPending}
      />

      <DetailDrawer
        row={detail && !flow ? detail : null}
        pending={pending}
        onClose={() => setDetail(null)}
        onAction={async (status) => {
          setPending(true);
          try {
            await updateLeadCatalogRequest(detail!.id, status);
            showToast(detail!.title + (status === "added" ? " approved and added to your practice." : " sent back to L&D."));
            setDetail(null);
            reload();
          } catch (error: unknown) {
            showToast(error instanceof Error ? error.message : "That change was refused.");
          } finally {
            setPending(false);
          }
        }}
      />

      {toast ? (
        <div className="cl-req-toast" role="status">
          <span>{toast.text}</span>
          <button type="button" onClick={() => setToast(null)}>Dismiss</button>
        </div>
      ) : null}
    </section>
  );
}

function RequestDrawer({
  flow,
  detail,
  pending,
  onClose,
  onSaved,
  showToast,
  setPending,
}: {
  flow: FlowKey | null;
  detail: LeadRequestRow | null;
  pending: boolean;
  onClose: () => void;
  onSaved: () => void;
  showToast: (text: string) => void;
  setPending: (value: boolean) => void;
}) {
  const open = Boolean(flow);
  const [title, setTitle] = useState("");
  const [family, setFamily] = useState("");
  const [level, setLevel] = useState("");
  const [track, setTrack] = useState("");
  const [group, setGroup] = useState("");
  const [brief, setBrief] = useState("");
  const [roles, setRoles] = useState("");
  const [skills, setSkills] = useState<SkillRow[]>([{ skill: "", level: "L3" }, { skill: "", level: "L3" }]);
  const [errors, setErrors] = useState<Record<string, string>>({});

  useEffect(() => {
    if (!flow) return;
    setTitle(detail?.title ?? "");
    setFamily(detail?.family ?? "");
    setLevel(detail?.level ?? "");
    setTrack(detail?.track ?? "");
    setGroup(detail?.group ?? "");
    setBrief(detail?.brief ?? "");
    setRoles(detail?.roles ?? "");
    setSkills(
      detail?.skills?.length
        ? detail.skills.map((row) => ({ skill: row.name, level: `L${row.targetLevel}` }))
        : [{ skill: "", level: "L3" }, { skill: "", level: "L3" }],
    );
    setErrors({});
  }, [detail, flow]);

  useEffect(() => {
    function onKey(event: KeyboardEvent) {
      if (event.key === "Escape" && open) onClose();
    }
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose, open]);

  const copy = flow ? FLOW_COPY[flow] : null;

  async function submit(asDraft: boolean) {
    if (!flow) return;
    const nextErrors: Record<string, string> = {};
    if (!title.trim()) nextErrors.title = "Enter a title.";
    if (isRoleFlow(flow)) {
      if (!family) nextErrors.family = "Choose a role family.";
      if (!level) nextErrors.level = "Choose a seniority.";
    }
    if (isTechFlow(flow) && !group) nextErrors.group = "Choose a skill group.";
    if ((flow === "role-ld" || flow === "tech-ld") && !brief.trim()) nextErrors.brief = "Add a short brief for L&D.";
  const skillPayload = skills.filter((row) => row.skill.trim()).map((row) => ({
    name: row.skill.trim(),
    targetLevel: Number.parseInt(row.level.replace(/\D/g, ""), 10) || 3,
  }));
    if (flow === "role-self" && !asDraft && skillPayload.length === 0) nextErrors.skills = "Add at least one skill before submitting.";
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0) return;

    setPending(true);
    try {
      await createLeadCatalogRequest({
        flow,
        title: title.trim(),
        family: family || undefined,
        level: level || undefined,
        track: track || undefined,
        group: group || undefined,
        brief: brief || undefined,
        roles: roles || undefined,
        draft: asDraft,
        skills: skillPayload.length ? skillPayload : undefined,
      });
      const message = flow === "role-self"
        ? `${title.trim()}${asDraft ? " saved as a draft." : " submitted and added to your practice."}`
        : flow === "tech-self"
          ? `${title.trim()} added to the skill taxonomy.`
          : `Request for ${title.trim()} sent to L&D.`;
      showToast(message);
      onSaved();
    } catch (error: unknown) {
      showToast(error instanceof Error ? error.message : "That request was refused.");
    } finally {
      setPending(false);
    }
  }

  const shell = (
    <div className={`cl-req-drawer${open ? " on" : ""}`} aria-hidden={!open}>
      <button type="button" className="cl-req-scrim" aria-label="Close" onClick={onClose} />
    </div>
  );

  if (!flow || !copy) {
    return shell;
  }

  return (
    <div className={`cl-req-drawer${open ? " on" : ""}`} aria-hidden={!open}>
      <button type="button" className="cl-req-scrim" aria-label="Close" onClick={onClose} />
      <aside className="cl-req-panel" role="dialog" aria-modal="true" aria-labelledby="req-drawer-title">
          <header className="cl-req-dhead">
            <button type="button" className="cl-req-dclose" aria-label="Close" onClick={onClose}>×</button>
            <p className="cl-eyebrow">{copy.eyebrow}</p>
            <h2 id="req-drawer-title">{detail ? "Continue draft" : copy.title}</h2>
            {copy.sub ? <p className="cl-sub">{copy.sub}</p> : null}
          </header>
          <div className="cl-req-dbody">
            {isRoleFlow(flow) ? (
              <>
                <div className="cl-req-fld">
                  <label htmlFor="req-title">Role title</label>
                  <input id="req-title" value={title} onChange={(e) => setTitle(e.target.value)} placeholder="e.g. Lead Analytics Engineer" />
                  {errors.title ? <p className="cl-req-ferr">{errors.title}</p> : null}
                </div>
                <div className="cl-req-two">
                  <div className="cl-req-fld">
                    <label htmlFor="req-family">Role family</label>
                    <select id="req-family" value={family} onChange={(e) => setFamily(e.target.value)}>
                      <option value="">Choose a family</option>
                      {FAMILIES.map((row) => <option key={row} value={row}>{row}</option>)}
                    </select>
                    {errors.family ? <p className="cl-req-ferr">{errors.family}</p> : null}
                  </div>
                  <div className="cl-req-fld">
                    <label htmlFor="req-level">Seniority</label>
                    <select id="req-level" value={level} onChange={(e) => setLevel(e.target.value)}>
                      <option value="">Choose a seniority</option>
                      {LEVELS.map((row) => <option key={row} value={row}>{row}</option>)}
                    </select>
                    {errors.level ? <p className="cl-req-ferr">{errors.level}</p> : null}
                  </div>
                </div>
                <div className="cl-req-fld">
                  <label htmlFor="req-track">Track or focus <span>(optional)</span></label>
                  <input id="req-track" value={track} onChange={(e) => setTrack(e.target.value)} placeholder="e.g. dbt" />
                </div>
                {flow === "role-ld" ? (
                  <div className="cl-req-fld">
                    <label htmlFor="req-brief">Short brief for L&amp;D</label>
                    <textarea id="req-brief" value={brief} onChange={(e) => setBrief(e.target.value)} placeholder="Why is this role needed?" />
                    {errors.brief ? <p className="cl-req-ferr">{errors.brief}</p> : null}
                  </div>
                ) : (
                  <>
                    <p style={{ fontSize: 13, fontWeight: 600, margin: "0 0 8px" }}>Skills &amp; target benchmarks</p>
                    {skills.map((row, index) => (
                      <div key={index} className="cl-req-skrow">
                        <input value={row.skill} placeholder="Skill name" aria-label="Skill name" onChange={(e) => setSkills((list) => list.map((item, i) => i === index ? { ...item, skill: e.target.value } : item))} />
                        <select value={row.level} aria-label="Target benchmark" onChange={(e) => setSkills((list) => list.map((item, i) => i === index ? { ...item, level: e.target.value } : item))}>
                          {BENCH.map(([code, name]) => <option key={code} value={code}>{code} · {name}</option>)}
                        </select>
                        <button type="button" className="cl-btn-ghost" aria-label="Remove skill" onClick={() => setSkills((list) => list.filter((_, i) => i !== index))}>×</button>
                      </div>
                    ))}
                    <button type="button" className="cl-req-link" onClick={() => setSkills((list) => [...list, { skill: "", level: "L3" }])}>+ Add skill</button>
                    {errors.skills ? <p className="cl-req-ferr">{errors.skills}</p> : null}
                  </>
                )}
              </>
            ) : (
              <>
                <div className="cl-req-fld">
                  <label htmlFor="req-name">Technology or tool name</label>
                  <input id="req-name" value={title} onChange={(e) => setTitle(e.target.value)} placeholder="e.g. Apache Iceberg" />
                  {errors.title ? <p className="cl-req-ferr">{errors.title}</p> : null}
                </div>
                <div className="cl-req-fld">
                  <label htmlFor="req-group">Skill group</label>
                  <select id="req-group" value={group} onChange={(e) => setGroup(e.target.value)}>
                    <option value="">Choose a skill group</option>
                    {GROUPS.map((row) => <option key={row} value={row}>{row}</option>)}
                  </select>
                  {errors.group ? <p className="cl-req-ferr">{errors.group}</p> : null}
                </div>
                {flow === "tech-self" ? (
                  <>
                    <div className="cl-req-fld">
                      <label htmlFor="req-desc">Short description</label>
                      <textarea id="req-desc" value={brief} onChange={(e) => setBrief(e.target.value)} placeholder="What is it, and what is it used for?" />
                    </div>
                    <div className="cl-req-fld">
                      <label htmlFor="req-roles">Roles that use it <span>(optional)</span></label>
                      <input id="req-roles" value={roles} onChange={(e) => setRoles(e.target.value)} placeholder="e.g. Lead Data Engineer" />
                    </div>
                  </>
                ) : (
                  <div className="cl-req-fld">
                    <label htmlFor="req-brief-tech">Why your practice needs it</label>
                    <textarea id="req-brief-tech" value={brief} onChange={(e) => setBrief(e.target.value)} placeholder="Context for L&D" />
                    {errors.brief ? <p className="cl-req-ferr">{errors.brief}</p> : null}
                  </div>
                )}
              </>
            )}
          </div>
          <footer className="cl-req-dfoot">
            <button type="button" className="cl-btn-ghost left" onClick={onClose}>Cancel</button>
            {flow === "role-self" ? (
              <>
                <button type="button" className="cl-btn-ghost" disabled={pending} onClick={() => void submit(true)}>Save draft</button>
                <button type="button" className="cl-btn-primary" disabled={pending} onClick={() => void submit(false)}>Submit role</button>
              </>
            ) : (
              <button type="button" className="cl-btn-primary" disabled={pending} onClick={() => void submit(false)}>
                {flow === "role-ld" ? "Send to L&D" : flow === "tech-ld" ? "Send to L&D" : "Add to taxonomy"}
              </button>
            )}
          </footer>
        </aside>
    </div>
  );
}

function DetailDrawer({
  row,
  pending,
  onClose,
  onAction,
}: {
  row: LeadRequestRow | null;
  pending: boolean;
  onClose: () => void;
  onAction: (status: string) => Promise<void>;
}) {
  const open = Boolean(row);
  useEffect(() => {
    function onKey(event: KeyboardEvent) {
      if (event.key === "Escape" && open) onClose();
    }
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose, open]);

  if (!row) return null;

  const rows: [string, string][] = [
    ["Type", row.kind === "job_role" ? "Job role" : "Technology or tool"],
    ["Started by", row.source.includes("ld") ? "Requested from L&D" : "Drafted by you"],
  ];
  if (row.kind === "job_role") {
    if (row.family) rows.push(["Role family", row.family]);
    if (row.level) rows.push(["Seniority", row.level]);
    if (row.track) rows.push(["Track or focus", row.track]);
  } else {
    if (row.group) rows.push(["Skill group", row.group]);
    if (row.roles) rows.push(["Roles that use it", row.roles]);
  }
  rows.push(["Status", row.status]);
  rows.push(["Last update", formatUpdated(row.updatedAt)]);

  const isCatalog = row.source === "lead_draft" || row.source === "lead_requested_ld";

  return (
    <div className={`cl-req-drawer${open ? " on" : ""}`}>
      <button type="button" className="cl-req-scrim" aria-label="Close" onClick={onClose} />
      <aside className="cl-req-panel" role="dialog" aria-modal="true" aria-labelledby="req-detail-title">
        <header className="cl-req-dhead">
          <button type="button" className="cl-req-dclose" aria-label="Close" onClick={onClose}>×</button>
          <p className="cl-eyebrow">{(row.kind === "job_role" ? "JOB ROLE" : "TECHNOLOGY") + " REQUEST"}</p>
          <h2 id="req-detail-title">{row.title}</h2>
        </header>
        <div className="cl-req-dbody">
          <dl className="cl-req-kv">
            {rows.map(([label, value]) => (
              <div key={label} style={{ display: "contents" }}>
                <dt>{label}</dt>
                <dd>{value}</dd>
              </div>
            ))}
          </dl>
          {row.brief ? (
            <div className="cl-req-note">
              <b>{row.source.includes("ld") ? "REQUEST BRIEF" : "DESCRIPTION"}</b>
              {row.brief}
            </div>
          ) : null}
          {row.note ? (
            <div className="cl-req-note">
              <b>NOTE FROM L&amp;D</b>
              {row.note}
            </div>
          ) : null}
          {row.skills && row.skills.length > 0 ? (
            <>
              <p style={{ fontSize: 13, fontWeight: 600, margin: "0 0 8px" }}>Skills &amp; target benchmarks</p>
              <table className="cl-table">
                <tbody>
                  {row.skills.map((skill) => (
                    <tr key={skill.name}>
                      <td>{skill.name}</td>
                      <td style={{ textAlign: "right" }}>
                        <SkillDots level={skill.targetLevel} />
                        {" "}L{skill.targetLevel}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </>
          ) : null}
        </div>
        <footer className="cl-req-dfoot">
          {row.status === "Ready to review" && isCatalog ? (
            <>
              <button type="button" className="cl-btn-ghost left" disabled={pending} onClick={() => void onAction("with_ld")}>Send back to L&amp;D</button>
              <button type="button" className="cl-btn-primary" disabled={pending} onClick={() => void onAction("added")}>Approve &amp; add</button>
            </>
          ) : row.status === "Ready to review" ? (
            <Link className="cl-btn-primary" to="/workspace/approval-queue">Open approval queue</Link>
          ) : (
            <button type="button" className="cl-btn-ghost" onClick={onClose}>Close</button>
          )}
        </footer>
      </aside>
    </div>
  );
}

const FLOW_COPY: Record<FlowKey, { eyebrow: string; title: string; sub: string }> = {
  "role-self": {
    eyebrow: "NEW JOB ROLE · DRAFT MYSELF",
    title: "Draft a new job role",
    sub: "Save it as a draft, or submit it to add it to your practice.",
  },
  "role-ld": {
    eyebrow: "NEW JOB ROLE · ASK L&D TO DRAFT",
    title: "Ask L&D to draft a job role",
    sub: "L&D will draft the role and skills, then send it back for your review.",
  },
  "tech-self": {
    eyebrow: "NEW TECHNOLOGY OR TOOL · ADD MYSELF",
    title: "Add a technology or tool",
    sub: "It will be added to the skill taxonomy for your practice.",
  },
  "tech-ld": {
    eyebrow: "NEW TECHNOLOGY OR TOOL · ASK L&D TO ADD",
    title: "Ask L&D to add a technology",
    sub: "L&D will review the request and add it to the skill taxonomy.",
  },
};