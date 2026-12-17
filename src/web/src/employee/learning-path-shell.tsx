import type { ReactNode } from "react";
import {
  EmployeeJourneyChrome,
  type EmployeeJourneySection,
} from "./employee-journey-shell";
import "./employee-learning-path.css";

export function LearningPathShell({
  children,
  activeSection = "learning-path",
}: {
  children: ReactNode;
  activeSection?: EmployeeJourneySection;
}) {
  return (
    <EmployeeJourneyChrome
      activeSection={activeSection}
      rootClassName="emp-lp"
      sideClassName="emp-lp-side"
      brandClassName="emp-lp-brand"
      mainClassName="emp-lp-main"
      wrapClassName="emp-lp-wrap"
    >
      {children}
    </EmployeeJourneyChrome>
  );
}