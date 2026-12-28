import { useEffect, type MouseEvent, type ReactNode } from "react";
import { SkillDots } from "./shared";

export const LEVEL_ORDER = ["Principal", "Lead", "Senior", "Mid", "Junior"] as const;

export function plural(n: number, word: string, pluralWord?: string) {
  return `${n} ${n === 1 ? word : pluralWord ?? `${word}s`}`;
}

export function pct(part: number, total: number) {
  return total ? Math.round((part / total) * 100) : 0;
}

export function roleLevel(subtitle: string) {
  const parts = subtitle.split("·").map((p) => p.trim());
  return parts[1] ?? "";
}

export function agoLabel(iso: string | null | undefined) {
  if (!iso) return "Not yet";
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return "Not yet";
  const days = Math.floor((Date.now() - date.getTime()) / 86400000);
  if (days <= 0) return "Today";
  if (days === 1) return "Yesterday";
  if (days < 14) return `${days} days ago`;
  if (days < 60) return `${Math.round(days / 7)} weeks ago`;
  return `${Math.round(days / 30)} months ago`;
}

export function dateLabel(iso: string | null | undefined) {
  if (!iso) return "Not yet assessed";
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return "Not yet assessed";
  return date.toLocaleDateString(undefined, { day: "numeric", month: "short", year: "numeric" });
}

export type PersonStatusKey = "at" | "close" | "needs" | "none";

export function personStatusKey(status: string): PersonStatusKey {
  if (status === "At benchmark") return "at";
  if (status.startsWith("Close")) return "close";
  if (status === "Needs development") return "needs";
  return "none";
}

const STATUS_LABEL: Record<PersonStatusKey, string> = {
  at: "At benchmark",
  close: "Close (1 below)",
  needs: "Needs development",
  none: "Not assessed",
};

export function personStatusLabel(status: string) {
  return STATUS_LABEL[personStatusKey(status)] ?? status;
}

export function personStatusClass(status: string) {
  return `cl-br-pst c-${personStatusKey(status)}`;
}

export function SearchIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true">
      <circle cx="7" cy="7" r="4.5" stroke="currentColor" strokeWidth="1.5" />
      <path d="M10.5 10.5L14 14" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
    </svg>
  );
}

export function ChevronDown() {
  return (
    <svg width="14" height="14" viewBox="0 0 14 14" fill="none" aria-hidden="true">
      <path d="M3.5 5.5l3.5 3.5 3.5-3.5" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  );
}

export function ClSearchInput({
  value,
  onChange,
  placeholder,
  label,
  className,
}: {
  value: string;
  onChange: (value: string) => void;
  placeholder: string;
  label: string;
  className?: string;
}) {
  return (
    <div className={`cl-br-search${className ? ` ${className}` : ""}`}>
      <SearchIcon />
      <input
        className="cl-br-search-input"
        type="search"
        value={value}
        onChange={(e) => onChange(e.target.value)}
        placeholder={placeholder}
        aria-label={label}
      />
    </div>
  );
}

export function ClSelect({
  value,
  onChange,
  label,
  children,
}: {
  value: string;
  onChange: (value: string) => void;
  label: string;
  children: ReactNode;
}) {
  return (
    <select className="cl-br-select" aria-label={label} value={value} onChange={(e) => onChange(e.target.value)}>
      {children}
    </select>
  );
}

export function ClClearFilters({ onClick }: { onClick: () => void }) {
  return (
    <button type="button" className="cl-br-clear" onClick={onClick}>
      Clear filters
    </button>
  );
}

export function ClPageHead({
  title,
  lede,
  filters,
  tabs,
}: {
  title: string;
  lede?: ReactNode;
  filters?: ReactNode;
  tabs?: ReactNode;
}) {
  return (
    <header className="cl-br-phead">
      <div className="cl-br-htitle">
        <h1>{title}</h1>
        {lede ? <p className="cl-br-lede">{lede}</p> : null}
      </div>
      {tabs ?? (filters ? <div className="cl-br-filters">{filters}</div> : null)}
    </header>
  );
}

export function rolePeopleAssigned(role: { peopleAssigned?: number; atBenchmark: number; close: number; needsDevelopment: number; notAssessed: number }) {
  if (typeof role.peopleAssigned === "number") return role.peopleAssigned;
  return role.atBenchmark + role.close + role.needsDevelopment + role.notAssessed;
}

export function ClBrEmptyState({
  title,
  description,
  action,
  compact,
  icon = "chart",
}: {
  title: string;
  description: string;
  action?: ReactNode;
  compact?: boolean;
  icon?: "chart" | "filter" | "tech" | "people";
}) {
  return (
    <div className={`cl-br-panel-empty${compact ? " compact" : ""}`}>
      <div className="cl-br-panel-empty-icon" aria-hidden="true">
        {icon === "filter" ? (
          <svg viewBox="0 0 48 48" fill="none">
            <circle cx="20" cy="20" r="9" stroke="currentColor" strokeWidth="1.5" />
            <path d="M27 27l10 10" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
          </svg>
        ) : icon === "tech" ? (
          <svg viewBox="0 0 48 48" fill="none">
            <path d="M14 32l10-16 10 16H14z" stroke="currentColor" strokeWidth="1.5" strokeLinejoin="round" />
            <path d="M10 36h28" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
          </svg>
        ) : icon === "people" ? (
          <svg viewBox="0 0 48 48" fill="none">
            <circle cx="18" cy="16" r="5" stroke="currentColor" strokeWidth="1.5" />
            <path d="M8 36c0-6 4.5-10 10-10s10 4 10 10" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
            <circle cx="32" cy="18" r="4" stroke="currentColor" strokeWidth="1.5" />
            <path d="M26 36c.5-4 3.5-7 8-7" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
          </svg>
        ) : (
          <svg viewBox="0 0 48 48" fill="none">
            <path d="M10 34V22M20 34V14M30 34V26M40 34V18" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
            <path d="M8 34h32" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
          </svg>
        )}
      </div>
      <h3>{title}</h3>
      <p>{description}</p>
      {action ? <div className="cl-br-panel-empty-action">{action}</div> : null}
    </div>
  );
}

