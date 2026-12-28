import { useCallback, useEffect, useMemo, useState, type ReactNode } from "react";
import { useSearchParams } from "react-router-dom";
import { PageHead } from "./frame";
import {
  acceptReviewComment,
  getBenchmarkCycle,
  getBenchmarkCycles,
  getJobRole,
  getJobRoles,
  getJobRolesSummary,
  getSkillLanguage,
  getVariantComments,
  getVariantStatusHistory,
  getVariantVersionProfile,
  resolveReviewComment,
  saveJobRole,
  startBenchmarkCycle,
  submitJobRole,
  type BenchmarkCycleDetail,
  type BenchmarkCycleListItem,
  type JobRoleDetail,
  type JobRoleListItem,
  type JobRoleWrite,
  type ReviewComment,
  type RoleListSummary,
  type SkillLanguageCatalogue,
  type StatusHistoryEntry,
  type VariantVersionLine,
  type VariantVersionProfile,
} from "./api";
import { useTitle } from "./ui";

const LEVELS = [
  { name: "Junior", band: "Associate / Engineer · G1–G2" },
  { name: "Mid", band: "Senior Engineer · G3" },
  { name: "Senior", band: "Lead Engineer / Specialist · G4" },
  { name: "Lead", band: "Principal / Architect · G5" },
  { name: "Principal", band: "Distinguished / Fellow · G6", optional: true },
];
const SCALE = ["—", "Awareness", "Working", "Practitioner", "Advanced", "Authority"];
const SHADE = ["transparent", "#ECE4CF", "#D9CFB2", "#A9B8A0", "#2E5442", "#1F3B2D"];
const STEPS = ["Basics & levels", "Common skills", "Tracks", "Benchmarks", "Competencies", "Review & submit"];
const STAGES = ["All", "Draft", "In review", "Changes requested", "Approved", "Active", "Scheduled"];
const COMPETENCIES = ["Data & Analytics", "Microsoft", "Application Technology", "Emerging Technology"];
const COMPETENCY_LEADS: Record<string, string> = {
  "Data & Analytics": "Meera K.",
  Microsoft: "Rohit S.",
  "Application Technology": "Ananya R.",
  "Emerging Technology": "Vikram P.",
};

type Skill = { id: string; name: string; core: boolean; pick: boolean; t: number[] };
type Track = { name: string; skills: Skill[] };
type Variant = {
  id?: string;
  comp: string;
  status: string;
  version: number;
  off: string[];
  ov: { id: string; li: number; target: number }[];
  excluded: string[];
  extras: { id: string; name: string; track: string | null; core: boolean; t: number[] }[];
  notes: string;
  versions?: VariantVersionLine[];
};
export type Role = {
  id?: string;
  name: string;
  code: string;
  summary: string;
  levels: boolean[];
  pickLabel: string;
  status: string;
  version: number;
  common: Skill[];
  tracks: Track[];
  variants: Variant[];
};

export function blankRole(): Role {
  return { name: "", code: "", summary: "", levels: [false, false, false, false, false], pickLabel: "", status: "Draft", version: 1, common: [], tracks: [], variants: [] };
}

function autoCode(name: string): string {
  const words = name.trim().split(/\s+/).filter(Boolean);
  if (!words.length) return "";
  const stem = words.length === 1 ? words[0].slice(0, 2) : words.slice(0, 3).map((word) => word[0]).join("");
  const suffix = stem.toUpperCase().replace(/[^A-Z0-9]/g, "");
  return suffix ? `RF-${suffix}` : "";
}

export function roleForWrite(role: Role, codeTouched: boolean): Role {
  if (codeTouched || role.code.trim()) return role;
  const code = autoCode(role.name);
  return code ? { ...role, code } : role;
}

function statusLabel(status: string): string {
  const map: Record<string, string> = {
    Submitted: "In review",
    in_review: "In review",
    changes_requested: "Changes requested",
    approved: "Approved",
    active: "Active",
    draft: "Draft",
    scheduled: "Scheduled",
    retired: "Retired",
  };
  return map[status] ?? status;
}

function isSubmittable(status: string): boolean {
  const label = statusLabel(status);
  return label === "Draft" || label === "Changes requested";
}

function formatShortDate(value: string | null): string {
  if (!value) return "—";
  const date = new Date(value.includes("T") ? value : `${value}T00:00:00`);
  return Number.isNaN(date.getTime()) ? value : date.toLocaleDateString(undefined, { day: "numeric", month: "short", year: "numeric" });
}

function formatVersionNote(profile: VariantVersionProfile): string {
  const parts = [
    `Viewing ${profile.roleName} · ${profile.competency}`,
    `${statusLabel(profile.status)} v${profile.versionNumber}`,
    profile.round > 0 ? `Round ${profile.round}` : null,
    profile.cycleName ? `${profile.cycleName} cycle` : null,
    profile.effectiveFrom ? `Effective ${formatShortDate(profile.effectiveFrom)}` : null,
    profile.scheduledFor ? `Scheduled ${formatShortDate(profile.scheduledFor)}` : null,
  ].filter(Boolean);
  return parts.join(" · ");
}

function cycleStatusLabel(status: string): string {
  const map: Record<string, string> = { planned: "Planned", open: "Open", closed: "Closed" };
  return map[status] ?? status;
}

function summarizeStatusCounts(counts: Record<string, number>): string {
  const order = ["draft", "in_review", "changes_requested", "approved", "active", "retired"];
  return order
    .filter((key) => (counts[key] ?? 0) > 0)
    .map((key) => `${counts[key]} ${statusLabel(key).toLowerCase()}`)
    .join(" · ");
}

function versionLineForComments(variant: Variant): string | null {
  const lines = variant.versions ?? [];
  const hit =
    lines.find((line) => line.status === "changes_requested") ??
    lines.find((line) => statusLabel(line.status) === "Changes requested") ??
    lines.find((line) => line.status === "draft");
  return hit?.variantVersionId ?? null;
}

function resolveRole(base: Role, variant: Variant): Role {
  const patch = (skill: Skill): Skill => {
    const override = variant.ov.filter((item) => item.id === skill.id);
    if (!override.length) return { ...skill, t: [...skill.t] };
    const t = [...skill.t];
    override.forEach((item) => {
      if (item.li >= 0) t[item.li] = item.target;
    });
    return { ...skill, t };
  };
  return {
    ...base,
    common: base.common.filter((skill) => !variant.excluded.includes(skill.id)).map(patch),
    tracks: base.tracks.map((track) => ({
      ...track,
      skills: track.skills.filter((skill) => !variant.excluded.includes(skill.id)).map(patch),
    })),
    variants: [],
  };
}

function variantForLens(role: Role, lens: string): Variant | null {
  if (lens === "Base") return null;
  return role.variants.find((item) => item.comp === lens) ?? null;
}

function targetsOf(values: Record<string, number> | undefined): number[] {
  return LEVELS.map((level) => values?.[level.name] ?? 0);
}

export function fromDetail(detail: JobRoleDetail): Role {
  const skill = (row: JobRoleDetail["roleSkills"][number]): Skill => ({
    id: row.skillId,
    name: row.name,
    core: row.isCore,
    pick: Boolean(row.choiceGroup),
    t: targetsOf(row.targets),
  });
  return {
    id: detail.id,
    name: detail.name,
    code: detail.code,
    summary: detail.summary,
    levels: LEVELS.map((level) => detail.levels.some((item) => item.level === level.name)),
    pickLabel: detail.roleSkills.find((row) => row.choiceGroup)?.choiceGroup ?? "",
    status: detail.status,
    version: detail.version,
    common: detail.roleSkills.filter((row) => !row.track).map(skill),
    tracks: detail.tracks.map((track) => ({ name: track.name, skills: detail.roleSkills.filter((row) => row.track === track.name).map(skill) })),
    variants: detail.variants.map((variant) => ({
      id: variant.id,
      comp: variant.competency,
      status: variant.status,
      version: variant.version,
      off: variant.disabledTracks,
      ov: variant.overrides.map((item) => ({ id: item.skillId, li: LEVELS.findIndex((level) => level.name === item.level), target: item.target })),
      excluded: variant.excludedSkills,
      extras: variant.extraSkills.map((item) => ({ id: item.skillId, name: item.name, track: item.track, core: item.isCore, t: targetsOf(item.targets) })),
      notes: variant.notes,
    })),
  };
}

function toWrite(role: Role): JobRoleWrite {
  const targets = (values: number[]) => {
    const map: Record<string, number> = {};
    role.levels.forEach((on, index) => {
      if (on) map[LEVELS[index].name] = values[index] ?? 0;
    });
    return map;
  };
  return {
    code: role.code.trim(),
    name: role.name.trim(),
    summary: role.summary.trim(),
    version: role.id ? role.version : undefined,
    levels: LEVELS.filter((_, index) => role.levels[index]).map((level) => ({ level: level.name, designationBand: level.band })),
    tracks: role.tracks.map((track) => ({ name: track.name })),
    roleSkills: [
      ...role.common.map((skill) => ({ skillId: skill.id, track: null, isCore: skill.core, choiceGroup: skill.pick ? role.pickLabel.trim() || "Pick any 1" : null, targets: targets(skill.t) })),
      ...role.tracks.flatMap((track) => track.skills.map((skill) => ({ skillId: skill.id, track: track.name, isCore: skill.core, choiceGroup: null, targets: targets(skill.t) }))),
    ],
    variants: role.variants.map((variant) => ({
      competency: variant.comp,
      enabledTracks: role.tracks.map((track) => track.name).filter((name) => !variant.off.includes(name)),
      disabledTracks: variant.off,
      overrides: variant.ov.filter((item) => item.li >= 0).map((item) => ({ skillId: item.id, level: LEVELS[item.li].name, target: item.target })),
      excludedSkills: variant.excluded,
      extraSkills: variant.extras.map((skill) => ({ skillId: skill.id, track: skill.track, isCore: skill.core, targets: targets(skill.t) })),
      notes: variant.notes,
    })),
  };
}

export function selectedLevels(role: Role): number[] {
  return role.levels.flatMap((on, index) => (on ? [index] : []));
}

function allSkills(role: Role): { section: string; skill: Skill }[] {
  return [
    ...role.common.map((skill) => ({ section: "c", skill })),
    ...role.tracks.flatMap((track) => track.skills.map((skill) => ({ section: `t:${track.name}`, skill }))),
  ];
}

function leadOf(competency: string): string {
  return COMPETENCY_LEADS[competency] ?? "";
}

function baseTarget(role: Role, skillId: string, levelIndex: number): number {
  const hit = allSkills(role).find((item) => item.skill.id === skillId);
  return hit ? hit.skill.t[levelIndex] ?? 0 : 0;
}

