import { describe, expect, it } from "vitest";
import { renderToStaticMarkup } from "react-dom/server";
import { MemoryRouter } from "react-router-dom";
import { RoleLearningPathUnassigned, RoleLearningPathView } from "./role-learning-path-view";
import { roleLearningPathWithRetakes } from "./role-learning-path-fixtures";
import { skillMatchesFilter } from "./role-learning-path-utils";
import { assertNoCompetencyCopy } from "./home-timeline-utils";

describe("Role learning path UI", () => {
  it("renders unassigned empty state", () => {
    const html = renderToStaticMarkup(
      <MemoryRouter>
        <RoleLearningPathUnassigned />
      </MemoryRouter>,
    );
    expect(html).toContain("No role assigned yet");
    expect(html).toContain("Go to My role");
    expect(assertNoCompetencyCopy(html)).toBe(true);
  });

  it("renders status filter pills with counts", () => {
    const learningPath = roleLearningPathWithRetakes();
    const html = renderToStaticMarkup(
      <MemoryRouter>
        <RoleLearningPathView
          learningPath={learningPath}
          lessonScreen={null}
          activeFilter="all_open"
          onFilterChange={() => undefined}
        />
      </MemoryRouter>,
    );
    expect(html).toContain("All open");
    expect(html).toContain("Retake pending");
    expect(html).toContain('>8<');
    expect(html).toContain('>2<');
    expect(html).toContain("No cool-down");
    expect(assertNoCompetencyCopy(html)).toBe(true);
  });

  it("shows missed topics and unlocked retake action for retake_pending skills", () => {
    const learningPath = roleLearningPathWithRetakes();
    const html = renderToStaticMarkup(
      <MemoryRouter>
        <RoleLearningPathView
          learningPath={learningPath}
          lessonScreen={null}
          activeFilter="retake_pending"
          onFilterChange={() => undefined}
        />
      </MemoryRouter>,
    );
    expect(html).toContain("Missed topics to review");
    expect(html).toContain("Joins");
    expect(html).toContain("Window functions");
    expect(html).toContain("Retake assessment");
    expect(html).toContain("Ready now — no cool-down");
    expect(html).not.toContain("14-day");
    expect(html.toLowerCase()).not.toContain("14 day");
  });
});

describe("skillMatchesFilter", () => {
  const retake = roleLearningPathWithRetakes().skills[0];

  it("filters retake_pending", () => {
    expect(skillMatchesFilter(retake, "retake_pending")).toBe(true);
    expect(skillMatchesFilter(retake, "cleared")).toBe(false);
  });
});