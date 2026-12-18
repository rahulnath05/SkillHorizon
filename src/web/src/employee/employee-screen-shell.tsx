import type { ReactNode } from "react";
import { EmployeeJourneyContent } from "./employee-journey-content";
import { RoleAssignmentNotificationBanner } from "./role-assignment-notification";
import "./employee-my-skills.css";

export function EmployeeScreenShell({ children }: { children: ReactNode }) {
  return (
    <EmployeeJourneyContent before={<RoleAssignmentNotificationBanner />}>{children}</EmployeeJourneyContent>
  );
}