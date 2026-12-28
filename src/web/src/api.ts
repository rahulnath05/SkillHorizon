import { useCallback, useEffect, useState } from "react";
import type { ShellState } from "./shell";

let requestToken = "";

function readShell(value: ShellState): ShellState {
  requestToken = value.requestToken ?? "";
  return {
    ...value,
    subjectId: value.subjectId ?? null,
    displayName: value.displayName ?? null,
    legalEntityId: value.legalEntityId ?? null,
    reason: value.reason ?? null,
    activeWorkspace: value.activeWorkspace ?? null,
    correlationId: value.correlationId ?? null,
    workspaces: value.workspaces ?? [],
    identities: value.identities ?? [],
    requestToken,
  };
}

export async function getShell(): Promise<ShellState> {
  const response = await fetch("/api/shell", {
    headers: { Accept: "application/json" },
    cache: "no-store",
  });
  if (!response.ok) throw new Error("SkillHorizon could not be reached.");
  return readShell((await response.json()) as ShellState);
}

async function postJson(path: string, body: unknown): Promise<Response> {
  return sendJson("POST", path, body);
}

async function putJson(path: string, body: unknown): Promise<Response> {
  return sendJson("PUT", path, body);
}

async function patchJson(path: string, body: unknown): Promise<Response> {
  return sendJson("PATCH", path, body);
}

async function deleteJson(path: string): Promise<Response> {
  return fetch(path, {
    method: "DELETE",
    headers: {
      Accept: "application/json",
      ...(requestToken ? { RequestVerificationToken: requestToken } : {}),
    },
  });
}

async function sendJson(method: string, path: string, body: unknown): Promise<Response> {
  return fetch(path, {
    method,
    headers: {
      Accept: "application/json",
      "Content-Type": "application/json",
      ...(requestToken ? { RequestVerificationToken: requestToken } : {}),
    },
    body: JSON.stringify(body),
  });
}

async function readError(response: Response): Promise<string> {
  try {
    const body = (await response.json()) as {
      error?: string;
      detail?: string;
      message?: string;
      cooldownUntil?: string;
    };
    if (body.cooldownUntil) {
      const day = body.cooldownUntil.slice(0, 10);
      return `You can retake this skill from ${day}.`;
    }
    if (body.message) return body.message;
    if (body.error) return body.error;
    if (body.detail) return body.detail;
  } catch {
    // The host answered without a JSON body.
  }
  return "That request was not accepted.";
}

export async function signIn(email: string, password: string): Promise<ShellState> {
  const response = await postJson("/api/signin", { email, password });
  if (response.status === 204) return getShell();
  throw new Error(await readError(response));
}

export async function chooseWorkspace(workspace: string): Promise<ShellState> {
  const response = await postJson("/api/workspace", { workspace });
  if (response.status === 204) return getShell();
  throw new Error(await readError(response));
}

export type DirectReport = {
  employeeId: string;
  displayName: string;
  legalEntityId: string;
  countryCode: string;
};

export async function getTeam(): Promise<DirectReport[]> {
  const response = await fetch("/api/team", {
    headers: { Accept: "application/json" },
    cache: "no-store",
  });
  if (!response.ok) throw new Error(await readError(response));
  const body = (await response.json()) as { people?: DirectReport[] };
  return body.people ?? [];
}

export type FrameworkLevel = {
  levelId: string;
  code: string;
  name: string;
  rank: number;
};

export type FrameworkProfile = {
  profileId: string;
  code: string;
  name: string;
  levelName: string;
  levelRank: number;
};

export type FrameworkView = {
  frameworkId: string;
  code: string;
  name: string;
  levels: FrameworkLevel[];
  profiles: FrameworkProfile[];
};

export type SkillTarget = {
  skillId: string;
  skillName: string;
  competencyName: string;
  practiceName: string;
  proficiencyRank: number;
  proficiencyName: string;
};

export type BenchmarkVersion = {
  benchmarkVersionId: string;
  jobProfileId: string;
  profileName: string;
  levelName: string;
  levelRank: number;
  taxonomyVersionId: string;
  versionNumber: number;
  status: string;
  targets: SkillTarget[];
};

export type Proficiency = {
  code: string;
  name: string;
  rank: number;
};

export type Standards = {
  source: "authoring" | "reference";
  frameworks: FrameworkView[];
  drafts: { draft: BenchmarkVersion; proficiencies: Proficiency[] }[];
  history: BenchmarkVersion[];
};

export async function getStandards(): Promise<Standards> {
  const response = await fetch("/api/standards", {
    headers: { Accept: "application/json" },
    cache: "no-store",
  });
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as Standards;
}

export async function saveBenchmarkDraft(body: {
  jobProfileId: string;
  taxonomyVersionId: string;
  targets: { skillId: string; proficiencyRank: number }[];
}): Promise<void> {
  const response = await postJson("/api/benchmarks/draft", body);
  if (!response.ok) throw new Error(await readError(response));
}

export type SkillGap = {
  skillName: string;
  currentName: string;
  currentRank: number;
  targetName: string;
  targetRank: number;
};

export type AssessmentSummary = {
  wave: { waveId: string; profileName: string; population: number } | null;
  gap: SkillGap[];
};

/** ADR-016: an option is an opaque id and a label. The browser never sees a rank or which option is right. */
export type SittingChoice = { choiceId: string; label: string };

export type SittingPanel = { panelId: string; title: string; body: string | null };

export type SittingItem = {
  itemId: string;
  skillCode: string;
  skillName: string;
  prompt: string;
  screen: string | null;
  format: "standard" | "hands_on";
  choices: SittingChoice[];
  freeText: boolean;
  panels: SittingPanel[];
  openLimit: number;
  opensLeft: number;
  secondsLeft: number;
  itemSeconds: number;
};

export type SittingProgress = { skillNumber: number; skillCount: number; itemNumber: number; sittingSecondsLeft: number };

export type OpenSitting = {
  token: string;
  sittingId: string;
  item: SittingItem | null;
  readyToSeal: boolean;
  progress: SittingProgress | null;
  notice: string | null;
  followUp?: SittingFollowUp | null;
};

/** Follow-up pilot: a choice-only follow-up to the last answer. Which option is sound stays on the server. */
export type SittingFollowUp = { stepId: string; stage: "why" | "proof"; skillName: string; question: string; youChose: string | null; options: SittingChoice[] };

/** What the follow-ups in one area showed. It explains the level; it never moves it. */
export type FollowUpSummary = { skillCode: string; skillName: string; asked: number; sound: number; proofAsked: number; proofSound: number; note: string };

/** keyed: questions with one right option. gradedLevels: the level of the option picked on each graded question. */
export type ResultArea = { skillCode: string; skillName: string; levelRank: number; levelName: string; measured: boolean; answered: number; keyed: number; right: number; timedOut: number; hardest: number; gradedLevels: number[] };
export type LatestResult = { resultId: string; sealedAt: string; fromAnswers: boolean; areas: ResultArea[]; followUps: FollowUpSummary[] };

/** The person's latest sealed result with the answers behind it, readable at any time. Null before a first seal. */
export async function getLatestResult(): Promise<LatestResult | null> {
  const body = await readJson<{ result?: LatestResult | null }>("/api/assessment/result");
  return body.result ?? null;
}

export type SealedSkill = { skillCode: string; skillName: string; measured: boolean; estimate: number | null; itemsUsed: number; rank: number; levelName: string };

export type EmployeeHome = {
  atTarget: number;
  belowTarget: number;
  openSteps: number;
  sittingOpen: boolean;
};

export type PersonSkill = {
  skillCode: string;
  skillName: string;
  currentRank: number;
  currentName: string;
  targetRank: number;
  targetName: string;
};

export type AssignedJobProfile = {
  profileId: string;
  profileCode: string;
  profileName: string;
  designationCode: string | null;
  designationName: string | null;
  competencyCode: string;
  competencyName: string;
  benchmarkVersionId: string;
  taxonomyVersionNumber: number;
};

export type DeclaredSkill = {
  skillCode: string;
  skillName: string;
  groupName: string;
  proficiencyRank: number;
  proficiencyName: string;
  note: string | null;
  recordedAt: string;
};

export type SkillCatalogEntry = {
  skillCode: string;
  skillName: string;
  areaName: string;
  groupName: string;
  alreadyAdded: boolean;
};

export type ProficiencyLevel = { rank: number; name: string };

export type SkillCatalog = {
  skills: SkillCatalogEntry[];
  levels: ProficiencyLevel[];
};

export type PersonSkillsPayload = {
  profile: AssignedJobProfile | null;
  skills: PersonSkill[];
  declared: DeclaredSkill[];
};

export type EvidenceDocument = {
  evidenceId: string;
  fileName: string;
  contentType: string;
  byteLength: number;
  recordedAt: string;
  stepTitle: string;
};

async function readJson<T>(path: string): Promise<T> {
  const response = await fetch(path, { headers: { Accept: "application/json" }, cache: "no-store" });
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as T;
}

async function readNullableJson<T>(path: string): Promise<T | null> {
  const response = await fetch(path, { headers: { Accept: "application/json" }, cache: "no-store" });
  if (!response.ok) throw new Error(await readError(response));
  if (response.status === 204) return null;
  const text = await response.text();
  if (!text.trim()) return null;
  return JSON.parse(text) as T | null;
}

export function getHome(): Promise<EmployeeHome> {
  return readJson<EmployeeHome>("/api/home");
}

export async function getSkills(): Promise<PersonSkillsPayload> {
  return readJson<PersonSkillsPayload>("/api/skills");
}

export type EmployeeMySkillRow = {
  skillCode: string;
  name: string;
  isCore: boolean;
  targetLevel: number;
  verifiedLevel: number | null;
  status: "not_tested" | "at_target" | "gap" | "not_assessable";
  cooldownUntil: string | null;
  lastAssessedAt: string | null;
};

export type EmployeeMySkills = {
  displayName: string;
  roleTitle: string | null;
  benchmarkAchieved: boolean;
  coreAtTarget: number;
  coreAssessable: number;
  roleSkills: EmployeeMySkillRow[];
  addedSkills: EmployeeMySkillRow[];
};

export type EmployeeSkillSittingHistory = {
  date: string;
  level: number;
  passed: boolean;
};

export function getMySkills(): Promise<EmployeeMySkills> {
  return readJson<EmployeeMySkills>("/api/my-skills");
}

export function getMySkillHistory(skillCode: string): Promise<{ history: EmployeeSkillSittingHistory[] }> {
  return readJson(`/api/my-skills/${encodeURIComponent(skillCode)}/history`);
}

export type AssessmentIntroLevel = {
  level: number;
  questionCount: number;
  minutes: number;
  startsHere: boolean;
};

export type AssessmentIntro = {
  displayName: string;
  roleTitle: string | null;
  mode: "assessment" | "retake";
  skill: {
    skillCode: string;
    name: string;
    targetLevel: number;
    verifiedLevel: number | null;
    status: string;
    lastAssessedAt: string | null;
    cooldownUntil: string | null;
  };
  startLevel: number;
  passMarkPercent: number;
  cooldownDays: number;
  maxLevelsPerSitting: number;
  likelyLevels: AssessmentIntroLevel[];
  totalMinutes: number;
  maxMinutesIfL5: number;
  block: {
    kind: "none" | "cooldown" | "not_assessable" | "open_session";
    cooldownUntil: string | null;
    openSessionId: number | null;
    message: string | null;
  };
};

export function getAssessmentIntro(skillCode: string, stepId?: string): Promise<AssessmentIntro> {
  const query = stepId ? `?step=${encodeURIComponent(stepId)}` : "";
  return readJson<AssessmentIntro>(`/api/assessment/skills/${encodeURIComponent(skillCode)}/intro${query}`);
}

export async function startSkillAssessment(skillCode: string): Promise<{ sessionId: number }> {
  const response = await postJson("/api/assessment/sessions", { skillCode });
  if (!response.ok) throw new Error(await readError(response));
  const body = (await response.json()) as { sessionId: number };
  return body;
}

export async function startSkillRetake(body: {
  skillCode: string;
  learningPathStepId: string;
  levelToTest: number;
}): Promise<{ sessionId: number }> {
  const response = await postJson("/api/assessment/retakes", {
    skillCode: body.skillCode,
    learningPathStepId: body.learningPathStepId,
    levelToTest: body.levelToTest,
  });
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as { sessionId: number };
}

export type LevelTestQuestion = {
  exposureId: number;
  slotIndex: number;
  questionId: string;
  responseFormat: string;
  stem: string;
  codeSnippet: string | null;
  options: { optionId: string; label: string; text: string }[];
  selectedOptionIds: string[];
  justificationText: string | null;
  answered: boolean;
};

export type LevelTestActiveAttempt = {
  attemptId: number;
  level: number;
  levelNumberInSitting: number;
  questionCount: number;
  timeLimitSeconds: number;
  secondsLeft: number;
  questions: LevelTestQuestion[];
};

export type LevelTestBetweenLevels = {
  submittedLevel: number;
  nextLevel: number;
  nextQuestionCount: number;
  nextMinutes: number;
  skillName: string;
  levelNumberInSitting: number;
};

export type LevelTestScreen = {
  sessionId: number;
  skillCode: string;
  skillName: string;
  sessionStatus: string;
  maxLevelsPerSitting: number;
  sessionVerifiedLevel: number | null;
  activeAttempt: LevelTestActiveAttempt | null;
  betweenLevels: LevelTestBetweenLevels | null;
};

export function getLevelTestScreen(sessionId: number): Promise<LevelTestScreen> {
  return readJson<LevelTestScreen>(`/api/assessment/sessions/${sessionId}/level-test`);
}

export type AssessmentSessionLevelResult = {
  level: number;
  correctCount: number | null;
  questionCount: number;
  scorePercent: number | null;
  passed: boolean | null;
  pendingGrading: boolean;
};

export type AssessmentSessionFocusArea = {
  subTopicId: string;
  name: string;
};

export type AssessmentSessionResult = {
  sessionId: number;
  kind: string;
  skillCode: string;
  skillName: string;
  displayName: string;
  roleTitle: string | null;
  targetLevel: number;
  verifiedLevel: number;
  previousVerifiedLevel: number | null;
  gap: number;
  status: string;
  retakeFailedKeepsLevel: boolean;
  l5PendingGrading: boolean;
  resultSaved: boolean;
  benchmarkAchieved: boolean;
  benchmarkJustAchieved: boolean;
  coreAtTarget: number | null;
  coreAssessable: number | null;
  cooldownUntil: string | null;
  passMarkPercent: number;
  levels: AssessmentSessionLevelResult[];
  focusAreas: AssessmentSessionFocusArea[];
  learningLevel: number | null;
  learningPathStepId: string | null;
};

