import { useEffect, useState, type ReactNode } from "react";
import {
  EmployeeJourneyChrome,
  type EmployeeJourneySection,
} from "./employee-journey-shell";
import { RoleAssignmentNotificationBanner } from "./role-assignment-notification";
import { getEmployeeRoleMappingPending } from "../api";
import "./employee-my-skills.css";

export function EmployeeScreenShell({
  children,
  activeSection = "skills",
}: {
  children: ReactNode;
  activeSection?: EmployeeJourneySection;
}) {
  const [rolePending, setRolePending] = useState(false);

  useEffect(() => {
    let live = true;
    void getEmployeeRoleMappingPending()
      .then((row) => {
        if (live) setRolePending(row !== null);
      })
      .catch(() => {
        if (live) setRolePending(false);
      });
    return () => {
      live = false;
    };
  }, []);

  return (
    <EmployeeJourneyChrome
      activeSection={activeSection}
      rolePending={rolePending}
      rootClassName="employee-screen"
      sideClassName="employee-screen-side"
      brandClassName="employee-screen-brand"
      mainClassName="employee-screen-main"
      wrapClassName="employee-screen-wrap"
    >
      <RoleAssignmentNotificationBanner />
      {children}
    </EmployeeJourneyChrome>
  );
}