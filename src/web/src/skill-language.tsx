import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import {
  createSkillLanguageArea,
  createSkillLanguageGroup,
  createSkillLanguageSkill,
  getSkillLanguage,
  importSkillLanguage,
  type SkillLanguageArea,
  type SkillLanguageCatalogue,
  type SkillLanguageGroup,
  type SkillLanguageSkill,
} from "./api";
import { PageHead } from "./frame";
import { useTitle } from "./ui";

const TYPES = ["Technical", "Tool / technology", "Methodology", "Behavioural"] as const;
const PAGE_SIZE = 50;
const OPEN_AREA = "Cloud platforms & infrastructure";

type Kind = "area" | "group" | "skill";
type FormState = {
  kind: Kind;
  areaId: string;
  groupId: string;
  newGroup: string;
  name: string;
  description: string;
  aliases: string;
  type: string;
  definition: string;
};

type PlacedSkill = { skill: SkillLanguageSkill; area: SkillLanguageArea; group: SkillLanguageGroup };

function blankForm(kind: Kind, areaId = "", groupId = ""): FormState {
  return { kind, areaId, groupId, newGroup: "", name: "", description: "", aliases: "", type: "Technical", definition: "" };
}

function fold(value: string) {
  return value.trim().toLowerCase();
}

function groupKey(areaId: string, groupId: string) {
  return `${areaId}\n${groupId}`;
}

function aliasText(skill: SkillLanguageSkill) {
  return skill.aliases.join("; ");
}

function typePill(type: string) {
  if (type === "Technical") return "pill mint";
  if (type === "Methodology") return "pill amber";
  return "pill grey";
}

function countLabel(count: number, singular: string, plural = `${singular}s`) {
  return `${count} ${count === 1 ? singular : plural}`;
}

type FilterChoice = { value: string; label: string; section?: string; mark?: string };

function FilterMenu({
  label,
  value,
  emptyLabel,
  choices,
  searchable,
  wide,
  onChange,
}: {
  label: string;
  value: string;
  emptyLabel: string;
  choices: FilterChoice[];
  searchable?: boolean;
  wide?: boolean;
  onChange: (value: string) => void;
}) {
  const [open, setOpen] = useState(false);
  const [find, setFind] = useState("");
  const root = useRef<HTMLDivElement>(null);
  const current = choices.find((choice) => choice.value === value);
  const needle = fold(find);
  const shown = choices.filter((choice) => !needle || fold(`${choice.section ?? ""} ${choice.label}`).includes(needle));
  const sections: { name: string; items: FilterChoice[] }[] = [];
  for (const choice of shown) {
    const name = choice.section ?? "";
    const last = sections.at(-1);
    if (last && last.name === name) last.items.push(choice);
    else sections.push({ name, items: [choice] });
  }
  useEffect(() => {
    if (!open) return;
    function onPointer(event: PointerEvent) {
      if (!root.current?.contains(event.target as Node)) setOpen(false);
    }
    function onKey(event: KeyboardEvent) {
      if (event.key === "Escape") setOpen(false);
    }
    document.addEventListener("pointerdown", onPointer);
    document.addEventListener("keydown", onKey);
    return () => {
      document.removeEventListener("pointerdown", onPointer);
      document.removeEventListener("keydown", onKey);
    };
  }, [open]);

  function choose(next: string) {
    onChange(next);
    setOpen(false);
    setFind("");
  }

  return (
    <div className={`lang-filter${value ? " is-set" : ""}${wide ? " is-wide" : ""}`} ref={root}>
      <button type="button" className="lang-filter-btn" aria-haspopup="listbox" aria-expanded={open} aria-label={label} onClick={() => { setOpen((currentOpen) => !currentOpen); setFind(""); }}>
        <span>{current?.label ?? emptyLabel}</span>
        <svg className={open ? "lang-caret is-open" : "lang-caret"} width="14" height="14" viewBox="0 0 14 14" aria-hidden="true">
          <path d="M3.2 5.2 7 9l3.8-3.8" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" />
        </svg>
      </button>
      {open ? (
        <div className="lang-filter-menu" role="listbox" aria-label={label}>
          {searchable ? (
            <input className="lang-filter-find" type="search" value={find} autoFocus placeholder={`Find a ${label.toLowerCase()}`} aria-label={`Find a ${label.toLowerCase()}`} onChange={(event) => setFind(event.target.value)} />
          ) : null}
          <button type="button" role="option" aria-selected={!value} className={value ? "lang-filter-option" : "lang-filter-option is-on"} onClick={() => choose("")}>{emptyLabel}</button>
          {shown.length === 0 ? <p className="lang-filter-empty">No matches.</p> : null}
          {sections.map((section) => (
            <div key={section.name || "choices"}>
              {section.name ? <p className="lang-filter-section">{section.name}</p> : null}
              {section.items.map((choice) => (
                <button key={choice.value} type="button" role="option" aria-selected={choice.value === value} className={choice.value === value ? "lang-filter-option is-on" : "lang-filter-option"} onClick={() => choose(choice.value)}>
                  {choice.mark ? <i className={`lang-filter-dot ${choice.mark}`} aria-hidden="true" /> : null}
                  <span>{choice.label}</span>
                </button>
              ))}
            </div>
          ))}
        </div>
      ) : null}
    </div>
  );
}