export function getAssessmentSessionResult(sessionId: number): Promise<AssessmentSessionResult> {
  return readJson<AssessmentSessionResult>(`/api/assessment/sessions/${sessionId}/result`);
}

export type LearningPathStepCard = {
  stepId: string;
  fromLevel: number;
  toLevel: number;
  status: string;
  lessonPercent: number;
  remainingMinutes: number;
  cooldownUntil: string | null;
  focusAreaNames: string[];
};

export type LearningPathSkillGroup = {
  skillCode: string;
  skillName: string;
  source: string;
  tagLabel: string;
  verifiedLevel: number;
  targetLevel: number;
  suggestedOrder: number;
  steps: LearningPathStepCard[];
};

export type LearningPathScreen = {
  displayName: string;
  roleTitle: string | null;
  stepsToGo: number;
  readingHoursLeft: number;
  rolePathId: string | null;
  weeklyPlan: { hoursPerWeek: number; expectedFinishDate: string } | null;
  roleSkillGroups: LearningPathSkillGroup[];
  otherSkillGroups: LearningPathSkillGroup[];
  notTestedSkills: { skillCode: string; skillName: string }[];
  completedSteps: {
    stepId: string;
    skillCode: string;
    skillName: string;
    fromLevel: number;
    toLevel: number;
    passedOn: string | null;
  }[];
};

export function getLearningPathScreen(): Promise<LearningPathScreen> {
  return readJson<LearningPathScreen>("/api/learning-path/me");
}

export async function saveLearningPathWeeklyPlan(pathId: string, hoursPerWeek: number): Promise<void> {
  const response = await putJson(`/api/learning-path/${pathId}/weekly-plan`, { hoursPerWeek });
  if (!response.ok) throw new Error(await readError(response));
}

export type LearningPathLessonSectionRow = {
  sectionId: string;
  title: string;
  kind: string;
  progressState: string;
  isFocus: boolean;
};

export type LearningPathStepDetailScreen = {
  stepId: string;
  skillCode: string;
  skillName: string;
  tagLabel: string;
  fromLevel: number;
  toLevel: number;
  verifiedLevel: number;
  targetLevel: number;
  status: string;
  passedOn: string | null;
  lessonPreparing: boolean;
  lesson: {
    lessonId: string;
    title: string;
    estimatedMinutes: number;
    percentRead: number;
    resumeSectionId: string | null;
    sections: LearningPathLessonSectionRow[];
  } | null;
  focusSubTopicIds: string[];
  retake: {
    level: number;
    questionCount: number;
    minutes: number;
    available: boolean;
    cooldownUntil: string | null;
    cooldownEndedOn: string | null;
  } | null;
  practice: { total: number; done: number } | null;
  markedDoneByEmployee: boolean;
};

export function getLearningPathStepDetail(stepId: string): Promise<LearningPathStepDetailScreen> {
  return readJson<LearningPathStepDetailScreen>(`/api/learning-path/steps/${stepId}`);
}

export async function markLearningPathStepDone(stepId: string): Promise<{ status: string; warning: string | null }> {
  const response = await postJson(`/api/learning-path/steps/${stepId}/done`, {});
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as { status: string; warning: string | null };
}

export async function requestLearningPathStepRetake(stepId: string): Promise<{
  outcome: string;
  sessionId: number | null;
}> {
  const response = await postJson(`/api/learning-path/steps/${stepId}/retake`, {});
  if (!response.ok) throw new Error(await readError(response));
  const payload = (await response.json()) as { outcome: string; sessionId: number | null };
  return payload;
}

export type LessonSubTopic = {
  sub_topic_id: string;
  title: string;
  explanation: string;
  estimated_minutes?: number;
  worked_example?: {
    scenario: string;
    setup: string;
    language: string;
    code: string;
    walkthrough: string;
  };
  exercise?: {
    task: string;
    expected_outcome: string;
    model_answer?: { language: string; code: string; explanation: string };
    solution_hints?: string[];
  };
  common_mistakes?: string[];
};

export type LessonIntroBlock = {
  what_you_will_be_able_to_do?: string;
  why_it_matters_at_work?: string;
  title?: string;
  body?: string;
};

export type LessonDemoSection = {
  type: string;
  body: string;
};

export type LessonSubTopicRow = LessonSubTopic & {
  sections?: LessonDemoSection[];
};

export type LessonJson = {
  title?: string;
  estimated_minutes?: number;
  intro: LessonIntroBlock;
  sub_topics: LessonSubTopicRow[];
  recap?: string[];
};

export type LessonReaderSection = {
  sectionId: string;
  title: string;
  kind: string;
  isFocus: boolean;
  isRead: boolean;
};

export type LessonPracticeItem = {
  id: string;
  sortOrder: number;
  prompt: string;
  options: { id: string; label: string; optionText: string; isCorrect: boolean }[];
};

export type LessonReaderScreen = {
  status: "preparing" | "live";
  stepId: string;
  displayName: string;
  skillCode: string;
  skillName: string;
  tagLabel: string;
  fromLevel: number;
  toLevel: number;
  verifiedLevel: number;
  stepStatus: string;
  lessonId: string | null;
  lesson: LessonJson | null;
  estimatedMinutes: number;
  percentRead: number;
  remainingMinutes: number;
  resumeSectionId: string | null;
  sections: LessonReaderSection[];
  sectionsDone: string[];
  exercisesDone: string[];
  retake: LearningPathStepDetailScreen["retake"];
  practice: { total: number; done: number; items: LessonPracticeItem[] } | null;
};

export function getLessonReaderScreen(stepId: string): Promise<LessonReaderScreen> {
  return readJson<LessonReaderScreen>(`/api/learning-path/steps/${stepId}/lesson`);
}

export async function recordLessonProgress(
  stepId: string,
  body: { sectionId: string; markSectionRead?: boolean; exerciseCompleted?: boolean },
): Promise<{ percentRead: number; remainingMinutes: number; sectionsDone: string[]; exercisesDone: string[] }> {
  const response = await postJson(`/api/learning-path/steps/${stepId}/progress`, {
    sectionId: body.sectionId,
    markSectionRead: body.markSectionRead ?? true,
    exerciseCompleted: body.exerciseCompleted ?? false,
  });
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as {
    percentRead: number;
    remainingMinutes: number;
    sectionsDone: string[];
    exercisesDone: string[];
  };
}

export async function completeLessonPracticeItem(
  stepId: string,
  practiceItemId: string,
): Promise<{ practiceDone: number }> {
  const response = await postJson(`/api/learning-path/steps/${stepId}/practice/${practiceItemId}/complete`, {});
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as { practiceDone: number };
}

export async function getLessonExtra(
  stepId: string,
  sectionId: string,
  extraType: string,
): Promise<{ available: boolean; message?: string; extra?: unknown }> {
  const response = await fetch(
    `/api/learning-path/steps/${stepId}/sections/${encodeURIComponent(sectionId)}/extras/${encodeURIComponent(extraType)}`,
    { credentials: "same-origin" },
  );
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as { available: boolean; message?: string; extra?: unknown };
}

export async function askLessonSectionQuestion(
  stepId: string,
  sectionId: string,
  question: string,
): Promise<{ answered: boolean; limitReached?: boolean; message?: string; answer?: unknown }> {
  const response = await postJson(
    `/api/learning-path/steps/${stepId}/sections/${encodeURIComponent(sectionId)}/questions`,
    { question },
  );
  if (response.status === 429) {
    const body = (await response.json()) as { message?: string };
    return { answered: false, limitReached: true, message: body.message };
  }
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as { answered: boolean; message?: string; answer?: unknown };
}

export async function getLessonWhereNext(
  stepId: string,
): Promise<{ available: boolean; whereNext?: { topics?: string[]; docs?: string[] } }> {
  const response = await fetch(`/api/learning-path/steps/${stepId}/where-next`, { credentials: "same-origin" });
  if (!response.ok) throw new Error(await readError(response));
  const body = (await response.json()) as { available: boolean; whereNext?: { topics?: string[]; docs?: string[] } };
  return body;
}

export async function getLearningPreferences(): Promise<{ lessonReferenceNoteDismissed: boolean }> {
  return readJson(`/api/learning-path/preferences`);
}

export async function dismissLessonReferenceNote(dismissed: boolean): Promise<void> {
  const response = await putJson(`/api/learning-path/preferences/lesson-reference-note`, { dismissed });
  if (!response.ok) throw new Error(await readError(response));
}

export async function drawLevelTest(sessionId: number, level?: number): Promise<void> {
  const response = await postJson(
    `/api/assessment/sessions/${sessionId}/level-tests`,
    level !== undefined ? { level } : {},
  );
  if (!response.ok) throw new Error(await readError(response));
}

export async function saveLevelTestAnswer(
  sessionId: number,
  exposureId: number,
  body: { selectedOptionIds?: string[]; justificationText?: string | null },
): Promise<void> {
  const response = await patchJson(`/api/assessment/sessions/${sessionId}/exposures/${exposureId}/answer`, body);
  if (!response.ok) throw new Error(await readError(response));
}

export type LevelTestSubmitResult = {
  sessionId: number;
  submittedLevel: number;
  sessionStatus: string;
  levelTestsCount: number;
  nextLevel: number | null;
  nextLevelPreview: { level: number; questionCount: number; minutes: number } | null;
  sessionVerifiedLevel: number;
};

export async function submitLevelTest(sessionId: number, attemptId: number): Promise<LevelTestSubmitResult> {
  const response = await postJson(`/api/assessment/sessions/${sessionId}/level-tests/${attemptId}/submit`, {});
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as LevelTestSubmitResult;
}

export async function abandonLevelTestSession(sessionId: number): Promise<void> {
  const response = await postJson(`/api/assessment/sessions/${sessionId}/abandon`, {});
  if (!response.ok) throw new Error(await readError(response));
}

export function getSkillCatalog(): Promise<SkillCatalog> {
  return readJson<SkillCatalog>("/api/skill-catalog");
}

export async function saveDeclaredSkill(body: { skillCode: string; proficiencyRank: number; note?: string }): Promise<DeclaredSkill> {
  const response = await fetch("/api/declared-skills", {
    method: "POST",
    headers: {
      Accept: "application/json",
      "Content-Type": "application/json",
      ...(requestToken ? { RequestVerificationToken: requestToken } : {}),
    },
    body: JSON.stringify({ ...body, note: body.note || undefined }),
  });
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as DeclaredSkill;
}

export async function removeDeclaredSkill(skillCode: string): Promise<void> {
  const response = await fetch(`/api/declared-skills/${encodeURIComponent(skillCode)}`, {
    method: "DELETE",
    headers: {
      Accept: "application/json",
      ...(requestToken ? { RequestVerificationToken: requestToken } : {}),
    },
  });
  if (!response.ok) throw new Error(await readError(response));
}

export type EmployeeTask = {
  stepId: string;
  title: string;
  skillCode: string;
  dueOn: string;
  status: string;
  evidenceName?: string | null;
};

export function getTasks(): Promise<EmployeeTask[]> {
  return readJson<{ tasks?: EmployeeTask[] }>("/api/tasks").then((body) => body.tasks ?? []);
}

export function getTask(stepId: string): Promise<EmployeeTask> {
  return readJson<EmployeeTask>(`/api/tasks/${stepId}`);
}

export async function closeTask(stepId: string, body: { fileName: string; contentBase64: string }): Promise<EmployeeTask> {
  const response = await postJson(`/api/tasks/${stepId}/close`, body);
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as EmployeeTask;
}

export async function getDocuments(): Promise<EvidenceDocument[]> {
  const body = await readJson<{ documents?: EvidenceDocument[] }>("/api/documents");
  return body.documents ?? [];
}

export async function getAssessment(): Promise<AssessmentSummary> {
  const response = await fetch("/api/assessment", {
    headers: { Accept: "application/json" },
    cache: "no-store",
  });
  if (!response.ok) throw new Error(await readError(response));
  const body = (await response.json()) as AssessmentSummary;
  return { wave: body.wave ?? null, gap: body.gap ?? [] };
}

export async function startSitting(waveId: string): Promise<OpenSitting> {
  const response = await postJson("/api/sittings/start", { waveId });
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as OpenSitting;
}

export async function answerSitting(body: {
  token: string;
  sittingId: string;
  itemId: string;
  choiceId?: string;
  responseBody?: string;
}): Promise<OpenSitting> {
  const response = await postJson("/api/sittings/answer", body);
  if (!response.ok) throw new Error(await readError(response));
  const next = (await response.json()) as Omit<OpenSitting, "token">;
  return {
    token: body.token,
    sittingId: body.sittingId,
    item: next.item ?? null,
    readyToSeal: next.readyToSeal,
    progress: next.progress ?? null,
    notice: next.notice ?? null,
    followUp: next.followUp ?? null,
  };
}

export async function answerFollowUp(body: { token: string; sittingId: string; stepId: string; optionId: string }): Promise<OpenSitting> {
  const response = await postJson("/api/sittings/followup", body);
  if (!response.ok) throw new Error(await readError(response));
  const next = (await response.json()) as Omit<OpenSitting, "token">;
  return {
    token: body.token,
    sittingId: body.sittingId,
    item: next.item ?? null,
    readyToSeal: next.readyToSeal,
    progress: next.progress ?? null,
    notice: next.notice ?? null,
    followUp: next.followUp ?? null,
  };
}

export async function openSittingPanel(body: { token: string; sittingId: string; panelId: string }): Promise<{ panelId: string; title: string; body: string; opensLeft: number }> {
  const response = await postJson("/api/sittings/panel", body);
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as { panelId: string; title: string; body: string; opensLeft: number };
}

export type BankItem = {
  itemId: string;
  skillCode: string;
  difficulty: number;
  prompt: string;
  rubric: string | null;
  kind?: string;
  exposure?: number;
};

export type BankMark = {
  itemId: string;
  skillCode: string;
  band: number;
  responseBody: string;
  markedAt: string;
};

export type PanelExpert = {
  smeId: string;
  domainName: string;
  expertName: string;
  credentials: string;
};

export async function getItemBank(): Promise<BankItem[]> {
  const body = await readJson<{ items?: BankItem[] }>("/api/studio/bank");
  return body.items ?? [];
}

export async function writeItem(body: {
  skillCode: string;
  prompt: string;
  difficulty: number;
  rubric?: string;
  kind?: "keyed" | "graded";
  choices?: { rank: number; label: string; correct?: boolean }[];
}): Promise<void> {
  const response = await postJson("/api/studio/items", body);
  if (!response.ok) throw new Error(await readError(response));
}

