import type {
  EmployeeRoleLearningPathFilterCounts,
  EmployeeRoleLearningPathSkill,
  LearningPathScreen,
} from "../api";

export type SkillStatusFilter =
  | "all_open"
  | "retake_pending"
  | "benchmark_learning"
  | "assessment_pending"
  | "cleared";

export const SKILL_FILTERS: { id: SkillStatusFilter; label: string; countKey: keyof EmployeeRoleLearningPathFilterCounts }[] = [
  { id: "all_open", label: "All open", countKey: "allOpen" },
  { id: "retake_pending", label: "Retake pending", countKey: "retakePending" },
  { id: "benchmark_learning", label: "Benchmark learning", countKey: "benchmarkLearning" },
  { id: "assessment_pending", label: "Assessment pending", countKey: "assessmentPending" },
  { id: "cleared", label: "Cleared", countKey: "cleared" },
];

export function skillMatchesFilter(skill: EmployeeRoleLearningPathSkill, filter: SkillStatusFilter): boolean {
  switch (filter) {
    case "all_open":
      return skill.status !== "cleared";
    case "retake_pending":
      return skill.status === "retake_pending";
    case "benchmark_learning":
      return skill.status === "benchmark_learning" || skill.status === "not_started";
    case "assessment_pending":
      return skill.status === "assessment_pending";
    case "cleared":
      return skill.status === "cleared";
    default:
      return true;
  }
}

export function workTypeLabel(workType: string): string {
  if (workType === "benchmark_learning") return "Benchmark lessons";
  return "Assessment";
}

export function primaryLessonStepId(lessonScreen: LearningPathScreen | null, skillCode: string): string | null {
  if (!lessonScreen) return null;
  const groups = [...lessonScreen.roleSkillGroups, ...lessonScreen.otherSkillGroups];
  const group = groups.find((g) => g.skillCode === skillCode);
  if (!group || group.steps.length === 0) return null;
  const inProgress = group.steps.find((s) => s.status === "in_progress");
  return (inProgress ?? group.steps[0]).stepId;
}