import { useCallback, useEffect, useState } from "react";
import {
  editStudioTable,
  getStudioTables,
  type FollowUpFamilyRow,
  type StudioTables,
  type TableEdit,
} from "./api";
import { PageHead } from "./frame";
import { formatAsOf, useTitle } from "./ui";

/*
 * Rules & wording: the tables behind follow-ups, the sitting and HALO.
 * Nothing on this screen is in code or a JSON file; every row is read from
 * the database, every save is audited with its old and new value, and the
 * running service uses the new value within seconds.
 */

type Tab = "rules" | "families" | "sitting" | "halo" | "wording" | "changes";

const tabs: { id: Tab; label: string }[] = [
  { id: "rules", label: "Follow-up rules" },
  { id: "families", label: "Family follow-ups" },
  { id: "sitting", label: "Sitting settings" },
  { id: "halo", label: "HALO settings" },
  { id: "wording", label: "HALO wording" },
  { id: "changes", label: "Recent changes" },
];

const askLabel: Record<string, string> = {
  none: "Never",
  surprise: "Only on a surprise",
  always: "Always",
};

export function TablesPage() {
  useTitle("Rules & wording");
  const [tab, setTab] = useState<Tab>("rules");
  const [tables, setTables] = useState<StudioTables | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const load = useCallback(async () => {
    setTables(await getStudioTables());
  }, []);

  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The tables could not be loaded."));
  }, [load]);

  const save = useCallback(async (edit: TableEdit) => {
    setNotice(null);
    try {
      setTables(await editStudioTable(edit));
      setProblem(null);
      setNotice("Saved. The service uses the new value from now on.");
      return true;
    } catch (error: unknown) {
      setProblem(error instanceof Error ? error.message : "The edit was refused.");
      return false;
    }
  }, []);

  return (
    <section data-screen="studio-tables">
      <PageHead
        eyebrow="Rules & wording"
        title="What the sitting and HALO do, as rows you can edit."
        lede="Follow-up rules, the reasons and checks behind each family, sitting settings, and everything HALO says in fixed wording. Each save is recorded with who changed what, from what, to what."
      />
      <div className="tables-tabs" role="tablist" aria-label="Tables">
        {tabs.map((item) => (
          <button
            key={item.id}
            type="button"
            role="tab"
            aria-selected={tab === item.id}
            className={tab === item.id ? "tables-tab is-on" : "tables-tab"}
            onClick={() => setTab(item.id)}
          >
            {item.label}
          </button>
        ))}
      </div>
      {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}
      {notice ? <p role="status" className="tables-notice">{notice}</p> : null}
      {tables === null ? <p>Loading the tables…</p> : (
        <div role="tabpanel">
          {tab === "rules" ? <RulesTab tables={tables} save={save} /> : null}
          {tab === "families" ? <FamiliesTab tables={tables} save={save} /> : null}
          {tab === "sitting" ? <SettingsTab tables={tables} scope="assessment" save={save} /> : null}
          {tab === "halo" ? <SettingsTab tables={tables} scope="assistant" save={save} /> : null}
          {tab === "wording" ? <WordingTab tables={tables} save={save} /> : null}
          {tab === "changes" ? <ChangesTab tables={tables} /> : null}
        </div>
      )}
    </section>
  );
}

type Save = (edit: TableEdit) => Promise<boolean>;