export async function getMarks(): Promise<BankMark[]> {
  const body = await readJson<{ marks?: BankMark[] }>("/api/studio/marks");
  return body.marks ?? [];
}

export async function getPanel(): Promise<PanelExpert[]> {
  const body = await readJson<{ panel?: PanelExpert[] }>("/api/studio/panel");
  return body.panel ?? [];
}

export async function nameExpert(body: { domainName: string; expertName: string; credentials: string }): Promise<void> {
  const response = await postJson("/api/studio/panel", body);
  if (!response.ok) throw new Error(await readError(response));
}

export type ProgrammeSnapshot = {
  snapshotId: string;
  kind: string;
  waveId: string | null;
  asOf: string;
  completedCount: number;
  openCount: number;
  durationSeconds: number;
};

export type DeclaredRow = {
  subjectId: string;
  skillCode: string;
  declaredRank: number | null;
  declaredName: string | null;
  assessedRank: number | null;
  assessedName: string | null;
};

export type RollingAdmission = {
  subjectId: string;
  waveId: string;
  admittedAt: string;
};

export type IntakeSummary = {
  launchCount: number;
  rollingCount: number;
  rolling: RollingAdmission[];
};

export async function getProgrammeSnapshot(kind: "operations" | "scorecard"): Promise<ProgrammeSnapshot | null> {
  const body = await readJson<{ snapshot?: ProgrammeSnapshot | null }>(`/api/studio/${kind}`);
  return body.snapshot ?? null;
}

export async function takeProgrammeSnapshot(): Promise<void> {
  const response = await postJson("/api/studio/snapshots", {});
  if (!response.ok) throw new Error(await readError(response));
}

export async function getPilot(waveId: string): Promise<ProgrammeSnapshot | null> {
  const body = await readJson<{ snapshot?: ProgrammeSnapshot | null }>(`/api/studio/pilot?wave=${encodeURIComponent(waveId)}`);
  return body.snapshot ?? null;
}

export async function takePilot(waveId: string): Promise<ProgrammeSnapshot> {
  const response = await postJson("/api/studio/pilot", { waveId });
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as ProgrammeSnapshot;
}

export async function getDeclared(): Promise<DeclaredRow[]> {
  const body = await readJson<{ rows?: DeclaredRow[] }>("/api/studio/declared");
  return body.rows ?? [];
}

export async function declareLevel(body: { subjectId: string; skillCode: string; declaredRank: number; declaredName: string }): Promise<void> {
  const response = await postJson("/api/studio/declarations", body);
  if (!response.ok) throw new Error(await readError(response));
}

export async function getIntake(path: "/api/studio/overview" | "/api/studio/rolling"): Promise<IntakeSummary> {
  const body = await readJson<IntakeSummary>(path);
  return { launchCount: body.launchCount ?? 0, rollingCount: body.rollingCount ?? 0, rolling: body.rolling ?? [] };
}

export async function sealSitting(body: { token: string; sittingId: string }): Promise<{ gap: SkillGap[]; skills: SealedSkill[]; followUps: FollowUpSummary[] }> {
  const response = await postJson("/api/sittings/seal", body);
  if (!response.ok) throw new Error(await readError(response));
  const sealed = (await response.json()) as { gap?: SkillGap[]; skills?: SealedSkill[]; followUps?: FollowUpSummary[] };
  return { gap: sealed.gap ?? [], skills: sealed.skills ?? [], followUps: sealed.followUps ?? [] };
}

/** ADR-018: the bundle goes as one zip; the learning service checks its signature and hashes. */
export async function uploadContent(file: File, map: string): Promise<{ families: number; instances: number; skipped: number; contentVersion: string }> {
  const response = await fetch("/api/studio/content" + (map.trim() ? "?map=" + encodeURIComponent(map.trim()) : ""), {
    method: "POST",
    headers: {
      Accept: "application/json",
      "Content-Type": "application/zip",
      ...(requestToken ? { RequestVerificationToken: requestToken } : {}),
    },
    body: file,
  });
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as { families: number; instances: number; skipped: number; contentVersion: string };
}

export type FamilySummary = {
  familyId: string;
  skillCode: string;
  sourceSkill: string;
  facet: string;
  level: number;
  format: string;
  title: string;
  status: string;
  openLimit: number;
  exposure: number;
  poolUsed: number;
  poolTotal: number;
  versionLabel: string;
  authorName: string;
  reviewerName: string;
  statusLabel: string;
};

export type FollowUpRuleRow = { level: number; ask: "none" | "surprise" | "always"; surpriseMargin: number; reasonsShown: number; askProof: boolean; whyQuestion: string; unsureText: string; proofQuestion: string; updatedBy: string; updatedAt: string };
export type FamilyBranchRow = { branch: string; label: string; correctOption: string; checkText: string | null };
export type FamilyOptionRow = { optionKey: string; reason: string | null; rightIn: string[] };
export type FollowUpFamilyRow = { familyId: string; title: string; level: number; hasFollowUps: boolean; enabled: boolean; proofQuestion: string | null; weakCheck: string | null; branches: FamilyBranchRow[]; options: FamilyOptionRow[] };
export type SettingRow = { scope: "assessment" | "assistant"; name: string; value: string; kind: "text" | "int" | "number" | "bool"; description: string; updatedBy: string; updatedAt: string };
export type TextRow = { key: string; body: string; note: string; updatedBy: string; updatedAt: string };
export type TableChangeRow = { table: string; key: string; oldValue: string | null; newValue: string; changedBy: string; changedAt: string };
export type StudioTables = { rules: FollowUpRuleRow[]; families: FollowUpFamilyRow[]; settings: SettingRow[]; texts: TextRow[]; changes: TableChangeRow[] };
export type TableEdit = { table: string; key: string; key2?: string; field: string; value: string };

/** Follow-up rules and content, sitting settings, and HALO's settings and wording, as rows L&D edit. */
export async function getStudioTables(): Promise<StudioTables> {
  return readJson<StudioTables>("/api/studio/tables");
}

/** One edit; the reply is the tables as they now stand. Every edit is audited with its old and new value. */
export async function editStudioTable(edit: TableEdit): Promise<StudioTables> {
  const response = await postJson("/api/studio/tables", edit);
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as StudioTables;
}

export type ContentRelease = { releaseId: string; contentVersion: string; importedBy: string; importedAt: string; familyCount: number; instanceCount: number; skillMap: string };

export async function getFamilies(): Promise<{ families: FamilySummary[]; releases: ContentRelease[] }> {
  const body = await readJson<{ families?: FamilySummary[]; releases?: ContentRelease[] }>("/api/studio/families");
  return { families: body.families ?? [], releases: body.releases ?? [] };
}

export type FamilyPreview = {
  familyId: string;
  instanceId: string;
  branch: string;
  platform: string;
  stem: string;
  screen: string;
  choices: { choiceId: string; label: string; correct: boolean }[];
  panels: { panelId: string; title: string; body: string; alwaysShow: boolean }[];
  openLimit: number;
  probe: { question?: string; rubric?: { criterion?: string; look_for?: string }[] };
};

export async function previewFamily(familyId: string): Promise<FamilyPreview> {
  const response = await postJson(`/api/studio/families/${encodeURIComponent(familyId)}/preview`, {});
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as FamilyPreview;
}

export async function retireFamily(familyId: string): Promise<void> {
  const response = await postJson(`/api/studio/families/${encodeURIComponent(familyId)}/retire`, {});
  if (!response.ok) throw new Error(await readError(response));
}

export type FamilyStatistic = { familyId: string; level: number; branch: string; served: number; right: number; medianSeconds: number; meanOpens: number };

export async function getFamilyStatistics(): Promise<FamilyStatistic[]> {
  const body = await readJson<{ rows?: FamilyStatistic[] }>("/api/studio/family-statistics");
  return body.rows ?? [];
}

export async function snapshotFamilyStatistics(): Promise<FamilyStatistic[]> {
  const response = await postJson("/api/studio/family-statistics", {});
  if (!response.ok) throw new Error(await readError(response));
  return ((await response.json()) as { rows?: FamilyStatistic[] }).rows ?? [];
}

export type PathStep = {
  stepId: string;
  skillCode: string;
  title: string;
  provider: string;
  status: string;
  evidenceName?: string | null;
  dueOn?: string | null;
  closedAt?: string | null;
};

export type DevelopmentPath = {
  pathId: string;
  benchmarkVersionId: string;
  steps: PathStep[];
};

export async function openPath(): Promise<DevelopmentPath> {
  const response = await postJson("/api/paths", {});
  if (!response.ok) throw new Error(await readError(response));
  const body = (await response.json()) as DevelopmentPath;
  return { ...body, steps: body.steps ?? [] };
}

export async function addEvidence(body: { stepId: string; fileName: string; contentBase64: string }): Promise<DevelopmentPath> {
  const response = await postJson("/api/paths/evidence", body);
  if (!response.ok) throw new Error(await readError(response));
  const next = (await response.json()) as DevelopmentPath;
  return { ...next, steps: next.steps ?? [] };
}

export type ReportPath = {
  employeeId: string;
  displayName: string;
  path: DevelopmentPath | null;
};

export type TeamMember = {
  employeeId: string;
  displayName: string;
  position: string;
  attention: boolean;
  assignmentStatus: string;
  declaredSkillCount: number;
  designationName: string;
};

export type TeamSnapshot = {
  asOf: string;
  reportCount: number;
  attentionCount: number;
  members: TeamMember[];
};

export type ProfileReview = {
  employeeId: string;
  displayName: string;
  jobProfileId: string;
  profileName: string;
};

export type AssessmentReviewItem = {
  employeeId: string;
  displayName: string;
  resultId: string;
};

export type PendingEvidence = {
  stepId: string;
  subjectId: string;
  displayName: string;
  title: string;
  fileName: string;
};

export type TeamSkillMeasure = {
  skillCode: string;
  skillName: string;
  currentRank: number;
  currentName: string;
  targetRank: number;
  targetName: string;
};

export type TeamSkillPerson = {
  employeeId: string;
  displayName: string;
  position: string;
  profileName: string | null;
  skills: TeamSkillMeasure[];
};

export type CoachingCommitment = {
  commitmentId: string;
  employeeId: string;
  displayName: string;
  title: string;
  dueOn: string;
};

export function getTeamSnapshot(): Promise<TeamSnapshot | null> {
  return readJson<{ snapshot?: TeamSnapshot | null }>("/api/team/snapshot").then((body) => body.snapshot ?? null);
}

export type CompletedSkillRequestReview = {
  requestId: string;
  employeeId: string;
  displayName: string;
  employeeNote: string;
  completedAt: string;
  declaredSkillCount: number;
};

export type ChangeRequestReview = {
  requestId: string;
  employeeId: string;
  displayName: string;
  recommendedProfileName: string;
  rationale: string;
  filedAt: string;
};

export function getTeamReviews(): Promise<{
  profiles: ProfileReview[];
  assessments: AssessmentReviewItem[];
  skillRequests: CompletedSkillRequestReview[];
  changeRequests: ChangeRequestReview[];
}> {
  return readJson<{
    profiles?: ProfileReview[];
    assessments?: AssessmentReviewItem[];
    skillRequests?: CompletedSkillRequestReview[];
    changeRequests?: ChangeRequestReview[];
  }>("/api/team/reviews").then((body) => ({
    profiles: body.profiles ?? [],
    assessments: body.assessments ?? [],
    skillRequests: body.skillRequests ?? [],
    changeRequests: body.changeRequests ?? [],
  }));
}

export function getTeamEvidence(): Promise<PendingEvidence[]> {
  return readJson<{ evidence?: PendingEvidence[] }>("/api/team/evidence").then((body) => body.evidence ?? []);
}

export function getTeamSkills(): Promise<TeamSkillPerson[]> {
  return readJson<{ people?: TeamSkillPerson[] }>("/api/team/skills").then((body) => body.people ?? []);
}

export type JobProfileOption = {
  profileId: string;
  code: string;
  displayName: string;
  band: string;
  typicalForDesignation: boolean;
  targets: { skillCode: string; skillName: string; targetRank: number; targetName: string }[];
};

export type SkillRequestView = {
  requestId: string;
  managerDisplayName: string;
  managerNote: string;
  requestedAt: string;
};

export type ProfileAssignmentView = {
  assignmentId: string;
  jobProfileId: string;
  profileName: string;
  profileBand: string;
  expiresAt: string;
  managerDisplayName: string;
};

export function getReportDeclaredSkills(employeeId: string): Promise<DeclaredSkill[]> {
  return readJson<{ skills?: DeclaredSkill[] }>(`/api/team/${encodeURIComponent(employeeId)}/declared-skills`).then((body) => body.skills ?? []);
}

export function requestReportSkills(employeeId: string, note: string): Promise<void> {
  return postOk(`/api/team/${encodeURIComponent(employeeId)}/skill-requests`, { note });
}

export function listReportJobProfiles(employeeId: string): Promise<JobProfileOption[]> {
  return readJson<{ profiles?: JobProfileOption[] }>(`/api/team/${encodeURIComponent(employeeId)}/job-profiles`).then((body) => body.profiles ?? []);
}

export function proposeJobProfile(employeeId: string, jobProfileId: string): Promise<void> {
  return postOk(`/api/team/${encodeURIComponent(employeeId)}/job-profile`, { jobProfileId });
}

export function decideChangeRequest(requestId: string, decision: string, note: string, jobProfileId?: string): Promise<void> {
  return postOk(`/api/team/change-requests/${requestId}/decide`, { decision, note, jobProfileId });
}

export function getEmployeeSkillRequest(): Promise<SkillRequestView | null> {
  return readJson<{ request?: SkillRequestView | null }>("/api/skill-request").then((body) => body.request ?? null);
}

export function completeSkillRequest(requestId: string, note: string): Promise<void> {
  return postOk(`/api/skill-request/${requestId}/complete`, { note });
}

export function getProfileAssignment(): Promise<ProfileAssignmentView | null> {
  return readJson<{ assignment?: ProfileAssignmentView | null }>("/api/profile-assignment").then((body) => body.assignment ?? null);
}

export function acceptProfileAssignment(assignmentId: string, note: string): Promise<void> {
  return postOk(`/api/profile-assignment/${assignmentId}/accept`, { note });
}

export function rejectProfileAssignment(assignmentId: string, note: string): Promise<void> {
  return postOk(`/api/profile-assignment/${assignmentId}/reject`, { note });
}

export function getCommitments(): Promise<CoachingCommitment[]> {
  return readJson<{ commitments?: CoachingCommitment[] }>("/api/team/commitments").then((body) => body.commitments ?? []);
}

