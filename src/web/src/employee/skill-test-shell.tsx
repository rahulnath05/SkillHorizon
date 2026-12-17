import type { ReactNode } from "react";
import { NavLink } from "react-router-dom";
import "./employee-skill-test.css";

export function SkillTestShell({ children }: { children: ReactNode }) {
  return (
    <div className="emp-test">
      <aside className="emp-test-side" aria-label="SkillHorizon">
        <div className="emp-test-brand" title="SkillHorizon" aria-label="SkillHorizon">
          SH
        </div>
        <NavLink className="emp-test-nav" to="/workspace/skills" title="My skills" aria-label="My skills">
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M4 6h16M4 12h16M4 18h10" />
            <circle cx="19" cy="18" r="1.6" />
          </svg>
        </NavLink>
      </aside>
      <main className="emp-test-main">
        <div className="emp-test-wrap">{children}</div>
      </main>
    </div>
  );
}