function sortVariants(variants: Variant[]): Variant[] {
  return [...variants].sort((left, right) => COMPETENCIES.indexOf(left.comp) - COMPETENCIES.indexOf(right.comp));
}

function blankVariant(comp: string, version: number): Variant {
  return { comp, status: "Draft", version, off: [], ov: [], excluded: [], extras: [], notes: "" };
}

export function guard(role: Role, blockFairness: boolean) {
  const selected = selectedLevels(role);
  const drops: string[] = [];
  const bad = new Set<string>();
  const check = (skill: Skill, where: string, section: string) => {
    let previous: number | null = null;
    let previousName = "";
    selected.forEach((index) => {
      const value = skill.t[index] ?? 0;
      if (previous !== null && value < previous) {
        bad.add(`${section}|${skill.id}|${index}`);
        drops.push(`${skill.name || skill.id} drops from ${previousName} L${previous} to ${LEVELS[index].name} L${value}${where}`);
      }
      previous = value;
      previousName = LEVELS[index].name;
    });
  };
  role.common.forEach((skill) => check(skill, "", "c"));
  role.tracks.forEach((track) => track.skills.forEach((skill) => check(skill, ` (${track.name})`, `t:${track.name}`)));
  const fair = selected.map((index) => {
    const per = role.tracks.map((track) => ({
      name: track.name,
      count: track.skills.filter((skill) => (skill.t[index] ?? 0) > 0).length,
      points: track.skills.reduce((total, skill) => total + (skill.t[index] ?? 0), 0),
    }));
    const picks = role.common.filter((skill) => skill.pick).map((skill) => skill.t[index] ?? 0);
    const common = role.common.filter((skill) => !skill.pick).reduce((total, skill) => total + (skill.t[index] ?? 0), 0) + (picks.length ? Math.max(...picks) : 0);
    const ok = new Set(per.map((item) => item.count)).size <= 1 && new Set(per.map((item) => item.points)).size <= 1;
    return { index, per, common, ok };
  });
  const uneven = role.tracks.length > 1 ? fair.filter((item) => !item.ok).map((item) => LEVELS[item.index].name) : [];
  const pickers = role.common.filter((skill) => skill.pick).length;
  const blockers = [
    !role.name.trim() ? "Give the role a name (step 1)" : "",
    selected.length === 0 ? "Select at least one level (step 1)" : "",
    role.common.length === 0 ? "Add at least one common skill (step 2)" : "",
    role.variants.length === 0 ? "Link at least one competency (step 5)" : "",
    drops.length ? `${drops.length} progression drop${drops.length === 1 ? "" : "s"} in benchmarks (step 4)` : "",
    blockFairness && uneven.length ? `Tracks are uneven at ${uneven.join(", ")}` : "",
  ].filter(Boolean);
  const warnings = [
    !blockFairness && uneven.length ? `Tracks are uneven at ${uneven.join(", ")}` : "",
    ...role.tracks.filter((track) => track.skills.length === 0).map((track) => `Track ${track.name} has no skills`),
    pickers === 1 ? "A pick-any-1 group needs at least two options" : "",
  ].filter(Boolean);
  return { drops, fair, uneven, blockers, warnings, pickers, bad };
}

function benchCols(selected: number[]): string {
  return `minmax(190px, 2.4fr) repeat(${Math.max(1, selected.length)}, minmax(58px, 1fr))`;
}

