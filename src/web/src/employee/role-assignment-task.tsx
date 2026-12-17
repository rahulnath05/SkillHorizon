import { useCallback, useEffect, useState } from "react";
import { Link } from "react-router-dom";
import {
  getEmployeeRoleAssignment,
  type EmployeeRoleAssignmentPending,
} from "../api";
import { PageHead } from "../frame";
import { useTitle } from "../ui";
import { RoleAssignmentCard } from "./role-assignment-card";

export function RoleAssignmentTaskPage() {
  const [assignment, setAssignment] = useState<EmployeeRoleAssignmentPending | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  useTitle("Review role proposal");

  const load = useCallback(async () => {
    try {
      setAssignment(await getEmployeeRoleAssignment());
      setProblem(null);
    } catch (error) {
      setProblem(error instanceof Error ? error.message : "This task could not be loaded.");
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  return (
    <section data-screen="task-role-assignment">
      <p className="back-link"><Link to="/workspace/tasks">My tasks</Link></p>
      <PageHead
        eyebrow="Employee · Task"
        title="Review your proposed role"
        lede="Your manager proposed a primary role. Accept to make it official for readiness and paths, or reject with a reason."
      />
      {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}
      {assignment ? (
        <RoleAssignmentCard
          assignment={assignment}
          onResolved={() => {
            setAssignment(null);
            window.dispatchEvent(new Event("skillhorizon-tasks"));
          }}
          onError={(message) => setProblem(message)}
        />
      ) : !problem ? (
        <p className="empty-note">Nothing is waiting for your decision. Return to <Link to="/workspace/dashboard">Dashboard</Link>.</p>
      ) : null}
    </section>
  );
}