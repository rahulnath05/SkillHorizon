import { useEffect, useRef, useState, type FormEvent } from "react";
import { useNavigate } from "react-router-dom";
import {
  approveEmployeeRoleMapping,
  getEmployeeRoleMappingPending,
  rejectEmployeeRoleMapping,
  type RoleMappingPendingAssignment,
} from "../api";

const REJECT_MIN = 10;

function formatProposed(iso: string) {
  const at = new Date(iso);
  if (Number.isNaN(at.getTime())) return iso;
  return at.toLocaleDateString("en-IN", { day: "numeric", month: "short", year: "numeric" });
}

function roleLine(pending: RoleMappingPendingAssignment) {
  const bits = [pending.roleName, pending.level];
  if (pending.track) bits.push(pending.track);
  return bits.join(" · ");
}

export function RoleAssignmentPendingCard({ onResolved }: { onResolved: () => void }) {
  const navigate = useNavigate();
  const [pending, setPending] = useState<RoleMappingPendingAssignment | null>(null);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [problem, setProblem] = useState<string | null>(null);
  const [rejectOpen, setRejectOpen] = useState(false);
  const [rejectReason, setRejectReason] = useState("");
  const rejectRef = useRef<HTMLDialogElement>(null);

  const load = () => {
    setLoading(true);
    void getEmployeeRoleMappingPending()
      .then((row) => {
        setPending(row);
        setProblem(null);
      })
      .catch((error: unknown) => {
        setProblem(error instanceof Error ? error.message : "The role proposal could not be loaded.");
        setPending(null);
      })
      .finally(() => setLoading(false));
  };

  useEffect(() => {
    load();
  }, []);

  useEffect(() => {
    if (window.location.hash !== "#role-proposal" || loading || !pending) return;
    document.getElementById("role-proposal")?.scrollIntoView({ behavior: "smooth", block: "start" });
  }, [loading, pending]);

  useEffect(() => {
    const dialog = rejectRef.current;
    if (!dialog) return;
    if (rejectOpen) {
      if (!dialog.open) dialog.showModal();
    } else if (dialog.open) {
      dialog.close();
    }
  }, [rejectOpen]);

  if (loading || !pending) return null;

  async function approve() {
    setBusy(true);
    setProblem(null);
    try {
      await approveEmployeeRoleMapping(pending!.assignmentId);
      setPending(null);
      onResolved();
      navigate("/workspace/assessments");
    } catch (error: unknown) {
      setProblem(error instanceof Error ? error.message : "Approval did not succeed.");
    } finally {
      setBusy(false);
    }
  }

  async function submitReject(event: FormEvent) {
    event.preventDefault();
    const reason = rejectReason.trim();
    if (reason.length < REJECT_MIN) {
      setProblem(`Add at least ${REJECT_MIN} characters explaining why you are rejecting.`);
      return;
    }
    setBusy(true);
    setProblem(null);
    try {
      await rejectEmployeeRoleMapping(pending!.assignmentId, reason);
      setRejectOpen(false);
      setRejectReason("");
      setPending(null);
      onResolved();
    } catch (error: unknown) {
      setProblem(error instanceof Error ? error.message : "Your response could not be saved.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <>
      <article className="emp-role-card" id="role-proposal" aria-labelledby="emp-role-card-title">
        <h2 id="emp-role-card-title">Incoming assigned role</h2>
        <p className="emp-role-lede">
          <strong>{pending.managerDisplayName}</strong> assigned <strong>{roleLine(pending)}</strong> on{" "}
          {formatProposed(pending.proposedAt)}.
        </p>
        {pending.managerComment ? (
          <div className="emp-role-comment">
            <span className="emp-role-comment-lbl">Manager comment</span>
            <p>{pending.managerComment}</p>
          </div>
        ) : null}
        {problem && !rejectOpen ? (
          <p className="emp-role-alert" role="alert">
            {problem}
          </p>
        ) : null}
        <span className="emp-role-note">Approve to make this role official and start your role assessments.</span>
        <div className="emp-role-actions">
          <button type="button" className="employee-screen-btn-primary" disabled={busy} onClick={() => void approve()}>
            Approve
          </button>
          <button type="button" className="emp-role-decline" disabled={busy} onClick={() => setRejectOpen(true)}>
            Reject
          </button>
        </div>
      </article>

      <dialog
        ref={rejectRef}
        className="emp-role-dialog"
        onClose={() => {
          setRejectOpen(false);
          setRejectReason("");
        }}
      >
        <form onSubmit={(event) => void submitReject(event)}>
          <h2>Reject assigned role</h2>
          <p>
            {roleLine(pending)} — your manager will see your reason.
          </p>
          <label>
            Reason <span className="emp-role-req">(at least {REJECT_MIN} characters)</span>
            <textarea
              value={rejectReason}
              onChange={(event) => setRejectReason(event.target.value)}
              rows={4}
              required
              minLength={REJECT_MIN}
              disabled={busy}
            />
          </label>
          {problem && rejectOpen ? (
            <p className="emp-role-alert" role="alert">
              {problem}
            </p>
          ) : null}
          <div className="emp-role-dialog-actions">
            <button type="submit" className="employee-screen-btn-primary" disabled={busy}>
              Reject role
            </button>
            <button type="button" className="emp-role-decline" disabled={busy} onClick={() => setRejectOpen(false)}>
              Cancel
            </button>
          </div>
        </form>
      </dialog>
    </>
  );
}
