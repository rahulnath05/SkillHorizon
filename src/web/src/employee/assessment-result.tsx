import { useEffect, useMemo, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { getAssessmentSessionResult, type AssessmentSessionResult } from "../api";
import { EmployeeScreenShell } from "./employee-screen-shell";
import { useTitle } from "../ui";
import "./employee-result.css";

const MONTHS = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

function shortDate(iso: string) {
  const day = iso.slice(0, 10);
  const d = new Date(`${day}T00:00:00`);
  return `${d.getDate()} ${MONTHS[d.getMonth()]}`;
}

function TickIcon() {
  return (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
      <path d="M20 6 9 17l-5-5" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  );
}

function LevelBar({
  verified,
  target,
  pendingLevel,
}: {
  verified: number;
  target: number;
  pendingLevel: number | null;
}) {
  const levels = [1, 2, 3, 4, 5];
  return (
    <>
      <div className="emp-result-lbar" aria-hidden="true">
        {levels.map((lv) => {
          let cls = "";
          if (lv <= verified) cls = "is-on";
          else if (pendingLevel === lv) cls = "is-pend";
          else if (lv <= target) cls = "is-tgt";
          return <i key={lv} className={cls || undefined} />;
        })}
      </div>
      <div className="emp-result-scale" aria-hidden="true">
        {levels.map((lv) => (
          <span key={lv}>L{lv}</span>
        ))}
      </div>
    </>
  );
}

type UiMode = "result" | "pass" | "retakefail" | "pending";

function resolveUiMode(r: AssessmentSessionResult): UiMode {
  if (r.l5PendingGrading) return "pending";
  if (r.retakeFailedKeepsLevel) return "retakefail";
  if (r.gap === 0 && r.verifiedLevel >= r.targetLevel) return "pass";
  return "result";
}

function learningPathHref(r: AssessmentSessionResult, level: number) {
  if (r.learningPathStepId) {
    return `/workspace/learning-path-step?step=${encodeURIComponent(r.learningPathStepId)}`;
  }
  const params = new URLSearchParams({
    skill: r.skillCode,
    level: String(level),
  });
  return `/workspace/learning-path?${params}`;
}

function ResultLevelRows({ levels, passMarkPercent }: { levels: AssessmentSessionResult["levels"]; passMarkPercent: number }) {
  return (
    <>
      {levels.map((row) => {
        let resultClass = "emp-result-res";
        let label = "";
        if (row.pendingGrading) {
          resultClass += " is-pend";
          label = "Pending grading";
        } else if (row.passed) {
          resultClass += " is-pass";
          label = "Passed";
        } else {
          resultClass += " is-fail";
          label = "Not passed";
        }
        const pct =
          row.correctCount !== null && row.questionCount > 0
            ? `${Math.round((100 * row.correctCount) / row.questionCount)}%`
            : row.scorePercent !== null
              ? `${Math.round(row.scorePercent)}%`
              : "—";
        return (
          <div className="emp-result-lrow" key={row.level}>
            <span className="lv">L{row.level}</span>
            <span className="n">
              {row.correctCount !== null ? `${row.correctCount} of ${row.questionCount}` : `${row.questionCount} questions`}
            </span>
            <span className="p">{pct}</span>
            <span className={resultClass}>{label}</span>
          </div>
        );
      })}
      <p className="emp-result-passmark">Pass mark {passMarkPercent}% per level.</p>
    </>
  );
}

export function AssessmentResultPage() {
  const [params] = useSearchParams();
  const sessionId = Number(params.get("session") ?? "");
  const [data, setData] = useState<AssessmentSessionResult | null>(null);
  const [error, setError] = useState<string | null>(null);
  useTitle(data ? `${data.skillName} result` : "Assessment result");

  useEffect(() => {
    if (!Number.isFinite(sessionId) || sessionId <= 0) {
      setError("Missing or invalid session.");
      return;
    }
    let cancelled = false;
    void getAssessmentSessionResult(sessionId)
      .then((view) => {
        if (!cancelled) {
          setData(view);
          setError(null);
        }
      })
      .catch((err: unknown) => {
        if (!cancelled) setError(err instanceof Error ? err.message : "Could not load this result.");
      });
    return () => {
      cancelled = true;
    };
  }, [sessionId]);

  const mode = useMemo(() => (data ? resolveUiMode(data) : null), [data]);

  const heroCopy = useMemo(() => {
    if (!data || mode === null) return null;
    const atTarget = data.verifiedLevel >= data.targetLevel;
    const pendingL5 = data.l5PendingGrading;
    let status = "";
    if (mode === "retakefail") status = `Your verified level stays at L${data.verifiedLevel}.`;
    else if (atTarget && !pendingL5) status = "Target reached";
    else if (!pendingL5) {
      const gap = data.gap;
      status = `${gap} ${gap === 1 ? "level" : "levels"} to go to reach your target`;
    }
    let note: string | null = null;
    if (pendingL5) note = "Your L5 result will update once written answers are graded.";
    else if (mode === "retakefail" && data.levels.length > 0)
      note = `L${data.levels[0].level} was not passed this time. Keep going with the lessons.`;

    return { atTarget, pendingL5, status, note };
  }, [data, mode]);

  const titleSuffix = data?.kind === "retake" ? " retake result" : " result";
  const learnLevel = data?.learningLevel ?? data?.levels.find((l) => l.passed === false)?.level ?? 1;

  return (
    <EmployeeScreenShell activeSection="assessments">
      {error ? <p className="emp-result-error">{error}</p> : null}

      {data && heroCopy && mode ? (
        <>
          {data.benchmarkAchieved && data.benchmarkJustAchieved ? (
            <div className="emp-result-banner" role="status">
              <span className="ic" aria-hidden="true">
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round">
                  <circle cx="12" cy="9" r="5.5" />
                  <path d="M8.5 13.5 7 21l5-2.5 5 2.5-1.5-7.5" />
                </svg>
              </span>
              <span>
                <div className="t">Benchmark achieved</div>
                <div className="s">All {data.coreAssessable ?? 0} core skills are at target.</div>
              </span>
            </div>
          ) : null}

          <header className="emp-result-head">
            <h1>
              {data.skillName}
              {titleSuffix}
              <span className="id">{data.skillCode}</span>
            </h1>
            <p className="emp-result-meta">
              {data.displayName}
              {data.roleTitle ? ` · ${data.roleTitle}` : ""}
              {data.kind === "retake" && data.levels.length > 0 ? ` · Retake of L${data.levels[0].level}` : ""}
            </p>
          </header>

          <section className="emp-result-hero" aria-labelledby="verified-level-label">
            <div className="left">
              <div className="eyebrow" id="verified-level-label">
                Verified level
              </div>
              <div className="vl">
                <span className="big">L{data.verifiedLevel}</span>
                {heroCopy.pendingL5 ? (
                  <span className="tag is-pending">L5 pending grading</span>
                ) : heroCopy.atTarget ? (
                  <span className="tag">
                    <TickIcon /> At target
                  </span>
                ) : null}
              </div>
              {heroCopy.status ? <p className="status">{heroCopy.status}</p> : null}
              {heroCopy.note ? <p className="note">{heroCopy.note}</p> : null}
              {data.resultSaved ? (
                <p className="saved">
                  <TickIcon /> Result saved
                </p>
              ) : null}
            </div>
            <div className="right">
              <div className="lbl">
                <span>
                  Verified <b>L{data.verifiedLevel}</b>
                </span>
                <span>
                  Target <b>L{data.targetLevel}</b>
                </span>
              </div>
              <LevelBar
                verified={data.verifiedLevel}
                target={data.targetLevel}
                pendingLevel={heroCopy.pendingL5 ? 5 : null}
              />
            </div>
          </section>

          <section className="emp-result-sec" aria-labelledby="sitting-outcomes">
            <div className="card">
              <h2 id="sitting-outcomes">{data.kind === "retake" ? "What happened in this retake" : "What happened in this sitting"}</h2>
              <ResultLevelRows levels={data.levels} passMarkPercent={data.passMarkPercent} />
            </div>
          </section>

          {data.focusAreas.length > 0 ? (
            <section className="emp-result-sec" aria-labelledby="focus-areas">
              <div className="card">
                <h2 id="focus-areas">Focus areas for L{learnLevel}</h2>
                <div className="emp-result-chips">
                  {data.focusAreas.map((area) => (
                    <span className="emp-result-chip" key={area.subTopicId}>
                      {area.name}
                    </span>
                  ))}
                </div>
              </div>
            </section>
          ) : null}

          <footer className="emp-result-next">
            <div className="emp-result-notes">
              {mode === "result" ? (
                <>
                  {data.cooldownUntil ? (
                    <div>
                      You can retake L{learnLevel} from {shortDate(data.cooldownUntil)}.
                    </div>
                  ) : null}
                  <div>You can start the lessons right away.</div>
                </>
              ) : null}
              {mode === "retakefail" ? (
                <>
                  {data.cooldownUntil ? <div>Retake available from {shortDate(data.cooldownUntil)}.</div> : null}
                  <div>You can keep working on the lessons in the meantime.</div>
                </>
              ) : null}
              {mode === "pending" ? <div>We&apos;ll update your result when grading is done.</div> : null}
            </div>
            <div className="emp-result-actions">
              {mode === "pass" || mode === "pending" ? (
                <Link className="emp-result-primary" to="/workspace/skills">
                  Back to My skills
                </Link>
              ) : null}
              {mode === "result" ? (
                <>
                  <Link className="emp-result-secondary" to="/workspace/skills">
                    Back to My skills
                  </Link>
                  <Link className="emp-result-primary" to={learningPathHref(data, learnLevel)}>
                    Start learning L{learnLevel}
                  </Link>
                </>
              ) : null}
              {mode === "retakefail" ? (
                <>
                  <Link className="emp-result-secondary" to="/workspace/skills">
                    Back to My skills
                  </Link>
                  <Link className="emp-result-primary" to={learningPathHref(data, learnLevel)}>
                    Continue learning
                  </Link>
                </>
              ) : null}
            </div>
          </footer>
        </>
      ) : !error ? (
        <p style={{ color: "var(--emp-muted)" }}>Loading your result…</p>
      ) : (
        <Link className="emp-result-primary" to="/workspace/skills">
          Back to My skills
        </Link>
      )}
    </EmployeeScreenShell>
  );
}