async function postOk(path: string, body: unknown): Promise<void> {
  const response = await postJson(path, body);
  if (!response.ok) throw new Error(await readError(response));
}

export function confirmProfile(subjectId: string): Promise<void> {
  return postOk("/api/team/profile-confirmations", { subjectId });
}

export function reviewAssessment(subjectId: string, note: string): Promise<void> {
  return postOk("/api/team/assessment-reviews", { subjectId, note });
}

export function fileCorrection(subjectId: string, note: string): Promise<void> {
  return postOk("/api/team/corrections", { subjectId, note });
}

export function createCommitment(body: { subjectId: string; title: string; dueOn: string }): Promise<void> {
  return postOk("/api/team/commitments", body);
}

export async function getTeamPaths(): Promise<ReportPath[]> {
  const response = await fetch("/api/team/paths", {
    headers: { Accept: "application/json" },
    cache: "no-store",
  });
  if (!response.ok) throw new Error(await readError(response));
  const body = (await response.json()) as { people?: ReportPath[] };
  return body.people ?? [];
}

export type PackRow = {
  rowId: string;
  jobProfileId: string;
  profileCode: string;
  profileName: string;
  classification: string;
  exceptionNote?: string | null;
  benchmarkVersionId?: string | null;
  reviewedAt?: string | null;
  decision?: string | null;
};

export type AttestationPack = {
  packId: string;
  practiceCode: string;
  status: string;
  submittedBy: string;
  taxonomyVersionId?: string | null;
  leadSubjectId?: string | null;
  sealedAt?: string | null;
  rows: PackRow[];
};

export async function getPacks(practice?: string): Promise<AttestationPack[]> {
  const path = practice ? `/api/packs?practice=${encodeURIComponent(practice)}` : "/api/packs";
  const response = await fetch(path, { headers: { Accept: "application/json" }, cache: "no-store" });
  if (!response.ok) throw new Error(await readError(response));
  const body = (await response.json()) as { packs?: AttestationPack[] };
  return body.packs ?? [];
}

export async function submitPack(body: {
  practiceCode: string;
  rows: { jobProfileId: string; classification: string; exceptionNote?: string }[];
}): Promise<AttestationPack> {
  const response = await postJson("/api/packs", body);
  if (!response.ok) throw new Error(await readError(response));
  const pack = (await response.json()) as AttestationPack;
  return { ...pack, rows: pack.rows ?? [] };
}

export async function sealPack(packId: string): Promise<AttestationPack> {
  const response = await postJson(`/api/packs/${packId}/seal`, {});
  if (!response.ok) throw new Error(await readError(response));
  const pack = (await response.json()) as AttestationPack;
  return { ...pack, rows: pack.rows ?? [] };
}

export async function markReviewed(packId: string, rowIds: string[]): Promise<AttestationPack> {
  const response = await postJson(`/api/packs/${packId}/reviews`, { rowIds });
  if (!response.ok) throw new Error(await readError(response));
  const pack = (await response.json()) as AttestationPack;
  return { ...pack, rows: pack.rows ?? [] };
}

export async function decideException(packId: string, rowId: string, decision: string): Promise<AttestationPack> {
  const response = await postJson(`/api/packs/${packId}/decisions`, { rowId, decision });
  if (!response.ok) throw new Error(await readError(response));
  const pack = (await response.json()) as AttestationPack;
  return { ...pack, rows: pack.rows ?? [] };
}

export type PracticeRequest = {
  requestId: string;
  reportEmployeeId: string;
  displayName: string;
  note: string;
  recordedAt: string;
  acceptedAt?: string | null;
  title?: string;
  evidence?: string;
  requestStatus?: string;
  competencyName?: string;
  profileName?: string | null;
  managerEmployeeId?: string;
  skills?: { name: string; level: string }[];
};

export type PracticeBriefing = {
  practiceCode: string;
  pack: AttestationPack | null;
  requests: PracticeRequest[];
  snapshot: PracticeSnapshot | null;
};

export type ProfileLens = {
  profileName: string;
  purpose: string;
  band: string;
  familyName: string;
  levelName: string;
  targets: { skillName: string; prior: string; proposed: string }[];
};

export function getPracticeProfile(practice: string, profileId: string): Promise<ProfileLens> {
  return readOk<ProfileLens>(`/api/practice/profile?practice=${encodeURIComponent(practice)}&profile=${encodeURIComponent(profileId)}`);
}

export async function getPracticeBriefing(practice: string): Promise<PracticeBriefing> {
  const body = await readOk<PracticeBriefing>(`/api/practice/briefing?practice=${encodeURIComponent(practice)}`);
  return {
    ...body,
    pack: body.pack ? { ...body.pack, rows: body.pack.rows ?? [] } : null,
    requests: body.requests ?? [],
  };
}

export async function acceptPracticeRequest(requestId: string, practiceCode: string): Promise<PracticeRequest> {
  const response = await postJson(`/api/practice/requests/${requestId}/accept`, { practiceCode });
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as PracticeRequest;
}

export async function filePracticeRequest(body: {
  practiceCode: string;
  profileName: string;
  purpose: string;
  path: "lead" | "ld";
  competencyCode: string;
  anchors: { name: string; rank: string }[];
}): Promise<PracticeRequest> {
  const response = await postJson("/api/practice/requests", body);
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as PracticeRequest;
}

export type PracticeSnapshot = {
  practiceCode: string;
  asOf: string;
  dirty: boolean;
  memberCount: number;
  measuredCount: number;
  gapCount: number;
  cohortCount: number;
};

export type HeatmapCell = {
  skillCode: string;
  skillName: string;
  levelCode: string;
  levelName: string;
  levelRank: number;
  proficiencyRank: number;
  proficiencyName: string;
};

export type PracticeHeatmap = {
  asOf: string | null;
  cells: HeatmapCell[];
};

export type PracticeProgression = {
  asOf: string | null;
  pathCount: number;
  stepCount: number;
  openStepCount: number;
};

export type ReadinessCut = {
  key: string;
  memberCount: number;
  measuredCount: number;
  gapCount: number;
  asOf: string;
};

export type PracticePicture = {
  snapshot: PracticeSnapshot | null;
  countries: ReadinessCut[];
  talentGroups: ReadinessCut[];
};

export type MarketDemand = {
  practiceCode: string;
  note: string;
  postingCount: number;
  roleCount: number;
  publishedAt?: string;
  status?: string;
  updatedAt?: string;
};

export async function getPracticeBaseline(practice: string): Promise<PracticeHeatmap> {
  const body = await readOk<PracticeHeatmap>(`/api/practice/baseline?practice=${encodeURIComponent(practice)}`);
  return { ...body, cells: body.cells ?? [] };
}

export async function getPracticeProgression(practice: string): Promise<PracticeProgression> {
  return readOk(`/api/practice/progression?practice=${encodeURIComponent(practice)}`);
}

export async function getPracticeMarket(practice: string): Promise<MarketDemand | null> {
  const body = await readOk<{ demand?: MarketDemand | null }>(`/api/practice/market?practice=${encodeURIComponent(practice)}`);
  return body.demand ?? null;
}

export async function getPracticePicture(practice: string): Promise<PracticePicture> {
  const body = await readOk<PracticePicture>(`/api/practice/readiness?practice=${encodeURIComponent(practice)}`);
  return { snapshot: body.snapshot ?? null, countries: body.countries ?? [], talentGroups: body.talentGroups ?? [] };
}

export async function getCatalogueMarket(practice: string): Promise<{ draft: MarketDemand | null; published: MarketDemand | null }> {
  const body = await readOk<{ draft?: MarketDemand | null; published?: MarketDemand | null }>(`/api/catalogue/market?practice=${encodeURIComponent(practice)}`);
  return { draft: body.draft ?? null, published: body.published ?? null };
}

export async function saveMarketDraft(body: { practiceCode: string; note: string; postingCount: number; roleCount: number }): Promise<void> {
  const response = await postJson("/api/market/draft", body);
  if (!response.ok) throw new Error(await readError(response));
}

export type ActivationWave = {
  waveId: string;
  benchmarkVersionId: string;
  profileName: string;
  population: number;
  admittedCount: number;
  openedAt: string;
  subjectIds: string[];
};

export type AssessmentActivationCentre = {
  sittingBudget: number | null;
  waves: ActivationWave[];
};

export async function getAssessmentActivationCentre(): Promise<AssessmentActivationCentre> {
  const body = await readOk<AssessmentActivationCentre>("/api/activation/centre");
  return { sittingBudget: body.sittingBudget ?? null, waves: body.waves ?? [] };
}

export async function setActivationBudget(sittingBudget: number): Promise<void> {
  const response = await postJson("/api/activation/budget", { sittingBudget });
  if (!response.ok) throw new Error(await readError(response));
}

export async function admitWave(benchmarkVersionId: string, subjectIds: string[]): Promise<void> {
  const response = await postJson("/api/waves/admit", { benchmarkVersionId, subjectIds });
  if (!response.ok) throw new Error(await readError(response));
}

export async function admitRolling(waveId: string, subjectId: string): Promise<void> {
  const response = await postJson("/api/waves/rolling", { waveId, subjectId });
  if (!response.ok) throw new Error(await readError(response));
}

export async function publishMarket(practiceCode: string): Promise<void> {
  const response = await postJson("/api/market/publish", { practiceCode });
  if (!response.ok) throw new Error(await readError(response));
}

export async function getPracticeReadiness(practice: string): Promise<PracticeSnapshot | null> {
  const response = await fetch(`/api/practice/readiness?practice=${encodeURIComponent(practice)}`, {
    headers: { Accept: "application/json" },
    cache: "no-store",
  });
  if (!response.ok) throw new Error(await readError(response));
  const body = (await response.json()) as { snapshot?: PracticeSnapshot | null };
  return body.snapshot ?? null;
}

export async function createCohort(body: {
  practiceCode: string;
  countryCode?: string;
  orgUnit?: string;
  jobProfileId: string;
  memberIds: string[];
}): Promise<void> {
  const response = await postJson("/api/cohorts", body);
  if (!response.ok) throw new Error(await readError(response));
}

export async function validateStep(body: { subjectId: string; stepId: string }): Promise<void> {
  const response = await postJson("/api/validations", body);
  if (!response.ok) throw new Error(await readError(response));
}

export type CatalogueSkill = { code: string; name: string };

export type CatalogueCompetency = {
  code: string;
  name: string;
  practiceCode: string;
  practiceName: string;
  skills: CatalogueSkill[];
};

export type CatalogueTaxonomy = {
  source: "authoring" | "reference";
  version: {
    taxonomyVersionId: string;
    versionNumber: number;
    status: string;
    competencies: CatalogueCompetency[];
    proficiencies: Proficiency[];
  } | null;
};

export type CatalogueBenchmark = {
  profile: { profileId: string; profileName: string; frameworkName: string; levelName: string };
  taxonomyVersionId: string;
  benchmarkVersionId: string | null;
  versionNumber: number | null;
  proficiencies: Proficiency[];
  skills: { skillId: string; skillName: string; competencyName: string; practiceName: string; proficiencyRank: number }[];
};

export type ProfileRequest = {
  requestId: string;
  managerEmployeeId: string;
  reportEmployeeId: string;
  displayName: string;
  note: string;
  recordedAt: string;
  profileId: string | null;
  profileName: string | null;
  title?: string;
  evidence?: string;
  requestStatus?: string;
  competencyCode?: string | null;
  competencyName?: string | null;
};

export type SentDraft = {
  benchmarkVersionId: string;
  jobProfileId: string;
  profileName: string;
  versionNumber: number;
  sentAt: string;
};

export type CatalogueOverview = {
  snapshots: { practiceCode: string; asOf: string; memberCount: number; measuredCount: number; gapCount: number; cohortCount: number }[];
  requestCount: number;
  approvalCount: number;
};

async function readOk<T>(path: string): Promise<T> {
  const response = await fetch(path, { headers: { Accept: "application/json" }, cache: "no-store" });
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as T;
}

export function getCatalogueTaxonomy(): Promise<CatalogueTaxonomy> {
  return readOk("/api/catalogue/taxonomy");
}

export type SkillLanguageCompetency = { name: string; primary: boolean };

export type SkillLanguageSkill = {
  skillId: string;
  code: string;
  name: string;
  type: string;
  definition: string;
  v4Code: string | null;
  aliases: string[];
  competencies: SkillLanguageCompetency[];
};

export type SkillLanguageGroup = {
  groupId: string;
  name: string;
  description: string;
  skills: SkillLanguageSkill[];
};

export type SkillLanguageArea = {
  areaId: string;
  code: string;
  name: string;
  description: string;
  groups: SkillLanguageGroup[];
};

export type SkillLanguageLevel = { rank: number; code: string; name: string; meaning: string };

export type SkillLanguageCatalogue = {
  areas: SkillLanguageArea[];
  proficiencies: SkillLanguageLevel[];
};

export function getSkillLanguage(): Promise<SkillLanguageCatalogue> {
  return readOk("/api/catalogue/skill-language");
}

export type VariantVersionLine = {
  variantVersionId: string;
  version: number;
  status: string;
  round: number;
  scheduledFor: string | null;
  effectiveFrom: string | null;
};

export type JobRoleListItem = {
  id: string;
  code: string;
  name: string;
  summary: string;
  version: number;
  status: string;
  levels: string[];
  tracks: string[];
  skillCount: number;
  pickLabel: string | null;
  variants: { id: string; competency: string; status: string; version: number; enabledTracks: string[]; versions?: VariantVersionLine[] }[];
};

export type RoleListSummary = {
  competency: string | null;
  fullyBenchmarked: number;
  totalRoles: number;
  statusCounts: Record<string, number>;
};

export type ActivationQueueRow = {
  variantVersionId: string;
  variantId: string;
  roleName: string;
  roleCode: string;
  competency: string;
  version: number;
  approvedBy: string | null;
  approvedAt: string | null;
  replacesLabel: string | null;
  scheduledFor: string | null;
};

export type ActivationQueue = {
  ready: ActivationQueueRow[];
  scheduled: ActivationQueueRow[];
  recent: ActivationQueueRow[];
  readyCount: number;
  scheduledCount: number;
  recentCount: number;
};

export type JobRoleDetail = {
  id: string;
  code: string;
  name: string;
  summary: string;
  version: number;
  status: string;
  fairnessMode: string;
  levels: { level: string; rank: number; designationBand: string }[];
  tracks: { name: string }[];
  roleSkills: { skillId: string; name: string; track: string | null; isCore: boolean; choiceGroup: string | null; targets: Record<string, number> }[];
  variants: {
    id: string;
    competency: string;
    version: number;
    status: string;
    enabledTracks: string[];
    disabledTracks: string[];
    overrides: { skillId: string; level: string; target: number }[];
    excludedSkills: string[];
    extraSkills: { skillId: string; name: string; track: string | null; isCore: boolean; targets: Record<string, number> }[];
    notes: string;
  }[];
  validation: { progression: string[]; fairness: string[]; warnings: string[] };
};

