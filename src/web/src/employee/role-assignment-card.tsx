import { useState } from "react";
import {
  approveEmployeeRoleAssignment,
  rejectEmployeeRoleAssignment,
  type EmployeeRoleAssignmentPending,
} from "../api";
import { formatAsOf } from "../ui";

type Props = {
  assignment: EmployeeRoleAssignmentPending;
  onResolved: () => void;
  onError: (message: string) => void;
};

export function RoleAssignmentCard({ assignment, onResolved, onError }: Props) {
  const [rejecting, setRejecting] = useState(false);
  const [reason, setReason] = useState("");
  const [busy, setBusy] = useState(false);
  const label = [assignment.roleName, assignment.level, assignment.track].filter(Boolean).join(" · ");

  async function approve() {
    setBusy(true);
    try {
      await approveEmployeeRoleAssignment(assignment.assignmentId);
      onResolved();
    } catch (error) {
      onError(error instanceof Error ? error.message : "Your response could not be saved.");
    } finally {
      setBusy(false);
    }
  }

  async function reject(event: React.FormEvent) {
    event.preventDefault();
    const trimmed = reason.trim();
    if (!trimmed) {
      onError("Say why this role does not fit before you reject it.");
      return;
    }
    setBusy(true);
    try {
      await rejectEmployeeRoleAssignment(assignment.assignmentId, trimmed);
      onResolved();
    } catch (error) {
      onError(error instanceof Error ? error.message : "Your response could not be saved.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <article className="act-card" role="status" data-testid="role-assignment-card">
      <h2>{assignment.isReassignment ? "Review your updated role" : "Review your proposed role"}</h2>
      <p>
        Your manager proposed <strong>{label}</strong>
        {assignment.proposedAt ? <> · sent {formatAsOf(assignment.proposedAt)}</> : null}
      </p>
      {assignment.managerComment ? <p className="card-note">{assignment.managerComment}</p> : null}
      <p className="card-note">Accept to make this your official role for readiness and learning paths. Reject sends your reason back to your manager.</p>
      {!rejecting ? (
        <>
          <button type="button" className="fill-btn" disabled={busy} onClick={() => void approve()}>
            Accept role
          </button>
          <button type="button" className="draft-save" disabled={busy} onClick={() => setRejecting(true)}>
            Reject role
          </button>
        </>
      ) : (
        <form onSubmit={(event) => void reject(event)}>
          <label>
            Reason for rejecting
            <textarea
              required
              value={reason}
              onChange={(event) => setReason(event.target.value)}
              placeholder="What does not fit about this role?"
              rows={3}
            />
          </label>
          <button type="submit" className="fill-btn" disabled={busy}>
            Send rejection
          </button>
          <button
            type="button"
            className="draft-save"
            disabled={busy}
            onClick={() => {
              setRejecting(false);
              setReason("");
            }}
          >
            Cancel
          </button>
        </form>
      )}
    </article>
  );
}