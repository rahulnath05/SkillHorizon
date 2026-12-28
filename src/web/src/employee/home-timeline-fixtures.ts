import type { EmployeeHomeTimelinePayload } from "../api";

const baseRole = {
  roleName: "Data Engineer (Mid)",
  assignedAt: "2026-11-09T00:00:00Z",
  dueAt: "2027-01-08T00:00:00Z",
  windowDays: 60,
  retakePolicy: { cooldownDays: 0 },
};

const baseCheckpoints = [
  { checkpointPercent: 25, checkpointDay: 15, expectedCleared: 3, expectedStarted: 5 },
  { checkpointPercent: 50, checkpointDay: 30, expectedCleared: 5, expectedStarted: 8 },
  { checkpointPercent: 75, checkpointDay: 45, expectedCleared: 8, expectedStarted: 10 },
];

export function timelineDay19RetakeFixture(): EmployeeHomeTimelinePayload {
  return {
    role: {
      ...baseRole,
      dayCount: 19,
      daysLeft: 41,
      pctWindowUsed: 31.67,
      isOverdue: false,
    },
    statusSummary: "Behind by 2 cleared skill(s); 2 assessment(s) need a retake after review.",
    metrics: {
      expectedCleared: 4,
      actualCleared: 2,
      clearedGap: 2,
      expectedStarted: 6,
      actualStarted: 5,
      startedGap: 1,
      takenCount: 6,
      retakePendingCount: 2,
      totalSkills: 10,
    },
    checkpoints: baseCheckpoints,
    slippageReason: "2 skills are in a retake loop — review missed topics before the next attempt.",
    nextAction: {
      skillCode: "PRG-015",
      skillName: "SQL for analysts",
      currentLevel: 3,
      targetLevel: 4,
      actionText: "Review missed topics, then retake when ready (no cool-down).",
      missedSubTopics: ["TOPIC-A", "TOPIC-B"],
      startByDate: "2026-11-28",
      softRetakeStartDay: 27,
      latestStartDay: 18,
    },
    urgentSkills: [
      {
        skillCode: "PRG-015",
        skillName: "SQL for analysts",
        targetLevel: 4,
        pendingTrack: "retake_pending",
        missedSubTopics: ["TOPIC-A", "TOPIC-B"],
        softRetakeStartDate: "2026-12-01",
        latestStartDate: "2026-11-27",
        latestStartDay: 18,
      },
      {
        skillCode: "PRG-014",
        skillName: "Python pipelines",
        targetLevel: 4,
        pendingTrack: "retake_pending",
        missedSubTopics: ["TOPIC-C"],
        softRetakeStartDate: "2026-12-02",
        latestStartDate: "2026-11-28",
        latestStartDay: 19,
      },
    ],
    weeklyActivity: {
      clearedThisWeek: 1,
      clearedLastWeek: 2,
      attemptsThisWeek: 3,
      attemptsLastWeek: 4,
      startedThisWeek: 1,
      openByTrack: { retakePending: 2, benchmarkLearning: 1, assessmentPending: 2, notStarted: 3 },
    },
    bufferForecast: {
      projectedFinishDay: 58,
      projectedFinishDate: "2027-01-06",
      bufferDays: 2,
      motivationSentence: "Buffer is tight (2 day(s)); prioritize retakes and the next open assessment.",
    },
  };
}

export function timelineDay62OverdueFixture(): EmployeeHomeTimelinePayload {
  return {
    role: {
      ...baseRole,
      dayCount: 62,
      daysLeft: 0,
      pctWindowUsed: 103.33,
      isOverdue: true,
    },
    statusSummary:
      "Your 60-day window has ended; clear 1 retake-pending skill(s) and finish open assessments.",
    metrics: {
      expectedCleared: 10,
      actualCleared: 7,
      clearedGap: 3,
      expectedStarted: 10,
      actualStarted: 9,
      startedGap: 1,
      takenCount: 9,
      retakePendingCount: 1,
      totalSkills: 10,
    },
    checkpoints: baseCheckpoints,
    slippageReason: "Expected 10 cleared by now; you have 7.",
    nextAction: {
      skillCode: "PRG-020",
      skillName: "Warehouse modeling",
      currentLevel: 3,
      targetLevel: 4,
      actionText: "Review missed topics, then retake when ready (no cool-down).",
      missedSubTopics: ["Grain"],
      startByDate: "2027-01-10",
      softRetakeStartDay: null,
      latestStartDay: 50,
    },
    urgentSkills: [
      {
        skillCode: "PRG-020",
        skillName: "Warehouse modeling",
        targetLevel: 4,
        pendingTrack: "retake_pending",
        missedSubTopics: ["Grain"],
        softRetakeStartDate: null,
        latestStartDate: "2026-12-29",
        latestStartDay: 50,
      },
    ],
    weeklyActivity: {
      clearedThisWeek: 0,
      clearedLastWeek: 1,
      attemptsThisWeek: 1,
      attemptsLastWeek: 2,
      startedThisWeek: 0,
      openByTrack: { retakePending: 1, benchmarkLearning: 0, assessmentPending: 2, notStarted: 0 },
    },
    bufferForecast: {
      projectedFinishDay: 72,
      projectedFinishDate: "2027-01-20",
      bufferDays: null,
      motivationSentence: "Current pace projects finishing after your due date — pick up retakes and new assessments this week.",
    },
  };
}