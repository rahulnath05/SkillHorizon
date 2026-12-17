import type { ReactNode } from "react";
import { NavLink } from "react-router-dom";
import "./employee-my-skills.css";

export function EmployeeScreenShell({ children }: { children: ReactNode }) {
  return (
    <div className="employee-screen">
      <aside className="employee-screen-side" aria-label="Employee navigation">
        <div className="employee-screen-brand">SkillHorizon</div>
        <NavLink className="employee-screen-nav" to="/workspace/skills" aria-current="page">
          My skills
        </NavLink>
      </aside>
      <main className="employee-screen-main">
        <div className="employee-screen-wrap">{children}</div>
      </main>
    </div>
  );
}