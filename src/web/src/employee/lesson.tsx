import { useCallback, useEffect, useMemo, useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import {
  askLessonSectionQuestion,
  completeLessonPracticeItem,
  dismissLessonReferenceNote,
  getLearningPreferences,
  getLessonExtra,
  getLessonReaderScreen,
  getLessonWhereNext,
  recordLessonProgress,
  requestLearningPathStepRetake,
  type LessonJson,
  type LessonReaderScreen,
  type LessonSubTopicRow,
} from "../api";
import { LearningPathShell } from "./learning-path-shell";
import { useTitle } from "../ui";
import "./employee-lesson.css";

const MONTHS = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
const EXTRA_TYPES = [
  { id: "more_examples", label: "More examples" },
  { id: "explain_simpler", label: "Explain it simpler" },
  { id: "go_deeper", label: "Go deeper" },
  { id: "extra_exercise", label: "Extra exercise" },
] as const;

function shortDate(iso: string) {
  const day = iso.slice(0, 10);
  const d = new Date(`${day}T00:00:00`);
  return `${d.getDate()} ${MONTHS[d.getMonth()]}`;
}

function paragraphs(text?: string | null) {
  if (!text) return [];
  return text.split(/\n\n+/).filter(Boolean);
}

function demoSectionHeading(type: string) {
  if (type === "explanation") return null;
  if (type === "example") return "Example";
  if (type === "exercise") return "Exercise";
  return type.replaceAll("_", " ");
}

function subTopic(lesson: LessonJson, sectionId: string) {
  return lesson.sub_topics.find((t) => t.sub_topic_id === sectionId);
}

function exerciseKey(stepId: string, sectionId: string) {
  return `sh-lesson-exercise:${stepId}:${sectionId}`;
}

type ExtraState =
  | { status: "idle" }
  | { status: "loading" }
  | { status: "live"; payload: unknown; hidden?: boolean }
  | { status: "failed"; message: string };

export function LessonViewPage() {
  const navigate = useNavigate();
  const [params, setParams] = useSearchParams();
  const stepId = params.get("step")?.trim() ?? "";
  const sectionParam = params.get("section")?.trim() ?? "";
  const openPractice = params.get("practice") === "1";

  const [data, setData] = useState<LessonReaderScreen | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [showFinished, setShowFinished] = useState(false);
  const [refDismissed, setRefDismissed] = useState(true);
  const [practiceOpen, setPracticeOpen] = useState(openPractice);
  const [extraState, setExtraState] = useState<ExtraState>({ status: "idle" });
  const [activeExtra, setActiveExtra] = useState<string | null>(null);
  const [askText, setAskText] = useState("");
  const [askBusy, setAskBusy] = useState(false);
  const [askError, setAskError] = useState<string | null>(null);
  const [askHistory, setAskHistory] = useState<{ q: string; answer: string }[]>([]);
  const [whereNext, setWhereNext] = useState<{ topics: string[]; docs: string[] } | null>(null);
  const [whereNextUnavailable, setWhereNextUnavailable] = useState(false);
  const [whereLoading, setWhereLoading] = useState(false);
  const [exerciseText, setExerciseText] = useState("");
  const [showHints, setShowHints] = useState(false);
  const [showAnswer, setShowAnswer] = useState(false);
  const [busy, setBusy] = useState(false);

  const title = data ? `Lesson: ${data.skillName} L${data.toLevel}` : "Lesson";
  useTitle(title);

  const reload = useCallback(async () => {
    if (!stepId) return null;
    const screen = await getLessonReaderScreen(stepId);
    setData(screen);
    return screen;
  }, [stepId]);

  useEffect(() => {
    if (!stepId) {
      setError("No step was selected. Open the lesson from step detail.");
      return;
    }
    let live = true;
    setError(null);
    void (async () => {
      try {
        const prefs = await getLearningPreferences();
        if (live) setRefDismissed(prefs.lessonReferenceNoteDismissed);
        const screen = await getLessonReaderScreen(stepId);
        if (!live) return;
        setData(screen);
        if (screen.status === "preparing") return;
        if (screen.percentRead >= 100) setShowFinished(true);
      } catch (caught: unknown) {
        if (!live) return;
        setError(caught instanceof Error ? caught.message : "This lesson could not be loaded.");
      }
    })();
    return () => {
      live = false;
    };
  }, [stepId]);

  useEffect(() => {
    if (!data || data.status !== "preparing") return;
    const timer = window.setInterval(() => {
      void reload().catch(() => {});
    }, 2500);
    return () => window.clearInterval(timer);
  }, [data?.status, reload]);

  const sections = data?.sections ?? [];
  const currentSectionId = useMemo(() => {
    if (sectionParam && sections.some((s) => s.sectionId === sectionParam)) return sectionParam;
    if (data?.resumeSectionId && sections.some((s) => s.sectionId === data.resumeSectionId))
      return data.resumeSectionId;
    return sections[0]?.sectionId ?? "intro";
  }, [sectionParam, sections, data?.resumeSectionId]);

  const currentIndex = sections.findIndex((s) => s.sectionId === currentSectionId);
  const current = sections[currentIndex];

  useEffect(() => {
    setExtraState({ status: "idle" });
    setActiveExtra(null);
    setShowHints(false);
    setShowAnswer(false);
    if (stepId && currentSectionId) {
      setExerciseText(localStorage.getItem(exerciseKey(stepId, currentSectionId)) ?? "");
    }
  }, [currentSectionId, stepId]);

  useEffect(() => {
    if (!data || data.status !== "live" || !stepId) return;
  }, [currentSectionId, data, stepId]);

  const goSection = useCallback(
    (sectionId: string) => {
      const next = new URLSearchParams(params);
      next.set("section", sectionId);
      next.delete("practice");
      setParams(next, { replace: true });
      setShowFinished(false);
    },
    [params, setParams],
  );

  const loadWhereNext = useCallback(async () => {
    if (!stepId || whereNext || whereNextUnavailable || whereLoading) return;
    setWhereLoading(true);
    try {
      const res = await getLessonWhereNext(stepId);
      if (res.available && res.whereNext) {
        setWhereNext({
          topics: res.whereNext.topics ?? [],
          docs: res.whereNext.docs ?? [],
        });
      } else {
        setWhereNextUnavailable(true);
      }
    } catch {
      setWhereNextUnavailable(true);
    } finally {
      setWhereLoading(false);
    }
  }, [stepId, whereNext, whereNextUnavailable, whereLoading]);

  useEffect(() => {
    setWhereNext(null);
    setWhereNextUnavailable(false);
    setWhereLoading(false);
  }, [stepId]);

  useEffect(() => {
    if (current?.kind === "recap" || showFinished) void loadWhereNext();
  }, [current?.kind, showFinished, loadWhereNext]);

  const onDismissRef = async () => {
    setRefDismissed(true);
    try {
      await dismissLessonReferenceNote(true);
    } catch {
      /* keep hidden in session */
    }
  };

  const saveExercise = async (completed: boolean) => {
    if (!data || !stepId || current?.kind !== "topic") return;
    localStorage.setItem(exerciseKey(stepId, currentSectionId), exerciseText);
    if (!completed) return;
    try {
      const res = await recordLessonProgress(stepId, {
        sectionId: currentSectionId,
        markSectionRead: false,
        exerciseCompleted: true,
      });
      setData((prev) =>
        prev
          ? {
              ...prev,
              exercisesDone: res.exercisesDone,
              percentRead: res.percentRead,
              remainingMinutes: res.remainingMinutes,
            }
          : prev,
      );
    } catch {
      /* non-blocking */
    }
  };

  const onMarkReadNext = async () => {
    if (!data || !stepId || busy) return;
    setBusy(true);
    try {
      const res = await recordLessonProgress(stepId, {
        sectionId: currentSectionId,
        markSectionRead: true,
        exerciseCompleted: false,
      });
      const updatedSections = sections.map((s) =>
        s.sectionId === currentSectionId ? { ...s, isRead: true } : s,
      );
      const nextSectionsDone = res.sectionsDone;
      const withRead = updatedSections.map((s) => ({
        ...s,
        isRead: nextSectionsDone.includes(s.sectionId),
      }));
      setData({
        ...data,
        sections: withRead,
        sectionsDone: nextSectionsDone,
        percentRead: res.percentRead,
        remainingMinutes: res.remainingMinutes,
      });
      if (res.percentRead >= 100 || currentIndex >= sections.length - 1) {
        setShowFinished(true);
        return;
      }
      goSection(sections[currentIndex + 1]!.sectionId);
    } catch (caught: unknown) {
      setError(caught instanceof Error ? caught.message : "Progress could not be saved.");
    } finally {
      setBusy(false);
    }
  };

  const onLoadExtra = async (extraType: string) => {
    if (!stepId || !currentSectionId) return;
    setActiveExtra(extraType);
    setExtraState({ status: "loading" });
    try {
      const res = await getLessonExtra(stepId, currentSectionId, extraType);
      if (!res.available) {
        setExtraState({
          status: "failed",
          message: res.message ?? "Couldn't load extra content right now, try again later.",
        });
        return;
      }
      setExtraState({ status: "live", payload: res.extra });
    } catch {
      setExtraState({
        status: "failed",
        message: "Couldn't load extra content right now, try again later.",
      });
    }
  };

  const onAsk = async () => {
    const q = askText.trim();
    if (!q || !stepId || askBusy) return;
    setAskBusy(true);
    setAskError(null);
    try {
      const res = await askLessonSectionQuestion(stepId, currentSectionId, q);
      if (res.limitReached) {
        setAskError(res.message ?? "You've reached today's question limit for lessons. You can ask again tomorrow.");
        return;
      }
      if (!res.answered) {
        setAskError(res.message ?? "Couldn't answer right now, try again later.");
        return;
      }
      const answerObj = res.answer as { answer?: string } | undefined;
      const text = answerObj?.answer ?? "No answer was returned.";
      setAskHistory((h) => [{ q, answer: text }, ...h]);
      setAskText("");
    } catch (caught: unknown) {
      setAskError(caught instanceof Error ? caught.message : "Couldn't answer right now, try again later.");
    } finally {
      setAskBusy(false);
    }
  };

  const onRetake = async () => {
    if (!data || busy) return;
    setBusy(true);
    try {
      const result = await requestLearningPathStepRetake(stepId);
      if (result.sessionId) {
        navigate(`/workspace/skill-test?session=${result.sessionId}`);
        return;
      }
      navigate(
        `/workspace/start-assessment?skill=${encodeURIComponent(data.skillCode)}&step=${encodeURIComponent(stepId)}`,
      );
    } catch (caught: unknown) {
      setError(caught instanceof Error ? caught.message : "Retake could not be started.");
    } finally {
      setBusy(false);
    }
  };

  const backHref = stepId ? `/workspace/learning-path-step?step=${encodeURIComponent(stepId)}` : "/workspace/learning-path";

  if (!stepId || error) {
    return (
      <LearningPathShell>
        <Link className="emp-lp-back" to="/workspace/learning-path">
          ← My learning path
        </Link>
        <p style={{ color: "var(--emp-muted)" }}>{error ?? "This lesson is not available."}</p>
      </LearningPathShell>
    );
  }

  if (!data || data.status === "preparing") {
    return (
      <LearningPathShell>
        <Link className="emp-lp-back" to={backHref}>
          ← Step detail
        </Link>
        <div className="emp-lp-card emp-lsn-prep">
          <div className="spin" aria-hidden />
          <h2>Preparing your lesson…</h2>
          <p>We are generating and checking the lesson for this step. This usually takes a short while.</p>
          <p className="emp-lsn-quiet">You can leave this screen and come back.</p>
        </div>
      </LearningPathShell>
    );
  }

  const lesson = data.lesson;
  if (!lesson) {
    return (
      <LearningPathShell>
        <Link className="emp-lp-back" to={backHref}>
          ← Step detail
        </Link>
        <p>No lesson content is available yet.</p>
      </LearningPathShell>
    );
  }

  const lessonTitle = lesson.title ?? `Lesson: ${data.skillName} L${data.toLevel}`;
  const topic = current?.kind === "topic" ? subTopic(lesson, currentSectionId) : undefined;
  const sectionMinutes =
    current?.kind === "topic" ? topic?.estimated_minutes ?? 12 : current?.kind === "intro" ? 8 : 6;

  const retakeLine = (() => {
    const r = data.retake;
    if (!r) return null;
    if (r.available) return { text: "Start retake", action: true, ok: true };
    if (r.cooldownUntil)
      return { text: `Retake available from ${shortDate(r.cooldownUntil)}`, action: false, ok: false };
    return { text: "Retake is not available yet.", action: false, ok: false };
  })();

  return (
    <LearningPathShell>
      <div className="emp-lsn-toprow">
        <Link className="emp-lp-back" to={backHref}>
          ← Step detail
        </Link>
      </div>

      <header className="emp-lsn-head">
        <div>
          <p className="emp-sd-eyebrow">
            Lesson · {data.displayName}
          </p>
          <h1 style={{ fontSize: 26, fontWeight: 600, margin: 0 }}>{lessonTitle}</h1>
          <div className="emp-sd-hmeta">
            <span>
              {data.skillName} · L{data.fromLevel} → L{data.toLevel}
            </span>
            <span className="dot">·</span>
            <span className="code">{data.skillCode}</span>
            <span className="dot">·</span>
            <span className="emp-sd-tag">{data.tagLabel}</span>
            <span className="dot">·</span>
            <span>About {data.estimatedMinutes} min</span>
          </div>
        </div>
        <div className="emp-lsn-hprog">
          <div className="row">
            <span>Lesson {data.percentRead}% read</span>
            <span>{data.remainingMinutes} min left</span>
          </div>
          <div className="emp-lp-bar">
            <i style={{ width: `${data.percentRead}%` }} />
          </div>
        </div>
      </header>

      {!refDismissed ? (
        <div className="emp-lsn-refnote" role="note">
          <p>
            This lesson covers the key ideas for this level. Use it as a starting point, and learn from other sources
            too, like official docs, courses and hands-on practice.
          </p>
          <button type="button" className="emp-lsn-linkbtn" onClick={() => void onDismissRef()}>
            Got it
          </button>
        </div>
      ) : null}

      {showFinished ? (
        <div className="emp-lp-card emp-lsn-finished">
          <FinishedCard
            data={data}
            retakeLine={retakeLine}
            whereNext={whereNext}
            whereLoading={whereLoading}
            onBack={() => navigate(backHref)}
            onReread={() => {
              setShowFinished(false);
              goSection("intro");
            }}
            onRetake={() => void onRetake()}
            busy={busy}
          />
        </div>
      ) : (
        <div className="emp-lsn-layout">
          <div className="emp-lp-card emp-lsn-toc" aria-label="Contents">
            <h2>Contents</h2>
            <ol>
              {sections.map((sec) => {
                const isCurrent = sec.sectionId === currentSectionId;
                const tickClass = sec.isRead ? "read" : isCurrent ? "cur" : "";
                return (
                  <li key={sec.sectionId} className={[isCurrent ? "current" : "", sec.isRead ? "read" : ""].join(" ")}>
                    <button type="button" onClick={() => goSection(sec.sectionId)}>
                      <span className={`emp-lsn-tick ${tickClass}`} aria-hidden />
                      <span className="emp-lsn-tname">{sec.title}</span>
                      {sec.isFocus ? <span className="emp-lsn-ftag">Focus</span> : null}
                    </button>
                  </li>
                );
              })}
            </ol>
            <p className="saved">Your reading progress saves automatically.</p>
          </div>

          <div className="emp-lsn-col">
            <div className="emp-lp-card emp-lsn-toc-mobile">
              <label htmlFor="empLsnSectionSelect">
                Contents · section {currentIndex + 1} of {sections.length}
              </label>
              <select
                id="empLsnSectionSelect"
                value={currentSectionId}
                onChange={(e) => goSection(e.target.value)}
              >
                {sections.map((sec, i) => (
                  <option key={sec.sectionId} value={sec.sectionId}>
                    {i + 1}. {sec.title}
                    {sec.isFocus ? " · Focus" : ""}
                  </option>
                ))}
              </select>
              <p className="saved">Your reading progress saves automatically.</p>
            </div>

            <div className="emp-lp-card">
              <SectionBody
                lesson={lesson}
                sectionId={currentSectionId}
                kind={current?.kind ?? "topic"}
                title={current?.title ?? ""}
                isFocus={current?.isFocus ?? false}
                sectionIndex={currentIndex}
                sectionCount={sections.length}
                sectionMinutes={sectionMinutes}
                topic={topic}
                exerciseText={exerciseText}
                setExerciseText={(v) => {
                  setExerciseText(v);
                  if (stepId) localStorage.setItem(exerciseKey(stepId, currentSectionId), v);
                }}
                showHints={showHints}
                setShowHints={setShowHints}
                showAnswer={showAnswer}
                setShowAnswer={setShowAnswer}
                onSaveExercise={() => void saveExercise(true)}
                exercisesDone={data.exercisesDone.includes(currentSectionId)}
              />

              {current?.kind === "topic" ? (
                <>
                  <div className="emp-lsn-more">
                    <h3>
                      Learn more <span className="emp-lp-opt">Optional</span>
                    </h3>
                    <p className="d">Get more AI content for this section.</p>
                    <div className="emp-lsn-chiprow">
                      {EXTRA_TYPES.map((ex) => (
                        <button
                          key={ex.id}
                          type="button"
                          className="emp-lsn-chip"
                          aria-pressed={activeExtra === ex.id}
                          disabled={extraState.status === "loading"}
                          onClick={() => void onLoadExtra(ex.id)}
                        >
                          {ex.label}
                        </button>
                      ))}
                    </div>
                    <ExtraBlock
                      state={extraState}
                      label={EXTRA_TYPES.find((e) => e.id === activeExtra)?.label}
                      onHide={() => setExtraState({ status: "idle" })}
                    />
                  </div>

                  <div className="emp-lsn-ask">
                    <h3>
                      Ask about this section <span className="emp-lp-opt">Optional</span>
                    </h3>
                    <p className="d">Answers stay within this skill and level.</p>
                    <form
                      onSubmit={(e) => {
                        e.preventDefault();
                        void onAsk();
                      }}
                    >
                      <input
                        value={askText}
                        onChange={(e) => setAskText(e.target.value)}
                        placeholder="Type a question about this section"
                        disabled={askBusy}
                      />
                      <button type="submit" className="emp-lp-btn-sm primary" disabled={askBusy || !askText.trim()}>
                        Send
                      </button>
                    </form>
                    {askError ? <p style={{ color: "var(--emp-amber)", fontSize: 13 }}>{askError}</p> : null}
                    {askHistory.map((row) => (
                      <div key={row.q} className="emp-lsn-aibox" style={{ marginTop: 12 }}>
                        <div className="tag">AI generated, may have mistakes</div>
                        <p>
                          <strong>You asked:</strong> {row.q}
                        </p>
                        <p>{row.answer}</p>
                      </div>
                    ))}
                  </div>
                </>
              ) : null}

              {current?.kind === "recap" ? <WhereNextBlock whereNext={whereNext} loading={whereLoading} /> : null}

              {data.practice && data.practice.total > 0 ? (
                <div className="emp-lp-card emp-lsn-practice practice">
                  <div className="ph">
                    <div>
                      <h3>
                        Practice questions <span className="emp-lp-opt">Optional</span>
                      </h3>
                      <p className="d">
                        {data.practice.total} practice questions · not part of your result · {data.practice.done} of{" "}
                        {data.practice.total} done
                      </p>
                    </div>
                    <button
                      type="button"
                      className="emp-lp-btn-sm"
                      onClick={() => setPracticeOpen((o) => !o)}
                    >
                      {practiceOpen ? "Hide" : data.practice.done > 0 ? "Continue practice" : "Try practice"}
                    </button>
                  </div>
                  {practiceOpen ? (
                    <ul className="emp-lsn-pq" style={{ listStyle: "none", margin: 0, padding: 0 }}>
                      {data.practice.items.map((item) => (
                        <li key={item.id} style={{ borderTop: "1px solid var(--emp-line2)", padding: "12px 0" }}>
                          <p className="q" style={{ fontSize: 14 }}>
                            {item.prompt}
                          </p>
                          {item.options.map((opt) => (
                            <label key={opt.id} style={{ display: "block", fontSize: 13.5, marginBottom: 4 }}>
                              <input
                                type="radio"
                                name={`pq-${item.id}`}
                                onChange={() =>
                                  void completeLessonPracticeItem(stepId, item.id).then((res) => {
                                    setData((prev) =>
                                      prev && prev.practice
                                        ? { ...prev, practice: { ...prev.practice, done: res.practiceDone } }
                                        : prev,
                                    );
                                  })
                                }
                              />{" "}
                              {opt.label}. {opt.optionText}
                            </label>
                          ))}
                        </li>
                      ))}
                    </ul>
                  ) : null}
                </div>
              ) : null}

              <p className="emp-lsn-quiet">Extra content never counts towards your retake or the benchmark.</p>

              <div className="emp-lsn-pager">
                <button
                  type="button"
                  className="emp-lp-btn"
                  disabled={currentIndex <= 0}
                  onClick={() => currentIndex > 0 && goSection(sections[currentIndex - 1]!.sectionId)}
                >
                  Previous
                </button>
                <span className="mid">
                  Section {currentIndex + 1} of {sections.length}
                </span>
                <button type="button" className="emp-lp-btn primary" disabled={busy} onClick={() => void onMarkReadNext()}>
                  {currentIndex >= sections.length - 1 ? "Mark section read & finish" : "Mark section read & next"}
                </button>
              </div>
              <p className="emp-lsn-quiet">Your place and reading progress save automatically, so you can leave and come back.</p>
            </div>
          </div>
        </div>
      )}
    </LearningPathShell>
  );
}

function SectionBody(props: {
  lesson: LessonJson;
  sectionId: string;
  kind: string;
  title: string;
  isFocus: boolean;
  sectionIndex: number;
  sectionCount: number;
  sectionMinutes: number;
  topic?: LessonSubTopicRow;
  exerciseText: string;
  setExerciseText: (v: string) => void;
  showHints: boolean;
  setShowHints: (v: boolean) => void;
  showAnswer: boolean;
  setShowAnswer: (v: boolean) => void;
  onSaveExercise: () => void;
  exercisesDone: boolean;
}) {
  const {
    lesson,
    kind,
    title,
    isFocus,
    sectionIndex,
    sectionCount,
    sectionMinutes,
    topic,
    exerciseText,
    setExerciseText,
    showHints,
    setShowHints,
    showAnswer,
    setShowAnswer,
    onSaveExercise,
  } = props;

  return (
    <div className="emp-lsn-reader">
      <div className="emp-lsn-smeta">
        <span>
          Section {sectionIndex + 1} of {sectionCount}
        </span>
        <span>·</span>
        <span>About {sectionMinutes} min</span>
        {isFocus ? <span className="emp-lsn-ftag">Focus</span> : null}
      </div>
      <h2>{title}</h2>

      {kind === "intro" ? (
        <>
          {lesson.intro.what_you_will_be_able_to_do || lesson.intro.why_it_matters_at_work ? (
            <>
              {lesson.intro.what_you_will_be_able_to_do ? (
                <>
                  <h3>What you will be able to do</h3>
                  {paragraphs(lesson.intro.what_you_will_be_able_to_do).map((p) => (
                    <p key={p.slice(0, 24)}>{p}</p>
                  ))}
                </>
              ) : null}
              {lesson.intro.why_it_matters_at_work ? (
                <>
                  <h3>Why it matters at work</h3>
                  {paragraphs(lesson.intro.why_it_matters_at_work).map((p) => (
                    <p key={p.slice(0, 24)}>{p}</p>
                  ))}
                </>
              ) : null}
            </>
          ) : lesson.intro.body ? (
            <>
              {lesson.intro.title ? <h3>{lesson.intro.title}</h3> : null}
              {paragraphs(lesson.intro.body).map((p) => (
                <p key={p.slice(0, 24)}>{p}</p>
              ))}
            </>
          ) : (
            <p className="emp-lsn-quiet">No introduction text is available yet.</p>
          )}
        </>
      ) : null}

      {kind === "recap" ? (
        (lesson.recap?.length ?? 0) > 0 ? (
          <ul className="emp-lsn-checks">
            {(lesson.recap ?? []).map((point) => (
              <li key={point}>
                <span>{point}</span>
              </li>
            ))}
          </ul>
        ) : (
          <p className="emp-lsn-quiet">Recap points will appear when the lesson is fully generated.</p>
        )
      ) : null}

      {kind === "topic" && topic ? (
        <>
          {topic.explanation
            ? paragraphs(topic.explanation).map((p) => <p key={p.slice(0, 24)}>{p}</p>)
            : null}
          {topic.sections?.map((block) => (
            <div key={`${block.type}-${block.body.slice(0, 32)}`}>
              {demoSectionHeading(block.type) ? <h3>{demoSectionHeading(block.type)}</h3> : null}
              {paragraphs(block.body).map((p) => (
                <p key={p.slice(0, 24)}>{p}</p>
              ))}
            </div>
          ))}
          {!topic.explanation && !(topic.sections?.length ?? 0) ? (
            <p className="emp-lsn-quiet">This section has no content yet.</p>
          ) : null}
          {topic.worked_example ? <WorkedExampleBlock example={topic.worked_example} /> : null}
          {topic.exercise ? (
            <div className="emp-lsn-exercise">
              <h3>Exercise</h3>
              <p>{topic.exercise.task}</p>
              <p className="lead" style={{ fontSize: 13, color: "var(--emp-muted)" }}>
                Expected outcome: {topic.exercise.expected_outcome}
              </p>
              <label className="lbl" style={{ fontSize: 12, color: "var(--emp-muted)" }}>
                Your answer (optional)
              </label>
              <textarea
                value={exerciseText}
                onChange={(e) => setExerciseText(e.target.value)}
                placeholder="Write your code or notes here"
                onBlur={() => onSaveExercise()}
              />
              <div className="emp-lsn-exrow">
                <button type="button" className="emp-lsn-linkbtn" onClick={() => setShowAnswer(true)}>
                  Show answer
                </button>
                <button type="button" className="emp-lsn-linkbtn" onClick={() => setShowHints(true)}>
                  Show hints
                </button>
              </div>
              {showHints && topic.exercise.solution_hints ? (
                <ul className="hints" style={{ margin: "10px 0 0", paddingLeft: 18, color: "var(--emp-muted)" }}>
                  {topic.exercise.solution_hints.map((h) => (
                    <li key={h}>{h}</li>
                  ))}
                </ul>
              ) : null}
              {showAnswer && topic.exercise.model_answer ? (
                <div className="answer" style={{ marginTop: 14, borderTop: "1px solid var(--emp-line2)", paddingTop: 12 }}>
                  <p className="lbl" style={{ fontWeight: 600, color: "var(--emp-green)" }}>
                    Model answer
                  </p>
                  <CodeBlock
                    language={topic.exercise.model_answer.language}
                    code={topic.exercise.model_answer.code}
                  />
                  <p>{topic.exercise.model_answer.explanation}</p>
                </div>
              ) : null}
            </div>
          ) : null}
          {topic.common_mistakes && topic.common_mistakes.length > 0 ? (
            <div className="mistakes" style={{ marginTop: 24 }}>
              <h3>Common mistakes</h3>
              <ul style={{ paddingLeft: 20, fontSize: 14 }}>
                {topic.common_mistakes.map((m) => (
                  <li key={m}>{m}</li>
                ))}
              </ul>
            </div>
          ) : null}
        </>
      ) : null}
    </div>
  );
}

function hasLessonText(value?: string | null) {
  return Boolean(value?.trim());
}

function WorkedExampleBlock({ example }: { example: NonNullable<LessonSubTopicRow["worked_example"]> }) {
  const hasScenario = hasLessonText(example.scenario);
  const hasSetup = hasLessonText(example.setup);
  const hasCode = hasLessonText(example.code);
  const walkthroughRaw = example.walkthrough ?? "";
  const walkthroughReferencesSetup = /setup above/i.test(walkthroughRaw);
  const hasWalkthrough =
    hasLessonText(walkthroughRaw) && !(walkthroughReferencesSetup && !hasSetup);
  if (!hasScenario && !hasSetup && !hasCode && !hasWalkthrough) return null;

  return (
    <>
      <h3>Worked example</h3>
      {hasScenario ? <p>{example.scenario}</p> : null}
      {hasSetup ? <p className="emp-lsn-setup">{example.setup}</p> : null}
      {hasCode ? (
        <CodeBlock language={hasLessonText(example.language) ? example.language! : "text"} code={example.code!} />
      ) : null}
      {hasWalkthrough ? <p>{example.walkthrough}</p> : null}
    </>
  );
}

function CodeBlock({ language, code }: { language: string; code: string }) {
  if (!hasLessonText(code)) return null;
  return (
    <pre className="emp-lsn-pre">
      <div className="emp-lsn-codehead">
        <span>{language}</span>
      </div>
      <code>{code}</code>
    </pre>
  );
}

function ExtraBlock({ state, label, onHide }: { state: ExtraState; label?: string; onHide: () => void }) {
  if (state.status === "idle") return null;
  if (state.status === "loading")
    return (
      <div className="emp-lsn-aibox" aria-busy>
        Generating {label ?? "extra content"}…
      </div>
    );
  if (state.status === "failed") return <div className="emp-lsn-aibox">{state.message}</div>;
  if (state.hidden) return null;
  const payload = state.payload as { content?: unknown; extra_type?: string };
  const content = payload?.content ?? payload;
  const extraType =
    payload?.extra_type ??
    (typeof content === "object" && content !== null && "extra_type" in content
      ? String((content as { extra_type?: string }).extra_type)
      : undefined);
  return (
    <div className="emp-lsn-aibox">
      <div style={{ display: "flex", justifyContent: "space-between", gap: 8 }}>
        <span className="tag">
          {label} · AI-generated, may have mistakes
        </span>
        <button type="button" className="emp-lsn-linkbtn" onClick={onHide}>
          Hide
        </button>
      </div>
      <div style={{ marginTop: 10 }}>{renderLessonExtraBody(content, extraType)}</div>
    </div>
  );
}

function renderLessonExtraBody(content: unknown, extraType?: string) {
  if (typeof content === "string") {
    return <p>{content}</p>;
  }
  if (!content || typeof content !== "object") {
    return (
      <pre className="emp-lsn-pre">
        <code>{JSON.stringify(content, null, 2)}</code>
      </pre>
    );
  }

  const body = content as Record<string, unknown>;
  if (Array.isArray(body.examples)) {
    return (
      <div style={{ display: "grid", gap: 14 }}>
        {(body.examples as Array<Record<string, unknown>>).map((ex, i) => (
          <div key={String(ex.title ?? i)} style={{ fontSize: 14 }}>
            {(ex.title as string) && <strong>{String(ex.title)}</strong>}
            {ex.scenario ? <p style={{ margin: "6px 0 0" }}>{String(ex.scenario)}</p> : null}
            {ex.setup ? <p style={{ margin: "6px 0 0", color: "var(--emp-muted, #6f7568)" }}>{String(ex.setup)}</p> : null}
            {ex.code ? <CodeBlock language={String(ex.language ?? "code")} code={String(ex.code)} /> : null}
            {ex.walkthrough ? <p style={{ margin: "8px 0 0" }}>{String(ex.walkthrough)}</p> : null}
          </div>
        ))}
      </div>
    );
  }

  if (Array.isArray(body.paragraphs)) {
    return (
      <>
        {(body.paragraphs as string[]).map((p) => (
          <p key={p} style={{ margin: "0 0 10px" }}>
            {p}
          </p>
        ))}
        {body.code ? <CodeBlock language={String(body.language ?? "code")} code={String(body.code)} /> : null}
      </>
    );
  }

  if (body.task) {
    return (
      <>
        <p style={{ margin: "0 0 8px" }}>{String(body.task)}</p>
        {body.expected_outcome ? (
          <p style={{ margin: "0 0 8px", color: "var(--emp-muted, #6f7568)" }}>
            Expected: {String(body.expected_outcome)}
          </p>
        ) : null}
        {body.model_answer && typeof body.model_answer === "object" ? (
          <CodeBlock
            language={String((body.model_answer as { language?: string }).language ?? "code")}
            code={String((body.model_answer as { code?: string }).code ?? "")}
          />
        ) : null}
        {Array.isArray(body.solution_hints) ? (
          <ul style={{ margin: "10px 0 0", paddingLeft: 18 }}>
            {(body.solution_hints as string[]).map((h) => (
              <li key={h}>{h}</li>
            ))}
          </ul>
        ) : null}
      </>
    );
  }

  if (extraType) {
    return (
      <pre className="emp-lsn-pre">
        <code>{JSON.stringify(content, null, 2)}</code>
      </pre>
    );
  }

  return (
    <pre className="emp-lsn-pre">
      <code>{JSON.stringify(content, null, 2)}</code>
    </pre>
  );
}

function WhereNextBlock({
  whereNext,
  loading,
}: {
  whereNext: { topics: string[]; docs: string[] } | null;
  loading: boolean;
}) {
  if (loading && !whereNext) return <div className="emp-lsn-wln emp-lsn-aibox">Loading suggestions…</div>;
  if (!whereNext) return null;
  return (
    <div className="emp-lsn-wln">
      <h3>Where to learn next</h3>
      <p className="d">Suggested by AI. Search for these by name.</p>
      <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 16, marginTop: 12 }}>
        <div>
          <strong style={{ fontSize: 13 }}>Topics</strong>
          <ul style={{ margin: "8px 0 0", paddingLeft: 18, fontSize: 14 }}>
            {whereNext.topics.map((t) => (
              <li key={t}>{t}</li>
            ))}
          </ul>
        </div>
        <div>
          <strong style={{ fontSize: 13 }}>Official docs</strong>
          <ul style={{ margin: "8px 0 0", paddingLeft: 18, fontSize: 14 }}>
            {whereNext.docs.map((d) => (
              <li key={d}>{d}</li>
            ))}
          </ul>
        </div>
      </div>
    </div>
  );
}

