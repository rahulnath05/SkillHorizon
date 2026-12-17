import type { ReactNode } from "react";
import { NavLink } from "react-router-dom";
import "./employee-journey-shell.css";

export type EmployeeJourneySection = "skills" | "assessments" | "learning-path";

const JOURNEY_NAV: { section: EmployeeJourneySection; label: string; to: string }[] = [
  { section: "skills", label: "My skills", to: "/workspace/skills" },
  { section: "assessments", label: "Assessments", to: "/workspace/assessments" },
  { section: "learning-path", label: "My learning path", to: "/workspace/learning-path" },
];

export function EmployeeJourneyMenu({ activeSection }: { activeSection: EmployeeJourneySection }) {
  return (
    <nav className="emp-journey-menu" aria-label="Employee menu">
      {JOURNEY_NAV.map((item) => {
        const active = activeSection === item.section;
        return (
          <NavLink
            key={item.section}
            to={item.to}
            className={`emp-journey-nav${active ? " is-active" : ""}`}
            aria-current={active ? "page" : undefined}
          >
            {item.label}
          </NavLink>
        );
      })}
    </nav>
  );
}

type ShellProps = {
  activeSection: EmployeeJourneySection;
  children: ReactNode;
  rootClassName: string;
  sideClassName: string;
  brandClassName: string;
  mainClassName: string;
  wrapClassName: string;
  brand?: string;
};

export function EmployeeJourneyChrome({
  activeSection,
  children,
  rootClassName,
  sideClassName,
  brandClassName,
  mainClassName,
  wrapClassName,
  brand = "SkillHorizon",
}: ShellProps) {
  return (
    <div className={rootClassName}>
      <aside className={sideClassName} aria-label="Employee navigation">
        <div className={brandClassName}>{brand}</div>
        <EmployeeJourneyMenu activeSection={activeSection} />
      </aside>
      <main className={mainClassName}>
        <div className={wrapClassName}>{children}</div>
      </main>
    </div>
  );
}