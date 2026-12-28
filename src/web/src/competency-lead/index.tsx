import { useCallback, useEffect, useState } from "react";
import { Navigate, useParams } from "react-router-dom";
import { PersonaFrame, type RailItem } from "../frame";
import { getLeadNavCounts, useShell } from "../api";
import { LeadHomePage } from "./home";
import { LeadApprovalQueuePage } from "./approval-queue";
import { LeadRequestsPage } from "./requests";
import { LeadCompetencyRolesPage } from "./competency-roles";
import { LeadPeoplePage } from "./people";
import { LeadReadinessTechnologyPage } from "./readiness-technology";
import "./competency-lead.css";

const screens: RailItem[] = [
  { id: "home", label: "Home", icon: "◫" },
  { id: "approval-queue", label: "Approval queue", icon: "✓" },
  { id: "requests", label: "Requests", icon: "+" },
  { id: "competency-roles", label: "Competency roles", icon: "▣" },
  { id: "people", label: "People", icon: "◎" },
  { id: "readiness-technology", label: "Readiness & technology", icon: "↗" },
];

const LEGACY_ROUTES: Record<string, string> = {
  briefing: "home",
  review: "approval-queue",
  "sign-off": "approval-queue",
  roles: "competency-roles",
  baseline: "readiness-technology",
  progression: "readiness-technology",
  market: "readiness-technology",
  readiness: "readiness-technology",
};

export function PracticeHome() {
  const { screen } = useParams();
  if (screen === "job-role-draft") return <Navigate to="/workspace/requests?draft=role" replace />;
  const legacy = screen ? LEGACY_ROUTES[screen] : undefined;
  if (legacy) return <Navigate to={`/workspace/${legacy}`} replace />;
  const current = screens.some((item) => item.id === screen) ? screen! : "home";
  const { shell } = useShell();
  const [counts, setCounts] = useState({ approvalQueue: 0, requests: 0 });
  const refresh = useCallback(() => {
    void getLeadNavCounts().then(setCounts).catch(() => setCounts({ approvalQueue: 0, requests: 0 }));
  }, []);
  useEffect(() => {
    refresh();
    const onChange = () => refresh();
    window.addEventListener("skillhorizon-lead-nav", onChange);
    return () => window.removeEventListener("skillhorizon-lead-nav", onChange);
  }, [refresh]);
  const items = screens.map((item) => ({
    ...item,
    count:
      item.id === "approval-queue" ? counts.approvalQueue :
        item.id === "requests" ? counts.requests :
          undefined,
  }));
  const pageLabel = screens.find((item) => item.id === current)?.label ?? "Home";
  return (
    <PersonaFrame label="Competency Lead" page={pageLabel} navLabel="Your practice" items={items} currentId={current} crumb={shell?.displayName ?? undefined}>
      {current === "home" ? <LeadHomePage /> : null}
      {current === "approval-queue" ? <LeadApprovalQueuePage /> : null}
      {current === "requests" ? <LeadRequestsPage /> : null}
      {current === "competency-roles" ? <LeadCompetencyRolesPage /> : null}
      {current === "people" ? <LeadPeoplePage /> : null}
      {current === "readiness-technology" ? <LeadReadinessTechnologyPage /> : null}
    </PersonaFrame>
  );
}