import { useCallback, useEffect, useState, type FormEvent } from "react";
import { Navigate, NavLink, useLocation, useParams } from "react-router-dom";
import { PageHead, PersonaFrame, type RailItem } from "./frame";
import {
  getCatalogueBoards,
  getCatalogueMarket,
  publishMarket,
  saveMarketDraft,
} from "./api";
import { ActivationPage, OverviewPage, RequestsPage } from "./ld";
import { TaxonomyPage } from "./skill-language";
import { JobRolesPage } from "./job-roles";
import { EnginePage, StudioPage } from "./studio";
import { TablesPage } from "./tables";
import { OperationsPage } from "./operations";
import { formatAsOf, useTitle } from "./ui";

const primaryNav: RailItem[] = [
  { id: "overview", label: "Overview", icon: "◫" },
  { id: "roles", label: "Job Roles", icon: "▣" },
  { id: "taxonomy", label: "Skill taxonomy", icon: "◇" },
  { id: "requests", label: "Profile requests", icon: "+" },
  { id: "activation", label: "Activation centre", icon: "→" },
  { id: "studio", label: "Assessment & programme", icon: "▦" },
];

const studioNav = [
  { id: "studio", icon: "◫", label: "Overview" },
  { id: "engine", icon: "≡", label: "Adaptive engine" },
  { id: "marking", icon: "◇", label: "Rubric & marking" },
  { id: "panel", icon: "✓", label: "SME panel" },
  { id: "bank", icon: "→", label: "Item bank" },
  { id: "tables", icon: "▤", label: "Rules & wording" },
  { id: "scorecard", icon: "▦", label: "Programme scorecard" },
  { id: "operations", icon: "◔", label: "Assessment operations" },
  { id: "declared", icon: "◎", label: "Declared vs assessed" },
  { id: "pilot", icon: "✔", label: "Pilot report" },
  { id: "rolling", icon: "↻", label: "Rolling intake" },
];

const studioIds = new Set(studioNav.map((item) => item.id).concat("assessment"));

function workspaceScreen(pathname: string): string | undefined {
  const tail = pathname.replace(/^\/workspace\/?/, "").split("/").filter(Boolean)[0];
  return tail && tail !== "tasks" ? tail : undefined;
}

export function CatalogueHome() {
  const { pathname } = useLocation();
  const { screen: paramScreen } = useParams();
  const screen = paramScreen ?? workspaceScreen(pathname);
  const known = primaryNav.some((item) => item.id === screen) || studioIds.has(screen ?? "") || screen === "market" || screen === "workspace";
  const raw = screen === "workspace" ? "roles" : known ? screen! : "overview";
  const studioCurrent = raw === "assessment" ? "studio" : studioIds.has(raw) ? raw : null;
  const inStudio = studioCurrent !== null;
  const [counts, setCounts] = useState<{ requests?: number; activation?: number }>({});

  useEffect(() => {
    let live = true;
    void getCatalogueBoards()
      .then((board) => {
        if (!live) return;
        setCounts(board.counts);
      })
      .catch(() => {
        if (live) setCounts({});
      });
    return () => {
      live = false;
    };
  }, [raw]);

  const items = primaryNav.map((item) => ({
    ...item,
    count: item.id === "requests" ? counts.requests : item.id === "activation" ? counts.activation : undefined,
  }));
  const page = inStudio ? "Assessment & programme" : raw === "market" ? "Market demand" : primaryNav.find((item) => item.id === raw)?.label ?? "Overview";

  return (
    <PersonaFrame
      label="Learning & Development"
      crumb="L&D Workspace"
      navLabel="Your workspace"
      railAction={<NavLink className="rail-new" to="/workspace/roles">New job role</NavLink>}
      page={page}
      items={items}
      currentId={inStudio ? "studio" : raw}
      highlightId={inStudio ? "studio" : raw}
      studio={{
        parentId: "studio",
        open: inStudio,
        currentId: studioCurrent ?? "studio",
        items: studioNav,
      }}
    >
      {raw === "roles" ? <JobRolesPage /> : null}
      {raw === "taxonomy" ? <TaxonomyPage /> : null}
      {screen === "workspace" ? <Navigate to="/workspace/roles" replace /> : null}
      {raw === "requests" ? <RequestsPage /> : null}
      {raw === "approvals" ? <Navigate to="/workspace/overview" replace /> : null}
      {raw === "market" ? <MarketPage /> : null}
      {raw === "activation" ? <ActivationPage /> : null}
      {inStudio ? <StudioScreen id={studioCurrent!} /> : null}
      {raw === "overview" ? <OverviewPage /> : null}
    </PersonaFrame>
  );
}