function FinishedCard({
  data,
  retakeLine,
  whereNext,
  whereLoading,
  onBack,
  onReread,
  onRetake,
  busy,
}: {
  data: LessonReaderScreen;
  retakeLine: { text: string; action: boolean; ok: boolean } | null;
  whereNext: { topics: string[]; docs: string[] } | null;
  whereLoading: boolean;
  onBack: () => void;
  onReread: () => void;
  onRetake: () => void;
  busy: boolean;
}) {
  return (
    <>
      <div style={{ width: 36, height: 36, borderRadius: "50%", background: "#e3ebdf", color: "var(--emp-green)", display: "flex", alignItems: "center", justifyContent: "center", fontSize: 18, marginBottom: 12 }}>
        ✓
      </div>
      <h2>You&apos;ve reached the end of this lesson</h2>
      <p style={{ color: "var(--emp-muted)" }}>
        {data.percentRead}% read for {data.skillName} L{data.toLevel}. You can re-read any section or return to the step.
      </p>
      {retakeLine ? (
        <p className="retake" style={{ color: retakeLine.ok ? "var(--emp-green2)" : "var(--emp-amber)", marginTop: 12 }}>
          {retakeLine.action ? (
            <button type="button" className="emp-lsn-linkbtn" disabled={busy} onClick={onRetake}>
              {retakeLine.text}
            </button>
          ) : (
            retakeLine.text
          )}
        </p>
      ) : null}
      <WhereNextBlock whereNext={whereNext} loading={whereLoading} />
      <div style={{ display: "flex", gap: 10, flexWrap: "wrap", marginTop: 20 }}>
        <button type="button" className="emp-lp-btn primary" onClick={onBack}>
          Back to step detail
        </button>
        <button type="button" className="emp-lp-btn" onClick={onReread}>
          Re-read lesson
        </button>
      </div>
    </>
  );
}

/** @deprecated use LessonViewPage */
export function LessonReaderPlaceholderPage() {
  return <LessonViewPage />;
}