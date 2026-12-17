import { Link } from "react-router-dom";
import { EmployeeScreenShell } from "./employee-screen-shell";
import { useTitle } from "../ui";

export function EmployeePlaceholderPage({ title, detail }: { title: string; detail: string }) {
  useTitle(title);
  return (
    <EmployeeScreenShell>
      <div className="employee-placeholder">
        <h1>{title}</h1>
        <p>{detail}</p>
        <Link className="employee-screen-btn-primary" to="/workspace/skills">
          Back to My skills
        </Link>
      </div>
    </EmployeeScreenShell>
  );
}