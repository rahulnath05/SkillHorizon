import type { ReactNode } from "react";
import { EmployeeJourneyContent } from "./employee-journey-content";
import "./employee-learning-path.css";

export function LearningPathShell({ children }: { children: ReactNode }) {
  return <EmployeeJourneyContent variant="learning-path">{children}</EmployeeJourneyContent>;
}