/* The assessment screens were built and then left unreachable: studio.tsx
   and operations.tsx were imported nowhere, the rail entry carried a
   "Coming soon" pill, and every screen fell through to a stub. The API
   calls they need already exist, so this only connects what was there. */
type StudioId = "studio" | "scorecard" | "operations" | "declared" | "pilot" | "rolling";

function StudioScreen({ id }: { id: string }) {
  if (id === "engine") return <EnginePage />;
  if (id === "tables") return <TablesPage />;
  if (id === "bank" || id === "marking" || id === "panel") return <StudioPage screen={id} />;
  return <OperationsPage screen={id as StudioId} />;
}

function MarketPage() {
  useTitle("Market demand");
  const [note, setNote] = useState("");
  const [postingCount, setPostingCount] = useState("");
  const [roleCount, setRoleCount] = useState("");
  const [draftNote, setDraftNote] = useState<string | null>(null);
  const [publishedNote, setPublishedNote] = useState<string | null>(null);
  const [publishedAt, setPublishedAt] = useState<string | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  const load = useCallback(async () => {
    const market = await getCatalogueMarket("data");
    setDraftNote(market.draft?.note ?? null);
    setPublishedNote(market.published?.note ?? null);
    setPublishedAt(market.published?.publishedAt ?? null);
    if (market.draft) {
      setNote(market.draft.note);
      setPostingCount(String(market.draft.postingCount));
      setRoleCount(String(market.draft.roleCount));
    }
  }, []);

  useEffect(() => {
    void load().catch((error: unknown) => setProblem(error instanceof Error ? error.message : "Market demand could not be loaded."));
  }, [load]);

  function save(event: FormEvent) {
    event.preventDefault();
    const postings = Number(postingCount);
    const roles = Number(roleCount);
    if (!Number.isInteger(postings) || !Number.isInteger(roles) || postings < 0 || roles < 0) {
      setProblem("Postings and roles are whole numbers.");
      return;
    }
    setPending(true);
    void saveMarketDraft({
      practiceCode: "data",
      note,
      postingCount: postings,
      roleCount: roles,
    })
      .then(() => load())
      .then(() => setProblem(null))
      .catch((error: unknown) => setProblem(error instanceof Error ? error.message : "The draft was refused."))
      .finally(() => setPending(false));
  }

  function publish() {
    setPending(true);
    void publishMarket("data")
      .then(() => load())
      .then(() => setProblem(null))
      .catch((error: unknown) => setProblem(error instanceof Error ? error.message : "Publish was refused."))
      .finally(() => setPending(false));
  }

  return (
    <section data-screen="catalogue-market">
      <PageHead
        eyebrow="Authoring zone"
        title="Market demand"
        lede="Write the note and counts for the data practice. Publishing is what the competency lead can read. An empty draft stays empty until you save one."
        action={<NavLink to="/workspace/roles">Back to job roles</NavLink>}
      />
      {problem ? <p className="gate-alert" role="alert">{problem}</p> : null}
      <form className="task-close" onSubmit={save}>
        <h2>Draft</h2>
        <label>
          Note
          <textarea value={note} onChange={(event) => setNote(event.target.value)} maxLength={500} required />
        </label>
        <label>
          Postings
          <input inputMode="numeric" value={postingCount} onChange={(event) => setPostingCount(event.target.value)} required />
        </label>
        <label>
          Roles
          <input inputMode="numeric" value={roleCount} onChange={(event) => setRoleCount(event.target.value)} required />
        </label>
        <button type="submit" className="draft-save" disabled={pending || note.trim().length === 0}>Save draft</button>
        <button type="button" className="draft-publish" disabled={pending || draftNote === null} onClick={publish}>Publish</button>
      </form>
      {draftNote ? <p data-draft-note={draftNote}>Draft: {draftNote}</p> : <p>No draft is stored.</p>}
      {publishedNote ? (
        <p data-published-note={publishedNote}>Published copy{publishedAt ? ` · ${formatAsOf(publishedAt)}` : ""}: {publishedNote}</p>
      ) : <p>Nothing has been published for this practice.</p>}
    </section>
  );
}
