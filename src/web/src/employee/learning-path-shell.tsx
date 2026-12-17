import type { ReactNode } from "react";
import { NavLink } from "react-router-dom";
import "./employee-learning-path.css";

export function LearningPathShell({ children }: { children: ReactNode }) {
  return (
    <div className="emp-lp">
      <aside className="emp-lp-side" aria-label="Employee navigation">
        <div className="emp-lp-brand">SkillHorizon</div>
        <NavLink className="emp-lp-nav" to="/workspace/learning-path" aria-current="page">
          My learning path
        </NavLink>
      </aside>
      <main className="emp-lp-main">
        <div className="emp-lp-wrap">{children}</div>
      </main>
    </div>
  );
}