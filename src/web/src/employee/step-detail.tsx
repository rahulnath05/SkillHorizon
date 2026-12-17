import { useCallback, useEffect, useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import {
  getLearningPathStepDetail,
  markLearningPathStepDone,
  requestLearningPathStepRetake,
  type LearningPathStepDetailScreen,
} from "../api";
import { LearningPathShell } from "./learning-path-shell";
import { useTitle } from "../ui";
import "./employee-step-detail.css";

const MONTHS = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

function shortDate(iso: string | null | undefined) {
  if (!iso) return "";
  const day = iso.slice(0, 10);
  const d = new Date(`${day}T00:00:00`);
  return `${d.getDate()} ${MONTHS[d.getMonth()]}`;
}

function chipFor(status: string) {
  const map: Record<string, { cls: string; label: string }> = {
    open: { cls: "not_started", label: "Not started" },
    in_progress: { cls: "in_progress", label: "In progress" },
    done_by_employee: { cls: "lesson_done", label: "Lesson done" },
    retake_waiting: { cls: "lesson_done", label: "Lesson done" },
    ready_for_retake: { cls: "ready", label: "Ready for retake" },
    passed: { cls: "passed", label: "Passed" },
  };
  return map[status] ?? { cls: "not_started", label: status.replaceAll("_", " ") };
}

function lessonHref(stepId: string, lessonId: string, sectionId: string) {
  const params = new URLSearchParams({ step: stepId, section: sectionId });
  return `/workspace/lesson?${params.toString()}&lesson=${encodeURIComponent(lessonId)}`;
}

export function StepDetailPage() {
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const stepId = params.get("step")?.trim() ?? "";
  const [data, setData] = useState<LearningPathStepDetailScreen | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [warnOpen, setWarnOpen] = useState(false);
  const [busy, setBusy] = useState(false);

  const skillTitle = data ? `${data.skillName} · L${data.fromLevel} → L${data.toLevel}` : "Step detail";
  useTitle(skillTitle);

  const reload = useCallback(() => {
    if (!stepId) return Promise.resolve();
    return getLearningPathStepDetail(stepId)
      .then(setData)
      .catch((caught: unknown) => {
        setData(null);
        setError(caught instanceof Error ? caught.message : "This step could not be loaded.");
      });
  }, [stepId]);

  useEffect(() => {
    if (!stepId) {
      setError("No step was selected. Open this screen from My learning path.");
      return;
    }
    let live = true;
    setError(null);
    void getLearningPathStepDetail(stepId)
      .then((view) => {
        if (live) setData(view);
      })
      .catch((caught: unknown) => {
        if (!live) return;
        setData(null);
        setError(caught instanceof Error ? caught.message : "This step could not be loaded.");
      });
    return () => {
      live = false;
    };
  }, [stepId]);

  useEffect(() => {
    if (!warnOpen) return;
    const onKey = (event: KeyboardEvent) => {
      if (event.key === "Escape") setWarnOpen(false);
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [warnOpen]);

  const onMarkDone = useCallback(async () => {
    if (!stepId || busy) return;
    setBusy(true);
    try {
      await markLearningPathStepDone(stepId);
      setWarnOpen(false);
      await reload();
    } catch (caught: unknown) {
      setError(caught instanceof Error ? caught.message : "The step could not be marked done.");
    } finally {
      setBusy(false);
    }
  }, [stepId, busy, reload]);

  const onRetake = useCallback(async () => {
    if (!data || busy) return;
    setBusy(true);
    try {
      const result = await requestLearningPathStepRetake(stepId);
      const skill = encodeURIComponent(data.skillCode);
      const step = encodeURIComponent(stepId);
      if (result.sessionId) {
        navigate(`/workspace/skill-test?session=${result.sessionId}`);
        return;
      }
      navigate(`/workspace/start-assessment?skill=${skill}&step=${step}`);
    } catch (caught: unknown) {
      setError(caught instanceof Error ? caught.message : "The retake could not be started.");
    } finally {
      setBusy(false);
    }
  }, [data, busy, navigate, stepId]);

  if (!stepId || error) {
    return (
      <LearningPathShell>
        <Link className="emp-lp-back" to="/workspace/learning-path">
          ← My learning path
        </Link>
        <p className="emp-lp-summary" style={{ marginTop: 24 }}>
          {error ?? "Loading…"}
        </p>
      </LearningPathShell>
    );
  }

  if (!data) {
    return (
      <LearningPathShell>
        <Link className="emp-lp-back" to="/workspace/learning-path">
          ← My learning path
        </Link>
        <p className="emp-sd-preparing">Preparing your lesson…</p>
      </LearningPathShell>
    );
  }

  const chip = chipFor(data.status);
  const lesson = data.lesson;
  const focus = data.focusSubTopicIds?.length ?? 0;
  const passed = data.status === "passed";
  const marked =
    passed ||
    data.markedDoneByEmployee ||
    data.status === "done_by_employee" ||
    data.status === "retake_waiting" ||
    data.status === "ready_for_retake";

  const lessonBtnPrimary =
    lesson && !passed && (lesson.percentRead === 0 || (lesson.percentRead > 0 && lesson.percentRead < 100));
  const lessonBtnLabel =
    passed || (lesson && lesson.percentRead >= 100)
      ? "Read lesson again"
      : lesson && lesson.percentRead > 0
        ? "Continue lesson"
        : "Start lesson";
  const lessonHint = passed
    ? "You can re-read this lesson any time."
    : lesson && lesson.percentRead >= 100
      ? "All sections read."
      : "Pick up where you left off.";

  const resumeSection =
    lesson && (passed || lesson.percentRead >= 100)
      ? "intro"
      : lesson?.resumeSectionId ?? "intro";

  return (
    <LearningPathShell>
      <Link className="emp-lp-back" to="/workspace/learning-path">
        ← My learning path
      </Link>

      <header className="emp-sd-head">
        <p className="emp-sd-eyebrow">Step · {data.skillName}</p>
        <div className="emp-sd-title-row">
          <h1>
            {data.skillName} · L{data.fromLevel} → L{data.toLevel}
          </h1>
          <span className={`emp-sd-chip ${chip.cls}`}>{chip.label}</span>
        </div>
        <div className="emp-sd-hmeta">
          <span className="code">{data.skillCode}</span>
          <span className="emp-sd-tag">{data.tagLabel}</span>
          <span className="dot">·</span>
          <span>
            Verified L{data.verifiedLevel} · Target L{data.targetLevel}
          </span>
        </div>
        {passed && data.passedOn ? (
          <p className="emp-sd-passedline">
            Passed on {shortDate(data.passedOn)} · Verified L{data.verifiedLevel}
          </p>
        ) : null}
      </header>

      <div className="emp-sd-grid">
        <section className="emp-sd-card emp-sd-lesson" aria-labelledby="empLessonTitle">
          {lesson ? (
            <>
              <div className="emp-sd-lhead">
                <div>
                  <h2 id="empLessonTitle">{lesson.title}</h2>
                  <div className="sub">
                    About {lesson.estimatedMinutes} min · text, code and exercises
                  </div>
                </div>
                <div className="emp-sd-lpct">Lesson {lesson.percentRead}% read</div>
              </div>
              <div className="emp-sd-bar">
                <i style={{ width: `${lesson.percentRead}%` }} />
              </div>
              <p className="emp-sd-refnote">
                This lesson covers the key ideas for this level. Use it as a starting point, and learn from other
                sources too, like official docs, courses and hands-on practice.
              </p>
              <p className="emp-sd-note">
                {focus > 0
                  ? "Sections you missed in the assessment are shown first. You can open any section."
                  : "You can open any section."}
              </p>
              <ol className="emp-sd-secs">
                {lesson.sections.map((sec) => {
                  const read = sec.progressState === "read";
                  const part = sec.progressState === "partial";
                  return (
                    <li key={sec.sectionId} className={read ? "read" : ""}>
                      <button
                        type="button"
                        onClick={() =>
                          navigate(lessonHref(stepId, lesson.lessonId, sec.sectionId))
                        }
                      >
                        <span
                          className={`emp-sd-tick${read ? " read" : part ? " part" : ""}`}
                          aria-hidden
                        />
                        <span className="emp-sd-sname">{sec.title}</span>
                        {sec.isFocus ? <span className="emp-sd-ftag">Focus</span> : null}
                        {read ? <span className="emp-sd-stag">Read</span> : null}
                        {part ? <span className="emp-sd-stag">In progress</span> : null}
                        <span className="emp-sd-chev" aria-hidden>
                          ›
                        </span>
                      </button>
                    </li>
                  );
                })}
              </ol>
              <div className="emp-sd-lfoot">
                <span className="hint">{lessonHint}</span>
                <button
                  type="button"
                  className={`emp-lp-btn${lessonBtnPrimary ? " primary" : ""}`}
                  onClick={() => navigate(lessonHref(stepId, lesson.lessonId, resumeSection))}
                >
                  {lessonBtnLabel}
                </button>
              </div>
            </>
          ) : (
            <p className="emp-sd-preparing">Preparing your lesson…</p>
          )}
        </section>

        <div className="emp-sd-col">
          <section
            className={`emp-sd-card emp-sd-side emp-sd-retake${passed ? " passedcard" : ""}`}
            aria-labelledby="empRetakeTitle"
          >
            {passed ? (
              <>
                <h3 id="empRetakeTitle">Retake</h3>
                <p className="ok">✓ Passed · Verified L{data.verifiedLevel}</p>
                <p className="stay">This step is complete. No retake is needed.</p>
              </>
            ) : data.retake ? (
              <>
                <h3 id="empRetakeTitle">Retake</h3>
                <p className="big">
                  Retake L{data.retake.level} · {data.retake.questionCount} questions · {data.retake.minutes} min
                </p>
                <p className="d">Tests only L{data.toLevel}.</p>
                {data.retake.available ? (
                  <>
                    <button
                      type="button"
                      className="emp-lp-btn primary"
                      disabled={busy}
                      onClick={() => void onRetake()}
                    >
                      Start retake
                    </button>
                    <p className="avail ok">
                      Available now
                      {data.retake.cooldownEndedOn ? ` · cool-down ended ${shortDate(data.retake.cooldownEndedOn)}` : ""}
                    </p>
                  </>
                ) : (
                  <>
                    <button type="button" className="emp-lp-btn primary" disabled>
                      {data.retake.cooldownUntil
                        ? `Available from ${shortDate(data.retake.cooldownUntil)}`
                        : "Available when you mark the step done"}
                    </button>
                    <p className="stay">Lessons stay open while you wait.</p>
                  </>
                )}
              </>
            ) : null}
          </section>

          {data.practice ? (
            <section className="emp-sd-card emp-sd-side" aria-labelledby="empPracticeTitle">
              <h3 id="empPracticeTitle">
                Practice questions <span className="emp-sd-opt">Optional</span>
              </h3>
              <p className="d">
                {data.practice.total} practice questions · Optional · not part of your result
              </p>
              <div className="emp-sd-prow">
                <button
                  type="button"
                  className="emp-lp-btn-sm"
                  onClick={() =>
                    lesson &&
                    navigate(`/workspace/lesson?step=${stepId}&lesson=${lesson.lessonId}&practice=1`)
                  }
                >
                  {data.practice.done >= data.practice.total
                    ? "Try again"
                    : data.practice.done > 0
                      ? "Continue practice"
                      : "Try practice"}
                </button>
                <span className="done">
                  {data.practice.done} of {data.practice.total} done
                </span>
              </div>
            </section>
          ) : null}
        </div>
      </div>

      <section className="emp-sd-card emp-sd-markdone">
        {passed && data.passedOn ? (
          <span className="emp-sd-marked">✓ Step passed on {shortDate(data.passedOn)}</span>
        ) : marked ? (
          <>
            <span className="emp-sd-marked">✓ You marked this step done</span>
            {data.status === "ready_for_retake" ? (
              <span className="t">Take the retake when you are ready.</span>
            ) : null}
          </>
        ) : (
          <>
            <span className="t">
              <b>Finished studying this step?</b> Mark it done when you feel ready. You can still come back to the
              lesson.
            </span>
            <button
              type="button"
              className="emp-lp-btn"
              disabled={busy}
              onClick={() => {
                if (lesson && lesson.percentRead < 100) setWarnOpen(true);
                else void onMarkDone();
              }}
            >
              Mark step done
            </button>
          </>
        )}
      </section>

      {warnOpen && lesson ? (
        <div
          className="emp-sd-overlay"
          role="dialog"
          aria-modal
          aria-labelledby="empWarnTitle"
          onClick={(event) => {
            if (event.target === event.currentTarget) setWarnOpen(false);
          }}
        >
          <div className="emp-sd-dialog">
            <h2 id="empWarnTitle">Mark step done?</h2>
            <p>
              You&apos;ve read {lesson.percentRead}% of this lesson. You can still mark the step done.
            </p>
            <div className="emp-sd-dialog-btns">
              <button type="button" className="emp-lp-btn" onClick={() => setWarnOpen(false)}>
                Keep studying
              </button>
              <button type="button" className="emp-lp-btn primary" disabled={busy} onClick={() => void onMarkDone()}>
                Mark done anyway
              </button>
            </div>
          </div>
        </div>
      ) : null}
    </LearningPathShell>
  );
}