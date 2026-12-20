import type { ReactNode } from "react";

export function greeting(name: string) {
  const hour = new Date().getHours();
  const hello = hour < 12 ? "Good morning" : hour < 17 ? "Good afternoon" : "Good evening";
  return `${hello}, ${name}.`;
}

/** Short display for home metadata (e.g. Today, 8:53 AM). */
export function formatLeadTimestamp(iso: string | null | undefined): string {
  if (!iso) return "Today";
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return "Today";
  const now = new Date();
  const sameDay = date.toDateString() === now.toDateString();
  const time = date.toLocaleTimeString(undefined, { hour: "numeric", minute: "2-digit" });
  if (sameDay) return `Today, ${time}`;
  const yesterday = new Date(now);
  yesterday.setDate(yesterday.getDate() - 1);
  if (date.toDateString() === yesterday.toDateString()) return `Yesterday, ${time}`;
  return date.toLocaleDateString(undefined, { month: "short", day: "numeric", hour: "numeric", minute: "2-digit" });
}

export function SkillDots({ level, max = 5 }: { level: number; max?: number }) {
  const ranks = Array.from({ length: max }, (_, index) => index + 1);
  return (
    <span className="cl-skill-dots" aria-label={`Level ${level}`}>
      {ranks.map((rank) => (
        <i key={rank} className={rank <= level ? "on" : undefined} />
      ))}
    </span>
  );
}

export function Drawer({ open, title, onClose, children }: { open: boolean; title: string; onClose: () => void; children: ReactNode }) {
  if (!open) return null;
  return (
    <div className="cl-drawer" role="dialog" aria-modal="true" aria-label={title}>
      <button type="button" className="cl-drawer-back" aria-label="Close" onClick={onClose} style={{ flex: 1, border: 0, background: "transparent" }} />
      <div className="cl-drawer-panel">
        <header style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
          <h2 style={{ margin: 0 }}>{title}</h2>
          <button type="button" className="cl-btn-ghost" onClick={onClose}>Close</button>
        </header>
        <div style={{ marginTop: 16 }}>{children}</div>
      </div>
    </div>
  );
}

export function statusClass(status: string) {
  if (status.includes("benchmark")) return "green";
  if (status.startsWith("Close")) return "amber";
  if (status.includes("development")) return "amber";
  return "";
}