export type JobRoleWrite = {
  code: string;
  name: string;
  summary: string;
  version?: number;
  levels: { level: string; designationBand: string }[];
  tracks: { name: string }[];
  roleSkills: { skillId: string; track: string | null; isCore: boolean; choiceGroup: string | null; targets: Record<string, number> }[];
  variants: {
    competency: string;
    enabledTracks: string[];
    disabledTracks: string[];
    overrides: { skillId: string; level: string; target: number }[];
    excludedSkills: string[];
    extraSkills: { skillId: string; track: string | null; isCore: boolean; targets: Record<string, number> }[];
    notes: string;
  }[];
};

export function getJobRoles(status?: string, competency?: string, q?: string): Promise<{ items: JobRoleListItem[] }> {
  const params = new URLSearchParams();
  if (status && status !== "All") params.set("status", status);
  if (competency && competency !== "All") params.set("competency", competency);
  if (q) params.set("q", q);
  const query = params.toString();
  return readOk(`/api/catalogue/roles${query ? `?${query}` : ""}`);
}

export function getJobRole(id: string): Promise<JobRoleDetail> {
  return readOk(`/api/catalogue/roles/${id}`);
}

export async function saveJobRole(id: string | undefined, body: JobRoleWrite): Promise<{ id: string; version: number; status: string; validation: JobRoleDetail["validation"] }> {
  const response = id ? await putJson(`/api/catalogue/roles/${id}`, body) : await postJson("/api/catalogue/roles", body);
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as { id: string; version: number; status: string; validation: JobRoleDetail["validation"] };
}

export async function submitJobRole(id: string, variantIds: string[], comment: string): Promise<void> {
  const response = await postJson(`/api/catalogue/roles/${id}/submit`, { variantIds, comment });
  if (!response.ok) throw new Error(await readError(response));
}

export async function decideJobRoleVariant(variantId: string, decision: string, comment: string): Promise<{ status: string }> {
  const response = await postJson(`/api/catalogue/variants/${variantId}/approve`, { decision, comment });
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as { status: string };
}

export function getJobRolesSummary(competency?: string): Promise<RoleListSummary> {
  const query = competency && competency !== "All" ? `?competency=${encodeURIComponent(competency)}` : "";
  return readOk(`/api/catalogue/roles/summary${query}`);
}

export async function submitVariantVersions(variantVersionIds: string[], comment: string): Promise<void> {
  const response = await postJson("/api/catalogue/variant-versions/submit", { variantVersionIds, comment });
  if (!response.ok) throw new Error(await readError(response));
}

export function getActivationQueue(): Promise<ActivationQueue> {
  return readOk("/api/catalogue/activation-queue");
}

export type ActivationCheckItem = {
  key: string;
  severity: string;
  status: string;
  label: string;
  detail: string;
  action: string | null;
  short: string | null;
};

export type ActivationDiff = {
  againstVersion: number;
  levels: string[];
  added: { skillId: string; targets: Record<string, number> }[];
  removed: { skillId: string; targets: Record<string, number> }[];
  targetChanges: { skillId: string; level: string; from: number; to: number }[];
};

export type ActivationCheckBundle = {
  checks: ActivationCheckItem[];
  diff: ActivationDiff | null;
  impact: { employeesOnVariant: number; readinessNow: number | null; readinessAfter: number | null } | null;
};

export type ActivationPendingRow = {
  variantVersionId: string;
  variantId: string;
  roleName: string;
  roleCode: string;
  competency: string;
  version: number;
  isRevision: boolean;
  approvedBy: string | null;
  approvedAt: string | null;
  approvedWithComments: boolean;
  approvalNotes: string | null;
  notesAcknowledged: boolean;
  replaces: { version: number; effectiveFrom: string | null } | null;
  managersToNotify: number;
  employeesOnOlderVersion: number | null;
  readinessNow: number | null;
  readinessAfter: number | null;
  blocked: boolean;
  blockReason: string | null;
  checks: ActivationCheckItem[];
  readinessWindowDays: number;
};

export const ROLE_READINESS_WINDOW_PRESETS = [60, 90, 120, 180] as const;

export type ActivationScheduledRow = {
  activationId: string;
  variantVersionId: string;
  variantId: string;
  roleName: string;
  roleCode: string;
  competency: string;
  version: number;
  goLiveAt: string;
  notifyScope: string;
};

export type ActivationRecentRow = {
  variantVersionId: string;
  activationId: string | null;
  roleName: string;
  roleCode: string;
  competency: string;
  version: number;
  goLiveAt: string;
  activatedBy: string | null;
  managersNotified: number;
  status: string;
};

export type ActivationCentre = {
  summary: { readyCount: number; blockedCount: number; scheduledCount: number; recentCount: number };
  pending: ActivationPendingRow[];
  scheduled: ActivationScheduledRow[];
  recent: ActivationRecentRow[];
};

export function getActivationCentre(): Promise<ActivationCentre> {
  return readOk("/api/catalogue/activation-centre");
}

export type ActivationAudienceRow = { competency: string; managers: number; employees: number };

export function getActivationAudience(): Promise<ActivationAudienceRow[]> {
  return readOk("/api/catalogue/activation-audience");
}

export function getActivationChecks(variantVersionId: string): Promise<ActivationCheckBundle> {
  return readOk(`/api/catalogue/variant-versions/${variantVersionId}/activation-checks`);
}

export async function acknowledgeApprovalNotes(variantVersionId: string): Promise<void> {
  const response = await postJson(`/api/catalogue/variant-versions/${variantVersionId}/approval-notes/acknowledge`, {});
  if (!response.ok) throw new Error(await readError(response));
}

export type ActivationCommitResult = {
  activated: number;
  scheduled: number;
  skipped: { variantVersionId: string; reason: string }[];
  batchId: string | null;
};

export async function setVariantReadinessWindow(variantId: string, readinessWindowDays: number): Promise<number> {
  const response = await patchJson(`/api/catalogue/variants/${variantId}/readiness-window`, { readinessWindowDays });
  if (!response.ok) throw new Error(await readError(response));
  const body = (await response.json()) as { readinessWindowDays: number };
  return body.readinessWindowDays;
}

export async function commitActivations(body: {
  variantVersionIds: string[];
  mode: "now" | "scheduled";
  goLiveAt?: string;
  notifyScope: "competency_managers" | "none";
  note?: string;
  readinessWindowDays?: number;
}): Promise<ActivationCommitResult> {
  const response = await postJson("/api/catalogue/activations", body);
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as ActivationCommitResult;
}

export async function rescheduleActivation(activationId: string, goLiveAt: string): Promise<void> {
  const response = await patchJson(`/api/catalogue/activations/${activationId}`, { goLiveAt });
  if (!response.ok) throw new Error(await readError(response));
}

export async function cancelActivation(activationId: string): Promise<void> {
  const response = await deleteJson(`/api/catalogue/activations/${activationId}`);
  if (!response.ok) throw new Error(await readError(response));
}

export async function retireVariantVersion(variantVersionId: string): Promise<void> {
  const response = await postJson(`/api/catalogue/variant-versions/${variantVersionId}/retire`, {});
  if (!response.ok) throw new Error(await readError(response));
}

export type LdHomeOverview = {
  attention: {
    newRequests: number;
    waitingLead: number;
    changesRequested: number;
    readyToActivate: number;
    readyToActivateReady?: number;
    readyToActivateBlocked?: number;
    scheduledThisWeek: number;
    scheduledThisWeekItems?: { roleName: string; competency: string; goLiveDate: string }[];
    reviewsOver7: number;
  };
  competencies: {
    name: string;
    lead: string | null;
    rolesLinked: number;
    activeRoles: number;
    inReview: number;
    drafts: number;
    openRequests: number;
  }[];
  cycle: null | {
    cycleId: string;
    name: string;
    deadline: string | null;
    daysLeft: number;
    done: number;
    total: number;
    competencies: { name: string; confirmed: number; revised: number; pending: number }[];
  };
  activity: { at: string; kind: string; text: string }[];
};

export function getCatalogueHome(): Promise<LdHomeOverview> {
  return readOk("/api/catalogue/home");
}

export async function activateVariantVersions(variantVersionIds: string[], effectiveFrom: string): Promise<void> {
  const response = await postJson("/api/catalogue/variant-versions/activate", { variantVersionIds, effectiveFrom });
  if (!response.ok) throw new Error(await readError(response));
}

export async function activateVariantVersion(variantVersionId: string, effectiveFrom: string): Promise<void> {
  const response = await postJson(`/api/catalogue/variant-versions/${variantVersionId}/activate`, { effectiveFrom });
  if (!response.ok) throw new Error(await readError(response));
}

export async function cancelVariantSchedule(variantVersionId: string): Promise<void> {
  const response = await postJson(`/api/catalogue/variant-versions/${variantVersionId}/cancel-schedule`, {});
  if (!response.ok) throw new Error(await readError(response));
}

export async function reviseJobVariant(variantId: string): Promise<void> {
  const response = await postJson(`/api/catalogue/variants/${variantId}/revise`, {});
  if (!response.ok) throw new Error(await readError(response));
}

export type BenchmarkCycleResult = {
  cycleId: string;
  name: string;
  draftsCreated: number;
  skipped: number;
};

export type StatusHistoryEntry = {
  id: string;
  changedAt: string;
  oldStatus: string | null;
  newStatus: string;
  changedBy: string;
  note: string;
};

export type ReviewComment = {
  id: string;
  type: string;
  skillCode: string | null;
  skillName: string | null;
  level: string | null;
  currentTarget: number | null;
  suggestedTarget: number | null;
  text: string;
  status: string;
  authorId: string;
  createdAt: string;
};

export async function startBenchmarkCycle(name: string, startDate: string, competencies: string[]): Promise<BenchmarkCycleResult> {
  const response = await postJson("/api/catalogue/benchmark-cycles", { name, startDate, competencies });
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as BenchmarkCycleResult;
}

export type BenchmarkCycleListItem = {
  id: string;
  name: string;
  startDate: string;
  endDate: string | null;
  status: string;
  createdAt: string;
  variantCount: number;
  statusCounts: Record<string, number>;
};

export type BenchmarkCycleVariantRow = {
  variantVersionId: string;
  roleFamilyId: string;
  roleName: string;
  roleCode: string;
  variantId: string;
  competency: string;
  version: number;
  status: string;
  round: number;
  scheduledFor: string | null;
  effectiveFrom: string | null;
};

export type BenchmarkCycleDetail = {
  id: string;
  name: string;
  startDate: string;
  endDate: string | null;
  status: string;
  createdAt: string;
  createdBy: string;
  variants: BenchmarkCycleVariantRow[];
};

export type VariantVersionProfile = {
  variantVersionId: string;
  roleFamilyId: string;
  roleName: string;
  roleCode: string;
  variantId: string;
  competency: string;
  versionNumber: number;
  status: string;
  round: number;
  scheduledFor: string | null;
  effectiveFrom: string | null;
  cycleId: string | null;
  cycleName: string | null;
  cycleStartDate: string | null;
  cycleStatus: string | null;
  detail: JobRoleDetail;
};

export function getBenchmarkCycles(): Promise<{ items: BenchmarkCycleListItem[] }> {
  return readOk("/api/catalogue/benchmark-cycles");
}

export function getBenchmarkCycle(id: string): Promise<BenchmarkCycleDetail> {
  return readOk(`/api/catalogue/benchmark-cycles/${id}`);
}

export function getVariantVersionProfile(variantVersionId: string): Promise<VariantVersionProfile> {
  return readOk(`/api/catalogue/variant-versions/${variantVersionId}`);
}

export function getVariantStatusHistory(variantId: string): Promise<{ items: StatusHistoryEntry[] }> {
  return readOk(`/api/catalogue/variants/${variantId}/status-history`);
}

export function getVariantComments(variantVersionId: string): Promise<{ items: ReviewComment[] }> {
  return readOk(`/api/catalogue/variant-versions/${variantVersionId}/comments`);
}

export async function acceptReviewComment(commentId: string): Promise<void> {
  const response = await postJson(`/api/catalogue/review-comments/${commentId}/accept`, {});
  if (!response.ok) throw new Error(await readError(response));
}

export async function resolveReviewComment(commentId: string): Promise<void> {
  const response = await postJson(`/api/catalogue/review-comments/${commentId}/resolve`, {});
  if (!response.ok) throw new Error(await readError(response));
}

export async function activateJobVariant(id: string, effectiveFrom: string): Promise<void> {
  const response = await postJson(`/api/catalogue/variants/${id}/activate`, { effectiveFrom });
  if (!response.ok) throw new Error(await readError(response));
}

export async function createSkillLanguageArea(body: { name: string; description: string }): Promise<SkillLanguageArea> {
  const response = await postJson("/api/catalogue/skill-language/areas", body);
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as SkillLanguageArea;
}

export async function createSkillLanguageGroup(body: { areaId: string; name: string; description: string }): Promise<SkillLanguageGroup> {
  const response = await postJson("/api/catalogue/skill-language/groups", body);
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as SkillLanguageGroup;
}

export async function createSkillLanguageSkill(body: {
  areaId: string;
  groupId?: string | null;
  newGroupName?: string;
  name: string;
  type: string;
  definition: string;
  aliases: string[];
}): Promise<SkillLanguageSkill> {
  const response = await postJson("/api/catalogue/skill-language/skills", body);
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as SkillLanguageSkill;
}

export async function importSkillLanguage(body: { format: "json" | "csv"; text: string }): Promise<{ areas: number; groups: number; skills: number; skipped: number }> {
  const response = await postJson("/api/catalogue/skill-language/import", body);
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as { areas: number; groups: number; skills: number; skipped: number };
}

export function saveTaxonomyDraft(body: {
  practices: { code: string; name: string; competencies: { code: string; name: string; skills: { code: string; name: string }[] }[] }[];
  proficiencies: { code: string; name: string; rank: number }[];
}): Promise<void> {
  return postJson("/api/catalogue/taxonomy/draft", body).then(async (response) => {
    if (!response.ok) throw new Error(await readError(response));
  });
}

export function getCatalogueBenchmark(profileId: string): Promise<CatalogueBenchmark> {
  return readOk(`/api/catalogue/benchmark?profileId=${encodeURIComponent(profileId)}`);
}

