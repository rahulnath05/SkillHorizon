import type { ReactNode } from "react";
import {
  EmployeeJourneyChrome,
  type EmployeeJourneySection,
} from "./employee-journey-shell";
import "./employee-my-skills.css";

export function EmployeeScreenShell({
  children,
  activeSection = "skills",
}: {
  children: ReactNode;
  activeSection?: EmployeeJourneySection;
}) {
  return (
    <EmployeeJourneyChrome
      activeSection={activeSection}
      rootClassName="employee-screen"
      sideClassName="employee-screen-side"
      brandClassName="employee-screen-brand"
      mainClassName="employee-screen-main"
      wrapClassName="employee-screen-wrap"
    >
      {children}
    </EmployeeJourneyChrome>
  );
}