function Chevron({ open }: { open: boolean }) {
  return (
    <svg className={open ? "lang-chevron is-open" : "lang-chevron"} width="14" height="14" viewBox="0 0 14 14" aria-hidden="true">
      <path d="M5 3.2 9 7 5 10.8" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  );
}

function nextCode(area: SkillLanguageArea) {
  let max = 0;
  for (const group of area.groups) {
    for (const skill of group.skills) {
      const number = Number.parseInt(skill.code.split("-")[1] ?? "0", 10);
      if (number > max) max = number;
    }
  }
  return `${area.code}-${String(max + 1).padStart(3, "0")}`;
}

function placed(catalogue: SkillLanguageCatalogue | null): PlacedSkill[] {
  const rows: PlacedSkill[] = [];
  for (const area of catalogue?.areas ?? []) {
    for (const group of area.groups) {
      for (const skill of group.skills) rows.push({ skill, area, group });
    }
  }
  return rows;
}

function csvCell(value: string) {
  return /[",\r\n]/.test(value) ? `"${value.replaceAll('"', '""')}"` : value;
}

function toCsv(catalogue: SkillLanguageCatalogue) {
  const rows = [["area", "skill_group", "skill", "id", "aliases", "type", "definition"]];
  for (const area of catalogue.areas) {
    if (area.groups.length === 0) rows.push([area.name, "", "", "", "", "", ""]);
    for (const group of area.groups) {
      if (group.skills.length === 0) rows.push([area.name, group.name, "", "", "", "", ""]);
      for (const skill of group.skills) {
        rows.push([area.name, group.name, skill.name, skill.code, aliasText(skill), skill.type, skill.definition]);
      }
    }
  }
  return `\uFEFF${rows.map((row) => row.map(csvCell).join(",")).join("\r\n")}\r\n`;
}

function toTree(catalogue: SkillLanguageCatalogue) {
  return {
    taxonomy: catalogue.areas.map((area) => ({
      area: area.name,
      ...(area.description ? { description: area.description } : {}),
      skill_groups: area.groups.map((group) => ({
        skill_group: group.name,
        ...(group.description ? { description: group.description } : {}),
        skills: group.skills.map((skill) => ({
          id: skill.code,
          skill: skill.name,
          type: skill.type,
          aliases: skill.aliases,
          definition: skill.definition,
          competencies: skill.competencies.map((item) => item.name),
          primary_competency: skill.competencies.find((item) => item.primary)?.name ?? "",
          ...(skill.v4Code ? { v4_id: skill.v4Code } : {}),
        })),
      })),
    })),
  };
}

function download(name: string, mime: string, text: string) {
  const url = URL.createObjectURL(new Blob([text], { type: mime }));
  const link = document.createElement("a");
  link.href = url;
  link.download = name;
  document.body.append(link);
  link.click();
  setTimeout(() => {
    URL.revokeObjectURL(url);
    link.remove();
  }, 500);
}

export function TaxonomyPage() {
  const [catalogue, setCatalogue] = useState<SkillLanguageCatalogue | null>(null);
  const [query, setQuery] = useState("");
  const [areaId, setAreaId] = useState("");
  const [groupId, setGroupId] = useState("");
  const [skillType, setSkillType] = useState("");
  const [view, setView] = useState<"tree" | "table">("tree");
  const [page, setPage] = useState(0);
  const [openAreas, setOpenAreas] = useState<Set<string>>(() => new Set());
  const [openGroups, setOpenGroups] = useState<Set<string>>(() => new Set());
  const [selected, setSelected] = useState("");
  const [highlight, setHighlight] = useState("");
  const [problem, setProblem] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  const [modal, setModal] = useState<null | "add" | "import">(null);
  const [form, setForm] = useState<FormState>(() => blankForm("skill"));
  const [tried, setTried] = useState(false);
  const [importNote, setImportNote] = useState("");
  const [toast, setToast] = useState("");
  useTitle("Skill taxonomy");

  const load = useCallback(async () => {
    const next = await getSkillLanguage();
    setCatalogue(next);
    setProblem(null);
    setOpenAreas((current) => {
      if (current.size > 0) return current;
      const area = next.areas.find((item) => item.name === OPEN_AREA) ?? next.areas[0];
      return area ? new Set([area.areaId]) : new Set();
    });
    setOpenGroups((current) => {
      if (current.size > 0) return current;
      const area = next.areas.find((item) => item.name === OPEN_AREA) ?? next.areas[0];
      const group = area?.groups[0];
      return area && group ? new Set([groupKey(area.areaId, group.groupId)]) : new Set();
    });
    return next;
  }, []);

  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The taxonomy could not be loaded."));
  }, [load]);

  useEffect(() => {
    if (!toast) return;
    const timer = window.setTimeout(() => setToast(""), 3200);
    return () => window.clearTimeout(timer);
  }, [toast]);

  const areas = catalogue?.areas ?? [];
  const rows = useMemo(() => placed(catalogue), [catalogue]);
  const needle = fold(query);
  const narrowed = Boolean(needle || areaId || groupId || skillType);
  const groupChoices = useMemo(() => {
    const source = areaId ? areas.filter((area) => area.areaId === areaId) : areas;
    return source.flatMap((area) => area.groups.map((group) => ({ value: group.groupId, label: group.name, section: areaId ? undefined : area.name })));
  }, [areas, areaId]);
  const visible = useMemo(() => {
    return areas.flatMap((area) => {
      if (areaId && area.areaId !== areaId) return [];
      const groups = area.groups.flatMap((group) => {
        if (groupId && group.groupId !== groupId) return [];
        const skills = group.skills.filter((skill) => {
          if (skillType && skill.type !== skillType) return false;
          if (!needle) return true;
          return `${skill.code} ${skill.name} ${aliasText(skill)} ${group.name} ${area.name}`.toLowerCase().includes(needle);
        });
        return skills.length > 0 ? [{ ...group, skills }] : [];
      });
      return groups.length > 0 ? [{ ...area, groups }] : [];
    });
  }, [areas, areaId, groupId, needle, skillType]);
  const flat = useMemo(() => {
    const ids = new Set(visible.flatMap((area) => area.groups.flatMap((group) => group.skills.map((skill) => skill.skillId))));
    return rows.filter((row) => ids.has(row.skill.skillId));
  }, [rows, visible]);
  const pages = Math.max(1, Math.ceil(flat.length / PAGE_SIZE));
  const safePage = Math.min(page, pages - 1);
  const pageRows = flat.slice(safePage * PAGE_SIZE, safePage * PAGE_SIZE + PAGE_SIZE);
  const current = rows.find((row) => row.skill.skillId === selected) ?? null;
  const groupCount = areas.reduce((total, area) => total + area.groups.length, 0);
  const skillCount = rows.length;
  const matchGroups = visible.reduce((total, area) => total + area.groups.length, 0);
  const formArea = areas.find((area) => area.areaId === form.areaId) ?? null;

  function show(message: string) {
    setToast(message);
  }

  function openAdd(kind: Kind, areaId = "", groupId = "") {
    setForm(blankForm(kind, areaId, groupId));
    setTried(false);
    setModal("add");
  }

  function reveal(areaId: string, groupId?: string) {
    setOpenAreas((current) => new Set(current).add(areaId));
    if (groupId) setOpenGroups((current) => new Set(current).add(groupKey(areaId, groupId)));
    setQuery("");
    setAreaId("");
    setGroupId("");
    setSkillType("");
    setPage(0);
  }

  async function submit() {
    setTried(true);
    if (errors.length > 0 || duplicate) return;
    setPending(true);
    try {
      if (form.kind === "area") {
        const created = await createSkillLanguageArea({ name: form.name.trim(), description: form.description.trim() });
        await load();
        reveal(created.areaId);
        setHighlight(`area:${created.areaId}`);
        show(`Technology area added: ${created.name}`);
      } else if (form.kind === "group") {
        const created = await createSkillLanguageGroup({ areaId: form.areaId, name: form.name.trim(), description: form.description.trim() });
        await load();
        reveal(form.areaId, created.groupId);
        setHighlight(`group:${created.groupId}`);
        show(`Skill group added: ${created.name}`);
      } else {
        const created = await createSkillLanguageSkill({
          areaId: form.areaId,
          groupId: form.groupId === "__new__" ? null : form.groupId,
          newGroupName: form.groupId === "__new__" ? form.newGroup.trim() : undefined,
          name: form.name.trim(),
          type: form.type,
          definition: form.definition.trim(),
          aliases: form.aliases.split(",").map((item) => item.trim()).filter(Boolean),
        });
        const next = await load();
        const place = placed(next).find((row) => row.skill.skillId === created.skillId);
        if (place) reveal(place.area.areaId, place.group.groupId);
        setSelected(created.skillId);
        setHighlight(`skill:${created.skillId}`);
        show(`Skill added: ${created.name} (${created.code})`);
      }
      setModal(null);
    } catch (error: unknown) {
      setProblem(error instanceof Error ? error.message : "That addition was not saved.");
    } finally {
      setPending(false);
    }
  }

  const errors = useMemo(() => {
    const missing: string[] = [];
    if (!form.name.trim()) missing.push("name");
    if (form.kind !== "area" && !form.areaId) missing.push("area");
    if (form.kind === "skill" && !form.groupId) missing.push("group");
    if (form.kind === "skill" && form.groupId === "__new__" && !form.newGroup.trim()) missing.push("new group");
    if (form.kind === "skill" && !form.definition.trim()) missing.push("definition");
    return missing;
  }, [form]);

  const duplicate = useMemo(() => {
    const name = fold(form.name);
    if (!name) return "";
    if (form.kind === "area" && areas.some((area) => fold(area.name) === name)) return "A technology area with this name already exists.";
    if (form.kind === "group" && formArea?.groups.some((group) => fold(group.name) === name)) return "A skill group in this area with this name already exists.";
    if (form.kind === "skill") {
      const groupName = form.groupId === "__new__" ? fold(form.newGroup) : fold(formArea?.groups.find((group) => group.groupId === form.groupId)?.name ?? "");
      const group = formArea?.groups.find((item) => fold(item.name) === groupName);
      if (group?.skills.some((skill) => fold(skill.name) === name)) return "A skill with this name already exists in this group.";
    }
    return "";
  }, [areas, form, formArea]);

  const similar = useMemo(() => {
    const name = fold(form.name);
    if (name.length < 2) return [];
    const found: { level: string; name: string; where: string }[] = [];
    const seen = new Set<string>();
    function test(level: string, label: string, where: string) {
      const folded = fold(label);
      const hit = folded.includes(name) || (name.length >= 4 && name.includes(folded) && folded.length >= 3);
      const key = `${level}|${folded}|${where}`;
      if (!hit || seen.has(key)) return;
      seen.add(key);
      found.push({ level, name: label, where });
    }
    for (const area of areas) {
      test("technology area", area.name, "");
      for (const group of area.groups) {
        test("skill group", group.name, area.name);
        for (const skill of group.skills) {
          test("skill", skill.name, `${area.name} › ${group.name}`);
          for (const alias of skill.aliases) test("alias", alias, skill.name);
        }
      }
    }
    found.sort((left, right) => Number(fold(right.name) === name) - Number(fold(left.name) === name));
    return found.slice(0, 5);
  }, [areas, form.name]);

  const exactSimilar = similar.some((item) => fold(item.name) === fold(form.name));

  return (
    <section data-screen="taxonomy">
      <PageHead
        eyebrow="Shared skill language"
        title="Skill taxonomy"
        lede="Create each skill once, under its technology area and skill group."
        action={(
          <div className="lang-actions">
            <button type="button" className="outline-btn" onClick={() => { setImportNote(""); setModal("import"); }}>Import / export</button>
            <button type="button" className="fill-btn" onClick={() => openAdd("skill")}>+ Add</button>
          </div>
        )}
      />
      {problem ? <p className="gate-alert" role="alert">{problem} <button type="button" className="team-retry" onClick={() => void load()}>Try again</button></p> : null}
      <div className="stat-row cols-3">
        <div><span className="kicker">Technology areas</span><strong>{areas.length}</strong></div>
        <div><span className="kicker">Skill groups</span><strong>{groupCount}</strong></div>
        <div><span className="kicker">Skills</span><strong>{skillCount.toLocaleString("en-IN")}</strong></div>
      </div>
      <div className="lang-bar">
        <input
          className="lang-search"
          type="search"
          value={query}
          aria-label="Search taxonomy"
          placeholder='Search skill, alias, ID or group… try "Lambda", "BigQuery" or "Airflow"'
          onChange={(event) => { setQuery(event.target.value); setPage(0); }}
        />
        <div className="lang-views" role="group" aria-label="View">
          <button type="button" className={view === "tree" ? "is-on" : undefined} onClick={() => setView("tree")}>Tree view</button>
          <button type="button" className={view === "table" ? "is-on" : undefined} onClick={() => setView("table")}>Table view</button>
        </div>
      </div>
      <div className="lang-filters">
        <FilterMenu label="Technology area" value={areaId} emptyLabel="All technology areas" searchable choices={areas.map((area) => ({ value: area.areaId, label: area.name }))} onChange={(next) => { setAreaId(next); setGroupId(""); setPage(0); }} />
        <FilterMenu label="Skill group" value={groupId} emptyLabel="All skill groups" searchable wide choices={groupChoices} onChange={(next) => { setGroupId(next); setPage(0); }} />
        <FilterMenu label="Skill type" value={skillType} emptyLabel="All skill types" choices={TYPES.map((type) => ({ value: type, label: type, mark: typePill(type).replace("pill ", "") }))} onChange={(next) => { setSkillType(next); setPage(0); }} />
        {narrowed ? <button type="button" className="text-link" onClick={() => { setQuery(""); setAreaId(""); setGroupId(""); setSkillType(""); setPage(0); }}>Clear</button> : null}
      </div>
      <p className="lang-match">{narrowed ? `${flat.length} ${flat.length === 1 ? "skill" : "skills"} in ${matchGroups} ${matchGroups === 1 ? "skill group" : "skill groups"}${needle ? ` matching “${query.trim()}”` : ""}` : ""}</p>
      <div className="lang-cols">
        <div className="lang-panel">
          {view === "tree" ? (
            <>
              <div className="lang-panel-head">
                <span>{narrowed ? "Matching skills" : "Skill tree"}</span>
                {narrowed ? null : (
                  <span className="lang-actions">
                    <button type="button" className="outline-btn" onClick={() => {
                      setOpenAreas(new Set(areas.map((area) => area.areaId)));
                      setOpenGroups(new Set(areas.flatMap((area) => area.groups.map((group) => groupKey(area.areaId, group.groupId)))));
                    }}>Expand all</button>
                    <button type="button" className="outline-btn" onClick={() => { setOpenAreas(new Set()); setOpenGroups(new Set()); }}>Collapse all</button>
                  </span>
                )}
              </div>
              <div className="lang-scroll">
                {catalogue && visible.length === 0 ? <p className="empty-note">No skills match these filters.</p> : null}
                {visible.map((area) => {
                  const open = narrowed || openAreas.has(area.areaId);
                  const count = area.groups.reduce((total, group) => total + group.skills.length, 0);
                  return (
                    <div className="lang-branch" key={area.areaId}>
                      <div className={highlight === `area:${area.areaId}` ? "lang-area is-on" : "lang-area"}>
                        <button type="button" className="lang-toggle" aria-expanded={open} onClick={() => setOpenAreas((current) => {
                          const next = new Set(current);
                          if (next.has(area.areaId)) next.delete(area.areaId);
                          else next.add(area.areaId);
                          return next;
                        })}>
                          <Chevron open={open} />
                          <strong>{area.name}</strong>
                        </button>
                        <span className="lang-count">{countLabel(area.groups.length, "group")} · {countLabel(count, "skill")}</span>
                        <button type="button" className="lang-plus" aria-label={`Add skill group to ${area.name}`} onClick={() => openAdd("group", area.areaId)}>+</button>
                      </div>
                      {open ? (
                        <div className="lang-nest">
                          {area.description ? <p className="lang-desc">{area.description}</p> : null}
                          {area.groups.length === 0 ? <p className="empty-note">No skill groups yet. Use + to add one.</p> : null}
                          {area.groups.map((group) => {
                            const groupOpen = narrowed || openGroups.has(groupKey(area.areaId, group.groupId));
                            return (
                              <div key={group.groupId}>
                                <div className={highlight === `group:${group.groupId}` ? "lang-group is-on" : "lang-group"}>
                                  <button type="button" className="lang-toggle" aria-expanded={groupOpen} onClick={() => setOpenGroups((current) => {
                                    const key = groupKey(area.areaId, group.groupId);
                                    const next = new Set(current);
                                    if (next.has(key)) next.delete(key);
                                    else next.add(key);
                                    return next;
                                  })}>
                                    <Chevron open={groupOpen} />
                                    <strong>{group.name}</strong>
                                  </button>
                                  <span className="lang-count">{countLabel(group.skills.length, "skill")}</span>
                                  <button type="button" className="lang-plus" aria-label={`Add skill to ${group.name}`} onClick={() => openAdd("skill", area.areaId, group.groupId)}>+</button>
                                </div>
                                {groupOpen ? (
                                  <div className="lang-skills">
                                    {group.skills.length === 0 ? <p className="empty-note">No skills yet. Use + to add one.</p> : null}
                                    {group.skills.map((skill) => (
                                      <button key={skill.skillId} type="button" className={selected === skill.skillId || highlight === `skill:${skill.skillId}` ? "lang-skill is-on" : "lang-skill"} onClick={() => setSelected(skill.skillId)}>
                                        <span className="lang-skill-main"><strong>{skill.name}</strong><span className="code-chip">{skill.code}</span></span>
                                        <em className={typePill(skill.type)}>{skill.type}</em>
                                      </button>
                                    ))}
                                  </div>
                                ) : null}
                              </div>
                            );
                          })}
                        </div>
                      ) : null}
                    </div>
                  );
                })}
              </div>
            </>
          ) : (
            <>
              <div className="lang-table" role="table">
                <div className="lang-grid-scroll">
                <div className="lang-grid lang-grid-head" role="row">
                  <span>Technology area</span><span>Skill group</span><span>Skill</span><span>Type</span>
                </div>
                  {pageRows.map((row, index) => {
                    const previous = pageRows[index - 1];
                    const sameArea = previous?.area.areaId === row.area.areaId;
                    return (
                      <button key={row.skill.skillId} type="button" role="row" className={`lang-grid lang-row${selected === row.skill.skillId ? " is-on" : ""}${index > 0 && !sameArea ? " is-break" : ""}`} onClick={() => setSelected(row.skill.skillId)}>
                        <span className="lang-cell" title={row.area.name}>{row.area.name}</span>
                        <span className="lang-cell" title={row.group.name}>{row.group.name}</span>
                        <span className="lang-skill-cell">
                          <strong>{row.skill.name}</strong>
                          <small><span className="code-chip">{row.skill.code}</span>{row.skill.aliases.length > 0 ? aliasText(row.skill) : ""}</small>
                        </span>
                        <span><em className={typePill(row.skill.type)}>{row.skill.type}</em></span>
                      </button>
                    );
                  })}
                  {catalogue && pageRows.length === 0 ? <p className="empty-note">No skills match these filters.</p> : null}
                </div>
              </div>
              <div className="lang-pager">
                <span>{flat.length === 0 ? "0 skills" : `${safePage * PAGE_SIZE + 1}–${Math.min(flat.length, safePage * PAGE_SIZE + PAGE_SIZE)} of ${flat.length} skills`}</span>
                <span className="lang-actions">
                  <button type="button" className="outline-btn" disabled={safePage === 0} onClick={() => setPage(Math.max(0, safePage - 1))}>‹ Prev</button>
                  <span>Page {safePage + 1} of {pages}</span>
                  <button type="button" className="outline-btn" disabled={safePage >= pages - 1} onClick={() => setPage(safePage + 1)}>Next ›</button>
                </span>
              </div>
            </>
          )}
        </div>
        {current ? (
          <aside className="lang-drawer">
            <div className="lang-drawer-head">
              <h2>{current.skill.name}</h2>
              <button type="button" className="text-link" onClick={() => setSelected("")}>Close</button>
            </div>
            <div className="pill-row">
              <span className="pill grey">{current.skill.code}</span>
              <span className="pill mint">{current.skill.type}</span>
              {current.skill.competencies.map((item) => (
                <span key={item.name} className={item.primary ? "pill mint" : "pill grey"}>{item.primary ? `${item.name} · primary` : item.name}</span>
              ))}
            </div>
            <p className="lang-path">{current.area.name} › {current.group.name}</p>
            <p className="section-kicker">Definition</p>
            <p>{current.skill.definition || "No definition yet."}</p>
            {current.skill.aliases.length > 0 ? (
              <>
                <p className="section-kicker">Also known as</p>
                <p>{current.skill.aliases.join(" · ")}</p>
              </>
            ) : null}
          </aside>
        ) : null}
      </div>
      {modal === "add" ? (
        <div className="ld-backdrop" onMouseDown={(event) => { if (event.target === event.currentTarget) setModal(null); }}>
          <section className="ld-sheet" role="dialog" aria-modal="true" aria-labelledby="skill-language-add-title">
            <header>
              <div>
                <p>Skill taxonomy</p>
                <h2 id="skill-language-add-title">Add to taxonomy</h2>
              </div>
              <button type="button" className="close-x" aria-label="Close" onClick={() => setModal(null)}>×</button>
            </header>
            <div className="lang-kinds" role="radiogroup" aria-label="What do you want to add?">
              {(["area", "group", "skill"] as const).map((kind) => (
                <button key={kind} type="button" role="radio" aria-checked={form.kind === kind} className={form.kind === kind ? "is-on" : undefined} onClick={() => { setForm((current) => ({ ...current, kind })); setTried(false); }}>
                  {kind === "area" ? "Technology area" : kind === "group" ? "Skill group" : "Skill"}
                </button>
              ))}
            </div>
            {form.kind !== "area" ? (
              <label>Technology area
                <select value={form.areaId} onChange={(event) => setForm((current) => ({ ...current, areaId: event.target.value, groupId: "" }))}>
                  <option value="">Select a technology area…</option>
                  {areas.map((area) => <option key={area.areaId} value={area.areaId}>{area.name}</option>)}
                </select>
                {tried && errors.includes("area") ? <span className="lang-err">Required</span> : null}
              </label>
            ) : null}
            {form.kind === "skill" ? (
              <label>Skill group
                <select value={form.groupId} disabled={!form.areaId} onChange={(event) => setForm((current) => ({ ...current, groupId: event.target.value }))}>
                  <option value="">{form.areaId ? "Select a skill group…" : "Choose a technology area first"}</option>
                  {(formArea?.groups ?? []).map((group) => <option key={group.groupId} value={group.groupId}>{group.name}</option>)}
                  {form.areaId ? <option value="__new__">+ New group…</option> : null}
                </select>
                {tried && errors.includes("group") ? <span className="lang-err">Required</span> : null}
                {form.groupId === "__new__" ? (
                  <>
                    <span className="lang-field-label">New skill group name</span>
                    <input value={form.newGroup} onChange={(event) => setForm((current) => ({ ...current, newGroup: event.target.value }))} />
                    {tried && errors.includes("new group") ? <span className="lang-err">Required</span> : null}
                  </>
                ) : null}
              </label>
            ) : null}
            <label>{form.kind === "area" ? "Technology area name" : form.kind === "group" ? "Skill group name" : "Skill name"}
              <input value={form.name} onChange={(event) => setForm((current) => ({ ...current, name: event.target.value }))} onKeyDown={(event) => { if (event.key === "Enter") { event.preventDefault(); void submit(); } }} />
              {tried && errors.includes("name") ? <span className="lang-err">Required</span> : null}
              {similar.length > 0 ? (
                <span className={exactSimilar ? "lang-similar is-dup" : "lang-similar"}>
                  <strong>{exactSimilar ? "Already exists. Similar existing:" : "Similar existing:"}</strong>
                  {similar.map((item) => <span key={`${item.level}-${item.name}-${item.where}`}>{item.name} <em>({item.level}{item.where ? ` · ${item.where}` : ""})</em></span>)}
                </span>
              ) : null}
              {tried && duplicate ? <span className="lang-err">{duplicate}</span> : null}
            </label>
            {form.kind === "skill" ? (
              <>
                <label>Aliases
                  <input value={form.aliases} placeholder="Separate with commas, e.g. AWS Lambda, serverless functions" onChange={(event) => setForm((current) => ({ ...current, aliases: event.target.value }))} />
                </label>
                <label>Type
                  <select value={form.type} onChange={(event) => setForm((current) => ({ ...current, type: event.target.value }))}>
                    {TYPES.map((type) => <option key={type} value={type}>{type}</option>)}
                  </select>
                </label>
                <label>Definition
                  <textarea rows={3} value={form.definition} placeholder="One line describing what someone with this skill can do" onChange={(event) => setForm((current) => ({ ...current, definition: event.target.value }))} />
                  {tried && errors.includes("definition") ? <span className="lang-err">Required</span> : null}
                </label>
                <p className="ld-note"><strong>ID:</strong> {formArea ? nextCode(formArea) : "Select a technology area to preview the ID"}</p>
              </>
            ) : (
              <label>Description
                <textarea rows={3} value={form.description} onChange={(event) => setForm((current) => ({ ...current, description: event.target.value }))} />
              </label>
            )}
            <div className="dialog-actions">
              <button type="button" className="outline-btn" onClick={() => setModal(null)}>Cancel</button>
              <button type="button" className="fill-btn" disabled={pending} onClick={() => void submit()}>
                Add {form.kind === "area" ? "technology area" : form.kind === "group" ? "skill group" : "skill"}
              </button>
            </div>
          </section>
        </div>
      ) : null}
      {modal === "import" && catalogue ? (
        <div className="ld-backdrop" onMouseDown={(event) => { if (event.target === event.currentTarget) setModal(null); }}>
          <section className="ld-sheet" role="dialog" aria-modal="true" aria-labelledby="skill-language-import-title">
            <header>
              <div>
                <p>Skill taxonomy</p>
                <h2 id="skill-language-import-title">Import / export</h2>
              </div>
              <button type="button" className="close-x" aria-label="Close" onClick={() => setModal(null)}>×</button>
            </header>
            <p className="ld-note">Download the taxonomy as it is stored now ({areas.length} areas, {skillCount} skills).</p>
            <div className="lang-actions">
              <button type="button" className="fill-btn" onClick={() => { download(`skillhorizon-taxonomy-${stamp()}.json`, "application/json", JSON.stringify(toTree(catalogue), null, 2)); show("Downloaded JSON"); }}>Download JSON</button>
              <button type="button" className="outline-btn" onClick={() => { download(`skillhorizon-taxonomy-${stamp()}.csv`, "text/csv;charset=utf-8", toCsv(catalogue)); show("Downloaded CSV"); }}>Download CSV</button>
            </div>
            <p className="ld-note">Choose a .json or .csv file. New items are saved. A skill that already exists in its group is left as it is.</p>
            <label>Import file
              <input type="file" accept=".json,.csv,application/json,text/csv" onChange={(event) => {
                const file = event.target.files?.[0];
                event.target.value = "";
                if (!file) return;
                const reader = new FileReader();
                reader.onload = () => {
                  const text = String(reader.result ?? "");
                  const format = /\.csv$/i.test(file.name) ? "csv" : "json";
                  setPending(true);
                  void importSkillLanguage({ format, text })
                    .then(async (result) => {
                      if (result.skills === 0 && result.groups === 0 && result.areas === 0) {
                        setImportNote(result.skipped > 0 ? `Nothing new to import (${result.skipped} skills already exist).` : "Nothing new to import.");
                        return;
                      }
                      await load();
                      const note = `Imported ${result.skills} skills, ${result.groups} new groups, ${result.areas} new areas${result.skipped ? `; skipped ${result.skipped} that already exist` : ""}.`;
                      setImportNote(note);
                      show(`Imported ${result.skills} skills`);
                    })
                    .catch((error: unknown) => setImportNote(error instanceof Error ? error.message : "Import failed."))
                    .finally(() => setPending(false));
                };
                reader.readAsText(file);
              }} />
            </label>
            {importNote ? <p className="ld-note" role="status">{importNote}</p> : null}
            <div className="dialog-actions">
              <button type="button" className="outline-btn" onClick={() => setModal(null)}>Close</button>
            </div>
          </section>
        </div>
      ) : null}
      {toast ? <p className="lang-toast" role="status">{toast}</p> : null}
    </section>
  );
}

function stamp() {
  return new Date().toISOString().slice(0, 10);
}
