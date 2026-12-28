import type { EmployeeRoleLearningPathPayload } from "../api";

const baseRole = {
  roleName: "Data Engineer (Mid)",
  assignedAt: "2026-11-09T00:00:00Z",
  dueAt: "2027-01-08T00:00:00Z",
  windowDays: 60,
  dayCount: 19,
  daysLeft: 41,
  pctWindowUsed: 31.67,
  isOverdue: false,
  retakePolicy: { cooldownDays: 0 },
};

export function roleLearningPathWithRetakes(): EmployeeRoleLearningPathPayload {
  return {
    role: baseRole,
    filterCounts: {
      allOpen: 8,
      retakePending: 2,
      benchmarkLearning: 3,
      assessmentPending: 2,
      cleared: 2,
    },
    alerts: [
      {
        skillCode: "PRG-015",
        skillName: "SQL for analysts",
        alertKind: "retake_pending",
        message: "Review missed topics and retake when ready.",
      },
    ],
    skills: [
      {
        skillCode: "PRG-015",
        skillName: "SQL for analysts",
        currentLevel: 3,
        targetLevel: 4,
        status: "retake_pending",
        workType: "assessment",
        statusLabel: "Retake pending",
        missedSubTopics: ["Joins", "Window functions"],
        latestStartDate: "2026-11-27",
        softRetakeStartDate: "2026-12-01",
        latestStartDay: 18,
        isSlipping: false,
        isCore: true,
      },
      {
        skillCode: "PRG-014",
        skillName: "Python pipelines",
        currentLevel: 3,
        targetLevel: 4,
        status: "benchmark_learning",
        workType: "benchmark_learning",
        statusLabel: "Benchmark learning",
        missedSubTopics: [],
        latestStartDate: "2026-11-30",
        softRetakeStartDate: null,
        latestStartDay: 21,
        isSlipping: false,
        isCore: true,
      },
      {
        skillCode: "PRG-010",
        skillName: "Data modeling",
        currentLevel: 4,
        targetLevel: 4,
        status: "cleared",
        workType: "assessment",
        statusLabel: "Cleared",
        missedSubTopics: [],
        latestStartDate: null,
        softRetakeStartDate: null,
        latestStartDay: null,
        isSlipping: false,
        isCore: false,
      },
    ],
  };
}