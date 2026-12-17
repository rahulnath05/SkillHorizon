import { useEffect, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { getLevelTestScreen } from "../api";
import { EmployeeScreenShell } from "./employee-screen-shell";
import { useTitle } from "../ui";

export function AssessmentResultPage() {
  const [params] = useSearchParams();
  const sessionId = Number(params.get("session") ?? "");
  const verifiedParam = params.get("verified");
  const [verified, setVerified] = useState<number | null>(verifiedParam !== null ? Number(verifiedParam) : null);
  const [skillName, setSkillName] = useState<string | null>(null);
  useTitle("Assessment result");

  useEffect(() => {
    if (!Number.isFinite(sessionId) || sessionId <= 0) return;
    void getLevelTestScreen(sessionId)
      .then((view) => {
        setSkillName(view.skillName);
        if (view.sessionVerifiedLevel !== null) setVerified(view.sessionVerifiedLevel);
      })
      .catch(() => {
        /* keep query param */
      });
  }, [sessionId]);

  return (
    <EmployeeScreenShell>
      <h1 className="employee-start-head" style={{ fontSize: "26px", marginBottom: 8 }}>
        Assessment complete
      </h1>
      <p style={{ color: "var(--emp-muted)", marginBottom: 24 }}>
        {skillName ? `${skillName} — ` : ""}
        Screen 4 (full result) is the next slice. Your verified level is shown below.
      </p>
      <p style={{ fontSize: 18, fontWeight: 600, marginBottom: 32 }}>
        Verified level: {verified !== null && Number.isFinite(verified) ? `L${verified}` : "—"}
      </p>
      <Link className="employee-screen-btn-primary" to="/workspace/skills">
        Back to My skills
      </Link>
    </EmployeeScreenShell>
  );
}