export function JobRolesPage() {
  useTitle("Job roles");
  const [searchParams] = useSearchParams();
  const [items, setItems] = useState<JobRoleListItem[]>([]);
  const [taxonomy, setTaxonomy] = useState<SkillLanguageCatalogue | null>(null);
  const [stage, setStage] = useState(() => searchParams.get("stage")?.trim() || "All");
  const [competency, setCompetency] = useState(() => {
    const fromUrl = searchParams.get("competency")?.trim() ?? "";
    return fromUrl && COMPETENCIES.includes(fromUrl) ? fromUrl : "All";
  });
  const [query, setQuery] = useState("");
  const [role, setRole] = useState<Role | null>(null);
  const [mode, setMode] = useState<"new" | "edit" | "clone" | "view">("new");
  const [step, setStep] = useState(0);
  const [problem, setProblem] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  const [fairnessMode, setFairnessMode] = useState("warn");
  const [summary, setSummary] = useState<RoleListSummary | null>(null);
  const [picker, setPicker] = useState<{ target: string; query: string; selected: string[]; open: string[] } | null>(null);
  const [openVariants, setOpenVariants] = useState<Record<string, boolean>>({});
  const [crOpen, setCrOpen] = useState<Record<string, boolean>>({});
  const [view, setView] = useState<"list" | "compare" | "cycles" | "cycle">("list");
  const [cycleId, setCycleId] = useState<string | null>(null);
  const [versionNote, setVersionNote] = useState<string | null>(null);
  const [picked, setPicked] = useState<Set<string>>(new Set());
  const [compareLens, setCompareLens] = useState("Base");
  const [compareSharedOnly, setCompareSharedOnly] = useState(false);
  const [compareRoles, setCompareRoles] = useState<Role[]>([]);
  const [cycleOpen, setCycleOpen] = useState(false);
  const [historyFor, setHistoryFor] = useState<{ variantId: string; label: string } | null>(null);
  const [codeTouched, setCodeTouched] = useState(false);

  const load = useCallback(async () => {
    const [list, catalogue] = await Promise.all([getJobRoles(), getSkillLanguage()]);
    setItems(list.items);
    setTaxonomy(catalogue);
  }, []);

  const loadSummary = useCallback(async (filter: string) => {
    setSummary(await getJobRolesSummary(filter));
  }, []);

  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "Job roles could not be loaded."));
  }, [load]);

  useEffect(() => {
    const nextStage = searchParams.get("stage")?.trim();
    if (nextStage && STAGES.includes(nextStage)) setStage(nextStage);
    const nextCompetency = searchParams.get("competency")?.trim() ?? "";
    if (nextCompetency && COMPETENCIES.includes(nextCompetency)) setCompetency(nextCompetency);
    if (searchParams.get("startCycle") === "1") setCycleOpen(true);
  }, [searchParams]);

  useEffect(() => {
    void loadSummary(competency).catch(() => setSummary(null));
  }, [competency, loadSummary, items.length]);

  const names = useMemo(() => {
    const map = new Map<string, string>();
    taxonomy?.areas.forEach((area) => area.groups.forEach((group) => group.skills.forEach((skill) => map.set(skill.code, skill.name))));
    role?.common.forEach((skill) => map.set(skill.id, skill.name));
    role?.tracks.forEach((track) => track.skills.forEach((skill) => map.set(skill.id, skill.name)));
    return map;
  }, [taxonomy, role]);

  const groups = useMemo(() => {
    const map = new Map<string, string>();
    taxonomy?.areas.forEach((area) => area.groups.forEach((group) => group.skills.forEach((skill) => map.set(skill.code, group.name))));
    return map;
  }, [taxonomy]);

  const shown = items.filter((item) => {
    if (competency !== "All" && !item.variants.some((variant) => variant.competency === competency)) return false;
    if (stage !== "All") {
      const pool = (competency === "All" ? item.variants : item.variants.filter((variant) => variant.competency === competency))
        .map((variant) => statusLabel(variant.status))
        .concat(statusLabel(item.status));
      if (!pool.includes(stage)) return false;
    }
    const haystack = `${item.name} ${item.code} ${item.summary} ${item.tracks.join(" ")} ${item.variants.map((variant) => variant.competency).join(" ")}`.toLowerCase();
    return !query.trim() || haystack.includes(query.trim().toLowerCase());
  });
  const variantCount = items.reduce((total, item) => total + item.variants.length, 0);
  const statusCounts = summary?.statusCounts ?? {};
  const activeCount = statusCounts.Active ?? items.reduce((total, item) => total + item.variants.filter((variant) => statusLabel(variant.status) === "Active").length, 0);
  const reviewCount = statusCounts["In review"] ?? items.reduce((total, item) => total + item.variants.filter((variant) => statusLabel(variant.status) === "In review").length, 0);
  const benchmarked = summary ? `${summary.fullyBenchmarked} / ${summary.totalRoles}` : "—";

  useEffect(() => {
    if (view !== "compare" || picked.size < 2) {
      setCompareRoles([]);
      return;
    }
    const ids = [...picked].slice(0, 4);
    let live = true;
    void Promise.all(ids.map((id) => getJobRole(id).then(fromDetail)))
      .then((roles) => {
        if (live) setCompareRoles(roles);
      })
      .catch((error: unknown) => {
        if (live) setProblem(error instanceof Error ? error.message : "Compare could not be loaded.");
      });
    return () => {
      live = false;
    };
  }, [view, picked]);

  async function openVariantVersion(variantVersionId: string) {
    setProblem(null);
    setNotice(null);
    const profile = await getVariantVersionProfile(variantVersionId);
    const next = fromDetail(profile.detail);
    next.variants = next.variants.map((variant) =>
      variant.comp === profile.competency
        ? { ...variant, status: profile.status, version: profile.versionNumber, versions: variant.versions }
        : variant,
    );
    setVersionNote(formatVersionNote(profile));
    setMode("view");
    setStep(3);
    setOpenVariants({ [profile.competency]: true });
    setRole(next);
    setView("list");
  }

  async function openRole(id: string, nextMode: "edit" | "clone" | "view") {
    setProblem(null);
    setVersionNote(null);
    const detail = await getJobRole(id);
    const next = fromDetail(detail);
    const listRow = items.find((row) => row.id === id);
    if (listRow) {
      next.variants = next.variants.map((variant) => {
        const meta = listRow.variants.find((item) => item.competency === variant.comp);
        return meta ? { ...variant, versions: meta.versions, status: meta.status, version: meta.version } : variant;
      });
    }
    setFairnessMode(detail.fairnessMode);
    if (nextMode === "clone") {
      next.id = undefined;
      next.code = "";
      next.status = "Draft";
      next.version = 1;
      next.variants = next.variants.map((variant) => ({ ...variant, id: undefined, status: "Draft", version: 1 }));
    }
    setMode(nextMode);
    setStep(0);
    setCodeTouched(nextMode === "edit" && Boolean(next.code.trim()));
    setRole(next);
  }

  async function save(current: Role) {
    setPending(true);
    setProblem(null);
    try {
      const draft = roleForWrite(current, codeTouched);
      const saved = await saveJobRole(draft.id, toWrite(draft));
      const detail = await getJobRole(saved.id);
      setCodeTouched(true);
      setRole(fromDetail(detail));
      setFairnessMode(detail.fairnessMode);
      setNotice("Draft saved");
      await load();
    } catch (error: unknown) {
      setProblem(error instanceof Error ? error.message : "The draft could not be saved.");
    } finally {
      setPending(false);
    }
  }

  function togglePicked(id: string) {
    setPicked((current) => {
      const next = new Set(current);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
  }

  async function bulkSubmit() {
    setPending(true);
    setProblem(null);
    try {
      for (const roleId of picked) {
        const item = items.find((row) => row.id === roleId);
        if (!item) continue;
        const variantIds = item.variants.filter((variant) => isSubmittable(variant.status)).map((variant) => variant.id);
        if (variantIds.length) await submitJobRole(roleId, variantIds, "");
      }
      setNotice("Submitted for review");
      setPicked(new Set());
      await load();
    } catch (error: unknown) {
      setProblem(error instanceof Error ? error.message : "Bulk submit failed.");
    } finally {
      setPending(false);
    }
  }

  async function refreshRole() {
    if (!role?.id) return;
    const detail = await getJobRole(role.id);
    const next = fromDetail(detail);
    const listRow = items.find((row) => row.id === role.id);
    if (listRow) {
      next.variants = next.variants.map((variant) => {
        const meta = listRow.variants.find((item) => item.competency === variant.comp);
        return meta ? { ...variant, versions: meta.versions, status: meta.status, version: meta.version } : variant;
      });
    }
    setRole(next);
    await load();
  }

  async function submit(current: Role) {
    const draft = roleForWrite(current, codeTouched);
    if (!draft.code.trim()) {
      setProblem("Give the role a name so a short code can be generated, or enter a code on step 1.");
      return;
    }
    setPending(true);
    setProblem(null);
    try {
      const saved = await saveJobRole(draft.id, toWrite(draft));
      const detail = await getJobRole(saved.id);
      const variantIds = detail.variants.filter((variant) => isSubmittable(variant.status)).map((variant) => variant.id);
      if (!variantIds.length) {
        setProblem("Link at least one competency variant before submitting.");
        setCodeTouched(true);
        setRole(fromDetail(detail));
        return;
      }
      await submitJobRole(saved.id, variantIds, "");
      setNotice("Submitted for approval");
      setRole(null);
      setCodeTouched(false);
      await load();
    } catch (error: unknown) {
      setProblem(error instanceof Error ? error.message : "The role could not be submitted.");
    } finally {
      setPending(false);
    }
  }

  return (
    <section data-screen="roles" className={role ? "is-builder" : undefined}>
      {role ? (
        <div className="jr-canvas">
        <Builder
          role={role}
          mode={mode}
          step={step}
          names={names}
          groups={groups}
          catalog={items}
          pending={pending}
          blockFairness={fairnessMode === "block"}
          openVariants={openVariants}
          problem={problem}
          notice={notice}
          codeTouched={codeTouched}
          onChange={setRole}
          onCodeTouched={() => setCodeTouched(true)}
          onStep={setStep}
          versionNote={versionNote}
          onBack={() => { setRole(null); setProblem(null); setVersionNote(null); setCodeTouched(false); }}
          onSave={() => void save(role)}
          onSubmit={() => void submit(role)}
          onCloneFrom={(id) => void openRole(id, "clone").catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The role could not be cloned."))}
          onToggleVariant={(name) => setOpenVariants((current) => ({ ...current, [name]: !current[name] }))}
          onPick={(target) => setPicker({ target, query: "", selected: [], open: [] })}
          crOpen={crOpen}
          onToggleCr={(name) => setCrOpen((current) => ({ ...current, [name]: !current[name] }))}
          onRefreshRole={() => void refreshRole()}
        />
        </div>
      ) : view === "cycles" ? (
        <CyclesView
          onBack={() => setView("list")}
          onOpen={(id) => { setCycleId(id); setView("cycle"); }}
        />
      ) : view === "cycle" && cycleId ? (
        <CycleDetailView
          cycleId={cycleId}
          onBack={() => setView("cycles")}
          onOpenVersion={(id) => void openVariantVersion(id).catch((error: unknown) => setProblem(error instanceof Error ? error.message : "That version could not be opened."))}
        />
      ) : view === "compare" ? (
        <CompareView
          roles={compareRoles}
          lens={compareLens}
          sharedOnly={compareSharedOnly}
          onBack={() => setView("list")}
          onLens={setCompareLens}
          onSharedOnly={setCompareSharedOnly}
        />
      ) : (
        <>
          <PageHead
            eyebrow="L&D workspace"
            title="Job roles"
            lede="Benchmark each competency variant independently, submit for lead review, then activate approved versions from the activation centre."
            action={(
              <div className="jr-head-actions">
                <button type="button" className="outline-btn" onClick={() => { setView("cycles"); setCycleId(null); }}>Benchmark cycles</button>
                <button type="button" className="outline-btn" onClick={() => setCycleOpen(true)}>Start benchmark cycle</button>
                <button type="button" className="fill-btn" onClick={() => { setMode("new"); setStep(0); setCodeTouched(false); setRole(blankRole()); }}>New job role</button>
              </div>
            )}
          />
          <div className="jr-counts">
            <article><b>{items.length}</b><span>role families</span></article>
            <article><b>{variantCount}</b><span>competency variants</span></article>
            <article><b>{benchmarked}</b><span>fully benchmarked{summary?.competency ? ` (${summary.competency})` : ""}</span></article>
            <article><b>{activeCount}</b><span>active · {reviewCount} in review</span></article>
          </div>
          <div className="lang-bar">
            <input className="lang-search" type="search" aria-label="Search job roles" placeholder="Search roles, codes, tracks or competencies" value={query} onChange={(event) => setQuery(event.target.value)} />
          </div>
          <div className="jr-filterbar">
            <div className="jr-filter-group" role="group" aria-label="Status">
              <span>Status</span>
              <div className="jr-status">
                {STAGES.map((item) => <button key={item} type="button" className={stage === item ? "is-on" : ""} aria-pressed={stage === item} onClick={() => setStage(item)}>{item}</button>)}
              </div>
            </div>
            <div className="jr-filter-group" role="group" aria-label="Competency">
              <span>Competency</span>
              <div className="jr-comp-filters">
                {["All", ...COMPETENCIES].map((item) => <button key={item} type="button" className={competency === item ? "is-on" : ""} aria-pressed={competency === item} onClick={() => setCompetency(item)}>{item}</button>)}
              </div>
            </div>
          </div>
          {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}
          {notice ? <p className="empty-note">{notice}</p> : null}
          {picked.size > 0 ? (
            <div className="jr-bulk">
              <b>{picked.size} selected</b>
              <span className="jr-bulk-spacer" />
              <button type="button" className="jr-btn" disabled={picked.size < 2 || picked.size > 4} onClick={() => setView("compare")}>Compare (2–4)</button>
              <button type="button" className="jr-btn jr-btn-primary" disabled={pending} onClick={() => void bulkSubmit()}>Submit for review</button>
              <button type="button" className="jr-link jr-bulk-clear" onClick={() => setPicked(new Set())}>Clear</button>
            </div>
          ) : null}
          <div className="jr-table">
            <div className="jr-row jr-head jr-row-sel">
              <span className="jr-sel-col">
                <input
                  type="checkbox"
                  aria-label="Select all on this page"
                  checked={shown.length > 0 && shown.every((item) => picked.has(item.id))}
                  onChange={(event) => {
                    if (!event.target.checked) setPicked(new Set());
                    else setPicked(new Set(shown.map((item) => item.id)));
                  }}
                />
              </span>
              <span>Role family</span><span>Levels</span><span>Tracks</span><span>Competency variants</span><span />
            </div>
            {shown.map((item) => (
              <div className={`jr-row jr-row-sel${picked.has(item.id) ? " is-selected" : ""}`} key={item.id}>
                <span className="jr-sel-col">
                  <input type="checkbox" aria-label={`Select ${item.name}`} checked={picked.has(item.id)} onChange={() => togglePicked(item.id)} />
                </span>
                <div>
                  <strong>{item.name}</strong> <Status status={item.status} version={item.version} />
                  <p>{item.code} · {item.skillCount} skills{item.pickLabel ? ` · pick 1: ${item.pickLabel}` : ""}</p>
                  {item.summary ? <p>{item.summary}</p> : null}
                </div>
                <div>{item.levels.length} levels<p>{item.levels.length ? `${item.levels[0]} → ${item.levels[item.levels.length - 1]}` : "—"}</p></div>
                <div>{item.tracks.length ? item.tracks.map((track) => <em key={track}>{track}</em>) : <p>—</p>}</div>
                <div className="jr-variants">
                  {item.variants.length ? item.variants.map((variant) => {
                    const limited = item.tracks.length > 0 && variant.enabledTracks.length < item.tracks.length;
                    return (
                      <div className="jr-vrow" key={variant.id}>
                        <span className="jr-vn">
                          {variant.competency}
                          {limited ? <span className="jr-vn-only"> · {variant.enabledTracks.join(", ") || "none"} only</span> : null}
                        </span>
                        <Status status={variant.status} version={variant.version} />
                        {variant.versions?.length ? (
                          <span className="jr-version-lines">
                            {variant.versions.map((line) => (
                              <button
                                key={line.variantVersionId}
                                type="button"
                                className="jr-version-chip"
                                title="View this version"
                                onClick={() => void openVariantVersion(line.variantVersionId).catch((error: unknown) => setProblem(error instanceof Error ? error.message : "That version could not be opened."))}
                              >
                                {statusLabel(line.status)} v{line.version}
                              </button>
                            ))}
                          </span>
                        ) : null}
                        <button type="button" className="jr-link" onClick={() => setHistoryFor({ variantId: variant.id, label: `${item.name} · ${variant.competency}` })}>History</button>
                      </div>
                    );
                  }) : <p>No competency linked yet</p>}
                </div>
                <div className="jr-actions">
                  <button type="button" className="outline-btn" onClick={() => void openRole(item.id, "view").catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The role could not be opened."))}>View</button>
                  <button type="button" className="outline-btn" onClick={() => void openRole(item.id, "edit").catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The role could not be opened."))}>Edit</button>
                  <button type="button" className="outline-btn" onClick={() => void openRole(item.id, "clone").catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The role could not be cloned."))}>Clone</button>
                </div>
              </div>
            ))}
            {shown.length === 0 ? <p className="empty-note">No job roles match.</p> : null}
          </div>
          {cycleOpen ? (
            <CycleModal
              pending={pending}
              onClose={() => setCycleOpen(false)}
              onDone={async (name, startDate, competencies) => {
                setPending(true);
                try {
                  const result = await startBenchmarkCycle(name, startDate, competencies);
                  setCycleOpen(false);
                  setNotice(`Cycle started · ${result.draftsCreated} draft${result.draftsCreated === 1 ? "" : "s"} created${result.skipped ? ` · ${result.skipped} skipped` : ""}`);
                  await load();
                  setCycleId(result.cycleId);
                  setView("cycle");
                } catch (error: unknown) {
                  setProblem(error instanceof Error ? error.message : "The cycle could not be started.");
                } finally {
                  setPending(false);
                }
              }}
            />
          ) : null}
          {historyFor ? (
            <HistoryModal
              label={historyFor.label}
              variantId={historyFor.variantId}
              onClose={() => setHistoryFor(null)}
            />
          ) : null}
        </>
      )}
      {picker && role ? (
        <Picker
          taxonomy={taxonomy}
          role={role}
          picker={picker}
          onChange={setPicker}
          onClose={() => setPicker(null)}
          onAdd={(ids) => {
            const added = ids.map((id) => ({ id, name: names.get(id) ?? id, core: true, pick: false, t: [2, 3, 3, 4, 4] }));
            setRole((current) => {
              if (!current) return current;
              if (picker.target === "common") return { ...current, common: [...current.common, ...added] };
              const index = Number(picker.target.slice("track:".length));
              return { ...current, tracks: current.tracks.map((track, trackIndex) => trackIndex === index ? { ...track, skills: [...track.skills, ...added] } : track) };
            });
            setPicker(null);
          }}
        />
      ) : null}
    </section>
  );
}

function Status({ status, version }: { status: string; version: number }) {
  const label = statusLabel(status);
  const tone = label === "Active" || label === "Approved" ? "mint" : label === "In review" || label === "Changes requested" || label === "Scheduled" ? "amber" : "grey";
  return <span className={`pill ${tone}`}>v{version} · {label}</span>;
}

function RoleStatusPill({ status, version, unsaved }: { status: string; version: number; unsaved?: boolean }) {
  const label = statusLabel(status);
  const slug = label.toLowerCase().replace(/ /g, "-");
  return (
    <span className={`jr-pill s-${slug}`}>
      <span className="jr-pv">v{unsaved ? "0.1" : version}</span>
      ● {label}
    </span>
  );
}

function StepSecHead({ title, lede, action }: { title: string; lede: string; action?: ReactNode }) {
  return (
    <div className="jr-sec-head">
      <div>
        <div className="jr-sec-title">{title}</div>
        <p className="jr-sec-lede">{lede}</p>
      </div>
      {action ?? null}
    </div>
  );
}

export function Builder({
  role, mode, step, names, groups, catalog, pending, blockFairness, openVariants, crOpen, problem, notice, versionNote, codeTouched, onChange, onCodeTouched, onStep, onBack, onBackLabel, onSave, onSubmit, onCloneFrom, onToggleVariant, onPick, onToggleCr, onRefreshRole, competencyScope, reviewLede, reviewSubmitLabel, reviewLeadPractice,
}: {
  role: Role;
  mode: "new" | "edit" | "clone" | "view";
  step: number;
  names: Map<string, string>;
  groups: Map<string, string>;
  catalog: JobRoleListItem[];
  pending: boolean;
  blockFairness: boolean;
  openVariants: Record<string, boolean>;
  crOpen: Record<string, boolean>;
  problem: string | null;
  notice: string | null;
  versionNote: string | null;
  codeTouched: boolean;
  onChange: (role: Role) => void;
  onCodeTouched: () => void;
  onStep: (step: number) => void;
  onBack: () => void;
  onBackLabel?: string;
  onSave: () => void;
  onSubmit: () => void;
  onCloneFrom: (id: string) => void;
  onToggleVariant: (name: string) => void;
  onPick: (target: string) => void;
  onToggleCr: (name: string) => void;
  onRefreshRole: () => void;
  competencyScope?: string[];
  reviewLede?: string;
  reviewSubmitLabel?: string;
  reviewLeadPractice?: boolean;
}) {
  const report = guard(role, blockFairness);
  const selected = selectedLevels(role);
  const readOnly = mode === "view";
  const snapshotVariant = readOnly && versionNote ? role.variants.find((variant) => openVariants[variant.comp]) ?? null : null;
  const benchRole = snapshotVariant ? resolveRole(role, snapshotVariant) : role;
  const benchReport = guard(benchRole, blockFairness);
  const updateSkill = (section: string, index: number, next: Skill) => {
    if (section === "common") onChange({ ...role, common: role.common.map((skill, skillIndex) => skillIndex === index ? next : skill) });
    else {
      const trackIndex = Number(section.slice("track:".length));
      onChange({ ...role, tracks: role.tracks.map((track, current) => current === trackIndex ? { ...track, skills: track.skills.map((skill, skillIndex) => skillIndex === index ? next : skill) } : track) });
    }
  };
  return (
    <>
      <div className="jr-builder-top">
        <div>
          <button type="button" className="jr-link" onClick={onBack}>{onBackLabel ?? "← Back to job roles"}</button>
          <div className="jr-builder-title">
            <h1>{role.name.trim() || "New job role"}</h1>
            {role.code ? <span className="jr-builder-code">{role.code}</span> : null}
            <RoleStatusPill status={role.status} version={role.version} unsaved={mode === "new" && !role.id} />
          </div>
        </div>
        {readOnly ? null : <button type="button" className="jr-btn" disabled={pending} onClick={onSave}>Save draft</button>}
      </div>
      {versionNote ? <p className="jr-version-banner">{versionNote} · read-only snapshot</p> : null}
      <div className="jr-stepper">
        {STEPS.map((label, index) => {
          const flag = index === 3 && report.drops.length > 0;
          const badge = flag ? "!" : index < step ? "✓" : String(index + 1);
          return (
            <button
              key={label}
              type="button"
              className={`jr-step${index === step ? " is-on" : ""}${index < step ? " is-done" : ""}${flag ? " is-flag" : ""}`}
              aria-current={index === step ? "step" : undefined}
              onClick={() => onStep(index)}
            >
              <span className="jr-step-n" aria-hidden="true">{badge}</span>
              <span className="jr-step-t">{label}</span>
            </button>
          );
        })}
      </div>
      {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}
      {notice ? <p className="empty-note">{notice}</p> : null}
      <div className="jr-step-body">
      {step === 0 ? (
        <>
          <StepSecHead title="Basics & levels" lede="Name the role family and choose the levels it covers." />
          <div className="jr-basics-split">
            <article className="jr-card jr-basics-main">
              <div className="jr-name-row">
                <label className="jr-field">
                  <span className="jr-label">Role name <span className="jr-req">*</span></span>
                  <input
                    value={role.name}
                    readOnly={readOnly}
                    onChange={(event) => {
                      const name = event.target.value;
                      onChange(codeTouched ? { ...role, name } : { ...role, name, code: autoCode(name) });
                    }}
                    placeholder="e.g. Backend Developer"
                    autoComplete="off"
                  />
                </label>
                <label className="jr-field jr-field-code">
                  <span className="jr-label">Short code</span>
                  <input
                    value={role.code}
                    readOnly={readOnly}
                    onChange={(event) => {
                      onCodeTouched();
                      onChange({ ...role, code: event.target.value.toUpperCase() });
                    }}
                    placeholder="RF-…"
                    autoComplete="off"
                  />
                </label>
              </div>
              <label className="jr-field">
                <span className="jr-label">Summary</span>
                <textarea rows={2} value={role.summary} readOnly={readOnly} onChange={(event) => onChange({ ...role, summary: event.target.value })} placeholder="Two lines on what this role does" />
              </label>
              {mode === "new" && catalog.length > 0 ? (
                <label className="jr-field">
                  <span className="jr-label">Clone from existing role (optional)</span>
                  <select defaultValue="" onChange={(event) => { const id = event.target.value; if (id) onCloneFrom(id); event.target.value = ""; }}>
                    <option value="">Start from scratch</option>
                    {catalog.map((item) => <option key={item.id} value={item.id}>{item.name} ({item.code})</option>)}
                  </select>
                </label>
              ) : null}
            </article>
            <article className="jr-card jr-basics-levels">
              <span className="jr-label">Levels · mapped designation bands (sample)</span>
              {LEVELS.map((level, index) => (
                <button key={level.name} type="button" className="jr-check jr-level" role="checkbox" aria-checked={role.levels[index]} disabled={readOnly} onClick={() => onChange({ ...role, levels: role.levels.map((on, current) => current === index ? !on : on) })}>
                  <span className="jr-box" aria-hidden="true">{role.levels[index] ? "✓" : ""}</span>
                  <b>{level.name}</b>
                  <span className="jr-muted-fs">{level.band}{level.optional ? " · optional" : ""}</span>
                </button>
              ))}
            </article>
          </div>
        </>
      ) : null}
      {step === 1 ? (
        <>
          <StepSecHead
            title="Common skills"
            lede="Required for everyone in this role, whatever their track."
            action={readOnly ? undefined : <button type="button" className="jr-btn jr-btn-primary" onClick={() => onPick("common")}>+ Add skills from taxonomy</button>}
          />
          {report.pickers ? (
            <form className="jr-card jr-pick-banner" onSubmit={(event) => event.preventDefault()}>
              <span>Pick-any-1 group ({report.pickers} options):</span>
              <input aria-label="Pick any 1 group label" value={role.pickLabel} readOnly={readOnly} onChange={(event) => onChange({ ...role, pickLabel: event.target.value })} placeholder="e.g. Cloud data platform" autoComplete="off" />
              <span className="jr-muted-fs">Use only for interchangeable single tools.</span>
            </form>
          ) : null}
          <article className="jr-card jr-skill-list">
            {role.common.length === 0 ? <p className="jr-empty">No common skills yet. Add them from the skill taxonomy.</p> : role.common.map((skill, index) => (
              <SkillRow
                key={`${skill.id}-${index}`}
                skill={skill}
                group={groups.get(skill.id)}
                onChange={(next) => updateSkill("common", index, next)}
                onRemove={() => onChange({ ...role, common: role.common.filter((_, current) => current !== index) })}
                allowPick
                locked={readOnly}
              />
            ))}
          </article>
        </>
      ) : null}
      {step === 2 ? (
        <>
          <StepSecHead title="Tracks (optional)" lede="Bundles of stack-specific skills. A person is assigned one track." />
          {role.tracks.length === 0 ? (
            <article className="jr-card jr-empty-track">
              No tracks — everyone in this role shares the common skill list. Add tracks only if the role splits by tech stack.
            </article>
          ) : (
            <div className="jr-tcards">
              {role.tracks.map((track, trackIndex) => (
                <article key={track.name} className="jr-card jr-tcard">
                  <header className="jr-tcard-head">
                    <span>
                      <b>{track.name} track</b>{" "}
                      <span className="jr-muted-fs">{track.skills.length} skills</span>
                    </span>
                    {readOnly ? null : (
                      <button
                        type="button"
                        className="jr-link-err"
                        onClick={() => onChange({ ...role, tracks: role.tracks.filter((_, current) => current !== trackIndex), variants: role.variants.map((variant) => ({ ...variant, off: variant.off.filter((name) => name !== track.name) })) })}
                      >
                        Remove track
                      </button>
                    )}
                  </header>
                  <div className="jr-skill-list">
                    {track.skills.length === 0 ? <p className="jr-empty">No skills in this track yet.</p> : track.skills.map((skill, index) => (
                      <SkillRow
                        key={`${skill.id}-${index}`}
                        skill={skill}
                        group={groups.get(skill.id)}
                        onChange={(next) => updateSkill(`track:${trackIndex}`, index, next)}
                        onRemove={() => onChange({ ...role, tracks: role.tracks.map((item, current) => current === trackIndex ? { ...item, skills: item.skills.filter((_, skillIndex) => skillIndex !== index) } : item) })}
                        locked={readOnly}
                      />
                    ))}
                  </div>
                  {readOnly ? null : (
                    <footer className="jr-tcard-foot">
                      <button type="button" className="jr-btn" onClick={() => onPick(`track:${trackIndex}`)}>+ Add skills from taxonomy</button>
                    </footer>
                  )}
                </article>
              ))}
            </div>
          )}
          {readOnly ? null : <TrackAdder onAdd={(name) => onChange({ ...role, tracks: [...role.tracks, { name, skills: [] }] })} taken={role.tracks.map((track) => track.name)} />}
        </>
      ) : null}
      {step === 3 ? (
        <Benchmarks role={benchRole} selected={selected} drops={benchReport.drops} uneven={benchReport.uneven} fair={benchReport.fair} bad={benchReport.bad} readOnly={readOnly} onCycle={(section, id) => {
          const cycle = (skill: Skill) => skill.id === id ? { ...skill, t: skill.t.map((value, index) => index === section.level ? (value + 1) % 6 : value) } : skill;
          if (section.kind === "common") onChange({ ...role, common: role.common.map(cycle) });
          else onChange({ ...role, tracks: role.tracks.map((track) => track.name === section.track ? { ...track, skills: track.skills.map(cycle) } : track) });
        }} />
      ) : null}
      {step === 4 ? (
        <Competencies
          role={role}
          selected={selected}
          names={names}
          openVariants={openVariants}
          crOpen={crOpen}
          readOnly={readOnly}
          pending={pending}
          onChange={onChange}
          onToggleVariant={onToggleVariant}
          onToggleCr={onToggleCr}
          onRefreshRole={onRefreshRole}
          competencyScope={competencyScope}
        />
      ) : null}
      {step === 5 ? (
        <Review
          role={role}
          selected={selected}
          report={report}
          pending={pending}
          readOnly={readOnly}
          onSubmit={onSubmit}
          lede={reviewLede}
          submitLabel={reviewSubmitLabel}
          leadPractice={reviewLeadPractice}
        />
      ) : null}
      </div>
      <div className="jr-foot">
        <button type="button" className="jr-btn" disabled={step === 0} onClick={() => onStep(step - 1)}>← Previous</button>
        <span className="jr-foot-sub">Step {step + 1} of {STEPS.length} · {STEPS[step]}</span>
        {step < STEPS.length - 1 ? <button type="button" className="jr-btn jr-btn-primary" onClick={() => onStep(step + 1)}>Next: {STEPS[step + 1]} →</button> : <span className="jr-foot-spacer" aria-hidden="true" />}
      </div>
    </>
  );
}

function Review({ role, selected, report, pending, readOnly, onSubmit, lede, submitLabel, leadPractice }: {
  role: Role;
  selected: number[];
  report: ReturnType<typeof guard>;
  pending: boolean;
  readOnly?: boolean;
  onSubmit: () => void;
  lede?: string;
  submitLabel?: string;
  leadPractice?: boolean;
}) {
  const core = role.common.filter((skill) => skill.core).length;
  const common = `${role.common.length} (${core} core, ${role.common.length - core} secondary)${report.pickers ? ` · pick 1 of ${report.pickers}${role.pickLabel ? `: ${role.pickLabel}` : ""}` : ""}`;
  const rows = [
    ["Role", `${role.name.trim() || "—"} · ${role.code.trim() || "—"}`],
    ["Levels", selected.map((index) => LEVELS[index].name).join(" · ") || "—"],
    ["Common skills", common],
    ["Tracks", role.tracks.length ? role.tracks.map((track) => `${track.name} (${track.skills.length})`).join(" · ") : "None"],
    ["Progression", report.drops.length ? `✕ ${report.drops.length} drop${report.drops.length === 1 ? "" : "s"}` : "✓ No drops"],
    ["Track fairness", role.tracks.length > 1 ? (report.uneven.length ? `✕ Uneven at ${report.uneven.join(", ")}` : "✓ Even at every level") : "n/a"],
  ];
  return (
    <>
      <StepSecHead
        title="Review & submit"
        lede={readOnly ? "A read-only summary of this role." : (lede ?? "Check the pre-flight summary, then send each variant to its competency lead.")}
      />
      <div className="jr-review">
        <article className="jr-card jr-review-main">
          <span className="jr-label">Pre-flight summary</span>
          {rows.map(([key, value]) => (
            <div key={key} className="jr-sumrow">
              <span className="jr-sum-k">{key}</span>
              <span className={value.startsWith("✕") ? "is-bad" : value.startsWith("✓") ? "is-good" : undefined}>{value}</span>
            </div>
          ))}
          {report.blockers.length ? <div className="jr-box2 is-bad"><b>Fix before submitting</b>{report.blockers.map((item) => <div key={item}>• {item}</div>)}</div> : null}
          {report.warnings.length ? <div className="jr-box2 is-warn"><b>Worth a look</b>{report.warnings.map((item) => <div key={item}>• {item}</div>)}</div> : null}
        </article>
        <article className="jr-card jr-review-side">
          {leadPractice ? (
            <>
              <span className="jr-label">Your practice</span>
              <div className="jr-muted-fs">
                {role.variants.length
                  ? `This role will be added for ${role.variants.map((variant) => variant.comp).join(", ")}.`
                  : "Link your competency on the previous step before submitting."}
              </div>
            </>
          ) : (
            <>
              <span className="jr-label">Competency leads to notify</span>
              {role.variants.length ? sortVariants(role.variants).map((variant) => {
                const tracks = role.tracks.filter((track) => !variant.off.includes(track.name)).map((track) => track.name);
                return (
                  <div key={variant.comp} className="jr-lead">
                    <b>{leadOf(variant.comp)}</b> <span className="jr-lead-meta">· {variant.comp} lead (sample)</span>
                    <div className="jr-muted-fs">
                      Reviews the {variant.comp} variant
                      {role.tracks.length ? ` · tracks: ${tracks.join(", ") || "none"}` : ""}
                      {variant.ov.length ? ` · ${variant.ov.length} custom benchmark${variant.ov.length === 1 ? "" : "s"}` : ""}
                    </div>
                  </div>
                );
              }) : <div className="jr-muted-note">No competency linked yet.</div>}
            </>
          )}
          {readOnly ? null : (
            <div className="jr-submit-wrap">
              <button type="button" className="jr-btn jr-btn-primary jr-submit" disabled={pending || report.blockers.length > 0} onClick={onSubmit}>{submitLabel ?? "Submit for approval"}</button>
            </div>
          )}
        </article>
      </div>
    </>
  );
}

function SkillRow({ skill, group, onChange, onRemove, allowPick = false, locked = false }: { skill: Skill; group?: string; onChange: (skill: Skill) => void; onRemove: () => void; allowPick?: boolean; locked?: boolean }) {
  return (
    <div className="jr-srow">
      <div className="jr-srow-name">
        {skill.name} <small>{skill.id}{group ? ` · ${group}` : ""}</small>
      </div>
      {locked && allowPick ? <span className="jr-muted-fs">{skill.core ? "Core" : "Secondary"}{skill.pick ? " · Pick any 1" : ""}</span> : null}
      {!locked && allowPick ? (
        <>
          <span className="jr-seg">
            <button type="button" className={skill.core ? "is-on" : ""} onClick={() => onChange({ ...skill, core: true, pick: skill.pick })}>Core</button>
            <button type="button" className={!skill.core ? "is-on" : ""} onClick={() => onChange({ ...skill, core: false, pick: false })}>Secondary</button>
          </span>
          <button
            type="button"
            className={`jr-pick${skill.pick ? " is-on" : ""}`}
            title="Interchangeable tools: the person needs any one of them"
            onClick={() => onChange({ ...skill, pick: !skill.pick, core: true })}
          >
            {skill.pick ? "✓ " : ""}Pick any 1
          </button>
        </>
      ) : null}
      {locked ? null : <button type="button" className="jr-remove" aria-label={`Remove ${skill.name}`} onClick={onRemove}>✕</button>}
    </div>
  );
}

function TrackAdder({ onAdd, taken }: { onAdd: (name: string) => void; taken: string[] }) {
  const [name, setName] = useState("");
  return (
    <form className="jr-bar" onSubmit={(event) => { event.preventDefault(); const next = name.trim(); if (!next || taken.includes(next)) return; onAdd(next); setName(""); }}>
      <input className="jr-track-name" aria-label="New track name" placeholder="Track name, e.g. .NET, Python" value={name} onChange={(event) => setName(event.target.value)} autoComplete="off" />
      <button type="submit" className="jr-btn" disabled={!name.trim()}>+ Add track</button>
    </form>
  );
}

function Benchmarks({ role, selected, drops, uneven, fair, bad, readOnly, onCycle }: {
  role: Role;
  selected: number[];
  drops: string[];
  uneven: string[];
  fair: { index: number; common: number; per: { name: string; count: number; points: number }[]; ok: boolean }[];
  bad: Set<string>;
  readOnly?: boolean;
  onCycle: (section: { kind: "common"; level: number } | { kind: "track"; track: string; level: number }, id: string) => void;
}) {
  const cols = benchCols(selected);
  return (
    <>
      <StepSecHead title="Benchmarks (L1–L5)" lede={readOnly ? "Targets for each level, as saved." : "Click a cell to step — → L1 → … → L5. Targets should hold or rise with seniority."} />
      <div className="jr-legend">
        {[1, 2, 3, 4, 5].map((level) => (
          <div key={level} style={{ background: SHADE[level], color: level >= 4 ? "#f6f1e4" : "#1e2a22" }}>
            <b>L{level}</b> {SCALE[level]}
          </div>
        ))}
      </div>
      <div className="jr-banners">
        <div className={`jr-banner${drops.length ? " is-bad" : " is-ok"}`}>
          <b>{drops.length ? `✕ Progression: ${drops.length} drop${drops.length === 1 ? "" : "s"}` : "✓ Progression: every target holds or rises"}</b>
          {drops.slice(0, 3).map((drop) => <div key={drop}>• {drop}</div>)}
          {drops.length > 3 ? <div>• and {drops.length - 3} more</div> : null}
        </div>
        {role.tracks.length > 1 ? (
          <div className={`jr-banner${uneven.length ? " is-bad" : " is-ok"}`}>
            <b>{uneven.length ? `✕ Track fairness: uneven at ${uneven.join(", ")}` : "✓ Track fairness: tracks carry the same demand"}</b>
            <div className="jr-banner-note">Same skill count and total points per level across tracks.</div>
          </div>
        ) : null}
      </div>
      {selected.length === 0 ? (
        <article className="jr-card jr-muted-note">Select at least one level in step 1.</article>
      ) : (
        <article className="jr-card jr-bench-card">
          <div className="jr-bench-scroll" style={{ minWidth: 200 + selected.length * 70 }}>
            <GridHeader selected={selected} cols={cols} />
            <div className="jr-gsec">Common skills</div>
            {role.common.map((skill) => (
              <GridRow key={skill.id} skill={skill} section="c" selected={selected} cols={cols} bad={bad} readOnly={readOnly} onCycle={(level) => onCycle({ kind: "common", level }, skill.id)} />
            ))}
            {role.tracks.map((track) => (
              <div key={track.name}>
                <div className="jr-gsec">{track.name} track</div>
                {track.skills.map((skill) => (
                  <GridRow key={skill.id} skill={skill} section={`t:${track.name}`} selected={selected} cols={cols} bad={bad} readOnly={readOnly} onCycle={(level) => onCycle({ kind: "track", track: track.name, level }, skill.id)} />
                ))}
              </div>
            ))}
            {role.tracks.length > 1 ? (
              <div className="jr-fair">
                <div className="jr-gsec">Fairness check · skills / points per level</div>
                {role.tracks.map((track) => (
                  <div key={track.name} className="jr-grid" style={{ gridTemplateColumns: cols, fontSize: "11.5px" }}>
                    <div>{track.name} track</div>
                    {fair.map((row) => {
                      const item = row.per.find((entry) => entry.name === track.name);
                      return <div key={`${track.name}-${row.index}`} className={`jr-fair-cell jr-gcol${row.ok ? "" : " is-bad"}`}>{item ? `${item.count} · ${item.points}` : ""}</div>;
                    })}
                  </div>
                ))}
                <div className="jr-grid jr-fair-total" style={{ gridTemplateColumns: cols, fontSize: "11.5px" }}>
                  <div>Each person (common + 1 track)</div>
                  {fair.map((row) => (
                    <div key={row.index} className="jr-gcol">{row.ok && row.per.length ? `${row.common + row.per[0].points} pts` : "—"}</div>
                  ))}
                </div>
              </div>
            ) : null}
          </div>
        </article>
      )}
    </>
  );
}

function Competencies({ role, selected, names, openVariants, crOpen, readOnly, pending, onChange, onToggleVariant, onToggleCr, onRefreshRole, competencyScope }: {
  role: Role;
  selected: number[];
  names: Map<string, string>;
  openVariants: Record<string, boolean>;
  crOpen: Record<string, boolean>;
  readOnly?: boolean;
  pending: boolean;
  onChange: (role: Role) => void;
  onToggleVariant: (name: string) => void;
  onToggleCr: (name: string) => void;
  onRefreshRole: () => void;
  competencyScope?: string[];
}) {
  const competencyOptions = competencyScope ?? COMPETENCIES;
  const toggleCompetency = (name: string) => {
    const on = role.variants.some((variant) => variant.comp === name);
    onChange({
      ...role,
      variants: on ? role.variants.filter((variant) => variant.comp !== name) : sortVariants([...role.variants, blankVariant(name, role.version)]),
    });
  };
  const updateVariant = (comp: string, next: Variant) => {
    onChange({ ...role, variants: role.variants.map((item) => (item.comp === comp ? next : item)) });
  };
  return (
    <>
      <StepSecHead title="Competencies" lede="Each linked competency gets a variant that inherits the base role. Only differences are stored." />
      <div className="jr-comp-bar">
        {competencyOptions.map((name) => {
          const on = role.variants.some((variant) => variant.comp === name);
          return (
            <button key={name} type="button" className={`jr-card jr-comp-chk${on ? " is-on" : ""}`} role="checkbox" aria-checked={on} disabled={readOnly} onClick={() => toggleCompetency(name)}>
              <span className="jr-box" aria-hidden="true">{on ? "✓" : ""}</span>
              {name}
            </button>
          );
        })}
      </div>
      <div className="jr-vcards">
        {sortVariants(role.variants).map((variant) => {
          const custom = variant.ov.length;
          const open = Boolean(openVariants[variant.comp]);
          const inherit = custom ? `Inherits base benchmarks except ${custom} custom` : "Inherits all base benchmarks";
          const changesRequested = statusLabel(variant.status) === "Changes requested";
          return (
            <article key={variant.comp} className="jr-card jr-vcard">
              {changesRequested && !readOnly ? (
                <ChangesRequestedPanel
                  role={role}
                  variant={variant}
                  open={crOpen[variant.comp] !== false}
                  pending={pending}
                  onToggle={() => onToggleCr(variant.comp)}
                  onRefresh={onRefreshRole}
                />
              ) : null}
              <div className="jr-vtop">
                <div>
                  <b style={{ fontSize: 13 }}>{variant.comp}</b>
                  <div className="jr-vsub">Lead: {leadOf(variant.comp)} (sample) · {inherit}</div>
                </div>
                <RoleStatusPill status={variant.status} version={variant.version} />
              </div>
              {role.tracks.length ? (
                <div className="jr-tracks-block">
                  <span className="jr-label">Tracks for this competency</span>
                  <div>
                    {role.tracks.map((track) => {
                      const on = !variant.off.includes(track.name);
                      return (
                        <button
                          key={track.name}
                          type="button"
                          className={`jr-tsw${on ? " is-on" : ""}`}
                          role="switch"
                          aria-checked={on}
                          disabled={readOnly}
                          onClick={() =>
                            updateVariant(variant.comp, {
                              ...variant,
                              off: on ? [...variant.off, track.name] : variant.off.filter((item) => item !== track.name),
                            })
                          }
                        >
                          {on ? "✓ " : "○ "}{track.name}
                        </button>
                      );
                    })}
                  </div>
                </div>
              ) : null}
              <div style={{ marginTop: 8 }}>
                <button type="button" className="jr-link" aria-expanded={open} onClick={() => onToggleVariant(variant.comp)}>
                  {open ? "▾ " : "▸ "}{custom ? `Customize benchmarks (${custom} custom)` : "Customize a benchmark (optional)"}
                </button>
              </div>
              {open ? (
                <OverrideEditor role={role} variant={variant} selected={selected} names={names} readOnly={readOnly} onChange={(next) => updateVariant(variant.comp, next)} />
              ) : null}
            </article>
          );
        })}
        {role.variants.length === 0 ? (
          <article className="jr-card jr-empty-comp">Tick at least one competency. Its lead approves that competency&apos;s variant.</article>
        ) : null}
      </div>
    </>
  );
}

function GridHeader({ selected, cols }: { selected: number[]; cols: string }) {
  return (
    <div className="jr-grid jr-grid-head" style={{ gridTemplateColumns: cols }}>
      <div>Skill</div>
      {selected.map((index) => <div key={LEVELS[index].name} className="jr-gcol">{LEVELS[index].name}</div>)}
    </div>
  );
}

function GridRow({ skill, section, selected, cols, bad, readOnly, onCycle }: { skill: Skill; section: string; selected: number[]; cols: string; bad: Set<string>; readOnly?: boolean; onCycle: (level: number) => void }) {
  return (
    <div className="jr-grid" style={{ gridTemplateColumns: cols }}>
      <div className="jr-grid-skill">
        {skill.name} <small>{skill.id}{section === "c" && !skill.core ? " · secondary" : ""}{skill.pick ? " · pick 1" : ""}</small>
      </div>
      {selected.map((index) => {
        const value = skill.t[index] ?? 0;
        const isBad = bad.has(`${section}|${skill.id}|${index}`);
        return (
          <button
            key={LEVELS[index].name}
            type="button"
            className={`jr-cell jr-gcol${value ? "" : " is-zero"}${!isBad && value >= 4 ? " is-hi" : ""}${isBad ? " is-bad" : ""}${readOnly ? " is-locked" : ""}`}
            style={isBad ? undefined : { background: SHADE[value], color: value >= 4 ? "#f6f1e4" : "#1e2a22" }}
            title={`${LEVELS[index].name}: ${value ? `L${value} ${SCALE[value]}` : "not required"}`}
            disabled={readOnly}
            onClick={() => onCycle(index)}
          >
            {value ? `L${value}` : "—"}
          </button>
        );
      })}
    </div>
  );
}

function OverrideEditor({ role, variant, selected, names, readOnly, onChange }: { role: Role; variant: Variant; selected: number[]; names: Map<string, string>; readOnly?: boolean; onChange: (variant: Variant) => void }) {
  const skills = allSkills(role);
  const [skillId, setSkillId] = useState(skills[0]?.skill.id ?? "");
  const [level, setLevel] = useState(selected[0] ?? 0);
  const [target, setTarget] = useState(3);
  return (
    <div style={{ marginTop: 8 }}>
      {variant.ov.length ? variant.ov.map((item, index) => (
        <div key={`${item.id}-${item.li}-${index}`} className="jr-ovrow">
          <span>
            {names.get(item.id) ?? item.id} · {LEVELS[item.li]?.name}: base L{baseTarget(role, item.id, item.li)} → <b>L{item.target}</b>
          </span>
          {readOnly ? null : <button type="button" className="jr-remove" aria-label="Remove override" onClick={() => onChange({ ...variant, ov: variant.ov.filter((_, current) => current !== index) })}>✕</button>}
        </div>
      )) : <div className="jr-muted-fs">No custom benchmarks yet.</div>}
      {!readOnly && skills.length && selected.length ? (
        <div className="jr-ovform">
          <select className="jr-ov-skill" aria-label="Override skill" value={skillId} onChange={(event) => setSkillId(event.target.value)}>
            {skills.map((item) => <option key={item.skill.id} value={item.skill.id}>{item.skill.name}</option>)}
          </select>
          <select className="jr-ov-level" aria-label="Override level" value={level} onChange={(event) => setLevel(Number(event.target.value))}>
            {selected.map((index) => <option key={LEVELS[index].name} value={index}>{LEVELS[index].name}</option>)}
          </select>
          <select className="jr-ov-target" aria-label="Override target" value={target} onChange={(event) => setTarget(Number(event.target.value))}>
            {[1, 2, 3, 4, 5].map((value) => <option key={value} value={value}>L{value}</option>)}
          </select>
          <button type="button" className="jr-btn" onClick={() => onChange({ ...variant, ov: [...variant.ov.filter((item) => !(item.id === skillId && item.li === level)), { id: skillId, li: level, target }] })}>Add</button>
        </div>
      ) : null}
    </div>
  );
}

function pickerTarget(role: Role, target: string): string {
  if (target === "common") return "Common skills";
  const index = Number(target.slice("track:".length));
  return `${role.tracks[index]?.name ?? "track"} track`;
}

export function Picker({ taxonomy, role, picker, onChange, onClose, onAdd }: {
  taxonomy: SkillLanguageCatalogue | null;
  role: Role;
  picker: { target: string; query: string; selected: string[]; open: string[] };
  onChange: (picker: { target: string; query: string; selected: string[]; open: string[] }) => void;
  onClose: () => void;
  onAdd: (ids: string[]) => void;
}) {
  const taken = new Set(allSkills(role).map((item) => item.skill.id));
  const needle = picker.query.trim().toLowerCase();
  const areas = taxonomy?.areas ?? [];
  const skillCount = areas.reduce((total, area) => total + area.groups.reduce((count, group) => count + group.skills.length, 0), 0);
  const toggle = (id: string) => onChange({
    ...picker,
    selected: picker.selected.includes(id) ? picker.selected.filter((item) => item !== id) : [...picker.selected, id],
  });
  const hits = needle
    ? areas.flatMap((area) => area.groups.flatMap((group) => group.skills.filter((skill) => `${skill.code} ${skill.name} ${skill.aliases.join(" ")} ${group.name}`.toLowerCase().includes(needle)).map((skill) => ({ skill, group: group.name }))))
    : [];
  return (
    <div className="ld-backdrop">
      <div className="ld-sheet jr-pick-sheet" role="dialog" aria-modal="true" aria-labelledby="picker-title">
        <header>
          <h2 id="picker-title">Add skills to {pickerTarget(role, picker.target)}</h2>
          <button type="button" className="close-x" aria-label="Close" onClick={onClose}>×</button>
        </header>
        <form onSubmit={(event) => event.preventDefault()}>
          <input aria-label="Search skills" placeholder='Search by name, alias or ID, e.g. "Postgres", "K8s", "EF Core"' value={picker.query} onChange={(event) => onChange({ ...picker, query: event.target.value })} autoComplete="off" />
          <p className="jr-pick-note">Skill taxonomy · {skillCount} skills · browse an area, then a skill group</p>
          <div className="jr-picker">
            {needle ? (
              hits.length ? hits.map(({ skill, group }) => (
                <PickRow key={skill.code} id={skill.code} name={skill.name} aliases={skill.aliases.join("; ")} group={group} taken={taken.has(skill.code)} selected={picker.selected.includes(skill.code)} onToggle={() => toggle(skill.code)} />
              )) : <p className="jr-pick-empty">No skills match “{picker.query.trim()}”.</p>
            ) : areas.map((area) => {
              const open = picker.open.includes(area.name);
              const count = area.groups.reduce((total, group) => total + group.skills.length, 0);
              return (
                <div key={area.areaId}>
                  <button
                    type="button"
                    className="jr-pick-area"
                    aria-expanded={open}
                    onClick={() => onChange({ ...picker, open: open ? picker.open.filter((name) => name !== area.name) : [...picker.open, area.name] })}
                  >
                    <span className="jr-pick-chev" aria-hidden="true">{open ? "▾" : "▸"}</span>
                    <span>{area.name}</span>
                    <span className="jr-pick-count">{count}</span>
                  </button>
                  {open ? area.groups.map((group) => (
                    <div key={group.groupId} className="jr-pick-group">
                      <div className="jr-pick-grp">{group.name}</div>
                      <div className="jr-pick-items">
                        {group.skills.map((skill) => (
                          <PickRow key={skill.code} id={skill.code} name={skill.name} aliases={skill.aliases.join("; ")} taken={taken.has(skill.code)} selected={picker.selected.includes(skill.code)} onToggle={() => toggle(skill.code)} />
                        ))}
                      </div>
                    </div>
                  )) : null}
                </div>
              );
            })}
          </div>
          <div className="dialog-actions">
            <button type="button" className="outline-btn" onClick={onClose}>Cancel</button>
            <button type="button" className="fill-btn" disabled={picker.selected.length === 0} onClick={() => onAdd(picker.selected)}>Add {picker.selected.length || ""} skill{picker.selected.length === 1 ? "" : "s"}</button>
          </div>
        </form>
      </div>
    </div>
  );
}

function PickRow({ id, name, aliases, group, taken, selected, onToggle }: { id: string; name: string; aliases?: string; group?: string; taken: boolean; selected: boolean; onToggle: () => void }) {
  return (
    <button type="button" className={`jr-pick-it${selected ? " is-on" : ""}${taken ? " is-added" : ""}`} disabled={taken} role="checkbox" aria-checked={selected} onClick={onToggle}>
      <span className="jr-box" aria-hidden="true">{selected ? "✓" : ""}</span>
      <span className="jr-pick-name">{name} <small>{id}{aliases ? ` · ${aliases}` : ""}{group ? ` · ${group}` : ""}</small></span>
      {taken ? <small className="jr-pick-in">in role</small> : null}
    </button>
  );
}

function CyclesView({ onBack, onOpen }: { onBack: () => void; onOpen: (cycleId: string) => void }) {
  const [items, setItems] = useState<BenchmarkCycleListItem[]>([]);
  const [problem, setProblem] = useState<string | null>(null);

  useEffect(() => {
    void getBenchmarkCycles()
      .then((body) => setItems(body.items))
      .catch((error: unknown) => setProblem(error instanceof Error ? error.message : "Benchmark cycles could not be loaded."));
  }, []);

  return (
    <>
      <PageHead
        eyebrow="L&D workspace"
        title="Benchmark cycles"
        lede="Each cycle clones active competency variants into new drafts so L&D can re-benchmark without disturbing live profiles until activation."
        action={<button type="button" className="outline-btn" onClick={onBack}>Back to job roles</button>}
      />
      {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}
      <div className="jr-cycle-table">
        <div className="jr-cycle-row jr-cycle-head">
          <span>Cycle</span>
          <span>Effective from</span>
          <span>Status</span>
          <span>Variants</span>
          <span>Progress</span>
          <span />
        </div>
        {items.map((item) => (
          <div className="jr-cycle-row" key={item.id}>
            <div>
              <strong>{item.name}</strong>
              <p className="jr-muted-fs">Opened {formatShortDate(item.createdAt)}</p>
            </div>
            <div>{formatShortDate(item.startDate)}{item.endDate ? ` → ${formatShortDate(item.endDate)}` : ""}</div>
            <div><span className="pill grey">{cycleStatusLabel(item.status)}</span></div>
            <div><b>{item.variantCount}</b></div>
            <div className="jr-muted-fs">{item.variantCount ? summarizeStatusCounts(item.statusCounts) : "No variants linked"}</div>
            <div className="jr-actions">
              <button type="button" className="outline-btn" onClick={() => onOpen(item.id)}>View cycle</button>
            </div>
          </div>
        ))}
        {items.length === 0 && !problem ? <p className="empty-note">No benchmark cycles yet. Start one from the job roles list when you are ready to re-benchmark active variants.</p> : null}
      </div>
    </>
  );
}

function CycleDetailView({
  cycleId,
  onBack,
  onOpenVersion,
}: {
  cycleId: string;
  onBack: () => void;
  onOpenVersion: (variantVersionId: string) => void;
}) {
  const [detail, setDetail] = useState<BenchmarkCycleDetail | null>(null);
  const [problem, setProblem] = useState<string | null>(null);

  useEffect(() => {
    void getBenchmarkCycle(cycleId)
      .then(setDetail)
      .catch((error: unknown) => setProblem(error instanceof Error ? error.message : "That cycle could not be loaded."));
  }, [cycleId]);

  return (
    <>
      <PageHead
        eyebrow="Benchmark cycles"
        title={detail?.name ?? "Cycle"}
        lede={detail ? `Effective from ${formatShortDate(detail.startDate)} · ${cycleStatusLabel(detail.status)} · started by ${detail.createdBy}` : "Loading cycle…"}
        action={<button type="button" className="outline-btn" onClick={onBack}>All cycles</button>}
      />
      {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}
      {detail ? (
        <div className="jr-cycle-table jr-cycle-detail">
          <div className="jr-cycle-row jr-cycle-head jr-cycle-detail-head">
            <span>Role family</span>
            <span>Competency</span>
            <span>Version</span>
            <span>Status</span>
            <span>Round</span>
            <span>Dates</span>
            <span />
          </div>
          {detail.variants.map((row) => (
            <div className="jr-cycle-row jr-cycle-detail-row" key={row.variantVersionId}>
              <div>
                <strong>{row.roleName}</strong>
                <p className="jr-muted-fs">{row.roleCode}</p>
              </div>
              <div>{row.competency}</div>
              <div>v{row.version}</div>
              <div><Status status={row.status} version={row.version} /></div>
              <div>{row.round > 0 ? row.round : "—"}</div>
              <div className="jr-muted-fs">
                {row.effectiveFrom ? `Live ${formatShortDate(row.effectiveFrom)}` : row.scheduledFor ? `Sched. ${formatShortDate(row.scheduledFor)}` : "—"}
              </div>
              <div className="jr-actions">
                <button type="button" className="outline-btn" onClick={() => onOpenVersion(row.variantVersionId)}>View profile</button>
              </div>
            </div>
          ))}
          {detail.variants.length === 0 ? <p className="empty-note">This cycle has no variant versions.</p> : null}
        </div>
      ) : null}
    </>
  );
}

function CycleModal({
  pending,
  onClose,
  onDone,
}: {
  pending: boolean;
  onClose: () => void;
  onDone: (name: string, startDate: string, competencies: string[]) => Promise<void>;
}) {
  const [name, setName] = useState(`FY${new Date().getFullYear() + 1}`);
  const [startDate, setStartDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [comps, setComps] = useState<string[]>([...COMPETENCIES]);
  function toggle(comp: string) {
    setComps((current) => (current.includes(comp) ? current.filter((item) => item !== comp) : [...current, comp]));
  }
  return (
    <div className="ld-backdrop">
      <div className="ld-sheet" role="dialog" aria-modal="true" aria-labelledby="cycle-title">
        <header>
          <h2 id="cycle-title">Start benchmark cycle</h2>
          <button type="button" className="close-x" aria-label="Close" onClick={onClose}>×</button>
        </header>
        <form
          onSubmit={(event) => {
            event.preventDefault();
            if (!name.trim() || comps.length === 0) return;
            void onDone(name.trim(), startDate, comps);
          }}
        >
          <div className="jr-cycle-fields">
            <label>Cycle<input value={name} onChange={(event) => setName(event.target.value)} required /></label>
            <label>Effective from<input type="date" value={startDate} onChange={(event) => setStartDate(event.target.value)} required /></label>
          </div>
          <span className="jr-label">Competencies</span>
          <div className="jr-comp-bar">
            {COMPETENCIES.map((comp) => (
              <button key={comp} type="button" className={`jr-card jr-comp-chk${comps.includes(comp) ? " is-on" : ""}`} onClick={() => toggle(comp)}>
                <span className="jr-box" aria-hidden="true">{comps.includes(comp) ? "✓" : ""}</span>
                {comp}
              </button>
            ))}
          </div>
          <p className="jr-muted-note">Active variants in the selected competencies are cloned into new draft versions. Live versions stay active until you activate replacements.</p>
          <div className="dialog-actions">
            <button type="button" className="outline-btn" onClick={onClose}>Cancel</button>
            <button type="submit" className="fill-btn" disabled={pending || !name.trim() || comps.length === 0}>Create drafts</button>
          </div>
        </form>
      </div>
    </div>
  );
}

function HistoryModal({ label, variantId, onClose }: { label: string; variantId: string; onClose: () => void }) {
  const [items, setItems] = useState<StatusHistoryEntry[]>([]);
  const [problem, setProblem] = useState<string | null>(null);
  useEffect(() => {
    void getVariantStatusHistory(variantId)
      .then((body) => setItems(body.items ?? []))
      .catch((error: unknown) => setProblem(error instanceof Error ? error.message : "History could not be loaded."));
  }, [variantId]);
  return (
    <div className="ld-backdrop">
      <div className="ld-sheet" role="dialog" aria-modal="true" aria-labelledby="history-title">
        <header><h2 id="history-title">Status history</h2><button type="button" className="close-x" aria-label="Close" onClick={onClose}>×</button></header>
        <p>{label}</p>
        {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}
        <ul className="jr-history">
          {items.length === 0 && !problem ? <li className="jr-muted-note">No history is stored yet.</li> : null}
          {items.map((item) => (
            <li key={item.id}>
              <strong>{item.newStatus}</strong>
              {item.oldStatus ? <span> from {item.oldStatus}</span> : null}
              <p>{item.note || "—"} · {item.changedBy}</p>
            </li>
          ))}
        </ul>
      </div>
    </div>
  );
}

function ChangesRequestedPanel({
  role,
  variant,
  open,
  pending,
  onToggle,
  onRefresh,
}: {
  role: Role;
  variant: Variant;
  open: boolean;
  pending: boolean;
  onToggle: () => void;
  onRefresh: () => void;
}) {
  const versionId = versionLineForComments(variant);
  const [comments, setComments] = useState<ReviewComment[]>([]);
  const [problem, setProblem] = useState<string | null>(null);
  const slice = resolveRole(role, variant);
  const report = guard(slice, false);
  const openCount = comments.filter((comment) => comment.status === "open").length;
  useEffect(() => {
    if (!versionId) return;
    void getVariantComments(versionId)
      .then((body) => setComments(body.items ?? []))
      .catch((error: unknown) => setProblem(error instanceof Error ? error.message : "Comments could not be loaded."));
  }, [versionId]);
  async function act(work: () => Promise<void>) {
    setProblem(null);
    try {
      await work();
      onRefresh();
      if (versionId) {
        const body = await getVariantComments(versionId);
        setComments(body.items ?? []);
      }
    } catch (error: unknown) {
      setProblem(error instanceof Error ? error.message : "That comment could not be updated.");
    }
  }
  const canResubmit = openCount === 0 && report.blockers.length === 0 && role.id && variant.id;
  return (
    <div className="jr-cr">
      <header>
        <div>
          <b>Changes requested · {variant.comp} v{variant.version}</b>
          <p className="jr-muted-fs">{openCount} open comment{openCount === 1 ? "" : "s"} · lead: {leadOf(variant.comp)}</p>
        </div>
        <div className="jr-cr-actions">
          {canResubmit ? (
            <button
              type="button"
              className="jr-btn jr-btn-primary"
              disabled={pending}
              onClick={() =>
                void act(async () => {
                  await saveJobRole(role.id!, toWrite(role));
                  await submitJobRole(role.id!, [variant.id!], "Addressed review comments");
                })
              }
            >
              Resubmit for review
            </button>
          ) : null}
          <button type="button" className="jr-link" onClick={onToggle}>{open ? "Hide" : "Show"}</button>
        </div>
      </header>
      {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}
      {open ? (
        <div className="jr-cr-body">
          <div className={`jr-banner jr-banner-inline${report.blockers.length ? " is-bad" : " is-ok"}`}>
            <b>{report.blockers.length ? `Fix ${report.blockers.length} blocker${report.blockers.length === 1 ? "" : "s"} before resubmit` : "Progression and guardrails pass for this variant"}</b>
          </div>
          {comments.length === 0 && !problem ? <p className="jr-muted-note">No open comments.</p> : null}
          {comments.map((comment) => {
            const skillLabel = comment.skillName ?? comment.skillCode ?? "General";
            const levelIndex = comment.level ? LEVELS.findIndex((level) => level.name === comment.level) : -1;
            const isOpen = comment.status === "open";
            return (
              <div key={comment.id} className={`jr-cr-row${isOpen ? "" : " is-done"}`}>
                <div>
                  <b>{skillLabel}</b>
                  <p className="jr-muted-fs">{comment.type}{comment.level ? ` · ${comment.level}` : ""} · {comment.authorId}</p>
                </div>
                <div>
                  {comment.type === "suggest" && comment.suggestedTarget != null && comment.currentTarget != null ? (
                    <p>L{comment.currentTarget} → L{comment.suggestedTarget}</p>
                  ) : null}
                  <p>{comment.text}</p>
                  {isOpen ? (
                    <div className="jr-cr-comment-actions">
                      {comment.type === "suggest" ? (
                        <button type="button" className="jr-btn jr-btn-primary" disabled={pending} onClick={() => void act(() => acceptReviewComment(comment.id))}>Accept suggestion</button>
                      ) : null}
                      <button type="button" className="jr-btn" disabled={pending} onClick={() => void act(() => resolveReviewComment(comment.id))}>Mark resolved</button>
                    </div>
                  ) : (
                    <span className="pill mint">Resolved</span>
                  )}
                </div>
                {levelIndex >= 0 && comment.skillCode ? (
                  <span className="jr-muted-fs">
                    Current target L{baseTarget(slice, comment.skillCode, levelIndex)}
                  </span>
                ) : null}
              </div>
            );
          })}
        </div>
      ) : null}
    </div>
  );
}

function CompareView({
  roles,
  lens,
  sharedOnly,
  onBack,
  onLens,
  onSharedOnly,
}: {
  roles: Role[];
  lens: string;
  sharedOnly: boolean;
  onBack: () => void;
  onLens: (lens: string) => void;
  onSharedOnly: (on: boolean) => void;
}) {
  const resolved = roles.map((role) => {
    const variant = variantForLens(role, lens);
    const note = lens === "Base" ? "Base role" : variant ? `${lens} v${variant.version} · ${statusLabel(variant.status)}` : `Not linked to ${lens}`;
    return { role, view: variant ? resolveRole(role, variant) : lens === "Base" ? role : null, note };
  });
  const shared = new Set<string>();
  const counts: Record<string, number> = {};
  resolved.forEach((entry) => {
    if (!entry.view) return;
    allSkills(entry.view).forEach((item) => {
      counts[item.skill.id] = (counts[item.skill.id] ?? 0) + 1;
    });
  });
  Object.entries(counts).forEach(([id, count]) => {
    if (count > 1) shared.add(id);
  });
  return (
    <div className="jr-compare">
      <PageHead
        eyebrow="Job roles"
        title="Compare roles"
        lede={`Read-only · ${roles.length} role families side by side`}
        action={<button type="button" className="outline-btn" onClick={onBack}>← Back to job roles</button>}
      />
      <div className="jr-filterbar">
        <div className="jr-filter-group" role="group" aria-label="Lens">
          <span>Show</span>
          <div className="jr-comp-filters">
            {["Base", ...COMPETENCIES].map((item) => (
              <button key={item} type="button" className={lens === item ? "is-on" : ""} onClick={() => onLens(item)}>{item === "Base" ? "Base role" : item}</button>
            ))}
          </div>
        </div>
        <button type="button" className={`jr-comp-chk jr-card${sharedOnly ? " is-on" : ""}`} onClick={() => onSharedOnly(!sharedOnly)}>
          {sharedOnly ? "✓ " : ""}Shared skills only
        </button>
      </div>
      <div className="jr-cmp-wrap">
        {resolved.map(({ role, view, note }) => {
          const selected = view ? selectedLevels(view) : [];
          const cols = benchCols(selected);
          const bad = view ? guard(view, false).bad : new Set<string>();
          const skills = view
            ? allSkills(view).filter((item) => !sharedOnly || shared.has(item.skill.id))
            : [];
          return (
            <article key={role.code || role.name} className="jr-card jr-cmp-col">
              <header>
                <b>{role.name}</b>
                <p className="jr-muted-fs">{role.code} · {note}</p>
              </header>
              {!view ? <p className="empty-note">{note}</p> : selected.length === 0 ? <p className="empty-note">No levels selected.</p> : (
                <div className="jr-bench-scroll">
                  <GridHeader selected={selected} cols={cols} />
                  {role.common.length ? <div className="jr-gsec">Common skills</div> : null}
                  {role.common
                    .filter((skill) => !sharedOnly || shared.has(skill.id))
                    .map((skill, index) => (
                      <GridRow key={`c-${skill.id}-${index}`} skill={skill} section="c" selected={selected} cols={cols} bad={bad} readOnly onCycle={() => {}} />
                    ))}
                  {view.tracks.map((track) => (
                    <div key={track.name}>
                      <div className="jr-gsec">{track.name} track</div>
                      {track.skills
                        .filter((skill) => !sharedOnly || shared.has(skill.id))
                        .map((skill, index) => (
                          <GridRow key={`${track.name}-${skill.id}-${index}`} skill={skill} section={`t:${track.name}`} selected={selected} cols={cols} bad={bad} readOnly onCycle={() => {}} />
                        ))}
                    </div>
                  ))}
                  {skills.length === 0 ? <p className="empty-note">No skills match this filter.</p> : null}
                </div>
              )}
            </article>
          );
        })}
      </div>
      <p className="jr-muted-fs jr-shared-key"><span className="jr-shared-dot" aria-hidden="true" /> Skill appears in more than one compared role</p>
    </div>
  );
}
