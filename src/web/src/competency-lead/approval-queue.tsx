import { useCallback, useEffect, useMemo, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { decideJobRoleVariant, decideLeadApproval, getLeadApprovalQueue, type LeadApprovalFamily, type LeadApprovalRole } from "../api";
import { useTitle } from "../ui";
import "./approval-queue-option-c.css";

type QueueTab = "pending" | "decided";

function roleRowKey(role: LeadApprovalRole): string {
  return `${role.variantId}:${role.levelCode}`;
}

function variantIdsFromRowKeys(keys: Iterable<string>): string[] {
  return [...new Set([...keys].map((key) => key.split(":")[0]!).filter(Boolean))];
}

export function LeadApprovalQueuePage() {
  useTitle("Approval queue");
  const [params] = useSearchParams();
  const [families, setFamilies] = useState<LeadApprovalFamily[]>([]);
  const [pending, setPending] = useState<number | null>(null);
  const [tab, setTab] = useState<QueueTab>("pending");
  const [levelFilter, setLevelFilter] = useState("");
  const [familyFilter, setFamilyFilter] = useState("");
  const [search, setSearch] = useState("");
  const [searchDraft, setSearchDraft] = useState("");
  const [selected, setSelected] = useState<Set<string>>(new Set());
  const [expanded, setExpanded] = useState<Set<string>>(new Set());
  const [commentForId, setCommentForId] = useState<string | null>(null);
  const [comment, setComment] = useState("");
  const [commentError, setCommentError] = useState(false);
  const [problem, setProblem] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [loaded, setLoaded] = useState(false);
  const [allFamilyNames, setAllFamilyNames] = useState<string[]>([]);
  const [allLevels, setAllLevels] = useState<string[]>([]);

  const load = useCallback(async () => {
    const body = await getLeadApprovalQueue({
      level: levelFilter || undefined,
      family: familyFilter || undefined,
      q: search || undefined,
    });
    setFamilies(body.families);
    setPending(body.pending);
    setAllFamilyNames((current) => {
      const next = new Set(current);
      body.families.forEach((family) => next.add(family.name));
      return [...next].sort((a, b) => a.localeCompare(b));
    });
    setAllLevels((current) => {
      const next = new Set(current);
      body.families.forEach((family) => family.roles.forEach((role) => next.add(role.levelCode)));
      return [...next].sort((a, b) => a.localeCompare(b));
    });
    setExpanded((current) => {
      if (current.size > 0) return current;
      const first = body.families[0];
      return first ? new Set([first.familyId]) : new Set();
    });
    if (params.get("bulk") === "routine") {
      const routine = body.families.flatMap((f) => f.roles.filter((r) => !r.needsJudgement).map(roleRowKey));
      setSelected(new Set(routine));
    }
    setLoaded(true);
  }, [familyFilter, levelFilter, params, search]);

  useEffect(() => {
    setLoaded(false);
    void load().catch((error: unknown) => {
      setProblem(error instanceof Error ? error.message : "Approval queue failed to load.");
      setLoaded(true);
    });
  }, [load]);

  useEffect(() => {
    const handle = window.setTimeout(() => setSearch(searchDraft.trim()), 280);
    return () => window.clearTimeout(handle);
  }, [searchDraft]);

  const visibleFamilies = tab === "pending" ? families : [];
  const visibleRoleKeys = useMemo(
    () => visibleFamilies.flatMap((family) => family.roles.map(roleRowKey)),
    [visibleFamilies],
  );
  const selectedCount = visibleRoleKeys.filter((key) => selected.has(key)).length;
  const selectedFamilyCount = useMemo(() => {
    const names = new Set<string>();
    visibleFamilies.forEach((family) => {
      if (family.roles.some((role) => selected.has(roleRowKey(role)))) names.add(family.familyId);
    });
    return names.size;
  }, [selected, visibleFamilies]);

  const allVisibleSelected = visibleRoleKeys.length > 0 && visibleRoleKeys.every((key) => selected.has(key));

  const toggleRole = (id: string) => setSelected((current) => {
    const next = new Set(current);
    if (next.has(id)) next.delete(id);
    else next.add(id);
    return next;
  });

  async function approve(ids: string[]) {
    if (ids.length === 0) return;
    setBusy(true);
    setProblem(null);
    try {
      await decideLeadApproval(variantIdsFromRowKeys(ids), "approve");
      await load();
      setSelected(new Set());
      setCommentForId(null);
      window.dispatchEvent(new Event("skillhorizon-lead-nav"));
    } catch (error: unknown) {
      setProblem(error instanceof Error ? error.message : "Approve failed.");
    } finally {
      setBusy(false);
    }
  }

  async function sendBack(role: LeadApprovalRole) {
    if (comment.trim().length === 0) {
      setCommentError(true);
      return;
    }
    setBusy(true);
    setCommentError(false);
    try {
      await decideJobRoleVariant(role.variantId, "changes_requested", comment.trim());
      await load();
      setCommentForId(null);
      setComment("");
      window.dispatchEvent(new Event("skillhorizon-lead-nav"));
    } catch (error: unknown) {
      setProblem(error instanceof Error ? error.message : "Ask for changes failed.");
    } finally {
      setBusy(false);
    }
  }

  const showFilteredEmpty = loaded && tab === "pending" && pending === 0 && families.length === 0
    && (levelFilter.length > 0 || familyFilter.length > 0 || search.length > 0);
  const showQueueEmpty = loaded && tab === "pending" && pending === 0 && !showFilteredEmpty;
  const showList = tab === "pending" && !showQueueEmpty && !showFilteredEmpty;

  return (
    <section className="aq-oc" data-screen="approval-queue">
      <header className="head">
        <div className="htitle">
          <h1>Approval queue</h1>
          {pending !== null ? <span className="hcount">{pending} pending</span> : null}
        </div>
        <div className="controls">
          <div className="seg" role="group" aria-label="Show pending or decided roles">
            <button type="button" aria-pressed={tab === "pending"} onClick={() => { setTab("pending"); setCommentForId(null); }}>
              Pending
            </button>
            <button type="button" aria-pressed={tab === "decided"} onClick={() => { setTab("decided"); setCommentForId(null); setSelected(new Set()); }}>
              Decided
            </button>
          </div>
          <select
            className="select"
            aria-label="Filter by level"
            value={levelFilter}
            onChange={(e) => setLevelFilter(e.target.value)}
            disabled={tab !== "pending"}
          >
            <option value="">All levels</option>
            {allLevels.map((level) => (
              <option key={level} value={level}>{level}</option>
            ))}
          </select>
          <select
            className="select"
            aria-label="Filter by role family"
            value={familyFilter}
            onChange={(e) => setFamilyFilter(e.target.value)}
            disabled={tab !== "pending"}
          >
            <option value="">All families</option>
            {allFamilyNames.map((name) => (
              <option key={name} value={name}>{name}</option>
            ))}
          </select>
          <div className="searchwrap">
            <SearchIcon />
            <input
              className="search"
              type="search"
              placeholder="Search role or skill"
              aria-label="Search role or skill"
              value={searchDraft}
              onChange={(e) => setSearchDraft(e.target.value)}
              disabled={tab !== "pending"}
            />
          </div>
        </div>
      </header>

      {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}

      {tab === "pending" ? (
        <div className={`selrow${selectedCount > 0 ? " active" : ""}`} aria-label="Select roles to approve together">
          <div className="l">
            <label>
              <input
                type="checkbox"
                disabled={visibleRoleKeys.length === 0}
                checked={allVisibleSelected}
                ref={(input) => {
                  if (input) input.indeterminate = selectedCount > 0 && !allVisibleSelected;
                }}
                onChange={() => (allVisibleSelected ? setSelected(new Set()) : setSelected(new Set(visibleRoleKeys)))}
              />
              Select all ({visibleRoleKeys.length})
            </label>
            <span className="cnt">
              {selectedCount > 0
                ? `${selectedCount} ${selectedCount === 1 ? "role" : "roles"} selected across ${selectedFamilyCount} ${selectedFamilyCount === 1 ? "family" : "families"}`
                : "0 selected"}
            </span>
          </div>
          <div className="r">
            <button type="button" className="clear" disabled={selectedCount === 0} onClick={() => setSelected(new Set())}>
              Clear
            </button>
            <button type="button" className="go" disabled={busy || selectedCount === 0} onClick={() => void approve([...selected])}>
              Approve selected{selectedCount > 0 ? ` (${selectedCount})` : ""}
            </button>
          </div>
        </div>
      ) : null}

      {tab === "decided" ? (
        <section className="card fempty">
          Decided roles leave this queue after approval. Open <Link to="/workspace/competency-roles">competency roles</Link> or L&amp;D activation to see what is already in the catalogue.
        </section>
      ) : null}

      {showQueueEmpty ? (
        <section className="card fempty">
          All roles have been decided. New submissions from L&amp;D will appear here when they are ready for your review.
        </section>
      ) : null}

      {showFilteredEmpty ? (
        <section className="card fempty">
          No pending roles match these filters.
        </section>
      ) : null}

      {showList ? (
        <div className="families">
          {visibleFamilies.map((family) => (
            <FamilyCard
              key={family.familyId}
              family={family}
              open={expanded.has(family.familyId)}
              selected={selected}
              busy={busy}
              commentForId={commentForId}
              comment={comment}
              commentError={commentError}
              onToggleExpand={() => setExpanded((current) => {
                const next = new Set(current);
                if (next.has(family.familyId)) next.delete(family.familyId);
                else next.add(family.familyId);
                return next;
              })}
              onToggleFamily={() => {
                const keys = family.roles.map(roleRowKey);
                const every = keys.every((key) => selected.has(key));
                setSelected((current) => {
                  const next = new Set(current);
                  if (every) keys.forEach((key) => next.delete(key));
                  else keys.forEach((key) => next.add(key));
                  return next;
                });
              }}
              onToggleRole={toggleRole}
              onApproveFamily={() => void approve(family.roles.map(roleRowKey))}
              onApproveRole={(key) => void approve([key])}
              onAskChanges={(role) => {
                const key = roleRowKey(role);
                setCommentForId((current) => (current === key ? null : key));
                setComment("");
                setCommentError(false);
              }}
              onCommentChange={setComment}
              onCancelComment={() => { setCommentForId(null); setComment(""); setCommentError(false); }}
              onSendComment={sendBack}
            />
          ))}
        </div>
      ) : null}
    </section>
  );
}

function FamilyCard({
  family,
  open,
  selected,
  busy,
  commentForId,
  comment,
  commentError,
  onToggleExpand,
  onToggleFamily,
  onToggleRole,
  onApproveFamily,
  onApproveRole,
  onAskChanges,
  onCommentChange,
  onCancelComment,
  onSendComment,
}: {
  family: LeadApprovalFamily;
  open: boolean;
  selected: Set<string>;
  busy: boolean;
  commentForId: string | null;
  comment: string;
  commentError: boolean;
  onToggleExpand: () => void;
  onToggleFamily: () => void;
  onToggleRole: (key: string) => void;
  onApproveFamily: () => void;
  onApproveRole: (key: string) => void;
  onAskChanges: (role: LeadApprovalRole) => void;
  onCommentChange: (value: string) => void;
  onCancelComment: () => void;
  onSendComment: (role: LeadApprovalRole) => void;
}) {
  const familySelected = family.roles.length > 0 && family.roles.every((r) => selected.has(roleRowKey(r)));
  const familyIndeterminate = !familySelected && family.roles.some((r) => selected.has(roleRowKey(r)));
  const techLine = family.skillTags.length > 0 ? family.skillTags.join(", ") : null;

  return (
    <section className={`card fam${open ? " open" : ""}`}>
      <div className="fhead">
        <div className="fleft">
          <input
            type="checkbox"
            aria-label={`Select all roles in ${family.name}`}
            checked={familySelected}
            ref={(input) => {
              if (input) input.indeterminate = familyIndeterminate;
            }}
            onChange={onToggleFamily}
          />
          <button type="button" className="finfo" onClick={onToggleExpand}>
            <h2>{family.name}</h2>
            <p className="fmeta">
              {family.roleCount} {family.roleCount === 1 ? "role" : "roles"} · {family.peopleAssigned} people assigned
            </p>
            {techLine ? <p className="ftech">{techLine}</p> : null}
          </button>
        </div>
        <div className="factions">
          <button type="button" className="btn-outline" disabled={busy} onClick={onApproveFamily}>
            Approve all ({family.roleCount})
          </button>
          <button type="button" className="toggle" aria-expanded={open} onClick={onToggleExpand}>
            {open ? "Hide roles" : `View ${family.roleCount} ${family.roleCount === 1 ? "role" : "roles"}`}
            <ChevronDown />
          </button>
        </div>
      </div>
      {open ? (
        <div className="fbody">
          {family.roles.map((role) => (
            <RoleRow
              key={roleRowKey(role)}
              role={role}
              checked={selected.has(roleRowKey(role))}
              busy={busy}
              commentOpen={commentForId === roleRowKey(role)}
              comment={comment}
              commentError={commentError}
              onToggle={() => onToggleRole(roleRowKey(role))}
              onApprove={() => onApproveRole(roleRowKey(role))}
              onAskChanges={() => onAskChanges(role)}
              onCommentChange={onCommentChange}
              onCancelComment={onCancelComment}
              onSendComment={() => void onSendComment(role)}
            />
          ))}
        </div>
      ) : null}
    </section>
  );
}

function RoleRow({
  role,
  checked,
  busy,
  commentOpen,
  comment,
  commentError,
  onToggle,
  onApprove,
  onAskChanges,
  onCommentChange,
  onCancelComment,
  onSendComment,
}: {
  role: LeadApprovalRole;
  checked: boolean;
  busy: boolean;
  commentOpen: boolean;
  comment: string;
  commentError: boolean;
  onToggle: () => void;
  onApprove: () => void;
  onAskChanges: () => void;
  onCommentChange: (value: string) => void;
  onCancelComment: () => void;
  onSendComment: () => void;
}) {
  const meta = [role.levelCode, role.track, `${role.assigned} assigned`].filter(Boolean).join(" · ");

  return (
    <div className="frole">
      <div className="rtop">
        <div className="rleft">
          <input type="checkbox" aria-label={`Select ${role.roleTitle}`} checked={checked} onChange={onToggle} />
          <div className="rname">
            <span className="t">{role.roleTitle}</span>
            <span className="m">{meta}</span>
          </div>
        </div>
        <div className="racts">
          {!commentOpen ? (
            <button type="button" className="quiet-lnk" onClick={onAskChanges}>Ask for changes</button>
          ) : null}
          <button type="button" className="btn-outline btn-sm" disabled={busy} onClick={onApprove}>Approve</button>
        </div>
      </div>
      {role.skills.length > 0 ? (
        <div className="skills">
          {role.skills.map((skill) => (
            <div key={skill.name} className="sk">
              <span className="n" title={skill.name}>{skill.name}</span>
              <span className="b">
                <LevelDots level={skill.targetLevel} />
                <span className="lvl">L{skill.targetLevel}</span>
              </span>
            </div>
          ))}
        </div>
      ) : null}
      {commentOpen ? (
        <div className="cbox">
          <label htmlFor={`comment-${role.variantId}`}>
            What should L&amp;D change? <span>(required)</span>
          </label>
          <textarea
            id={`comment-${role.variantId}`}
            value={comment}
            onChange={(e) => onCommentChange(e.target.value)}
            placeholder="e.g. Please review the benchmark for this skill before resubmitting."
          />
          <div className="crow">
            {commentError ? <span className="err">Please add a comment before sending back.</span> : <span />}
            <span style={{ display: "flex", gap: 8 }}>
              <button type="button" className="btn-ghost" onClick={onCancelComment}>Cancel</button>
              <button type="button" className="btn-primary" disabled={busy} onClick={onSendComment}>Send back to L&amp;D</button>
            </span>
          </div>
        </div>
      ) : null}
    </div>
  );
}

function LevelDots({ level }: { level: number }) {
  return (
    <span className="dots" aria-hidden="true">
      {[1, 2, 3, 4, 5].map((rank) => (
        <i key={rank} className={rank <= level ? "on" : undefined} />
      ))}
    </span>
  );
}

function ChevronDown() {
  return (
    <svg width="14" height="14" viewBox="0 0 14 14" fill="none" aria-hidden="true">
      <path d="M3.5 5.5l3.5 3.5 3.5-3.5" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  );
}

function SearchIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true">
      <circle cx="7" cy="7" r="4.5" stroke="currentColor" strokeWidth="1.5" />
      <path d="M10.5 10.5L14 14" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
    </svg>
  );
}