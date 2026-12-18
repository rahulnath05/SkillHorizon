import type { EmployeeMySkillRow } from "../api";

const STATUS_LABEL: Record<string, string> = {
  gap: "Gap",
  at_target: "Met",
  not_tested: "Not assessed yet",
  not_assessable: "Not assessable",
};

const STATUS_CLASS: Record<string, string> = {
  gap: "gap",
  at_target: "met",
  not_tested: "nt",
  not_assessable: "na",
};

export function levelLabel(level: number | null | undefined) {
  return level === null || level === undefined ? "—" : `L${level}`;
}

export function statusLabel(status: string | null | undefined) {
  if (!status) return "—";
  return STATUS_LABEL[status] ?? status;
}

export function StatusTag({ status }: { status: string | null | undefined }) {
  if (!status) return <span className="employee-st nt">—</span>;
  const key = STATUS_CLASS[status] ? status : "nt";
  return <span className={`employee-st ${STATUS_CLASS[key]}`}>{statusLabel(status)}</span>;
}

export function LevelBar({ verified, target }: { verified: number; target: number }) {
  return (
    <div className="employee-lbar" role="img" aria-label={`Verified L${verified || 0}, benchmark L${target}`}>
      {[1, 2, 3, 4, 5].map((band) => {
        const on = band <= verified;
        const tgt = !on && band <= target;
        return <i key={band} className={[on ? "on" : "", tgt ? "tgt" : ""].filter(Boolean).join(" ")} />;
      })}
    </div>
  );
}

export function RoleSkillRowCells({
  benchmark,
  verified,
  status,
  showProgress,
}: {
  benchmark: number;
  verified: number | null;
  status: string | null;
  showProgress: boolean;
}) {
  if (!showProgress) {
    return (
      <>
        <div className="employee-lvl">L{benchmark}</div>
        <div className="employee-lvl is-none">—</div>
        <div />
        <div />
      </>
    );
  }
  const v = verified ?? 0;
  return (
    <>
      <div className="employee-lvl">L{benchmark}</div>
      <div className={`employee-lvl${verified === null ? " is-none" : ""}`}>{levelLabel(verified)}</div>
      <div>
        <LevelBar verified={v} target={benchmark} />
      </div>
      <div>
        <StatusTag status={status} />
      </div>
    </>
  );
}

export function verifiedText(row: EmployeeMySkillRow | undefined) {
  if (!row || row.verifiedLevel === null) return "Not assessed yet";
  return levelLabel(row.verifiedLevel);
}