export function ClStatCard({
  label,
  value,
  sub,
  onClick,
  active,
  className,
}: {
  label: ReactNode;
  value: ReactNode;
  sub?: string;
  onClick?: () => void;
  active?: boolean;
  className?: string;
}) {
  const body = (
    <>
      <div className="cl-br-stat-k">{label}</div>
      <div className="cl-br-stat-v">{value}</div>
      {sub ? <div className="cl-br-stat-s">{sub}</div> : null}
    </>
  );
  if (onClick) {
    return (
      <button
        type="button"
        className={`cl-card cl-br-stat${active ? " on" : ""}${className ? ` ${className}` : ""}`}
        onClick={onClick}
        aria-pressed={active}
      >
        {body}
      </button>
    );
  }
  return <div className={`cl-card cl-br-stat${className ? ` ${className}` : ""}`}>{body}</div>;
}

export function ClSeg4({ values, className }: { values: [number, number, number, number]; className?: string }) {
  const total = values[0] + values[1] + values[2] + values[3];
  const cats = ["c-at", "c-close", "c-needs", "c-none"] as const;
  return (
    <div className={`cl-br-seg4${className ? ` ${className}` : ""}`} aria-hidden="true">
      {total === 0
        ? null
        : values.map((n, i) => (n > 0 ? <i key={cats[i]} className={cats[i]} style={{ width: `${(n / total) * 100}%` }} /> : null))}
    </div>
  );
}

export function ClSeg3({ values, className }: { values: [number, number, number]; className?: string }) {
  const total = values[0] + values[1] + values[2];
  const cats = ["l-low", "l-mid", "l-high"] as const;
  return (
    <div className={`cl-br-seg3${className ? ` ${className}` : ""}`} aria-hidden="true">
      {total === 0
        ? null
        : values.map((n, i) => (n > 0 ? <i key={cats[i]} className={cats[i]} style={{ width: `${(n / total) * 100}%` }} /> : null))}
    </div>
  );
}

export function ClMeter({ percent, tall }: { percent: number; tall?: boolean }) {
  return (
    <span className={`cl-br-meter${tall ? " tall" : ""}`} aria-hidden="true">
      <i style={{ width: `${Math.min(100, Math.max(0, percent))}%` }} />
    </span>
  );
}

export function ClAvatar({ initials, large }: { initials: string; large?: boolean }) {
  return <span className={`cl-br-avatar${large ? " large" : ""}`} aria-hidden="true">{initials}</span>;
}

export function ClLinkButton({ children, onClick }: { children: ReactNode; onClick: (e: MouseEvent) => void }) {
  return (
    <button type="button" className="cl-br-link" onClick={onClick}>
      {children}
    </button>
  );
}

export function LeadBrowseDrawer({
  open,
  onClose,
  eyebrow,
  title,
  lede,
  footer,
  children,
  widthClass,
}: {
  open: boolean;
  onClose: () => void;
  eyebrow?: string;
  title: ReactNode;
  lede?: ReactNode;
  footer?: ReactNode;
  children: ReactNode;
  widthClass?: string;
}) {
  useEffect(() => {
    if (!open) return;
    const onKey = (e: KeyboardEvent) => {
      if (e.key === "Escape") onClose();
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [open, onClose]);

  return (
    <div className={`cl-br-drawer${open ? " on" : ""}`} aria-hidden={!open}>
      <button type="button" className="cl-br-scrim" aria-label="Close" onClick={onClose} tabIndex={open ? 0 : -1} />
      <aside
        className={`cl-br-panel${widthClass ? ` ${widthClass}` : ""}`}
        role="dialog"
        aria-modal="true"
        aria-labelledby="cl-br-drawer-title"
      >
        <header className="cl-br-dhead">
          <button type="button" className="cl-br-dclose" aria-label="Close" onClick={onClose}>×</button>
          {eyebrow ? <p className="cl-eyebrow">{eyebrow}</p> : null}
          <h2 id="cl-br-drawer-title">{title}</h2>
          {lede ? <p className="cl-br-dlede">{lede}</p> : null}
        </header>
        <div className="cl-br-dbody">{children}</div>
        {footer ? <footer className="cl-br-dfoot">{footer}</footer> : null}
      </aside>
    </div>
  );
}

export function LevelDots({ level }: { level: number }) {
  return <SkillDots level={level} />;
}

export function levelFromCode(code: string | number | null | undefined) {
  if (code == null) return 0;
  const n = typeof code === "number" ? code : parseInt(String(code).replace(/\D/g, ""), 10);
  return Number.isFinite(n) ? n : 0;
}