function RulesTab({ tables, save }: { tables: StudioTables; save: Save }) {
  return (
    <>
      <p className="tables-intro">One row per question level. A follow-up never changes the level a person gets; it explains it.</p>
      <div className="team-scroll">
        <table className="team-table tables-grid">
          <thead>
            <tr>
              <th>Level</th>
              <th>Ask "why"</th>
              <th>Surprise margin</th>
              <th>Reasons shown</th>
              <th>Ask "prove it"</th>
              <th>Wording</th>
            </tr>
          </thead>
          <tbody>
            {tables.rules.map((rule) => {
              const edit = (field: string) => (value: string) => save({ table: "followup_rule", key: String(rule.level), field, value });
              return (
                <tr key={rule.level} data-rule={rule.level}>
                  <td>L{rule.level}</td>
                  <td>
                    <Cell value={rule.ask} shown={askLabel[rule.ask] ?? rule.ask} options={["none", "surprise", "always"]} optionLabels={askLabel} onSave={edit("ask")} />
                  </td>
                  <td><Cell value={String(rule.surpriseMargin)} onSave={edit("surprise_margin")} hint="levels above the estimate" /></td>
                  <td><Cell value={String(rule.reasonsShown)} onSave={edit("reasons_shown")} /></td>
                  <td><Cell value={String(rule.askProof)} shown={rule.askProof ? "Yes, after a sound why" : "No"} options={["true", "false"]} optionLabels={{ true: "Yes", false: "No" }} onSave={edit("ask_proof")} /></td>
                  <td className="tables-wording">
                    <Labeled label="Why question"><Cell value={rule.whyQuestion} long onSave={edit("why_question")} /></Labeled>
                    <Labeled label="Not-sure option"><Cell value={rule.unsureText} long onSave={edit("unsure_text")} /></Labeled>
                    <Labeled label="Prove-it question"><Cell value={rule.proofQuestion} long onSave={edit("proof_question")} /></Labeled>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
    </>
  );
}

function FamiliesTab({ tables, save }: { tables: StudioTables; save: Save }) {
  const [open, setOpen] = useState<string | null>(tables.families.find((family) => family.hasFollowUps)?.familyId ?? null);
  if (tables.families.length === 0)
    return <p>No family has its structure in the tables yet. Import a bundle built with branches and option keys.</p>;
  return (
    <>
      <p className="tables-intro">
        A reason is what someone who picks that option believes. Leave it empty for an option that is right in some version of the case: the fact that decides that version is used.
        A check proves one version's answer; at the levels that ask "prove it", the person sees their version's check, two others and the weak check.
      </p>
      <ul className="tables-families">
        {tables.families.map((family) => (
          <li key={family.familyId} data-family={family.familyId}>
            <button type="button" className="tables-family-head" aria-expanded={open === family.familyId} onClick={() => setOpen(open === family.familyId ? null : family.familyId)}>
              <span className="tables-family-id">{family.familyId}</span>
              <span>{family.title}</span>
              <span className="tables-pill">L{family.level}</span>
              <span className={family.enabled ? "tables-pill is-good" : "tables-pill"}>{family.enabled ? "Follow-ups on" : family.hasFollowUps ? "Follow-ups off" : "No follow-ups"}</span>
            </button>
            {open === family.familyId ? <FamilyDetail family={family} save={save} /> : null}
          </li>
        ))}
      </ul>
    </>
  );
}

function FamilyDetail({ family, save }: { family: FollowUpFamilyRow; save: Save }) {
  const id = family.familyId;
  const missing = family.options.filter((option) => option.rightIn.length === 0 && !option.reason).map((option) => option.optionKey);
  return (
    <div className="tables-family-body">
      <div className="tables-family-switch">
        <Labeled label="Follow-ups">
          <Cell value={String(family.enabled)} shown={family.enabled ? "On" : "Off"} options={["true", "false"]} optionLabels={{ true: "On", false: "Off" }} onSave={(value) => save({ table: "followup_family", key: id, field: "enabled", value })} />
        </Labeled>
        <Labeled label="Prove-it question (empty uses the level's)">
          <Cell value={family.proofQuestion ?? ""} long onSave={(value) => save({ table: "followup_family", key: id, field: "proof_question", value })} />
        </Labeled>
        <Labeled label="Weak check (plausible, proves nothing)">
          <Cell value={family.weakCheck ?? ""} long onSave={(value) => save({ table: "followup_family", key: id, field: "weak_check", value })} />
        </Labeled>
      </div>
      {missing.length > 0 ? <p className="gate-alert">Options with no reason: {missing.join(", ")}. A "why" is skipped when the chosen or right option has none.</p> : null}
      <h3>Versions of the case</h3>
      <div className="team-scroll">
        <table className="team-table tables-grid">
          <thead>
            <tr><th>Version</th><th>Deciding fact</th><th>Right option</th><th>Check that proves it</th></tr>
          </thead>
          <tbody>
            {family.branches.map((branch) => (
              <tr key={branch.branch}>
                <td>{branch.branch}</td>
                <td>{branch.label}</td>
                <td>{branch.correctOption}</td>
                <td><Cell value={branch.checkText ?? ""} long onSave={(value) => save({ table: "family_branch", key: id, key2: branch.branch, field: "check_text", value })} /></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <h3>Options</h3>
      <div className="team-scroll">
        <table className="team-table tables-grid">
          <thead>
            <tr><th>Option</th><th>Right in</th><th>Reason behind it</th></tr>
          </thead>
          <tbody>
            {family.options.map((option) => (
              <tr key={option.optionKey}>
                <td>{option.optionKey}</td>
                <td>{option.rightIn.length > 0 ? option.rightIn.join(", ") : "Never right"}</td>
                <td>
                  <Cell
                    value={option.reason ?? ""}
                    shown={option.reason || (option.rightIn.length > 0 ? "(uses the deciding fact)" : "")}
                    long
                    onSave={(value) => save({ table: "family_option", key: id, key2: option.optionKey, field: "reason", value })}
                  />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <p className="tables-intro">The question text, options and versions come from the signed bundle and change only through a new bundle. A new bundle never overwrites what you edit here.</p>
    </div>
  );
}

function SettingsTab({ tables, scope, save }: { tables: StudioTables; scope: "assessment" | "assistant"; save: Save }) {
  const rows = tables.settings.filter((row) => row.scope === scope);
  return (
    <>
      <p className="tables-intro">
        {scope === "assessment"
          ? "How a sitting runs. A change applies to questions served from now on; answers already given keep the rules they were given under."
          : "HALO's name and limits. The model, its endpoint and its key stay in the deployment settings and are not shown here."}
      </p>
      <div className="team-scroll">
        <table className="team-table tables-grid">
          <thead>
            <tr><th>Setting</th><th>Value</th><th>What it does</th><th>Last change</th></tr>
          </thead>
          <tbody>
            {rows.map((row) => (
              <tr key={row.name} data-setting={row.name}>
                <td><code>{row.name}</code></td>
                <td>
                  <Cell
                    value={row.value}
                    options={row.kind === "bool" ? ["true", "false"] : undefined}
                    optionLabels={{ true: "Yes", false: "No" }}
                    shown={row.kind === "bool" ? (row.value === "true" ? "Yes" : "No") : undefined}
                    onSave={(value) => save({ table: scope === "assessment" ? "assessment_setting" : "assistant_setting", key: row.name, field: "value", value })}
                  />
                </td>
                <td>{row.description}</td>
                <td className="tables-when">{row.updatedBy} · {formatAsOf(row.updatedAt)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  );
}

function WordingTab({ tables, save }: { tables: StudioTables; save: Save }) {
  const [filter, setFilter] = useState("");
  const needle = filter.trim().toLowerCase();
  const rows = needle.length === 0 ? tables.texts : tables.texts.filter((row) => row.key.includes(needle) || row.body.toLowerCase().includes(needle));
  return (
    <>
      <p className="tables-intro">
        Everything HALO says in fixed wording. Words in braces, like {"{date}"}, are filled in by HALO and must stay. Nouns are written singular|plural.
      </p>
      <label className="tables-filter">
        Find a text
        <input value={filter} onChange={(event) => setFilter(event.target.value)} placeholder="greeting, path, who sees…" />
      </label>
      <div className="team-scroll">
        <table className="team-table tables-grid">
          <thead>
            <tr><th>Key</th><th>Text</th><th>Last change</th></tr>
          </thead>
          <tbody>
            {rows.map((row) => (
              <tr key={row.key} data-text={row.key}>
                <td><code>{row.key}</code>{row.note ? <p className="tables-intro">{row.note}</p> : null}</td>
                <td><Cell value={row.body} long onSave={(value) => save({ table: "assistant_text", key: row.key, field: "body", value })} /></td>
                <td className="tables-when">{row.updatedBy} · {formatAsOf(row.updatedAt)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  );
}

function ChangesTab({ tables }: { tables: StudioTables }) {
  if (tables.changes.length === 0) return <p>No edit has been made here yet.</p>;
  return (
    <div className="team-scroll">
      <table className="team-table tables-grid">
        <thead>
          <tr><th>When</th><th>Who</th><th>Table</th><th>Row</th><th>From</th><th>To</th></tr>
        </thead>
        <tbody>
          {tables.changes.map((change, index) => (
            <tr key={`${change.changedAt}-${index}`}>
              <td className="tables-when">{formatAsOf(change.changedAt)}</td>
              <td>{change.changedBy}</td>
              <td>{change.table}</td>
              <td><code>{change.key}</code></td>
              <td className="tables-old">{change.oldValue ?? "(empty)"}</td>
              <td>{change.newValue || "(empty)"}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function Labeled({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div className="tables-labeled">
      <span className="tables-label">{label}</span>
      {children}
    </div>
  );
}

/** A value with an Edit button. Saving sends one edit; a refused edit leaves the cell open with the message above. */
function Cell({
  value,
  shown,
  long = false,
  options,
  optionLabels,
  hint,
  onSave,
}: {
  value: string;
  shown?: string;
  long?: boolean;
  options?: string[];
  optionLabels?: Record<string, string>;
  hint?: string;
  onSave: (value: string) => Promise<boolean>;
}) {
  const [editing, setEditing] = useState(false);
  const [draft, setDraft] = useState(value);
  const [pending, setPending] = useState(false);

  useEffect(() => {
    if (!editing) setDraft(value);
  }, [value, editing]);

  if (!editing) {
    const text = shown ?? value;
    return (
      <span className="tables-cell">
        <span className={text ? "tables-value" : "tables-value is-empty"}>{text || "(empty)"}</span>
        {hint ? <span className="tables-hint">{hint}</span> : null}
        <button type="button" className="tables-edit" onClick={() => setEditing(true)}>Edit</button>
      </span>
    );
  }

  function commit() {
    setPending(true);
    void onSave(draft).then((saved) => {
      setPending(false);
      if (saved) setEditing(false);
    });
  }

  return (
    <span className="tables-cell is-editing">
      {options ? (
        <select value={draft} onChange={(event) => setDraft(event.target.value)}>
          {options.map((option) => <option key={option} value={option}>{optionLabels?.[option] ?? option}</option>)}
        </select>
      ) : long ? (
        <textarea value={draft} rows={Math.min(12, Math.max(2, Math.ceil(draft.length / 70)))} onChange={(event) => setDraft(event.target.value)} />
      ) : (
        <input value={draft} onChange={(event) => setDraft(event.target.value)} />
      )}
      <span className="tables-actions">
        <button type="button" className="draft-save" disabled={pending || draft === value} onClick={commit}>Save</button>
        <button type="button" className="tables-edit" disabled={pending} onClick={() => { setDraft(value); setEditing(false); }}>Cancel</button>
      </span>
    </span>
  );
}
