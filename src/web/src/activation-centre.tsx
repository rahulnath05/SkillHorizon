import { useCallback, useEffect, useMemo, useState, type ReactNode } from "react";
import {
  acknowledgeApprovalNotes,
  cancelActivation,
  commitActivations,
  getActivationAudience,
  getActivationCentre,
  getActivationChecks,
  rescheduleActivation,
  retireVariantVersion,
  type ActivationCentre,
  type ActivationCheckBundle,
  type ActivationCommitResult,
  type ActivationPendingRow,
  type ActivationRecentRow,
  type ActivationScheduledRow,
  ROLE_READINESS_WINDOW_PRESETS,
} from "./api";
import { PageHead } from "./frame";
import { useTitle } from "./ui";

const COMPETENCIES = ["Data & Analytics", "Microsoft", "Application Technology", "Emerging Technology"];

function compShort(name: string): string {
  if (name === "Data & Analytics") return "D&A";
  if (name === "Application Technology") return "AppTech";
  if (name === "Emerging Technology") return "Emerging";
  return name;
}

function formatShortDate(value: string | null | undefined): string {
  if (!value) return "—";
  const day = new Date(value);
  if (Number.isNaN(day.getTime())) return value.slice(0, 10);
  return day.toLocaleDateString("en-IN", { day: "numeric", month: "short", year: "numeric" });
}

