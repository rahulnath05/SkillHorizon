import { useCallback, useEffect, useState } from "react";
import { useSearchParams } from "react-router-dom";
import { decideJobRoleVariant, decideLeadApproval, getLeadApprovalQueue, type LeadApprovalFamily, type LeadApprovalRole } from "../api";
import { useTitle } from "../ui";
import { SkillDots } from "./shared";

export function LeadApprovalQueuePage() {
  useTitle("Approval queue");
  const [params] = useSearchParams();
  const [families, setFamilies] = useState<LeadApprovalFamily[]>([]);
  const [pending, setPending] = useState(0);
  const [selected, setSelected] = useState<Set<string>>(new Set());
  const [expanded, setExpanded] = useState<Set<string>>(new Set());
  const [commentFor, setCommentFor] = useState<LeadApprovalRole | null>(null);
  const [comment, setComment] = useState("");
  const [problem, setProblem] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    const body = await getLeadApprovalQueue();
    setFamilies(body.families);
    setPending(body.pending);
    setExpanded(new Set(body.families.slice(0, 1).map((f) => f.familyId)));
    if (params.get("bulk") === "routine") {
      const routine = body.families.flatMap((f) => f.roles.filter((r) => !r.needsJudgement).map((r) => r.variantId));
      setSelected(new Set(routine));
    }
  }, [params]);

  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "Approval queue failed to load."));
  }, [load]);

  const toggle = (id: string) => setSelected((current) => {
    const next = new Set(current);
    if (next.has(id)) next.delete(id); else next.add(id);
    return next;
  });

  async function approve(ids: string[]) {
    if (ids.length === 0) return;
    setBusy(true);
    setProblem(null);
    try {
      await decideLeadApproval(ids, "approve");
      await load();
      setSelected(new Set());
      window.dispatchEvent(new Event("skillhorizon-lead-nav"));
    } catch (error: unknown) {
      setProblem(error instanceof Error ? error.message : "Approve failed.");
    } finally {
      setBusy(false);
    }
  }

  async function askChanges() {
    if (!commentFor || comment.trim().length === 0) {
      setProblem("Add a comment for the competency lead request.");
      return;
    }
    setBusy(true);
    try {
      await decideJobRoleVariant(commentFor.variantId, "changes_requested", comment.trim());
      await load();
      setCommentFor(null);
      setComment("");
      window.dispatchEvent(new Event("skillhorizon-lead-nav"));
    } catch (error: unknown) {
      setProblem(error instanceof Error ? error.message : "Ask for changes failed.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="cl-wrap" data-screen="approval-queue">
      <h1 className="cl-title">Approval queue <small style={{ fontSize: 18, color: "var(--muted,#6f7568)" }}>{pending} pending</small></h1>
      {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}
      {selected.size > 0 ? (
        <div className="cl-bulk">
          <span>{selected.size} roles selected across {families.filter((f) => f.roles.some((r) => selected.has(r.variantId))).length} families</span>
          <span>
            <button type="button" className="cl-btn-ghost" onClick={() => setSelected(new Set())}>Clear</button>{" "}
            <button type="button" className="cl-btn-primary" disabled={busy} onClick={() => void approve([...selected])}>Approve selected ({selected.size})</button>
          </span>
        </div>
      ) : null}
      {families.map((family) => {
        const open = expanded.has(family.familyId);
        const familySelected = family.roles.every((r) => selected.has(r.variantId));
        return (
          <article key={family.familyId} className="cl-family">
            <header className="cl-family-head">
              <label>
                <input type="checkbox" checked={familySelected} onChange={() => {
                  const ids = family.roles.map((r) => r.variantId);
                  setSelected((current) => {
                    const next = new Set(current);
                    if (familySelected) ids.forEach((id) => next.delete(id));
                    else ids.forEach((id) => next.add(id));
                    return next;
                  });
                }} />{" "}
                <strong>{family.name}</strong> <span className="cl-sub">{family.roleCount} roles · {family.peopleAssigned} people assigned</span>
              </label>
              <span>
                <button type="button" className="cl-btn-ghost" disabled={busy} onClick={() => void approve(family.roles.map((r) => r.variantId))}>Approve all ({family.roleCount})</button>{" "}
                <button type="button" className="cl-btn-ghost" onClick={() => setExpanded((s) => {
                  const next = new Set(s);
                  if (open) next.delete(family.familyId); else next.add(family.familyId);
                  return next;
                })}>{open ? "Hide roles" : `View ${family.roleCount} roles`}</button>
              </span>
            </header>
            {open ? family.roles.map((role) => (
              <div key={role.variantId} className="cl-role-row">
                <input type="checkbox" checked={selected.has(role.variantId)} onChange={() => toggle(role.variantId)} />
                <div>
                  <strong>{role.roleTitle}</strong>
                  <p className="cl-sub">{role.levelCode}{role.track ? ` · ${role.track}` : ""} · {role.assigned} assigned</p>
                  <RoleSkills role={role} />
                </div>
                <button type="button" className="cl-btn-ghost" onClick={() => { setCommentFor(role); setComment(""); }}>Ask for changes</button>
                <button type="button" className="cl-btn-primary" disabled={busy} onClick={() => void approve([role.variantId])}>Approve</button>
              </div>
            )) : null}
          </article>
        );
      })}
      {commentFor ? (
        <div className="cl-drawer" role="dialog" aria-modal="true">
          <button type="button" aria-label="Close" style={{ flex: 1, border: 0, background: "transparent" }} onClick={() => setCommentFor(null)} />
          <div className="cl-drawer-panel">
            <h2>Ask for changes</h2>
            <p className="cl-sub">{commentFor.roleTitle}</p>
            <textarea value={comment} onChange={(e) => setComment(e.target.value)} rows={5} style={{ width: "100%" }} />
            <button type="button" className="cl-btn-primary" disabled={busy} onClick={() => void askChanges()}>Send to L&amp;D</button>
          </div>
        </div>
      ) : null}
    </section>
  );
}

function RoleSkills({ role }: { role: LeadApprovalRole }) {
  return (
    <div style={{ display: "flex", flexWrap: "wrap", gap: 8, marginTop: 6 }}>
      {role.skills.map((skill) => (
        <span key={skill.name} className="cl-pill">{skill.name} <SkillDots level={skill.targetLevel} /> L{skill.targetLevel}</span>
      ))}
    </div>
  );
}