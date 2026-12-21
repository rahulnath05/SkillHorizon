import { useCallback, useEffect, useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import {
  getAssessmentIntro,
  startSkillAssessment,
  startSkillRetake,
  type AssessmentIntro,
} from "../api";
import { EmployeeScreenShell } from "./employee-screen-shell";
import { useTitle } from "../ui";
import "./employee-start-assessment.css";

const MONTHS = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

function shortDate(iso: string) {
  const day = iso.slice(0, 10);
  const d = new Date(`${day}T00:00:00`);
  return `${d.getDate()} ${MONTHS[d.getMonth()]}`;
}

function levelLabel(level: number | null | undefined) {
  return level === null || level === undefined ? "—" : `L${level}`;
}

function formatCooldownMessage(until: string) {
  return `You can retake this skill from ${shortDate(until)}.`;
}

export function StartAssessmentPage() {
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const skillCode = params.get("skill")?.trim() ?? "";
  const stepId = params.get("step")?.trim() ?? "";

  const [intro, setIntro] = useState<AssessmentIntro | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [ready, setReady] = useState(false);
  const [msg, setMsg] = useState("");
  const [pending, setPending] = useState(false);

  const isRetake = intro?.mode === "retake";
  useTitle(intro ? `${intro.skill.name} ${isRetake ? "retake" : "assessment"}` : "Start assessment");

  useEffect(() => {
    if (!skillCode) {
      setLoadError("No skill was selected. Open this screen from My skills.");
      setIntro(null);
      return;
    }
    let live = true;
    setLoadError(null);
    void getAssessmentIntro(skillCode, stepId || undefined)
      .then((view) => {
        if (!live) return;
        setIntro(view);
      })
      .catch((error: unknown) => {
        if (!live) return;
        setIntro(null);
        setLoadError(error instanceof Error ? error.message : "That skill could not be loaded.");
      });
    return () => {
      live = false;
    };
  }, [skillCode, stepId]);

  const blocked = intro?.block.kind === "cooldown" || intro?.block.kind === "not_assessable";
  const openSessionId = intro?.block.kind === "open_session" ? intro.block.openSessionId : null;

  const onStart = useCallback(async () => {
    if (!intro || !skillCode || blocked) return;
    setMsg("");
    setPending(true);
    try {
      if (openSessionId) {
        navigate(`/workspace/skill-test?session=${openSessionId}`);
        return;
      }
      const result =
        intro.mode === "retake" && stepId
          ? await startSkillRetake({
              skillCode,
              learningPathStepId: stepId,
              levelToTest: intro.startLevel,
            })
          : await startSkillAssessment(skillCode);
      navigate(`/workspace/skill-test?session=${result.sessionId}`);
    } catch (error: unknown) {
      setMsg(error instanceof Error ? error.message : "The sitting could not be started.");
    } finally {
      setPending(false);
    }
  }, [intro, skillCode, stepId, blocked, openSessionId, navigate]);

  if (!skillCode) {
    return (
      <EmployeeScreenShell >
        <p className="employee-start-error" role="alert">
          {loadError}
        </p>
        <Link className="employee-start-back" to="/workspace/skills">
          ← Back to My skills
        </Link>
      </EmployeeScreenShell>
    );
  }

  if (loadError) {
    const roleGate = loadError.toLowerCase().includes("role proposal");
    return (
      <EmployeeScreenShell >
        <Link className="employee-start-back" to="/workspace/skills">
          ← Back to My skills
        </Link>
        <p className="employee-start-error" role="alert">
          {loadError}
        </p>
        {roleGate ? (
          <Link className="employee-screen-btn-primary" to="/workspace/role#role-proposal" style={{ marginTop: "1rem", display: "inline-block" }}>
            Review assigned role
          </Link>
        ) : null}
      </EmployeeScreenShell>
    );
  }

  if (!intro) {
    return (
      <EmployeeScreenShell >
        <p className="employee-placeholder">Loading…</p>
      </EmployeeScreenShell>
    );
  }

  const startLevel = intro.startLevel;
  const readyMinutes = isRetake ? intro.likelyLevels[0]?.minutes ?? intro.totalMinutes : intro.totalMinutes;
  const primaryLabel =
    openSessionId !== null ? "Continue test" : isRetake ? "Start retake" : "Start assessment";

  let blockMsg = msg;
  if (!blockMsg && intro.block.kind === "cooldown" && intro.block.cooldownUntil) {
    blockMsg = formatCooldownMessage(intro.block.cooldownUntil);
  } else if (
    !blockMsg
    && intro.block.message
    && intro.block.kind !== "none"
    && intro.block.kind !== "open_session"
  ) {
    blockMsg = intro.block.message;
  }

  const primaryDisabled =
    pending || blocked || (!openSessionId && !ready) || (isRetake && !stepId);

  return (
    <EmployeeScreenShell >
      <Link className="employee-start-back" to="/workspace/skills">
        ← Back to My skills
      </Link>

      <header className="employee-start-head">
        <div>
          <h1>
            {intro.skill.name} {isRetake ? "retake" : "assessment"}
            <span className="id">{intro.skill.skillCode}</span>
          </h1>
          <p className="employee-start-meta">
            <span className="who">
              {intro.displayName}
              {intro.roleTitle ? ` · ${intro.roleTitle}` : ""}
            </span>
            <span className="sep">|</span>
            <span>
              Verified <b>{levelLabel(intro.skill.verifiedLevel)}</b>
            </span>
            <span>
              Target <b>{levelLabel(intro.skill.targetLevel)}</b>
            </span>
            {intro.skill.lastAssessedAt ? (
              <span className="who">Last assessed {shortDate(intro.skill.lastAssessedAt)}</span>
            ) : null}
          </p>
        </div>
      </header>

      <section className="employee-start-card" aria-label="Assessment overview">
        {isRetake ? (
          <>
            <div className="employee-start-block">
              <div className="employee-start-retake-note">
                <span className="pill">Learning path step</span>
                <span>
                  This retake tests only <b>{levelLabel(startLevel)}</b>.
                </span>
              </div>
            </div>
            <div className="employee-start-block">
              <h2>How it works</h2>
              <ol className="employee-start-how">
                <li>You take one level test, at {levelLabel(startLevel)}.</li>
                <li>
                  Score {intro.passMarkPercent}% or more to pass {levelLabel(startLevel)}.
                </li>
                <li>
                  If you pass, your verified level goes up to {levelLabel(startLevel)}.
                </li>
              </ol>
            </div>
            <div className="employee-start-block">
              <div className="employee-start-facts-head">
                <h2>This retake</h2>
              </div>
              <div className="employee-start-facts is-single">
                {intro.likelyLevels.map((level) => (
                  <div key={level.level} className="employee-start-fact">
                    <div className="lv">
                      {levelLabel(level.level)}
                      <small>only level</small>
                    </div>
                    <div className="d">
                      {level.questionCount} questions · {level.minutes} min
                    </div>
                  </div>
                ))}
              </div>
            </div>
          </>
        ) : (
          <>
            <div className="employee-start-block">
              <h2>How it works</h2>
              <ol className="employee-start-how">
                <li>The test adapts level by level, not question by question.</li>
                <li>
                  It starts at your last known level, {levelLabel(startLevel)} here
                  {intro.skill.verifiedLevel !== null
                    ? " (your verified level, or your target if you have never been tested)."
                    : "."}
                </li>
                <li>
                  Pass a level ({intro.passMarkPercent}%) and the next level up comes. Fail and it steps down.
                </li>
                <li>At most {intro.maxLevelsPerSitting} levels per sitting.</li>
              </ol>
            </div>
            <div className="employee-start-block">
              <div className="employee-start-facts-head">
                <h2>Levels likely in this sitting</h2>
                <span className="total">
                  About {intro.totalMinutes} minutes in total, up to {intro.maxMinutesIfL5} if L5 is reached
                </span>
              </div>
              <div className="employee-start-facts">
                {intro.likelyLevels.map((level) => (
                  <div key={level.level} className="employee-start-fact">
                    <div className="lv">
                      {levelLabel(level.level)}
                      {level.startsHere ? <small>starts here</small> : null}
                    </div>
                    <div className="d">
                      {level.questionCount} questions · {level.minutes} min
                    </div>
                  </div>
                ))}
              </div>
            </div>
          </>
        )}

        <div className="employee-start-block">
          <h2>Rules</h2>
          <ul className="employee-start-rules">
            <li>One question at a time.</li>
            <li>Each level has its own timer.</li>
            <li>No going back once a level is submitted.</li>
            <li>Leaving mid-way ends the sitting.</li>
            <li>
              If you don&apos;t pass, a cool-down of {intro.cooldownDays} days applies before a retake.
            </li>
            <li>Your verified level is the highest level you pass.</li>
          </ul>
        </div>
      </section>

      <div className="employee-start-foot">
        {openSessionId ? (
          <span className="employee-start-ready">A sitting is already open for this skill.</span>
        ) : (
          <label className="employee-start-ready">
            <input
              type="checkbox"
              checked={ready}
              disabled={blocked}
              onChange={(event) => setReady(event.target.checked)}
            />
            <span>I&apos;m ready, and I have about {readyMinutes} minutes</span>
          </label>
        )}
        <div className="employee-start-actions">
          <Link className="employee-start-quiet" to="/workspace/skills">
            Not now
          </Link>
          <button type="button" className="employee-start-primary" disabled={primaryDisabled} onClick={() => void onStart()}>
            {pending ? "Starting…" : primaryLabel}
          </button>
        </div>
      </div>
      {pending ? (
        <p className="employee-start-preparing" role="status">
          Preparing your assessment… This may take a few seconds the first time for this skill.
        </p>
      ) : null}
      {blockMsg ? (
        <p className="employee-start-msg" role="status">
          {blockMsg}
        </p>
      ) : null}
      {isRetake && !stepId ? (
        <p className="employee-start-msg" role="alert">
          This retake link is missing a learning path step. Open it from your learning path.
        </p>
      ) : null}
    </EmployeeScreenShell>
  );
}