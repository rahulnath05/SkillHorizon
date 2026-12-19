import { useCallback, useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { PageHead } from "./frame";
import { decideJobRoleVariant, getJobRole, getJobRoles, type JobRoleListItem } from "./api";

function statusLabel(status: string): string {
  const map: Record<string, string> = {
    Submitted: "In review",
    in_review: "In review",
    changes_requested: "Changes requested",
    approved: "Approved",
    active: "Active",
    draft: "Draft",
    Draft: "Draft",
    scheduled: "Scheduled",
    retired: "Retired",
  };
  return map[status] ?? status;
}

type ReviewRow = {
  roleId: string;
  roleName: string;
  code: string;
  variantId: string;
  competency: string;
  version: number;
};

function flattenInReview(items: JobRoleListItem[]): ReviewRow[] {
  return items.flatMap((item) =>
    item.variants
      .filter((variant) => statusLabel(variant.status) === "In review")
      .map((variant) => ({
        roleId: item.id,
        roleName: item.name,
        code: item.code,
        variantId: variant.id,
        competency: variant.competency,
        version: variant.version,
      })),
  );
}

export function JobRoleReviewQueue({
  compact = false,
  onError,
  onCount,
}: {
  compact?: boolean;
  onError?: (message: string | null) => void;
  onCount?: (count: number) => void;
}) {
  const [rows, setRows] = useState<ReviewRow[]>([]);
  const [pending, setPending] = useState(false);
  const [changesFor, setChangesFor] = useState<ReviewRow | null>(null);
  const [comment, setComment] = useState("");
  const [loading, setLoading] = useState(true);

  const load = useCallback(async () => {
    const list = await getJobRoles("In review");
    const next = flattenInReview(list.items);
    setRows(next);
    onCount?.(next.length);
  }, [onCount]);

  useEffect(() => {
    let live = true;
    setLoading(true);
    void load()
      .catch((error: unknown) => {
        if (live) onError?.(error instanceof Error ? error.message : "Job roles in review could not be loaded.");
      })
      .finally(() => {
        if (live) setLoading(false);
      });
    return () => {
      live = false;
    };
  }, [load, onError]);

  async function decide(row: ReviewRow, decision: string, note: string) {
    setPending(true);
    onError?.(null);
    try {
      await decideJobRoleVariant(row.variantId, decision, note);
      await load();
      window.dispatchEvent(new Event("skillhorizon-practice"));
      setChangesFor(null);
      setComment("");
    } catch (error: unknown) {
      onError?.(error instanceof Error ? error.message : "That decision was not accepted.");
    } finally {
      setPending(false);
    }
  }

  if (loading) return <p className="empty-note">Loading job roles awaiting review…</p>;
  if (rows.length === 0) {
    return compact ? null : (
      <p className="empty-note">No job role variants are in review for your competencies right now.</p>
    );
  }

  const shown = compact ? rows.slice(0, 5) : rows;

  return (
    <section className={`jr-lead-queue${compact ? " is-compact" : ""}`} aria-labelledby="jr-lead-queue-title">
      <header className="jr-lead-queue-head">
        <div>
          <p className="eyebrow">Job role catalogue</p>
          <h2 id="jr-lead-queue-title">Variants L&amp;D sent for your review</h2>
          {!compact ? (
            <p className="lede">Approve a competency variant or request changes. L&amp;D activates approved variants from the activation centre.</p>
          ) : null}
        </div>
        {compact && rows.length > shown.length ? (
          <Link className="outline-btn" to="/workspace/roles">View all {rows.length}</Link>
        ) : null}
      </header>
      <ul className="jr-lead-queue-list">
        {shown.map((row) => (
          <li key={row.variantId} className="jr-lead-queue-row">
            <div className="jr-lead-queue-main">
              <strong>{row.roleName}</strong>
              <span className="jr-lead-queue-meta">
                {row.code} · {row.competency} · v{row.version}
              </span>
            </div>
            <div className="jr-lead-queue-actions">
              <OpenRoleButton roleId={row.roleId} onError={onError} />
              <button
                type="button"
                className="fill-btn"
                disabled={pending}
                onClick={() => void decide(row, "approve", "")}
              >
                Approve
              </button>
              <button
                type="button"
                className="outline-btn"
                disabled={pending}
                onClick={() => {
                  setChangesFor(row);
                  setComment("");
                }}
              >
                Request changes
              </button>
            </div>
          </li>
        ))}
      </ul>
      {changesFor ? (
        <div className="ld-backdrop" role="presentation">
          <label className="ld-sheet jr-lead-queue-sheet">
            <header>
              <h2>Request changes</h2>
            </header>
            <span className="jr-lead-queue-meta">
              {changesFor.roleName} · {changesFor.competency}
            </span>
            <textarea
              aria-label="Comment for L&D"
              placeholder="What should change before you can approve?"
              value={comment}
              onChange={(event) => setComment(event.target.value)}
              rows={4}
            />
            <div className="dialog-actions">
              <button type="button" className="outline-btn" disabled={pending} onClick={() => setChangesFor(null)}>
                Cancel
              </button>
              <button
                type="button"
                className="fill-btn"
                disabled={pending || !comment.trim()}
                onClick={() => void decide(changesFor, "changes_requested", comment.trim())}
              >
                Send to L&amp;D
              </button>
            </div>
          </label>
        </div>
      ) : null}
    </section>
  );
}

function OpenRoleButton({ roleId, onError }: { roleId: string; onError?: (message: string | null) => void }) {
  const [open, setOpen] = useState(false);
  const [detail, setDetail] = useState<Awaited<ReturnType<typeof getJobRole>> | null>(null);
  useEffect(() => {
    if (!open) return;
    let live = true;
    void getJobRole(roleId)
      .then((next) => {
        if (live) setDetail(next);
      })
      .catch((error: unknown) => {
        if (live) onError?.(error instanceof Error ? error.message : "That role could not be opened.");
        setOpen(false);
      });
    return () => {
      live = false;
    };
  }, [open, roleId, onError]);
  return (
    <>
      <button type="button" className="outline-btn" onClick={() => setOpen(true)}>
        View
      </button>
      {open && detail ? (
        <div className="ld-backdrop" role="presentation" onClick={() => setOpen(false)}>
          <div
            className="ld-sheet jr-lead-queue-sheet"
            role="dialog"
            aria-modal="true"
            onClick={(event) => event.stopPropagation()}
          >
            <header>
              <h2>{detail.name}</h2>
              <button type="button" className="close-x" aria-label="Close" onClick={() => setOpen(false)}>
                ×
              </button>
            </header>
            <p className="jr-lead-queue-meta">
              {detail.code} · v{detail.version} · {detail.status}
            </p>
            <p>{detail.summary || "—"}</p>
            <p className="jr-lead-queue-meta">{detail.roleSkills.length} skills · {detail.variants.length} competency variants</p>
            <ul className="jr-lead-queue-skills">
              {detail.roleSkills.slice(0, 12).map((skill) => (
                <li key={skill.skillId}>
                  {skill.name} <span className="jr-lead-queue-meta">({skill.skillId})</span>
                </li>
              ))}
              {detail.roleSkills.length > 12 ? <li className="jr-lead-queue-meta">+{detail.roleSkills.length - 12} more</li> : null}
            </ul>
            <div className="dialog-actions">
              <button type="button" className="outline-btn" onClick={() => setOpen(false)}>
                Close
              </button>
            </div>
          </div>
        </div>
      ) : null}
    </>
  );
}

export function LeadJobRolesPage() {
  const [problem, setProblem] = useState<string | null>(null);
  return (
    <section data-screen="roles">
      <PageHead
        eyebrow="Competency lead workspace"
        title="Job roles in review"
        lede="L&D submits competency variants for your approval. Request changes or approve; activation stays with L&D."
      />
      {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}
      <JobRoleReviewQueue onError={setProblem} />
    </section>
  );
}