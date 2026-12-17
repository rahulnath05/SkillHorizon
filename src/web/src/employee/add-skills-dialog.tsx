import { useEffect, useMemo, useRef, useState } from "react";
import { getSkillCatalog, saveDeclaredSkill, type SkillCatalogEntry } from "../api";

export function AddSkillsDialog({
  open,
  onClose,
  onAdded,
}: {
  open: boolean;
  onClose: () => void;
  onAdded: () => void;
}) {
  const dialogRef = useRef<HTMLDialogElement>(null);
  const [catalog, setCatalog] = useState<SkillCatalogEntry[]>([]);
  const [query, setQuery] = useState("");
  const [picked, setPicked] = useState<Set<string>>(new Set());
  const [busy, setBusy] = useState(false);
  const [problem, setProblem] = useState<string | null>(null);

  useEffect(() => {
    if (!open) return;
    let live = true;
    setProblem(null);
    void getSkillCatalog()
      .then((payload) => {
        if (live) setCatalog(payload.skills);
      })
      .catch((error: unknown) => {
        if (live) setProblem(error instanceof Error ? error.message : "The catalogue could not be loaded.");
      });
    return () => {
      live = false;
    };
  }, [open]);

  useEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) return;
    if (open) {
      if (!dialog.open) dialog.showModal();
    } else if (dialog.open) {
      dialog.close();
    }
  }, [open]);

  const tree = useMemo(() => {
    const q = query.trim().toLowerCase();
    const filtered = q
      ? catalog.filter(
          (row) =>
            row.skillName.toLowerCase().includes(q)
            || row.skillCode.toLowerCase().includes(q)
            || row.groupName.toLowerCase().includes(q)
            || row.areaName.toLowerCase().includes(q),
        )
      : catalog;
  const areas = new Map<string, Map<string, SkillCatalogEntry[]>>();
    for (const row of filtered) {
      const groups = areas.get(row.areaName) ?? new Map();
      const list = groups.get(row.groupName) ?? [];
      list.push(row);
      groups.set(row.groupName, list);
      areas.set(row.areaName, groups);
    }
    return areas;
  }, [catalog, query]);

  function toggle(code: string, disabled: boolean) {
    if (disabled) return;
    setPicked((prev) => {
      const next = new Set(prev);
      if (next.has(code)) next.delete(code);
      else next.add(code);
      return next;
    });
  }

  async function submit() {
    if (picked.size === 0) return;
    setBusy(true);
    setProblem(null);
    try {
      for (const code of picked) {
        await saveDeclaredSkill({ skillCode: code, proficiencyRank: 1 });
      }
      setPicked(new Set());
      setQuery("");
      onAdded();
      onClose();
    } catch (error: unknown) {
      setProblem(error instanceof Error ? error.message : "Skills could not be added.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <dialog ref={dialogRef} className="emp-add-skills-dialog" onClose={onClose}>
      <div className="emp-add-skills-head">
        <h2>Add skills</h2>
        <p>Search the catalogue and tick skills to add to your record.</p>
        <input
          type="search"
          className="emp-add-skills-search"
          placeholder="Search by name or code…"
          value={query}
          onChange={(event) => setQuery(event.target.value)}
        />
      </div>
      <div className="emp-add-skills-tree" role="tree">
        {[...tree.entries()].map(([area, groups]) => (
          <div key={area} className="emp-add-area">
            <div className="emp-add-area-name">{area}</div>
            {[...groups.entries()].map(([group, skills]) => (
              <div key={group} className="emp-add-group">
                <div className="emp-add-group-name">{group}</div>
                <ul>
                  {skills.map((skill) => {
                    const disabled = skill.alreadyAdded;
                    const on = picked.has(skill.skillCode);
                    return (
                      <li key={skill.skillCode}>
                        <label className={disabled ? "is-disabled" : ""}>
                          <input
                            type="checkbox"
                            checked={disabled || on}
                            disabled={disabled || busy}
                            onChange={() => toggle(skill.skillCode, disabled)}
                          />
                          <span>
                            {skill.skillName}
                            <small>{skill.skillCode}</small>
                          </span>
                          {disabled ? <em>Already added</em> : null}
                        </label>
                      </li>
                    );
                  })}
                </ul>
              </div>
            ))}
          </div>
        ))}
      </div>
      {problem ? (
        <p className="emp-role-alert" role="alert">
          {problem}
        </p>
      ) : null}
      <div className="emp-add-skills-actions">
        <button type="button" className="employee-screen-btn-primary" disabled={busy || picked.size === 0} onClick={() => void submit()}>
          Add {picked.size || ""} skill{picked.size === 1 ? "" : "s"}
        </button>
        <button type="button" className="emp-role-decline" disabled={busy} onClick={onClose}>
          Cancel
        </button>
      </div>
    </dialog>
  );
}