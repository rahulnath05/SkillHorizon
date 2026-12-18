import { useEffect, useState } from "react";
import { NavLink, Navigate, useParams } from "react-router-dom";
import { getDocuments, getEmployeeRoleMappingPending, type EvidenceDocument } from "./api";
import { MySkillsPage } from "./employee/my-skills";
import { MyRolePage } from "./employee/my-role";
import { LearningPathPage } from "./employee/learning-path";
import { StepDetailPage } from "./employee/step-detail";
import { LessonViewPage } from "./employee/lesson";
import { StartAssessmentPage } from "./employee/start-assessment";
import { SkillTestPage } from "./employee/skill-test";
import { AssessmentResultPage } from "./employee/assessment-result";
import { AssessmentsHubPage } from "./employee/assessments-hub";
import { HomePage } from "./employee/home";
import { PageHead, PersonaFrame, type RailItem } from "./frame";
import { AssistantPage } from "./assistant";
import { TaskPage, TasksPage } from "./tasks";
import { formatAsOf, useTitle } from "./ui";

const screens: RailItem[] = [
  { id: "assistant", label: "Conversation", icon: "◌" },
  { id: "home", label: "Home", icon: "◫" },
  { id: "skills", label: "My skills", icon: "◇" },
  { id: "role", label: "My role", icon: "◎" },
  { id: "assessments", label: "Assessments", icon: "✓" },
  { id: "learning-path", label: "My learning path", icon: "↗" },
];

const assessmentFlow = new Set(["assessments", "start-assessment", "skill-test", "assessment-result"]);
const learningFlow = new Set(["learning-path", "learning-path-step", "lesson"]);

function employeeRailId(screen: string | undefined, stepId: string | undefined): string {
  if (stepId || screen === "tasks") return "tasks";
  if (!screen) return "assistant";
  if (assessmentFlow.has(screen)) return "assessments";
  if (learningFlow.has(screen)) return "learning-path";
  if (screens.some((item) => item.id === screen)) return screen;
  return "assistant";
}

export function EmployeeHome() {
  const { screen, stepId } = useParams();
  const current = employeeRailId(screen, stepId);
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
  }, [screen]);

  if (screen === "path") {
    return <Navigate to="/workspace/learning-path" replace />;
  }
  if (screen === "assessment") {
    return <Navigate to="/workspace/assessments" replace />;
  }
  if (screen === "dashboard") {
    return <Navigate to="/workspace/home" replace />;
  }

  const items = screens.map((item) => ({
    ...item,
    marker: item.id === "role" && rolePending ? true : undefined,
  }));
  const page = stepId
    ? "Task"
    : screens.find((item) => item.id === current)?.label ??
      (assessmentFlow.has(screen ?? "") ? "Assessments" : screen === "role" ? "My role" : "Conversation");

  return (
    <PersonaFrame label="Employee" page={page} items={items} currentId={current}>
      {screen === "learning-path-step" ? <StepDetailPage /> : null}
      {screen === "learning-path" ? <LearningPathPage /> : null}
      {screen === "lesson" ? <LessonViewPage /> : null}
      {screen === "assessments" ? <AssessmentsHubPage /> : null}
      {screen === "start-assessment" ? <StartAssessmentPage /> : null}
      {screen === "skill-test" ? <SkillTestPage /> : null}
      {screen === "assessment-result" ? <AssessmentResultPage /> : null}
      {screen === "skills" ? <MySkillsPage /> : null}
      {screen === "role" ? <MyRolePage /> : null}
      {current === "tasks" && stepId ? <TaskPage /> : null}
      {current === "tasks" && !stepId ? <TasksPage /> : null}
      {current === "documents" ? <DocumentsPage /> : null}
      {current === "home" ? <HomePage /> : null}
      {current === "assistant" ? <AssistantPage /> : null}
    </PersonaFrame>
  );
}

function DocumentsPage() {
  const [documents, setDocuments] = useState<EvidenceDocument[] | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  useTitle("My documents");

  useEffect(() => {
    let live = true;
    void getDocuments()
      .then((next) => {
        if (!live) return;
        setDocuments(next);
        setProblem(null);
      })
      .catch((error: unknown) => {
        if (!live) return;
        setProblem(error instanceof Error ? error.message : "The documents could not be loaded.");
      });
    return () => {
      live = false;
    };
  }, []);

  return (
    <section data-screen="documents">
      <PageHead
        title="My documents"
        lede="Evidence stored for your path. The file stays in this zone. An upload closes a step. It does not change your sealed proficiency."
      />
      {problem ? <Problem text={problem} onRetry={() => window.location.reload()} /> : null}
      <article className="surface-card">
        <header>
          <div>
            <h2>On the record</h2>
            <p className="card-note">{documents ? `${documents.length} stored` : "Not loaded"}</p>
          </div>
          <NavLink to="/workspace/tasks">Hand in from a task</NavLink>
        </header>
        {documents && documents.length === 0 ? <p className="empty-note">No documents are stored.</p> : null}
        {documents && documents.length > 0 ? (
          <ul className="gap-list">
            {documents.map((document) => (
              <li key={document.evidenceId}>
                <b>{document.fileName}</b>
                <span>{document.stepTitle} · {formatAsOf(document.recordedAt)}</span>
                <a href={`/api/documents/${document.evidenceId}`}>Download</a>
              </li>
            ))}
          </ul>
        ) : null}
      </article>
      <p className="callout"><i aria-hidden="true">i</i><span><b>The file is yours to download.</b> This list does not show the file bytes on the page.</span></p>
    </section>
  );
}

function Problem({ text, onRetry }: { text: string; onRetry: () => void }) {
  return (
    <p className="gate-alert" role="alert">
      {text}
      <button type="button" className="team-retry" onClick={onRetry}>Try again</button>
    </p>
  );
}