export function getProfileRequests(): Promise<ProfileRequest[]> {
  return readOk<{ requests?: ProfileRequest[] }>("/api/catalogue/requests").then((body) => body.requests ?? []);
}

export function openProfileRequest(requestId: string, body: { profileName: string; frameworkCode: string; levelCode: string }): Promise<void> {
  return postJson(`/api/catalogue/requests/${requestId}/open`, body).then(async (response) => {
    if (!response.ok) throw new Error(await readError(response));
  });
}

export function getApprovals(): Promise<SentDraft[]> {
  return readOk<{ drafts?: SentDraft[] }>("/api/catalogue/approvals").then((body) => body.drafts ?? []);
}

export function sendDraft(benchmarkVersionId: string): Promise<void> {
  return postJson("/api/catalogue/submissions", { benchmarkVersionId }).then(async (response) => {
    if (!response.ok) throw new Error(await readError(response));
  });
}

export function getCatalogueReview(): Promise<SentDraft[]> {
  return readOk<{ drafts?: SentDraft[] }>("/api/catalogue/review").then((body) => body.drafts ?? []);
}

export function getCatalogueOverview(): Promise<CatalogueOverview> {
  return readOk("/api/catalogue/overview");
}

export type BoardSkill = {
  skillId: string;
  code: string;
  name: string;
  category: string;
  rank: number | null;
  levelSet: boolean;
  suggestedRank: number | null;
};

export type BoardProfile = {
  profileId: string;
  code: string;
  name: string;
  purpose: string;
  band: string;
  family: string;
  competencyCode: string;
  frameworkName: string;
  levelName: string;
  benchmarkVersionId: string | null;
  taxonomyVersionId: string | null;
  versionNumber: number | null;
  status: string | null;
  publishedAt: string | null;
  sentAt: string | null;
  sent: boolean;
  skills: BoardSkill[];
};

export type BoardCompetency = {
  code: string;
  name: string;
  practiceCode: string;
  practiceName: string;
  comLead: string;
  approvalStatus: string;
  profiles: BoardProfile[];
};

export type BoardTaxonomy = {
  taxonomyVersionId: string;
  versionNumber: number;
  status: string;
  skills: {
    skillId: string;
    code: string;
    name: string;
    category: string;
    definition: string;
    status: string;
    competencyCode: string;
    competencyName: string;
    practiceCode: string;
    practiceName: string;
  }[];
  proficiencies: { code: string; name: string; rank: number; meaning: string }[];
};

export type CatalogueBoard = {
  competencies: BoardCompetency[];
  profiles: BoardProfile[];
  taxonomy: BoardTaxonomy | null;
  requests: ProfileRequest[];
  overlaps: { title: string; detail: string }[];
  cycle: { cycleName: string; dueOn: string | null; selfAssessment: boolean; managerValidation: boolean; workEvidence: boolean } | null;
  baselines: { profileName: string; versionNumber: number; publishedAt: string | null; comLead: string }[];
  snapshots: CatalogueOverview["snapshots"];
  attention: { tone: string; title: string; detail: string; action: string; screen: string }[];
  counts: { requests: number; approvals: number; activation: number };
};

export function getCatalogueBoards(): Promise<CatalogueBoard> {
  return readOk<CatalogueBoard>("/api/catalogue/boards").then((body) => ({
    competencies: body.competencies ?? [],
    profiles: body.profiles ?? [],
    taxonomy: body.taxonomy ?? null,
    requests: body.requests ?? [],
    overlaps: body.overlaps ?? [],
    cycle: body.cycle ?? null,
    baselines: body.baselines ?? [],
    snapshots: body.snapshots ?? [],
    attention: body.attention ?? [],
    counts: body.counts ?? { requests: 0, approvals: 0, activation: 0 },
  }));
}

export async function createCatalogueProfile(body: {
  profileName: string;
  frameworkCode: string;
  levelCode: string;
  purpose: string;
  band: string;
  family: string;
  competencyCode: string;
}): Promise<string> {
  const response = await postJson("/api/catalogue/profiles", body);
  if (!response.ok) throw new Error(await readError(response));
  const created = await response.json() as { profile?: { profileId?: string } };
  return created.profile?.profileId ?? "";
}

export async function activateTaxonomySkill(code: string): Promise<void> {
  const response = await postJson("/api/catalogue/taxonomy/activate", { code });
  if (!response.ok) throw new Error(await readError(response));
}

export type SkillAverage = {
  skillCode: string;
  skillName: string;
  declaredBy: number;
  declaredAverage: number | null;
  assessedAverage: number | null;
  aliasCount: number;
};

export function getSkillAverages(): Promise<{ averages: SkillAverage[]; note: string | null }> {
  return readOk<{ averages?: SkillAverage[]; note?: string | null }>("/api/studio/skill-averages").then((body) => ({
    averages: body.averages ?? [],
    note: body.note ?? null,
  }));
}

export type StudioMeasures = {
  exposure: { skillCode: string; itemLabel: string; exposedCount: number; ceilingPercent: number }[];
  selection: { sittingLabel: string; stepNumber: number; skillCode: string; ruleName: string; estimate: number; band: number; outcome: string }[];
  stopping: { ruleName: string; detail: string; stopBand: number; itemCap: number }[];
  itemStatistics: { skillCode: string; itemCount: number; difficulty: number; discrimination: number; medianSeconds: number; disposition: string }[];
  geography: { placeName: string; invitedCount: number; satCount: number; medianSeconds: number; notStartedCount: number; targetPercent: number }[];
  agreements: { skillCode: string; skillName: string; sampleCount: number; exactPercent: number; adjacentPercent: number; weightedAgreement: number }[];
  bankDepth: { skillCode: string; populationBand: string; typedPercent: number; spread: number[]; smeName: string; state: string }[];
  bankPlans: { skillCode: string; currentCount: number; targetDepth: number; authorName: string; reviewerName: string; dueOn: string; phase: string }[];
  rollingGroups: { talentGroup: string; joinedCount: number; assessedCount: number; planCount: number; waitingCount: number }[];
  rollingSteps: { sortOrder: number; title: string; detail: string }[];
  blockers: { title: string; detail: string; stateLabel: string }[];
  experts: { smeId: string; domainName: string; expertName: string; credentials: string; skillsOwned: string; authoredCount: number; reviewedCount: number; signedOn: string | null }[];
  criteria: { itemId: string; skillCode: string; prompt: string; criterionName: string; weightPercent: number; description: string; machineScore: number; humanScore: number }[];
  records: { itemId: string; anchorSkill: string; targetLevel: string; itemType: string; rubricReference: string; authorName: string; reviewerName: string; versionLabel: string; statusLabel: string }[];
  versions: { itemId: string; versionLabel: string; recordedOn: string; note: string }[];
  scorecard: { completed: number; open: number; durationSeconds: number; invited: number; sat: number; notStarted: number; questions: { question: string; answer: string; stateLabel: string }[] };
  heldNote: string;
};

export function getStudioMeasures(): Promise<StudioMeasures> {
  return readOk<StudioMeasures>("/api/studio/measures").then((body) => ({
    exposure: body.exposure ?? [],
    selection: body.selection ?? [],
    stopping: body.stopping ?? [],
    itemStatistics: body.itemStatistics ?? [],
    geography: body.geography ?? [],
    agreements: body.agreements ?? [],
    bankDepth: body.bankDepth ?? [],
    bankPlans: body.bankPlans ?? [],
    rollingGroups: body.rollingGroups ?? [],
    rollingSteps: body.rollingSteps ?? [],
    blockers: body.blockers ?? [],
    experts: body.experts ?? [],
    criteria: body.criteria ?? [],
    records: body.records ?? [],
    versions: body.versions ?? [],
    scorecard: body.scorecard ?? { completed: 0, open: 0, durationSeconds: 0, invited: 0, sat: 0, notStarted: 0, questions: [] },
    heldNote: body.heldNote ?? "",
  }));
}

export async function publishBenchmark(benchmarkVersionId: string): Promise<void> {
  const response = await postJson("/api/benchmarks/publish", { benchmarkVersionId });
  if (!response.ok) throw new Error(await readError(response));
}

export type AdminGrant = {
  grantId: string;
  subjectId: string;
  workspace: string;
  grantedAt: string;
};

export type ResidencyEntity = {
  legalEntityId: string;
  displayName: string;
};

export type ZoneResidency = {
  zoneId: string;
  displayName: string;
  status: string;
  legalEntities: ResidencyEntity[];
};

export type ConnectorStatus = {
  connectorId: string;
  connectorType: string;
  enabled: boolean;
  endpoint: string | null;
};

export type ModelRegistration = {
  modelId: string;
  modelName: string;
  purpose: string;
  connected: boolean;
};

export type AuditRecord = {
  auditId: string;
  subjectId: string;
  action: string;
  recordType: string;
  recordId: string;
  occurredAt: string;
};

export type MalpracticeCase = {
  caseId: string;
  sittingId: string;
  status: string;
  openedBy: string;
  openedAt: string;
};

export type ExportType = {
  code: string;
  description: string;
};

export type PersonalMetadata = {
  exportId: string;
  subjectId: string;
  displayName: string;
  legalEntityId: string;
  countryCode: string;
  employmentStatus: string;
  workspaces: string[];
};

export type AdminCompetency = {
  competencyId: string;
  code: string;
  displayName: string;
  employeeCount?: number;
  leadEmail?: string | null;
  jobRoleCount?: number;
};

export type AdminJobRole = {
  profileId: string;
  code: string;
  displayName: string;
  band: string;
  competencyCode: string;
  purpose: string;
  skills: string[];
};

export type AdminPerson = {
  employeeId: string;
  email: string;
  displayName: string;
  employmentStatus: string;
  personalLearningAssigned: boolean;
  countryCode: string;
  managerEmployeeId: string | null;
  managerEmail: string | null;
  designationCode: string | null;
  designationName: string | null;
  jobProfileId: string | null;
  jobProfileName: string | null;
  competencies: string[];
  workspaces: string[];
};

export type AdminDesignation = {
  designationCode: string;
  displayName: string;
  rank: number;
};

export function getAdminCompetencies(): Promise<AdminCompetency[]> {
  return readOk<{ competencies?: AdminCompetency[] }>("/api/admin/competencies").then((body) => body.competencies ?? []);
}

export function getAdminDesignations(): Promise<AdminDesignation[]> {
  return readOk<{ designations?: AdminDesignation[] }>("/api/admin/designations").then((body) => body.designations ?? []);
}

export function getAdminJobRoles(competencyCode?: string): Promise<AdminJobRole[]> {
  const query = competencyCode ? `?competencyCode=${encodeURIComponent(competencyCode)}` : "";
  return readOk<{ jobRoles?: AdminJobRole[] }>(`/api/admin/job-roles${query}`).then((body) => body.jobRoles ?? []);
}

export function getAdminPeople(params: {
  competencyId?: string;
  workspace?: string;
  designationCode?: string;
  q?: string;
}): Promise<AdminPerson[]> {
  const query = new URLSearchParams();
  if (params.competencyId) query.set("competencyId", params.competencyId);
  if (params.workspace) query.set("workspace", params.workspace);
  if (params.designationCode) query.set("designationCode", params.designationCode);
  if (params.q) query.set("q", params.q);
  const suffix = query.toString();
  return readOk<{ people?: AdminPerson[] }>(`/api/admin/people${suffix ? `?${suffix}` : ""}`).then((body) => body.people ?? []);
}

export async function createAdminCompetency(name: string, leadEmail: string, code?: string): Promise<AdminCompetency> {
  const response = await postJson("/api/admin/competencies", { name, leadEmail, code: code ?? "" });
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as AdminCompetency;
}

export async function updateAdminCompetency(
  competencyId: string,
  name: string,
  leadEmail: string,
  code?: string,
): Promise<AdminCompetency> {
  const response = await fetch(`/api/admin/competencies/${encodeURIComponent(competencyId)}`, {
    method: "PATCH",
    headers: {
      Accept: "application/json",
      "Content-Type": "application/json",
      ...(requestToken ? { RequestVerificationToken: requestToken } : {}),
    },
    body: JSON.stringify({ name, leadEmail, code: code ?? "" }),
  });
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as AdminCompetency;
}

export async function updateAdminPerson(
  employeeId: string,
  displayName: string,
  managerEmail: string,
  designationCode?: string,
): Promise<void> {
  const response = await fetch(`/api/admin/people/${encodeURIComponent(employeeId)}`, {
    method: "PATCH",
    headers: {
      Accept: "application/json",
      "Content-Type": "application/json",
      ...(requestToken ? { RequestVerificationToken: requestToken } : {}),
    },
    body: JSON.stringify({ displayName, managerEmail, designationCode: designationCode || undefined }),
  });
  if (!response.ok && response.status !== 204) throw new Error(await readError(response));
}

export async function createAdminPerson(body: {
  email: string;
  displayName: string;
  managerEmail: string;
  competencyId: string;
  designationCode: string;
}): Promise<{ employeeId: string; email: string; displayName: string }> {
  const response = await postJson("/api/admin/people", body);
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as { employeeId: string; email: string; displayName: string };
}

export async function assignAdminCompetency(email: string, competencyId: string): Promise<void> {
  const response = await postJson("/api/admin/people/competencies", { email, competencyId });
  if (!response.ok && response.status !== 204) throw new Error(await readError(response));
}

export async function createAdminJobProfile(body: {
  profileName: string;
  competencyCode: string;
  frameworkCode?: string;
  levelCode?: string;
  purpose?: string;
  band?: string;
  family?: string;
}): Promise<void> {
  const response = await postJson("/api/admin/job-profiles", body);
  if (!response.ok) throw new Error(await readError(response));
}

export function getAdminGrants(): Promise<AdminGrant[]> {
  return readOk<{ grants?: AdminGrant[] }>("/api/admin/grants").then((body) => body.grants ?? []);
}

export async function grantWorkspace(subjectId: string, workspace: string): Promise<void> {
  const response = await postJson("/api/admin/grants", { subjectId, workspace });
  if (!response.ok) throw new Error(await readError(response));
}

export async function revokeWorkspace(subjectId: string, workspace: string): Promise<void> {
  const response = await postJson("/api/admin/grants/revoke", { subjectId, workspace });
  if (!response.ok && response.status !== 204) throw new Error(await readError(response));
}

export function getAdminSecurity(): Promise<{ residency: ZoneResidency | null; connectors: ConnectorStatus[] }> {
  return readOk<{ residency?: ZoneResidency | null; connectors?: ConnectorStatus[] }>("/api/admin/security").then((body) => ({
    residency: body.residency ?? null,
    connectors: body.connectors ?? [],
  }));
}

