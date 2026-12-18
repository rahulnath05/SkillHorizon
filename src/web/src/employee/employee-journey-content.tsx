import type { ReactNode } from "react";

type JourneyVariant = "screen" | "learning-path" | "skill-test";

const ROOT: Record<JourneyVariant, string> = {
  screen: "employee-screen",
  "learning-path": "emp-lp",
  "skill-test": "emp-test",
};

const MAIN: Record<JourneyVariant, string> = {
  screen: "employee-screen-main",
  "learning-path": "emp-lp-main",
  "skill-test": "emp-test-main",
};

const WRAP: Record<JourneyVariant, string> = {
  screen: "employee-screen-wrap",
  "learning-path": "emp-lp-wrap",
  "skill-test": "emp-test-wrap",
};

/** Journey page body without a duplicate left nav (navigation lives in persona-rail). */
export function EmployeeJourneyContent({
  children,
  variant = "screen",
  before,
  rootClassName,
}: {
  children: ReactNode;
  variant?: JourneyVariant;
  before?: ReactNode;
  rootClassName?: string;
}) {
  const root = [ROOT[variant], "employee-journey-in-rail", rootClassName].filter(Boolean).join(" ");
  return (
    <div className={root}>
      <div className={MAIN[variant]}>
        <div className={WRAP[variant]}>
          {before}
          {children}
        </div>
      </div>
    </div>
  );
}