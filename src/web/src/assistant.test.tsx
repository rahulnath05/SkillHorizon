import { describe, expect, it } from "vitest";
import { readFileSync } from "node:fs";
import { join } from "node:path";

/** Smoke tests: HALO timeline strip + card markup contracts (no full DOM render). */
describe("assistant HALO timeline", () => {
  const source = readFileSync(join(import.meta.dirname, "assistant.tsx"), "utf8");

  it("renders readiness strip when timeline has active role", () => {
    expect(source).toContain("assistant-readiness");
    expect(source).toContain("conversation?.timeline?.hasActiveRole");
  });

  it("supports timeline_snapshot and retake_review cards", () => {
    expect(source).toContain('card.kind === "timeline_snapshot"');
    expect(source).toContain('card.kind === "retake_review"');
    expect(source).toContain("assistant-topic-tag");
  });

  it("maps dynamic dock chips from conversation payload", () => {
    expect(source).toContain("conversation.chips.map");
  });
});