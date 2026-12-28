import { useCallback, useEffect, useState } from "react";
import { useSearchParams } from "react-router-dom";
import { getEmployeeRoleLearningPath, getLearningPathScreen, type LearningPathScreen } from "../api";
import { LearningPathShell } from "./learning-path-shell";
import { RoleLearningPathUnassigned, RoleLearningPathView } from "./role-learning-path-view";
import { type SkillStatusFilter } from "./role-learning-path-utils";
import { useTitle } from "../ui";

export function LearningPathPage() {
  const [params] = useSearchParams();
  const highlightSkill = params.get("skill");
  const [activeFilter, setActiveFilter] = useState<SkillStatusFilter>("all_open");
  const [rolePath, setRolePath] = useState<Awaited<ReturnType<typeof getEmployeeRoleLearningPath>> | null>(null);
  const [lessonScreen, setLessonScreen] = useState<LearningPathScreen | null>(null);
  const [error, setError] = useState<string | null>(null);
  useTitle("My learning path");

  const load = useCallback(() => {
    void getEmployeeRoleLearningPath()
      .then((view) => {
        setRolePath(view);
        setError(null);
        if (view.hasActiveRole) {
          void getLearningPathScreen()
            .then(setLessonScreen)
            .catch(() => setLessonScreen(null));
        } else {
          setLessonScreen(null);
        }
      })
      .catch((err: unknown) => {
        setError(err instanceof Error ? err.message : "Could not load your learning path.");
      });
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  useEffect(() => {
    if (!highlightSkill || !rolePath?.learningPath) return;
    const el = document.querySelector(`[data-skill-code="${CSS.escape(highlightSkill)}"]`);
    el?.scrollIntoView({ behavior: "smooth", block: "start" });
  }, [highlightSkill, rolePath]);

  return (
    <LearningPathShell>
      <header className="emp-lp-head">
        <h1>My learning path</h1>
        <p className="emp-lp-who">Ordered role skills, lessons, and assessments in one place.</p>
      </header>

      {error ? (
        <p className="emp-lp-error" role="alert">
          {error}
          <button type="button" className="team-retry" onClick={load}>
            Try again
          </button>
        </p>
      ) : null}

      {!rolePath && !error ? <p className="emp-lp-summary">Loading your learning path…</p> : null}

      {rolePath && !rolePath.hasActiveRole ? <RoleLearningPathUnassigned /> : null}

      {rolePath?.hasActiveRole && rolePath.learningPath ? (
        <RoleLearningPathView
          learningPath={rolePath.learningPath}
          lessonScreen={lessonScreen}
          activeFilter={activeFilter}
          onFilterChange={setActiveFilter}
        />
      ) : null}
    </LearningPathShell>
  );
}