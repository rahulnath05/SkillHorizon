import { describe, expect, it } from "vitest";
import { renderToStaticMarkup } from "react-dom/server";
import { MemoryRouter } from "react-router-dom";
import { HomeTimelineDashboard, HomeTimelineUnassigned } from "./home-timeline-dashboard";
import { timelineDay19RetakeFixture, timelineDay62OverdueFixture } from "./home-timeline-fixtures";
import { assertNoCompetencyCopy } from "./home-timeline-utils";

function renderDashboard(markup: Parameters<typeof HomeTimelineDashboard>[0]) {
  return renderToStaticMarkup(
    <MemoryRouter>
      <HomeTimelineDashboard {...markup} />
    </MemoryRouter>,
  );
}

describe("Home timeline UI", () => {
  it("renders unassigned empty state with My role guidance", () => {
    const html = renderToStaticMarkup(<HomeTimelineUnassigned onMyRole={() => undefined} />);
    expect(html).toContain("No role assigned yet");
    expect(html).toContain("Go to My role");
    expect(assertNoCompetencyCopy(html)).toBe(true);
  });

  it("renders day 19 retake loop with missed sub-topics and soft retake dates", () => {
    const timeline = timelineDay19RetakeFixture();
    const html = renderDashboard({ timeline, onOpenLearningPlan: () => undefined });
    expect(html).toContain("Day 19 of 60");
    expect(html).toContain("TOPIC-A");
    expect(html).toContain("TOPIC-C");
    expect(html).toContain("Soft retake from 1 Dec 2026");
    expect(html).toContain("Retake pending");
    expect(html).toContain("No cool-down");
    expect(html).toContain("Open full learning plan");
    expect(assertNoCompetencyCopy(html)).toBe(true);
    expect(html.toLowerCase()).not.toContain("sealed");
    expect(html.toLowerCase()).not.toContain("competency");
  });

  it("renders day 62 overdue styling and copy", () => {
    const timeline = timelineDay62OverdueFixture();
    const html = renderDashboard({ timeline, onOpenLearningPlan: () => undefined });
    expect(html).toContain("Day 62 of 60");
    expect(html).toContain("is-overdue");
    expect(html).toContain("2 days past due");
    expect(html).toContain("(overdue)");
    expect(assertNoCompetencyCopy(html)).toBe(true);
  });
});