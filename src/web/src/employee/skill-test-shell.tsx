import type { ReactNode } from "react";
import {
  EmployeeJourneyChrome,
  type EmployeeJourneySection,
} from "./employee-journey-shell";
import "./employee-skill-test.css";

export function SkillTestShell({
  children,
  activeSection = "assessments",
}: {
  children: ReactNode;
  activeSection?: EmployeeJourneySection;
}) {
  return (
    <EmployeeJourneyChrome
      activeSection={activeSection}
      rootClassName="emp-test"
      sideClassName="emp-test-side"
      brandClassName="emp-test-brand"
      mainClassName="emp-test-main"
      wrapClassName="emp-test-wrap"
      brand="SkillHorizon"
    >
      {children}
    </EmployeeJourneyChrome>
  );
}