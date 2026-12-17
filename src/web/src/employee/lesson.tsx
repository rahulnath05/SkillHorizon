import { Link, useSearchParams } from "react-router-dom";
import { LearningPathShell } from "./learning-path-shell";
import { useTitle } from "../ui";

export function LessonReaderPlaceholderPage() {
  const [params] = useSearchParams();
  const stepId = params.get("step")?.trim() ?? "";
  const back = stepId
    ? `/workspace/learning-path-step?step=${encodeURIComponent(stepId)}`
    : "/workspace/learning-path";
  useTitle("Lesson");
  return (
    <LearningPathShell>
      <Link className="emp-lp-back" to={back}>
        ← Step detail
      </Link>
      <div className="employee-placeholder" style={{ marginTop: 24 }}>
        <h1 style={{ fontSize: "26px", marginBottom: 8 }}>Lesson reader</h1>
        <p style={{ color: "var(--emp-muted)", marginBottom: 24 }}>
          Screen 7 will open lesson sections here. Return to the step to continue your path.
        </p>
        <Link className="emp-lp-btn-sm primary" to={back}>
          Back to step
        </Link>
      </div>
    </LearningPathShell>
  );
}