function tomorrowLocalInput(): string {
  const d = new Date();
  d.setDate(d.getDate() + 1);
  d.setHours(9, 0, 0, 0);
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T09:00`;
}

function localInputToIso(value: string): string {
  return new Date(value).toISOString();
}

function formatActivationNotice(result: ActivationCommitResult, rows: ActivationPendingRow[]): string {
  const skipped = result.skipped ?? [];
  const label = (row: ActivationPendingRow) => `${row.roleName} · ${row.competency} v${row.version}`;
  if (result.activated === 1 && rows.length === 1 && !result.scheduled) {
    return `${label(rows[0]!)} is now live.`;
  }
  if (result.scheduled === 1 && rows.length === 1 && !result.activated) {
    return `${label(rows[0]!)} is scheduled for go-live.`;
  }
  const parts: string[] = [];
  if (result.activated) parts.push(`${result.activated} activated`);
  if (result.scheduled) parts.push(`${result.scheduled} scheduled`);
  if (skipped.length) parts.push(`${skipped.length} skipped`);
  let message = parts.length ? `${parts.join(", ")}.` : "Activation updated.";
  if (skipped.length && (result.activated || result.scheduled)) {
    message += ` ${skipped.map((item) => item.reason).join("; ")}`;
  }
  return message;
}

function notifyPreview(roleName: string, competency: string, version: number, note: string): string {
  const lines = [
    `${roleName} · ${competency} v${version} is now available for assignment.`,
    "People managers in this competency can assign the updated role to their reports.",
  ];
  if (note.trim()) {
    lines.push("", note.trim());
  }
  return lines.join("\n");
}

type DialogState = null | { ids: string[]; rows: ActivationPendingRow[] };

export function ActivationPage() {
  useTitle("Activation centre");
  const [centre, setCentre] = useState<ActivationCentre | null>(null);
  const [competency, setCompetency] = useState("All");
  const [picked, setPicked] = useState<Set<string>>(new Set());
  const [open, setOpen] = useState<Set<string>>(new Set());
  const [details, setDetails] = useState<Record<string, ActivationCheckBundle>>({});
  const [dialog, setDialog] = useState<DialogState>(null);
  const [reschedule, setReschedule] = useState<ActivationScheduledRow | null>(null);
  const [menuId, setMenuId] = useState<string | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  const [audience, setAudience] = useState<Record<string, number>>({});

  const load = useCallback(async () => {
    const [nextCentre, rows] = await Promise.all([getActivationCentre(), getActivationAudience()]);
    setCentre(nextCentre);
    setAudience(Object.fromEntries(rows.map((row) => [row.competency, row.managers])));
  }, []);

  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The activation centre could not be loaded."));
  }, [load]);

  const competencies = useMemo(() => ["All", ...COMPETENCIES], []);

  const visible = useMemo(
    () => (centre?.pending ?? []).filter((row) => competency === "All" || row.competency === competency),
    [centre, competency],
  );

  function togglePick(id: string) {
    setPicked((current) => {
      const next = new Set(current);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
  }

  function selectAllShown() {
    const next = new Set(picked);
    const allOn = visible.length > 0 && visible.every((row) => picked.has(row.variantVersionId));
    if (allOn) visible.forEach((row) => next.delete(row.variantVersionId));
    else visible.forEach((row) => next.add(row.variantVersionId));
    setPicked(next);
  }

  async function toggleOpen(row: ActivationPendingRow) {
    const id = row.variantVersionId;
    const willOpen = !open.has(id);
    setOpen((current) => {
      const next = new Set(current);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
    if (willOpen && !details[id]) {
      try {
        const bundle = await getActivationChecks(id);
        setDetails((current) => ({ ...current, [id]: bundle }));
      } catch {
        // Embedded checks still render.
      }
    }
  }

  function run(work: () => Promise<unknown>, done: string | ((value: unknown) => string)): Promise<void> {
    setPending(true);
    setNotice(null);
    return work()
      .then((value) => {
        const message = typeof done === "function" ? done(value) : done;
        setDialog(null);
        setReschedule(null);
        setMenuId(null);
        setPicked(new Set());
        return load()
          .then(() => {
            setProblem(null);
            setNotice(message);
          })
          .catch(() => {
            setNotice(message);
            setProblem("Activation saved, but the centre could not be refreshed. Reload the page.");
          });
      })
      .catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The activation centre refused that."))
      .finally(() => setPending(false));
  }

  const pendingRows = centre?.pending ?? [];
  const blockedCount = pendingRows.filter((row) => row.blocked).length;
  const readyCount = pendingRows.length - blockedCount;
  const scheduledCount = centre?.scheduled.length ?? 0;
  const recentCount = centre?.recent.length ?? 0;
  const allShownPicked = visible.length > 0 && visible.every((row) => picked.has(row.variantVersionId));

  return (
    <section data-screen="activation-centre">
      <PageHead
        title="Activation centre"
        lede="The lead approves the content · you decide when it goes live and who is told · L&D"
      />
      {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}
      {notice ? <p className="ac-notice" role="status">{notice}</p> : null}

      <div className="ac-counts">
        <article className="ac-count"><b>{centre ? readyCount : "—"}</b><span>Ready to activate</span></article>
        <article className="ac-count"><b>{centre ? scheduledCount : "—"}</b><span>Scheduled</span></article>
        <article className="ac-count"><b>{centre ? recentCount : "—"}</b><span>Activated · last 90 days</span></article>
        <article className={`ac-count${blockedCount ? " is-bad" : ""}`}><b>{centre ? blockedCount : "—"}</b><span>Blocked</span></article>
      </div>

      <div className="ac-frow">
        <span className="ac-fl">Competency</span>
        {competencies.map((name) => (
          <button key={name} type="button" className={`ac-chip${competency === name ? " is-on" : ""}`} onClick={() => setCompetency(name)}>
            {name}
          </button>
        ))}
        {competency !== "All" ? (
          <button
            type="button"
            className="text-link ac-select-comp"
            onClick={() => {
              const next = new Set(picked);
              visible.forEach((row) => next.add(row.variantVersionId));
              setPicked(next);
            }}
          >
            Select all approved for {competency}
          </button>
        ) : null}
      </div>

      {picked.size > 0 ? (
        <div className="ac-bulk-bar">
          <strong>{picked.size} selected</strong>
          {(() => {
            const rows = (centre?.pending ?? []).filter((row) => picked.has(row.variantVersionId));
            const blocked = rows.filter((row) => row.blocked).length;
            return blocked ? <span>{blocked} blocked · will be skipped</span> : null;
          })()}
          <span className="ac-bulk-spacer" />
          <button
            type="button"
            className="outline-btn"
            disabled={pending}
            onClick={() => {
              const rows = (centre?.pending ?? []).filter((row) => picked.has(row.variantVersionId));
              setDialog({ ids: [...picked], rows });
            }}
          >
            Activate selected…
          </button>
          <button type="button" className="text-link ac-bulk-clear" onClick={() => setPicked(new Set())}>Clear</button>
        </div>
      ) : null}

      <div className="ac-pending-head">
        <button type="button" className="ac-check-btn" aria-pressed={allShownPicked} onClick={selectAllShown}>
          <span className={`ac-box${allShownPicked ? " is-on" : ""}`}>{allShownPicked ? "✓" : ""}</span>
        </button>
        <span className="label">
          Approved versions · {visible.length}
          {visible.some((row) => row.blocked) ? ` · ${visible.filter((row) => row.blocked).length} blocked` : ""}
        </span>
      </div>

      {visible.length === 0 ? (
        <div className="ac-empty card">Nothing waiting{competency !== "All" ? ` in ${competency}` : ""}. Approved versions appear here.</div>
      ) : (
        visible.map((row) => (
          <PendingCard
            key={row.variantVersionId}
            row={row}
            picked={picked.has(row.variantVersionId)}
            expanded={open.has(row.variantVersionId)}
            bundle={details[row.variantVersionId]}
            pending={pending}
            onPick={() => togglePick(row.variantVersionId)}
            onToggle={() => void toggleOpen(row)}
            onActivate={() => setDialog({ ids: [row.variantVersionId], rows: [row] })}
            onAck={() => run(() => acknowledgeApprovalNotes(row.variantVersionId), "Approval notes acknowledged.")}
          />
        ))
      )}

      <div className="ac-lists">
        <div className="ac-panel card">
          <span className="label">Scheduled · {scheduledCount}</span>
          {scheduledCount === 0 ? (
            <p className="ac-panel-empty">Nothing scheduled.</p>
          ) : (
            <ul className="ac-side-list">
              {(centre?.scheduled ?? []).map((row) => (
                <li key={row.activationId} className="ac-li">
                  <div className="ac-li-main">
                    <strong>{row.roleName}</strong>
                    <span className="card-note"> · {compShort(row.competency)} v{row.version}</span>
                    <p className="ac-li-meta">
                      Goes live {formatShortDate(row.goLiveAt)}
                      {row.notifyScope === "none"
                        ? " · no notification"
                        : ` · notifies ${audience[row.competency] ?? "—"} managers`}
                    </p>
                  </div>
                  <div className="ac-side-actions">
                    <button type="button" className="text-link" disabled={pending} onClick={() => setReschedule(row)}>Reschedule</button>
                    <button type="button" className="text-link ac-link-err" disabled={pending} onClick={() => run(() => cancelActivation(row.activationId), "Schedule cancelled.")}>Cancel</button>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </div>
        <div className="ac-panel card">
          <span className="label">Recently activated · last 90 days</span>
          {recentCount === 0 ? (
            <p className="ac-panel-empty">Nothing activated recently.</p>
          ) : (
            <ul className="ac-side-list">
              {(centre?.recent ?? []).map((row) => (
                <RecentRow
                  key={row.variantVersionId}
                  row={row}
                  menuOpen={menuId === row.variantVersionId}
                  pending={pending}
                  onMenu={() => setMenuId((current) => (current === row.variantVersionId ? null : row.variantVersionId))}
                  onRetire={() => {
                    if (!window.confirm(`Retire ${row.roleName} · ${row.competency} v${row.version}? It will take no new assignments.`)) return;
                    run(() => retireVariantVersion(row.variantVersionId), "Version retired.");
                  }}
                />
              ))}
            </ul>
          )}
        </div>
      </div>

      {dialog ? (
        <ActivateDialog
          rows={dialog.rows}
          pending={pending}
          onClose={() => setDialog(null)}
          onSubmit={(body) =>
            run(async () => {
              const result = await commitActivations(body);
              const skipped = result.skipped ?? [];
              if (skipped.length && !result.activated && !result.scheduled) {
                throw new Error(skipped.map((s) => s.reason).join("; "));
              }
              return result;
            }, (value) => formatActivationNotice(value as ActivationCommitResult, dialog.rows))
          }
        />
      ) : null}

      {reschedule ? (
        <RescheduleDialog
          row={reschedule}
          pending={pending}
          onClose={() => setReschedule(null)}
          onSubmit={(goLiveAt) => run(() => rescheduleActivation(reschedule.activationId, goLiveAt), "Go-live rescheduled.")}
        />
      ) : null}
    </section>
  );
}

function PendingCard({
  row,
  picked,
  expanded,
  bundle,
  pending,
  onPick,
  onToggle,
  onActivate,
  onAck,
}: {
  row: ActivationPendingRow;
  picked: boolean;
  expanded: boolean;
  bundle?: ActivationCheckBundle;
  pending: boolean;
  onPick: () => void;
  onToggle: () => void;
  onActivate: () => void;
  onAck: () => void;
}) {
  const diff = bundle?.diff ?? null;
  const warnCount = row.checks.filter((c) => c.status === "warn").length;
  return (
    <article className={`ac-card card${picked ? " is-picked" : ""}${row.blocked ? " is-blocked" : ""}`}>
      <div className="ac-arh">
        <button type="button" className="ac-check-btn" aria-pressed={picked} onClick={onPick}>
          <span className={`ac-box${picked ? " is-on" : ""}`}>{picked ? "✓" : ""}</span>
        </button>
        <div className="ac-arm">
          <strong>{row.roleName}</strong> <span className="ac-fs muted">{row.roleCode}</span>
          <div className="ac-fs muted ac-role-line">{row.competency} · v{row.version}</div>
          <div className="ac-tags">
            <span className="ac-tag cyc">{row.isRevision ? `Revision of v${row.replaces?.version ?? "?"}` : "New"}</span>
            {row.blocked ? <span className="ac-tag bad">Blocked</span> : warnCount ? <span className="ac-tag sug">{warnCount} warning{warnCount === 1 ? "" : "s"}</span> : <span className="ac-tag ok">Ready</span>}
            {row.approvedWithComments ? (
              <span className={`ac-tag ${row.notesAcknowledged ? "ok" : "sug"}`}>{row.notesAcknowledged ? "Notes acknowledged" : "Approved with comments"}</span>
            ) : null}
          </div>
        </div>
        <dl className="ac-kv">
          <div><dt>Approved</dt><dd>{row.approvedBy ?? "—"}<div className="ac-fs muted">{formatShortDate(row.approvedAt)}</div></dd></div>
          <div>
            <dt>Replaces</dt>
            <dd>
              {row.replaces ? (
                <>
                  v{row.replaces.version}
                  <div className="ac-fs muted">live since {formatShortDate(row.replaces.effectiveFrom)}</div>
                </>
              ) : (
                <span className="muted">New · no live version</span>
              )}
            </dd>
          </div>
          <div>
            <dt>Impact</dt>
            <dd>
              {row.managersToNotify} managers to be notified
              <div className="ac-fs muted">
                {row.employeesOnOlderVersion != null && row.employeesOnOlderVersion > 0
                  ? `${row.employeesOnOlderVersion} employees on v${row.replaces?.version ?? "?"}`
                  : row.isRevision ? `Employees on v${row.replaces?.version ?? "?"}` : "No one on an older version"}
              </div>
            </dd>
          </div>
        </dl>
        <div className="ac-ara">
          <button type="button" className="ac-btn ac-btn-primary" disabled={pending || row.blocked} title={row.blockReason ?? undefined} onClick={onActivate}>
            Activate…
          </button>
          <button type="button" className="text-link" aria-expanded={expanded} onClick={onToggle}>
            {expanded ? "Hide checks ▴" : "Checks ▾"}
          </button>
        </div>
      </div>
      {row.blocked && row.blockReason ? <p className="ac-why">{row.blockReason}</p> : null}
      {expanded ? (
        <div className="ac-detail">
          <div>
            <p className="label">Pre-activation checks</p>
            <ul className="ac-checks">
              {row.checks.map((check) => (
                <li key={check.key} className={`ac-check-item ac-check-${check.status}`}>
                  <span className="ac-check-ic" aria-hidden>{check.status === "pass" ? "✓" : check.status === "warn" ? "!" : "✕"}</span>
                  <div>
                    <strong>{check.label}</strong>
                    <span className="ac-check-sev">{check.severity === "block" ? "Blocking" : "Warning"}</span>
                    <p className="card-note">{check.detail}</p>
                    {check.action === "ack" ? (
                      <button type="button" className="ac-btn ac-ack" disabled={pending} onClick={onAck}>Acknowledge</button>
                    ) : null}
                  </div>
                </li>
              ))}
            </ul>
          </div>
          <div>
            <p className="label">What changes{diff ? ` vs v${diff.againstVersion} (live)` : ""}</p>
            <DiffPanel row={row} diff={diff} />
          </div>
        </div>
      ) : null}
    </article>
  );
}

function DiffPanel({ row, diff }: { row: ActivationPendingRow; diff: ActivationCheckBundle["diff"] }) {
  if (!diff) {
    return row.isRevision ? <p className="card-note">Loading comparison…</p> : <p className="card-note">New role: there is no live version to compare with.</p>;
  }
  return (
    <div>
      {diff.added.length > 0 ? <p className="ac-diff-line"><strong>{diff.added.length} skill{diff.added.length === 1 ? "" : "s"} added</strong></p> : null}
      {diff.removed.length > 0 ? <p className="ac-diff-line"><strong>{diff.removed.length} removed</strong> {diff.removed.map((s) => s.skillId).join(", ")}</p> : null}
      {diff.targetChanges.length > 0 ? (
        <ul className="ac-diff-list">
          {diff.targetChanges.slice(0, 8).map((change) => (
            <li key={`${change.skillId}-${change.level}`}>
              {change.skillId} · {change.level} {change.from || "—"} → {change.to || "—"}
            </li>
          ))}
        </ul>
      ) : null}
      {!diff.added.length && !diff.removed.length && !diff.targetChanges.length ? <p className="card-note">No changes to skills or targets.</p> : null}
      {row.employeesOnOlderVersion != null && row.employeesOnOlderVersion > 0 ? (
        <p className="ac-impact">
          <strong>Expected impact</strong>
          <br />
          {row.employeesOnOlderVersion} employees
          {row.readinessNow != null ? ` · avg readiness ${row.readinessNow}%` : ""}
          {row.readinessAfter != null ? ` → ${row.readinessAfter}%` : row.readinessNow != null ? " (projected readiness pending)" : ""}
        </p>
      ) : null}
    </div>
  );
}

function RecentRow({
  row,
  menuOpen,
  pending,
  onMenu,
  onRetire,
}: {
  row: ActivationRecentRow;
  menuOpen: boolean;
  pending: boolean;
  onMenu: () => void;
  onRetire: () => void;
}) {
  return (
    <li className={`ac-li${row.status === "retired" ? " is-muted" : ""}`}>
      <div className="ac-li-main">
        <strong>{row.roleName}</strong>
        <span className="card-note"> · {compShort(row.competency)} v{row.version}</span>
        <p className="ac-li-meta">
          Live {formatShortDate(row.goLiveAt)}
          {row.activatedBy ? ` · by ${row.activatedBy}` : ""}
          {row.managersNotified ? ` · ${row.managersNotified} managers notified` : " · managers not notified"}
        </p>
      </div>
      {row.status === "active" ? (
        <>
          <span className="ac-pill-active">● Active</span>
          <div className="ac-menu-wrap">
            <button type="button" className="ac-btn ac-menu-btn" aria-expanded={menuOpen} aria-label="More actions" onClick={onMenu}>…</button>
            {menuOpen ? (
              <div className="ac-menu" role="menu">
                <button type="button" role="menuitem" disabled={pending} onClick={onRetire}>Retire this version</button>
              </div>
            ) : null}
          </div>
        </>
      ) : (
        <span className="ac-pill-retired">● Retired</span>
      )}
    </li>
  );
}

function ActivateDialog({
  rows,
  pending,
  onClose,
  onSubmit,
}: {
  rows: ActivationPendingRow[];
  pending: boolean;
  onClose: () => void;
  onSubmit: (body: {
    variantVersionIds: string[];
    mode: "now" | "scheduled";
    goLiveAt?: string;
    notifyScope: "competency_managers" | "none";
    note?: string;
    readinessWindowDays?: number;
  }) => Promise<void>;
}) {
  const [mode, setMode] = useState<"now" | "scheduled">("now");
  const [goLive, setGoLive] = useState(tomorrowLocalInput());
  const [notifyScope, setNotifyScope] = useState<"competency_managers" | "none">("competency_managers");
  const [note, setNote] = useState("");
  const defaultWindow = rows.length === 1 ? rows[0]!.readinessWindowDays : 60;
  const [readinessWindowDays, setReadinessWindowDays] = useState(defaultWindow);
  const primary = rows[0]!;
  const preview = notifyPreview(primary.roleName, primary.competency, primary.version, note);
  const managers = rows.reduce((max, row) => Math.max(max, row.managersToNotify), 0);

  return (
    <Backdrop onClose={onClose}>
      <section className="ld-sheet ac-dialog" role="dialog" aria-modal="true" aria-labelledby="ac-dialog-title">
        <header>
          <div>
            <p>Go live</p>
            <h2 id="ac-dialog-title">{rows.length === 1 ? `${primary.roleName} · ${primary.competency}` : `${rows.length} versions`}</h2>
          </div>
          <button type="button" className="close-x" aria-label="Close" onClick={onClose}>×</button>
        </header>
        <div className="ac-dialog-body">
          <fieldset className="ac-radio-group">
            <legend className="label">When</legend>
            <label className="ac-rad"><input type="radio" name="mode" checked={mode === "now"} onChange={() => setMode("now")} /> Activate now</label>
            <label className="ac-rad"><input type="radio" name="mode" checked={mode === "scheduled"} onChange={() => setMode("scheduled")} /> Schedule</label>
          </fieldset>
          {mode === "scheduled" ? (
            <label className="ac-field">
              Go-live date and time
              <input type="datetime-local" value={goLive} min={tomorrowLocalInput()} onChange={(e) => setGoLive(e.target.value)} required />
              <span className="card-note">Use Activate now for today. Schedule requires a future date.</span>
            </label>
          ) : null}
          <fieldset className="ac-radio-group">
            <legend className="label">Who gets notified</legend>
            <label className="ac-rad">
              <input type="radio" name="notify" checked={notifyScope === "competency_managers"} onChange={() => setNotifyScope("competency_managers")} />
              All people managers in this competency ({managers})
            </label>
            <label className="ac-rad"><input type="radio" name="notify" checked={notifyScope === "none"} onChange={() => setNotifyScope("none")} /> Don&apos;t notify anyone</label>
          </fieldset>
          <fieldset className="ac-readiness-window">
            <legend className="label">Role readiness window</legend>
            <p className="card-note">Sets how long employees have to clear role skills after assignment. Due dates use assigned date + this window.</p>
            <div className="ac-window-pills">
              {ROLE_READINESS_WINDOW_PRESETS.map((days) => (
                <button
                  key={days}
                  type="button"
                  className={`ac-window-pill${readinessWindowDays === days ? " is-on" : ""}`}
                  onClick={() => setReadinessWindowDays(days)}
                >
                  {days} days{days === 60 ? " (default)" : ""}
                </button>
              ))}
            </div>
          </fieldset>
          <label className="ac-field">
            Optional note for managers
            <textarea value={note} rows={3} onChange={(e) => setNote(e.target.value)} />
          </label>
          <p className="label">Notification preview</p>
          <pre className="ac-notif-preview">{preview}</pre>
        </div>
        <div className="dialog-actions">
          <button type="button" className="outline-btn" onClick={onClose}>Cancel</button>
          <button
            type="button"
            className="fill-btn"
            disabled={pending}
            onClick={() => {
              void onSubmit({
                variantVersionIds: rows.map((row) => row.variantVersionId),
                mode,
                goLiveAt: mode === "scheduled" ? localInputToIso(goLive) : undefined,
                notifyScope,
                note: note.trim() || undefined,
                readinessWindowDays,
              });
            }}
          >
            {mode === "now" ? "Activate" : "Schedule"}
          </button>
        </div>
      </section>
    </Backdrop>
  );
}

function RescheduleDialog({
  row,
  pending,
  onClose,
  onSubmit,
}: {
  row: ActivationScheduledRow;
  pending: boolean;
  onClose: () => void;
  onSubmit: (goLiveAt: string) => Promise<void>;
}) {
  const [goLive, setGoLive] = useState(tomorrowLocalInput());
  return (
    <Backdrop onClose={onClose}>
      <section className="ld-sheet ac-dialog" role="dialog" aria-modal="true">
        <header>
          <div>
            <p>Reschedule</p>
            <h2>{row.roleName} · v{row.version}</h2>
          </div>
          <button type="button" className="close-x" aria-label="Close" onClick={onClose}>×</button>
        </header>
        <label className="ac-field">
          New go-live
          <input type="datetime-local" value={goLive} min={tomorrowLocalInput()} onChange={(e) => setGoLive(e.target.value)} />
        </label>
        <div className="dialog-actions">
          <button type="button" className="outline-btn" onClick={onClose}>Cancel</button>
          <button type="button" className="fill-btn" disabled={pending} onClick={() => void onSubmit(localInputToIso(goLive))}>Save</button>
        </div>
      </section>
    </Backdrop>
  );
}

function Backdrop({ children, onClose }: { children: ReactNode; onClose: () => void }) {
  return (
    <div className="ld-backdrop" onMouseDown={(event) => { if (event.target === event.currentTarget) onClose(); }}>
      {children}
    </div>
  );
}