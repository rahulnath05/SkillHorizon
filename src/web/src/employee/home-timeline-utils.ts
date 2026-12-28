const MONTHS = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

export function fmtShortDate(iso: string | null | undefined): string {
  if (!iso) return "—";
  const day = iso.length >= 10 ? iso.slice(0, 10) : iso;
  const [y, m, d] = day.split("-").map(Number);
  if (!y || !m || !d) return iso;
  return `${d} ${MONTHS[m - 1]} ${y}`;
}

export function fmtInstant(iso: string): string {
  const parsed = new Date(iso);
  if (Number.isNaN(parsed.getTime())) return iso;
  return `${parsed.getUTCDate()} ${MONTHS[parsed.getUTCMonth()]} ${parsed.getUTCFullYear()}`;
}

export function pendingTrackLabel(track: string): string {
  switch (track) {
    case "retake_pending":
      return "Retake pending";
    case "benchmark_learning":
      return "Benchmark learning";
    case "assessment_pending":
      return "Assessment pending";
    case "not_started":
      return "Not started";
    default:
      return track.replace(/_/g, " ");
  }
}

export function timelineProgressPct(dayCount: number, windowDays: number): number {
  if (windowDays <= 0) return 0;
  return Math.min(100, Math.round((dayCount / windowDays) * 1000) / 10);
}

export function assertNoCompetencyCopy(text: string): boolean {
  const lower = text.toLowerCase();
  return !lower.includes("competency") && !text.includes("Data & Analytics");
}