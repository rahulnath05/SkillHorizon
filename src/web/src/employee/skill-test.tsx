import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import {
  abandonLevelTestSession,
  drawLevelTest,
  getLevelTestScreen,
  saveLevelTestAnswer,
  submitLevelTest,
  type LevelTestBetweenLevels,
  type LevelTestQuestion,
  type LevelTestScreen,
} from "../api";
import { SkillTestShell } from "./skill-test-shell";
import { useTitle } from "../ui";
import "./employee-skill-test.css";

function mmss(totalSeconds: number) {
  const s = Math.max(0, totalSeconds);
  return `${String(Math.floor(s / 60)).padStart(2, "0")}:${String(s % 60).padStart(2, "0")}`;
}

function wordCount(text: string) {
  return text.trim() ? text.trim().split(/\s+/).length : 0;
}

function isWrittenFormat(format: string) {
  return format === "choice_with_justification";
}

function firstOpenIndex(questions: LevelTestQuestion[]) {
  const idx = questions.findIndex((q) => q.selectedOptionIds.length === 0);
  return idx >= 0 ? idx : 0;
}

function questionAnswered(q: LevelTestQuestion) {
  return q.selectedOptionIds.length > 0;
}

type ViewMode = "question" | "between";

export function SkillTestPage() {
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const sessionId = Number(params.get("session") ?? "");
  useTitle("Skill test");

  const [screen, setScreen] = useState<LevelTestScreen | null>(null);
  const [questions, setQuestions] = useState<LevelTestQuestion[]>([]);
  const [attemptId, setAttemptId] = useState<number | null>(null);
  const [levelMeta, setLevelMeta] = useState<{
    level: number;
    levelNumberInSitting: number;
    questionCount: number;
    timeLimitSeconds: number;
  } | null>(null);
  const [index, setIndex] = useState(0);
  const [secondsLeft, setSecondsLeft] = useState(0);
  const [skipped, setSkipped] = useState<Record<number, true>>({});
  const [mode, setMode] = useState<ViewMode>("question");
  const [between, setBetween] = useState<LevelTestBetweenLevels | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [dlgLeave, setDlgLeave] = useState(false);
  const [dlgSubmit, setDlgSubmit] = useState(false);
  const [pending, setPending] = useState(false);
  const [preparing, setPreparing] = useState(false);
  const submitLock = useRef(false);
  const saveTimers = useRef<Record<number, ReturnType<typeof setTimeout>>>({});

  const applyActive = useCallback((view: LevelTestScreen) => {
    const attempt = view.activeAttempt;
    if (!attempt) return false;
    setAttemptId(attempt.attemptId);
    setQuestions(attempt.questions);
    setIndex(firstOpenIndex(attempt.questions));
    setSkipped({});
    setLevelMeta({
      level: attempt.level,
      levelNumberInSitting: attempt.levelNumberInSitting,
      questionCount: attempt.questionCount,
      timeLimitSeconds: attempt.timeLimitSeconds,
    });
    setSecondsLeft(attempt.secondsLeft);
    setMode("question");
    setBetween(null);
    return true;
  }, []);

  const finishSubmit = useCallback(
    async (result: Awaited<ReturnType<typeof submitLevelTest>>) => {
      setDlgSubmit(false);
      submitLock.current = false;
      if (result.sessionStatus === "completed") {
        navigate(`/workspace/assessment-result?session=${sessionId}`, { replace: true });
        return;
      }
      if (result.nextLevel !== null && result.nextLevelPreview) {
        setBetween({
          submittedLevel: result.submittedLevel,
          nextLevel: result.nextLevel,
          nextQuestionCount: result.nextLevelPreview.questionCount,
          nextMinutes: result.nextLevelPreview.minutes,
          skillName: screen?.skillName ?? "Skill",
          levelNumberInSitting: result.levelTestsCount,
        });
        setMode("between");
        setQuestions([]);
        return;
      }
      const again = await getLevelTestScreen(sessionId);
      setScreen(again);
      if (again.betweenLevels) {
        setBetween(again.betweenLevels);
        setMode("between");
        setQuestions([]);
        return;
      }
      applyActive(again);
    },
    [navigate, sessionId, screen?.skillName, applyActive],
  );

  const load = useCallback(async () => {
    if (!Number.isFinite(sessionId) || sessionId <= 0) {
      setError("No sitting was specified.");
      return;
    }
    setError(null);
    setPreparing(true);
    const view = await getLevelTestScreen(sessionId);
    setScreen(view);
    if (view.sessionStatus === "completed" || (view.sessionVerifiedLevel !== null && !view.activeAttempt && !view.betweenLevels)) {
      navigate(`/workspace/assessment-result?session=${sessionId}`, { replace: true });
      return;
    }
    if (view.betweenLevels) {
      setBetween(view.betweenLevels);
      setMode("between");
      setQuestions([]);
      return;
    }
    if (applyActive(view)) return;
    await drawLevelTest(sessionId);
    const again = await getLevelTestScreen(sessionId);
    setScreen(again);
    if (again.betweenLevels) {
      setBetween(again.betweenLevels);
      setMode("between");
      return;
    }
    if (!applyActive(again)) {
      throw new Error("The level test could not be started.");
    }
    setPreparing(false);
  }, [sessionId, navigate, applyActive]);

  useEffect(() => {
    let live = true;
    void load()
      .catch((err: unknown) => {
        if (!live) return;
        setError(err instanceof Error ? err.message : "The test could not be loaded.");
      })
      .finally(() => {
        if (live) setPreparing(false);
      });
    return () => {
      live = false;
      Object.values(saveTimers.current).forEach(clearTimeout);
    };
  }, [load]);

  useEffect(() => {
    if (mode !== "question" || secondsLeft <= 0) return;
    const id = window.setInterval(() => {
      setSecondsLeft((value) => Math.max(0, value - 1));
    }, 1000);
    return () => clearInterval(id);
  }, [mode, secondsLeft > 0]);

  useEffect(() => {
    if (mode !== "question" || secondsLeft !== 0 || submitLock.current || !attemptId) return;
    submitLock.current = true;
    void submitLevelTest(sessionId, attemptId)
      .then((result) => finishSubmit(result))
      .catch((err: unknown) => {
        setError(err instanceof Error ? err.message : "The level could not be submitted.");
        submitLock.current = false;
      });
  }, [secondsLeft, mode, attemptId, sessionId, finishSubmit]);

  const current = questions[index];
  const isLast = levelMeta ? index === levelMeta.questionCount - 1 : false;
  const skillLabel = screen?.skillName ?? "Skill";

  const pickOption = async (optionId: string) => {
    if (!current || !attemptId || pending) return;
    setQuestions((prev) =>
      prev.map((q, i) => (i === index ? { ...q, selectedOptionIds: [optionId], answered: true } : q)),
    );
    setSkipped((prev) => {
      const next = { ...prev };
      delete next[index];
      return next;
    });
    setPending(true);
    try {
      await saveLevelTestAnswer(sessionId, current.exposureId, { selectedOptionIds: [optionId] });
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : "The answer could not be saved.");
    } finally {
      setPending(false);
    }
  };

  const saveJustification = (text: string) => {
    if (!current) return;
    setQuestions((prev) => prev.map((q, i) => (i === index ? { ...q, justificationText: text } : q)));
    const exposureId = current.exposureId;
    clearTimeout(saveTimers.current[exposureId]);
    saveTimers.current[exposureId] = setTimeout(() => {
      void saveLevelTestAnswer(sessionId, exposureId, {
        selectedOptionIds: current.selectedOptionIds,
        justificationText: text,
      }).catch((err: unknown) => {
        setError(err instanceof Error ? err.message : "The written answer could not be saved.");
      });
    }, 500);
  };

  const onSkip = () => {
    setSkipped((prev) => ({ ...prev, [index]: true }));
    if (!isLast) setIndex((value) => value + 1);
  };

  const onNext = () => {
    if (isLast) {
      setDlgSubmit(true);
      return;
    }
    setIndex((value) => value + 1);
  };

  const confirmSubmit = () => {
    if (!attemptId || pending) return;
    setPending(true);
    void submitLevelTest(sessionId, attemptId)
      .then((result) => finishSubmit(result))
      .catch((err: unknown) => setError(err instanceof Error ? err.message : "The level could not be submitted."))
      .finally(() => setPending(false));
  };

  const confirmLeave = () => {
    setPending(true);
    void abandonLevelTestSession(sessionId)
      .then(() => navigate("/workspace/skills"))
      .catch((err: unknown) => setError(err instanceof Error ? err.message : "The sitting could not be ended."))
      .finally(() => {
        setPending(false);
        setDlgLeave(false);
      });
  };

  const startNextLevel = () => {
    if (!between) return;
    setPending(true);
    setPreparing(true);
    void drawLevelTest(sessionId, between.nextLevel)
      .then(() => load())
      .catch((err: unknown) => setError(err instanceof Error ? err.message : "The next level could not be started."))
      .finally(() => setPending(false));
  };

  const dotClass = (i: number) => {
    if (i === index) return "is-current";
    if (questionAnswered(questions[i])) return "is-answered";
    if (skipped[i]) return "is-skipped";
    return "";
  };

  const topBar = useMemo(() => {
    if (!levelMeta && !between) return null;
    const level = mode === "between" && between ? between.submittedLevel : levelMeta?.level ?? 0;
    const levelNum =
      mode === "between" && between ? between.levelNumberInSitting : levelMeta?.levelNumberInSitting ?? 1;
    const sittingCap = screen?.maxLevelsPerSitting ?? 3;
    const questionPct =
      mode === "question" && levelMeta
        ? Math.round(((index + 1) / levelMeta.questionCount) * 100)
        : 0;

    const sittingLabel =
      mode === "between" && between
        ? `Level ${levelNum} of ${sittingCap} · L${between.submittedLevel} submitted`
        : `Level ${levelNum} of up to ${sittingCap}`;

    const timeRingPct =
      mode === "question" && levelMeta && levelMeta.timeLimitSeconds > 0
        ? secondsLeft / levelMeta.timeLimitSeconds
        : 1;

    return (
      <header className="emp-test-panel-head">
        <div className="emp-test-panel-head-top">
          <div>
            <p className="emp-test-kicker">Skill assessment</p>
            <h1 className="emp-test-panel-title">
              {skillLabel}
              <span className="emp-test-panel-level">Level {level}</span>
            </h1>
            <p className="emp-test-panel-note">{sittingLabel}</p>
          </div>
          <div className="emp-test-panel-tools">
            {mode === "question" && levelMeta ? (
              <div
                className={`emp-test-timer-ring${secondsLeft < 120 ? " is-low" : ""}`}
                style={{ "--ring-pct": timeRingPct } as React.CSSProperties}
                role="timer"
                aria-live="polite"
                aria-label={`${mmss(secondsLeft)} remaining of ${mmss(levelMeta.timeLimitSeconds)}`}
              >
                <span className="emp-test-timer-val">{mmss(secondsLeft)}</span>
              </div>
            ) : null}
            <button type="button" className="emp-test-leave" onClick={() => setDlgLeave(true)}>
              Leave sitting
            </button>
          </div>
        </div>
        {mode === "question" && levelMeta ? (
          <div className="emp-test-panel-progress">
            <span className="emp-test-panel-qcount">
              Question {index + 1} of {levelMeta.questionCount}
            </span>
            <div
              className="emp-test-bar"
              role="progressbar"
              aria-valuenow={index + 1}
              aria-valuemin={1}
              aria-valuemax={levelMeta.questionCount}
            >
              <i style={{ width: `${questionPct}%` }} />
            </div>
            <span className="emp-test-progress-pct">{questionPct}%</span>
          </div>
        ) : null}
      </header>
    );
  }, [between, index, levelMeta, mode, screen, secondsLeft, skillLabel]);

  if (error && !screen) {
    return (
      <SkillTestShell>
        <p className="emp-test-error" role="alert">
          {error}
        </p>
        <Link to="/workspace/skills">Back to My skills</Link>
      </SkillTestShell>
    );
  }

  if (!screen || (mode === "question" && !current && !between)) {
    return (
      <SkillTestShell>
        <p className="emp-test-preparing" role="status">
          {preparing
            ? "Preparing your assessment… This may take a few seconds the first time for this skill."
            : "Loading test…"}
        </p>
      </SkillTestShell>
    );
  }

  return (
    <SkillTestShell>
      <div className="emp-test-exam">
        {error ? (
          <p className="emp-test-error" role="alert">
            {error}
          </p>
        ) : null}
        {mode === "between" && between ? (
        <article className="emp-test-panel emp-test-panel--between">
          {topBar}
          <div className="emp-test-between">
          <div className="card">
            <div className="tick" aria-hidden="true">
              <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round">
                <path d="M5 12.5l4.5 4.5L19 7.5" />
              </svg>
            </div>
            <h1>Level {between.submittedLevel} submitted</h1>
            <p className="next">
              Next: Level {between.nextLevel} · {between.nextQuestionCount} questions · {between.nextMinutes} min
            </p>
            <button type="button" className="emp-test-primary" disabled={pending} onClick={startNextLevel}>
              Start Level {between.nextLevel}
            </button>
            <p className="timerline">The Level {between.nextLevel} timer starts when you press the button.</p>
          </div>
          </div>
        </article>
      ) : (
        <article className="emp-test-panel">
          {topBar}
          <div className="emp-test-panel-body" aria-labelledby="stem">
            <span className="emp-test-qmeta">
              {current && isWrittenFormat(current.responseFormat)
                ? "Choose one answer and explain it"
                : "Choose one answer"}
            </span>
            <h2 className="emp-test-stem" id="stem">
              {current?.stem}
            </h2>
            {current?.codeSnippet ? <pre className="emp-test-code">{current.codeSnippet}</pre> : null}
            <div className="emp-test-opts" role="radiogroup" aria-labelledby="stem">
              {current?.options.map((opt) => {
                const checked = current.selectedOptionIds[0] === opt.optionId;
                return (
                  <button
                    key={opt.optionId}
                    type="button"
                    className="emp-test-opt"
                    role="radio"
                    aria-checked={checked}
                    onClick={() => void pickOption(opt.optionId)}
                  >
                    <span className="emp-test-opt-letter" aria-hidden="true">
                      {opt.label}
                    </span>
                    <span className="emp-test-opt-text">{opt.text}</span>
                  </button>
                );
              })}
            </div>
            {current && isWrittenFormat(current.responseFormat) ? (
              <div className="emp-test-explain">
                <div className="lbl">
                  <label htmlFor="why">Explain your choice</label>
                  <span className="guide">80–150 words</span>
                </div>
                <textarea
                  id="why"
                  placeholder="Write your reasoning here…"
                  value={current.justificationText ?? ""}
                  onChange={(event) => saveJustification(event.target.value)}
                />
                <div className="foot">
                  <span>Written answers are graded after the test</span>
                  <span>{wordCount(current.justificationText ?? "")} words</span>
                </div>
              </div>
            ) : null}
          </div>

          <footer className="emp-test-panel-foot">
            <div className="emp-test-dots" aria-label="Questions in this level">
              {questions.map((_, i) => (
                <button
                  key={questions[i].exposureId}
                  type="button"
                  className={dotClass(i)}
                  aria-label={`Question ${i + 1}`}
                  aria-current={i === index ? "true" : undefined}
                  onClick={() => setIndex(i)}
                >
                  {i + 1}
                </button>
              ))}
              <span className="emp-test-legend" aria-hidden="true">
                <span>
                  <i className="is-answered" /> Answered
                </span>
                <span>
                  <i className="is-current" /> Current
                </span>
                <span>
                  <i className="is-skipped" /> Skipped
                </span>
              </span>
            </div>
            <div className="emp-test-actions">
              <button type="button" className="emp-test-quiet" onClick={onSkip}>
                Skip for now
              </button>
              <button
                type="button"
                className="emp-test-primary"
                disabled={!current || current.selectedOptionIds.length === 0 || pending}
                onClick={onNext}
              >
                {isLast ? "Submit level" : "Next"}
              </button>
            </div>
          </footer>
        </article>
        )}

        {dlgLeave ? (
        <div className="emp-test-overlay" role="presentation">
          <div className="emp-test-dialog" role="dialog" aria-modal="true" aria-labelledby="leave-title">
            <h2 id="leave-title">Leave test?</h2>
            <p>Leaving ends this sitting. Answers you have given so far are kept for scoring.</p>
            <div className="btns">
              <button type="button" className="emp-test-secondary" onClick={() => setDlgLeave(false)}>
                Stay
              </button>
              <button type="button" className="emp-test-primary" onClick={confirmLeave}>
                Leave test
              </button>
            </div>
          </div>
        </div>
        ) : null}

        {dlgSubmit ? (
        <div className="emp-test-overlay" role="presentation">
          <div className="emp-test-dialog" role="dialog" aria-modal="true" aria-labelledby="submit-title">
            <h2 id="submit-title">Submit level?</h2>
            <p>You can&apos;t change answers after submitting this level.</p>
            <div className="btns">
              <button type="button" className="emp-test-secondary" onClick={() => setDlgSubmit(false)}>
                Go back
              </button>
              <button type="button" className="emp-test-primary" disabled={pending} onClick={confirmSubmit}>
                Submit level
              </button>
            </div>
          </div>
        </div>
        ) : null}
      </div>
    </SkillTestShell>
  );
}