export function getAdminModels(): Promise<ModelRegistration[]> {
  return readOk<{ models?: ModelRegistration[] }>("/api/admin/models").then((body) => body.models ?? []);
}

export function getAdminAudit(): Promise<AuditRecord[]> {
  return readOk<{ records?: AuditRecord[] }>("/api/admin/audit").then((body) => body.records ?? []);
}

export function getMalpracticeCases(): Promise<MalpracticeCase[]> {
  return readOk<{ cases?: MalpracticeCase[] }>("/api/admin/malpractice").then((body) => body.cases ?? []);
}

export async function openMalpracticeCase(sittingId: string, status: string): Promise<void> {
  const response = await postJson("/api/admin/malpractice", { sittingId, status });
  if (!response.ok) throw new Error(await readError(response));
}

export function getAdminIntegrations(): Promise<ConnectorStatus[]> {
  return readOk<{ connectors?: ConnectorStatus[] }>("/api/admin/integrations").then((body) => body.connectors ?? []);
}

export function getAdminExports(): Promise<ExportType[]> {
  return readOk<{ types?: ExportType[] }>("/api/admin/exports").then((body) => body.types ?? []);
}

export async function exportPersonalMetadata(subjectId: string): Promise<PersonalMetadata> {
  const response = await postJson("/api/admin/exports/personal", { subjectId });
  if (!response.ok) throw new Error(await readError(response));
  const body = (await response.json()) as PersonalMetadata;
  return { ...body, workspaces: body.workspaces ?? [] };
}

export async function signOut(): Promise<void> {
  const response = await postJson("/api/signout", {});
  if (response.status !== 204) throw new Error(await readError(response));
  requestToken = "";
}

export type ManagerAttention = {
  yetToBeMapped: number;
  profilesPending: number;
  overdue: number;
  rolesChanged: number;
  unread: number;
};

export type ManagerOverview = {
  attention: ManagerAttention;
  newRoles: { noticeId: string; variantId: string | null; role: string; version: number; note: string; message: string; at: string }[];
  summary: { teamSize: number; mapped: number; yetToBeMapped: number; profilesPending: number; averageReadiness: number };
  recent: { kind: string; summary: string; at: string }[];
  competencyName: string;
};

export type ManagerPerson = {
  employeeId: string;
  name: string;
  designation: string;
  addedOn: string;
  daysOnTeam: number;
  profileStatus: string;
  profilePending: boolean;
  roleRetired: boolean;
  overdue: boolean;
  provisional: boolean;
  official: boolean;
  suggestedLevel: string | null;
  role: string | null;
  variantId: string | null;
  level: string | null;
  track: string | null;
  readiness: number | null;
  changed: boolean;
  versionLabel: string | null;
  gaps: string[];
  roleReadiness: {
    dayCount: number;
    windowDays: number;
    pctWindowUsed: number;
    clearedCount: number;
    totalSkills: number;
    retakePendingCount: number;
    isOverdue: boolean;
  } | null;
};

export type ManagerProfileSkill = {
  skillId: string;
  code: string;
  name: string;
  selfLevel: number;
  managerLevel: number | null;
  status: string;
  reason: string | null;
};

export type ManagerFit = {
  readinessPct: number;
  skills: { skillId: string; name: string; target: number; current: number; gap: number; countsForReadiness: boolean; choiceGroup: string | null }[];
  gaps: { name: string; target: number; current: number; gap: number }[];
};

export type ManagerPersonDetail = {
  person: ManagerPerson;
  tagged: boolean;
  profileDone: boolean;
  roleAssigned: boolean;
  profileSkills: ManagerProfileSkill[];
  roleFit: ManagerFit | null;
  history: { role: string; level: string; track: string | null; type: string; from: string; to: string | null; provisional: boolean; endReason: string | null; reason: string | null }[];
};

export type ManagerRoleCard = {
  variantId: string;
  name: string;
  code: string;
  version: number;
  liveOn: string | null;
  levels: string[];
  tracks: string[];
  holders: number;
};

export type ManagerRoleDetail = ManagerRoleCard & {
  summary: string;
  skills: { code: string; name: string; track: string | null; core: boolean; choiceGroup: string | null; targets: Record<string, number> }[];
};

export type ManagerRoleChange = {
  variantId: string;
  role: string;
  version: number;
  changes: string[];
  people: { employeeId: string; name: string; readinessBefore: number | null; readinessAfter: number }[];
};

export type ManagerGaps = {
  unconfirmed: number;
  skills: { code: string; name: string; below: number; inRole: number; people: { employeeId: string; name: string; current: number; target: number }[] }[];
};

export type ManagerNotice = { id: string; type: string; message: string; at: string; unread: boolean };

export type ManagerChoice = {
  variantId: string;
  level?: string | null;
  track?: string | null;
  growthVariantId?: string | null;
  growthLevel?: string | null;
  growthTrack?: string | null;
};

export function getManagerOverview(): Promise<ManagerOverview> {
  return readJson<ManagerOverview>("/api/manager/overview");
}

export function getManagerTeam(mapped: boolean): Promise<ManagerPerson[]> {
  return readJson<ManagerPerson[]>(`/api/manager/team?mapped=${mapped ? "true" : "false"}`);
}

export function getManagerPerson(employeeId: string): Promise<ManagerPersonDetail> {
  return readJson<ManagerPersonDetail>(`/api/manager/team/${encodeURIComponent(employeeId)}`);
}

export function previewManagerRole(employeeId: string, variantId: string, level: string, track: string): Promise<ManagerFit> {
  const query = new URLSearchParams({ variantId, level, track });
  return readJson<ManagerFit>(`/api/manager/team/${encodeURIComponent(employeeId)}/preview?${query.toString()}`);
}

export function getManagerRoles(): Promise<ManagerRoleCard[]> {
  return readJson<ManagerRoleCard[]>("/api/manager/roles");
}

export function getManagerRole(variantId: string): Promise<ManagerRoleDetail> {
  return readJson<ManagerRoleDetail>(`/api/manager/roles/${variantId}`);
}

export function getManagerRoleChange(variantId: string): Promise<ManagerRoleChange> {
  return readJson<ManagerRoleChange>(`/api/manager/roles/${variantId}/change`);
}

export function getManagerGaps(role?: string): Promise<ManagerGaps> {
  return readJson<ManagerGaps>(role ? `/api/manager/skill-gaps?role=${encodeURIComponent(role)}` : "/api/manager/skill-gaps");
}

export function getManagerNotices(): Promise<ManagerNotice[]> {
  return readJson<ManagerNotice[]>("/api/manager/notifications");
}

function managerPost(path: string, body: unknown) {
  return postJson(path, body).then(async (response) => {
    if (!response.ok) throw new Error(await readError(response));
    return response.json() as Promise<unknown>;
  });
}

export function assignManagerRole(employeeId: string, choice: ManagerChoice) {
  return managerPost(`/api/manager/team/${encodeURIComponent(employeeId)}/assign`, choice);
}

export function preselectManagerRole(employeeId: string, choice: ManagerChoice) {
  return managerPost(`/api/manager/team/${encodeURIComponent(employeeId)}/preselect`, choice);
}

export function changeManagerRole(employeeId: string, choice: ManagerChoice & { reason: string }) {
  return managerPost(`/api/manager/team/${encodeURIComponent(employeeId)}/change`, choice);
}

export function removeManagerRole(employeeId: string) {
  return managerPost(`/api/manager/team/${encodeURIComponent(employeeId)}/remove`, {});
}

export type RoleMappingAssignmentSummary = {
  assignmentId: string;
  decisionStatus: string;
  roleName: string | null;
  level: string | null;
  track: string | null;
  managerComment: string | null;
  rejectionReason: string | null;
  proposedAt: string;
  decidedAt: string | null;
  replacesAssignmentId: string | null;
};

export type RoleMappingReportee = {
  employeeId: string;
  name: string;
  profileStatus: string;
  hasCompleteProfile: boolean;
  lastRemindedAt: string | null;
  latestAssignment: RoleMappingAssignmentSummary | null;
};

export function getManagerRoleMappingReportees(): Promise<RoleMappingReportee[]> {
  return readJson<RoleMappingReportee[]>("/api/manager/role-mapping/reportees");
}

export function nudgeManagerProfile(employeeId: string) {
  return managerPost(`/api/manager/role-mapping/team/${encodeURIComponent(employeeId)}/nudge`, {});
}

export function assignRoleMappingRole(
  employeeId: string,
  body: { variantId: string; level: string; track: string | null; managerComment: string | null },
) {
  return managerPost(`/api/manager/role-mapping/team/${encodeURIComponent(employeeId)}/assign`, body);
}

export type RoleMappingPendingAssignment = {
  assignmentId: string;
  roleName: string;
  level: string;
  track: string | null;
  managerComment: string | null;
  proposedAt: string;
  managerDisplayName: string;
};

function employeePost(path: string, body: unknown) {
  return postJson(path, body).then(async (response) => {
    if (!response.ok) throw new Error(await readError(response));
    return response.json() as Promise<unknown>;
  });
}

export type EmployeeRoleSkillRow = {
  skillCode: string;
  name: string;
  benchmark: number;
  verifiedLevel: number | null;
  status: string | null;
  isCore: boolean;
};

export type EmployeeRolePage = {
  lifecycle: "none" | "pending" | "pursuing" | "active";
  pending: RoleMappingPendingAssignment | null;
  banner: { title: string; detail: string } | null;
  header: {
    roleName: string;
    levelCode: string;
    trackName: string | null;
    summary: string;
    chips: { label: string; value: string }[];
    showTracks: boolean;
  } | null;
  coreAtTarget: number;
  coreAssessable: number;
  benchmarkAchieved: boolean;
  sections: { title: string; hint: string | null; skills: EmployeeRoleSkillRow[] }[];
};

export function getEmployeeRolePage(): Promise<EmployeeRolePage> {
  return readJson<EmployeeRolePage>("/api/employee/role");
}

export type EmployeeHomeScreen = {
  displayName: string;
  state: "none" | "pending" | "pursuing";
  roleTitle: string | null;
  pending: {
    managerDisplayName: string;
    managerComment: string | null;
    assignedRoleTitle: string;
  } | null;
  readiness: { met: number; total: number; gaps: number; notAssessed: number };
  assessments: { readyNow: number; readyForRetake: number; onCooldown: number; locked: boolean };
  learningPath: { stepsPassed: number; stepsTotal: number; hoursLeft: number; estFinishDate: string | null };
  studyPace: { hoursPerWeek: number; estFinishDate: string | null };
  skills: { addedByYou: number; fromRole: number };
  upNext: {
    kind: string;
    tag: string;
    title: string;
    meta: string;
    detail: string;
    actionLabel: string;
    primary: boolean;
    navigate: string;
  }[];
};

export function getEmployeeHomeScreen(): Promise<EmployeeHomeScreen> {
  return readJson<EmployeeHomeScreen>("/api/employee/home");
}

export type EmployeeHomeTimelineRole = {
  roleName: string;
  assignedAt: string;
  dueAt: string;
  windowDays: number;
  dayCount: number;
  daysLeft: number;
  pctWindowUsed: number;
  isOverdue: boolean;
  retakePolicy: { cooldownDays: number };
};

export type EmployeeHomeTimelineMetrics = {
  expectedCleared: number;
  actualCleared: number;
  clearedGap: number;
  expectedStarted: number;
  actualStarted: number;
  startedGap: number;
  takenCount: number;
  retakePendingCount: number;
  totalSkills: number;
};

export type EmployeeHomeTimelineCheckpoint = {
  checkpointPercent: number;
  checkpointDay: number;
  expectedCleared: number;
  expectedStarted: number;
};

export type EmployeeHomeTimelineNextAction = {
  skillCode: string;
  skillName: string;
  currentLevel: number;
  targetLevel: number;
  actionText: string;
  missedSubTopics: string[];
  startByDate: string | null;
  softRetakeStartDay: number | null;
  latestStartDay: number | null;
};

export type EmployeeHomeTimelineUrgentSkill = {
  skillCode: string;
  skillName: string;
  targetLevel: number;
  pendingTrack: string;
  missedSubTopics: string[];
  softRetakeStartDate: string | null;
  latestStartDate: string | null;
  latestStartDay: number | null;
};

export type EmployeeHomeTimelineWeeklyActivity = {
  clearedThisWeek: number;
  clearedLastWeek: number;
  attemptsThisWeek: number;
  attemptsLastWeek: number;
  startedThisWeek: number;
  openByTrack: {
    retakePending: number;
    benchmarkLearning: number;
    assessmentPending: number;
    notStarted: number;
  };
};

export type EmployeeHomeTimelineBufferForecast = {
  projectedFinishDay: number | null;
  projectedFinishDate: string | null;
  bufferDays: number | null;
  motivationSentence: string;
};

export type EmployeeHomeTimelinePayload = {
  role: EmployeeHomeTimelineRole;
  statusSummary: string;
  metrics: EmployeeHomeTimelineMetrics;
  checkpoints: EmployeeHomeTimelineCheckpoint[];
  slippageReason: string | null;
  nextAction: EmployeeHomeTimelineNextAction | null;
  urgentSkills: EmployeeHomeTimelineUrgentSkill[];
  weeklyActivity: EmployeeHomeTimelineWeeklyActivity;
  bufferForecast: EmployeeHomeTimelineBufferForecast;
};

export type EmployeeHomeTimelineResponse = {
  hasActiveRole: boolean;
  timeline: EmployeeHomeTimelinePayload | null;
};

export function getEmployeeHomeTimeline(): Promise<EmployeeHomeTimelineResponse> {
  return readJson<EmployeeHomeTimelineResponse>("/api/employee/home-timeline");
}

export type EmployeeRoleLearningPathSkill = {
  skillCode: string;
  skillName: string;
  currentLevel: number;
  targetLevel: number;
  status: string;
  workType: string;
  statusLabel: string;
  missedSubTopics: string[];
  latestStartDate: string | null;
  softRetakeStartDate: string | null;
  latestStartDay: number | null;
  isSlipping: boolean;
  isCore: boolean;
};

export type EmployeeRoleLearningPathFilterCounts = {
  allOpen: number;
  retakePending: number;
  benchmarkLearning: number;
  assessmentPending: number;
  cleared: number;
};

export type EmployeeRoleLearningPathAlert = {
  skillCode: string;
  skillName: string;
  alertKind: string;
  message: string;
};

export type EmployeeRoleLearningPathPayload = {
  role: EmployeeHomeTimelineRole;
  skills: EmployeeRoleLearningPathSkill[];
  filterCounts: EmployeeRoleLearningPathFilterCounts;
  alerts: EmployeeRoleLearningPathAlert[];
};

