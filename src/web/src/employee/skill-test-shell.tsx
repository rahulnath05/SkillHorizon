import type { ReactNode } from "react";
import { EmployeeJourneyContent } from "./employee-journey-content";
import "./employee-skill-test.css";

export function SkillTestShell({ children }: { children: ReactNode }) {
  return (
    <EmployeeJourneyContent variant="skill-test" rootClassName="emp-test-focus">
      {children}
    </EmployeeJourneyContent>
  );
}