export type EmployeeRoleLearningPathResponse = {
  hasActiveRole: boolean;
  learningPath: EmployeeRoleLearningPathPayload | null;
};

export function getEmployeeRoleLearningPath(): Promise<EmployeeRoleLearningPathResponse> {
  return readJson<EmployeeRoleLearningPathResponse>("/api/employee/learning-path");
}

export function getEmployeeRoleMappingPending(): Promise<RoleMappingPendingAssignment | null> {
  return readNullableJson<RoleMappingPendingAssignment>("/api/employee/role-mapping/pending");
}

export function approveEmployeeRoleMapping(assignmentId: string) {
  return employeePost(`/api/employee/role-mapping/assignments/${assignmentId}/approve`, {});
}

export function rejectEmployeeRoleMapping(assignmentId: string, reason: string) {
  return employeePost(`/api/employee/role-mapping/assignments/${assignmentId}/reject`, { reason });
}

export type EmployeeInAppNotification = {
  id: string;
  type: string;
  message: string;
  createdAt: string;
  unread: boolean;
};

export function getEmployeeNotifications(): Promise<EmployeeInAppNotification[]> {
  return readJson<EmployeeInAppNotification[]>("/api/employee/notifications");
}

export function markEmployeeNotificationRead(noticeId: string) {
  return employeePost(`/api/employee/notifications/${noticeId}/read`, {});
}

export function confirmManagerSkill(employeeId: string, skillId: string) {
  return managerPost(`/api/manager/team/${encodeURIComponent(employeeId)}/skills/${skillId}/confirm`, {});
}

export function adjustManagerSkill(employeeId: string, skillId: string, level: number, reason: string) {
  return managerPost(`/api/manager/team/${encodeURIComponent(employeeId)}/skills/${skillId}/adjust`, { level, reason });
}

export function flagMissingRole(employeeId: string | null, note: string) {
  return managerPost("/api/manager/flags", { employeeId, note });
}

export function markManagerNoticeRead(noticeId: string) {
  return managerPost(`/api/manager/notifications/${noticeId}/read`, {});
}

export function markManagerRoleSeen(variantId: string) {
  return managerPost(`/api/manager/roles/${variantId}/seen`, {});
}

export function useShell() {
  const [shell, setShell] = useState<ShellState | null>(null);
  const [problem, setProblem] = useState<string | null>(null);

  const reload = useCallback(async () => {
    try {
      const next = await getShell();
      setShell(next);
      setProblem(null);
      return next;
    } catch (error) {
      setProblem(error instanceof Error ? error.message : "SkillHorizon could not be reached.");
      return null;
    }
  }, []);

  useEffect(() => {
    void reload();
  }, [reload]);

  return { shell, setShell, problem, reload };
}

export type AssistantChip = { id: string; label: string; action: "open" | "ask"; target?: string | null };

export type AssistantCardRow = { label: string; value: string; tone?: string | null };

export type AssistantCard = { kind: string; title: string; rows: AssistantCardRow[]; link?: string | null; linkLabel?: string | null };

export type AssistantMessage = {
  messageId: string;
  sender: "assistant" | "person";
  kind: string;
  text: string;
  card?: AssistantCard | null;
  chips: AssistantChip[];
  wordedBy: string;
  at: string;
};

export type AssistantTimelineStrip = {
  hasActiveRole: boolean;
  roleName?: string | null;
  currentDay?: number | null;
  windowDays?: number | null;
  percentConsumed?: number | null;
  clearedCount?: number | null;
  expectedCleared?: number | null;
  startedCount?: number | null;
  expectedStarted?: number | null;
  retakePendingCount?: number | null;
  isOverdue?: boolean | null;
  statusLabel?: string | null;
  bufferSummary?: string | null;
};

export type AssistantConversation = {
  assistantName: string;
  assistantMeaning: string;
  freeQuestions: boolean;
  messages: AssistantMessage[];
  chips: AssistantChip[];
  briefedAt?: string | null;
  timeline?: AssistantTimelineStrip | null;
};

export function getConversation(): Promise<AssistantConversation> {
  return readJson<AssistantConversation>("/api/assistant");
}

export async function askAssistant(body: { text?: string; chipId?: string }): Promise<AssistantMessage[]> {
  const response = await postJson("/api/assistant/messages", body);
  if (!response.ok) throw new Error(await readError(response));
  const reply = (await response.json()) as { messages?: AssistantMessage[] };
  return reply.messages ?? [];
}

export type LeadContext = { competencyName: string; competencyId: string; practiceCodes: string[] };
export type LeadNavCounts = { approvalQueue: number; requests: number };
export type LeadSkillBenchmark = { name: string; targetLevel: number };
export type LeadApprovalRole = {
  variantId: string;
  versionId: string;
  roleTitle: string;
  levelCode: string;
  track?: string | null;
  assigned: number;
  needsJudgement: boolean;
  skills: LeadSkillBenchmark[];
};
export type LeadApprovalFamily = {
  familyId: string;
  name: string;
  code: string;
  roleCount: number;
  peopleAssigned: number;
  skillTags: string[];
  roles: LeadApprovalRole[];
};
export type LeadHomeView = {
  pendingApprovals: {
    total: number;
    needsJudgement: number;
    routine: number;
    judgementExamples: string[];
    submittedBy: string;
    affectedPeople: number;
    openRequests: number;
    lastUpdated?: string | null;
  };
  glance: {
    activeRoles: number;
    peopleAssigned: number;
    peopleTotal: number;
    unmapped: number;
    benchmarkReadinessPercent: number;
    openRequests: number;
  };
  strongestTechnologies: { name: string; verified: number; percentAtOrAboveTarget: number }[];
  biggestGaps: { name: string; detail: string }[];
  openLdRequests: number;
};
export type LeadRequestRow = {
  id: string;
  kind: string;
  title: string;
  source: string;
  category: string;
  status: string;
  updatedAt: string;
  linkedRoleId?: string | null;
  brief?: string | null;
  note?: string | null;
  family?: string | null;
  level?: string | null;
  track?: string | null;
  group?: string | null;
  roles?: string | null;
  skills?: { name: string; targetLevel: number }[] | null;
  roleDefinition?: Record<string, unknown> | null;
};
export type LeadPersonRow = {
  employeeId: string;
  displayName: string;
  managerLine: string;
  roleTitle: string;
  roleSubtitle: string;
  status: string;
  skillsMet: number;
  skillsTotal: number;
  topGap: string;
  lastAssessed?: string | null;
  initials: string;
};

export type LeadRolesSummary = {
  activeRoles: number;
  families: number;
  peopleAssigned: number;
  rolesWithPeople: number;
  unassignedRoles: number;
  avgReadinessPercent: number;
};

export type LeadRoleCatalogRow = {
  variantId: string;
  title: string;
  subtitle: string;
  peopleAssigned: number;
  unassigned: boolean;
  readinessPercent: number | null;
  skillCount: number;
};

export type LeadRoleFamilyCard = {
  familyId: string;
  name: string;
  roleCount: number;
  peopleAssigned: number;
  sharePercent: number;
  readinessPercent: number;
  expandedDefault: boolean;
  roles: LeadRoleCatalogRow[];
};

export type LeadPeopleSummary = {
  total: number;
  atBenchmark: number;
  close: number;
  needsDevelopment: number;
  notAssessed: number;
};

export type LeadReadinessRole = {
  variantId: string;
  title: string;
  subtitle: string;
  peopleAssigned: number;
  atBenchmark: number;
  close: number;
  needsDevelopment: number;
  notAssessed: number;
  benchmarkPercent: number;
  topGap: string;
};

export type LeadReadinessRoleSkillRow = {
  name: string;
  targetLevel: number;
  atTarget: number;
  assessedPeople: number;
};

export type LeadReadinessRolePersonRow = {
  employeeId: string;
  displayName: string;
  initials: string;
  statusLabel: string;
  atBenchmark: boolean;
};

export type LeadReadinessRoleDetailView = {
  variantId: string;
  competencyName: string;
  familyName: string;
  title: string;
  subtitle: string;
  atBenchmark: number;
  close: number;
  needsDevelopment: number;
  notAssessed: number;
  skills: LeadReadinessRoleSkillRow[];
  people: LeadReadinessRolePersonRow[];
  assessedPeople: number;
  peopleShown: number;
};

export type LeadReadinessFamily = {
  familyId: string;
  name: string;
  roleCount: number;
  people: number;
  benchmarkPercent: number;
  roles: LeadReadinessRole[];
};

export type LeadTechnologyRow = {
  skillId: string;
  name: string;
  group: string;
  verifiedPeople: number;
  level12: number;
  level3: number;
  level45: number;
  avgLevel: number;
  rolesUsing: number;
  coverage: string;
};

export type LeadTechnologySummary = {
  tracked: number;
  groups: number;
  strong: number;
  growing: number;
  thin: number;
};

export type LeadPersonSkillRow = {
  code: string;
  name: string;
  verifiedLevel: number;
  targetLevel?: number | null;
  status: string;
};

export type LeadPersonReadinessSnapshot = {
  readinessPercent: number;
  skillsMet: number;
  skillsTotal: number;
  belowBenchmark: number;
  notAssessed: number;
};

export type LeadAssignmentHistoryRow = {
  role: string;
  level: string;
  track?: string | null;
  from: string;
  to?: string | null;
  type: string;
};

export type LeadPersonDetailView = {
  summary: LeadPersonRow;
  readiness: LeadPersonReadinessSnapshot | null;
  roleSkills: LeadPersonSkillRow[];
  otherSkills: LeadPersonSkillRow[];
  history: LeadAssignmentHistoryRow[];
};

export function getLeadContext(): Promise<LeadContext> {
  return readOk("/api/practice/lead/context");
}

export function getLeadNavCounts(): Promise<LeadNavCounts> {
  return readOk("/api/practice/lead/nav-counts");
}

export function getLeadHome(): Promise<LeadHomeView> {
  return readOk("/api/practice/lead/home");
}

export function getLeadApprovalQueue(params?: { level?: string; family?: string; q?: string }): Promise<{ pending: number; families: LeadApprovalFamily[] }> {
  const search = new URLSearchParams();
  if (params?.level) search.set("level", params.level);
  if (params?.family) search.set("family", params.family);
  if (params?.q) search.set("q", params.q);
  const query = search.toString();
  return readOk(`/api/practice/lead/approval-queue${query ? `?${query}` : ""}`);
}

export async function decideLeadApproval(variantIds: string[], decision: string, comment?: string): Promise<{ approved: number; skipped: number; errors: string[] }> {
  const response = await postJson("/api/practice/lead/approval-queue/decide", { variantIds, decision, comment });
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as { approved: number; skipped: number; errors: string[] };
}

export function getLeadRequests(params?: { kind?: string; status?: string; q?: string }): Promise<{ total: number; open: number; items: LeadRequestRow[] }> {
  const search = new URLSearchParams();
  if (params?.kind) search.set("kind", params.kind);
  if (params?.status) search.set("status", params.status);
  if (params?.q) search.set("q", params.q);
  const query = search.toString();
  return readOk(`/api/practice/lead/requests${query ? `?${query}` : ""}`);
}

export async function createLeadCatalogRequest(body: {
  flow: string;
  title: string;
  requestId?: string;
  family?: string;
  level?: string;
  track?: string;
  group?: string;
  brief?: string;
  roles?: string;
  draft?: boolean;
  skills?: { name: string; targetLevel: number }[];
  roleDefinition?: Record<string, unknown>;
}): Promise<{ requestId: string }> {
  const payload = {
    ...body,
    roleDefinition: body.roleDefinition ? JSON.stringify(body.roleDefinition) : undefined,
  };
  const response = await postJson("/api/practice/lead/requests", payload);
  if (!response.ok) throw new Error(await readError(response));
  return (await response.json()) as { requestId: string };
}

export async function updateLeadCatalogRequest(requestId: string, status: string): Promise<void> {
  const response = await fetch(`/api/practice/lead/requests/${encodeURIComponent(requestId)}`, {
    method: "PATCH",
    headers: {
      Accept: "application/json",
      "Content-Type": "application/json",
      ...(requestToken ? { RequestVerificationToken: requestToken } : {}),
    },
    body: JSON.stringify({ status }),
  });
  if (!response.ok && response.status !== 204) throw new Error(await readError(response));
}

export function getLeadRoles(params?: { level?: string; role?: string; q?: string }): Promise<{ summary: LeadRolesSummary; families: LeadRoleFamilyCard[] }> {
  const search = new URLSearchParams();
  if (params?.level) search.set("level", params.level);
  if (params?.role) search.set("role", params.role);
  if (params?.q) search.set("q", params.q);
  const query = search.toString();
  return readOk(`/api/practice/lead/roles${query ? `?${query}` : ""}`);
}

export function getLeadPeople(params?: { family?: string; status?: string; q?: string; page?: number; pageSize?: number }): Promise<{
  summary: LeadPeopleSummary;
  people: LeadPersonRow[];
  total: number;
  page: number;
  pageSize: number;
}> {
  const search = new URLSearchParams();
  if (params?.family) search.set("family", params.family);
  if (params?.status) search.set("status", params.status);
  if (params?.q) search.set("q", params.q);
  if (params?.page) search.set("page", String(params.page));
  if (params?.pageSize) search.set("pageSize", String(params.pageSize));
  const query = search.toString();
  return readOk(`/api/practice/lead/people${query ? `?${query}` : ""}`);
}

export function getLeadPerson(employeeId: string): Promise<LeadPersonDetailView> {
  return readOk(`/api/practice/lead/people/${encodeURIComponent(employeeId)}`);
}

export function getLeadReadinessRoleDetail(variantId: string): Promise<LeadReadinessRoleDetailView> {
  return readOk(`/api/practice/lead/readiness/roles/${encodeURIComponent(variantId)}`);
}

export function getLeadReadiness(params?: { level?: string; q?: string }): Promise<{ summary: LeadPeopleSummary; families: LeadReadinessFamily[] }> {
  const search = new URLSearchParams();
  if (params?.level) search.set("level", params.level);
  if (params?.q) search.set("q", params.q);
  const query = search.toString();
  return readOk(`/api/practice/lead/readiness${query ? `?${query}` : ""}`);
}

export function getLeadTechnology(params?: { group?: string; coverage?: string; q?: string }): Promise<{ summary: LeadTechnologySummary; technologies: LeadTechnologyRow[] }> {
  const search = new URLSearchParams();
  if (params?.group) search.set("group", params.group);
  if (params?.coverage) search.set("coverage", params.coverage);
  if (params?.q) search.set("q", params.q);
  const query = search.toString();
  return readOk(`/api/practice/lead/technology${query ? `?${query}` : ""}`);
}
