import { useCallback, useEffect, useMemo, useState } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";
import {
  createLeadCatalogRequest,
  getJobRole,
  getJobRoles,
  getLeadContext,
  getLeadRequests,
  getSkillLanguage,
  type JobRoleListItem,
  type LeadRequestRow,
  type SkillLanguageCatalogue,
} from "../api";
import { useTitle } from "../ui";
import {
  Builder,
  Picker,
  blankRole,
  fromDetail,
  guard,
  roleForWrite,
  selectedLevels,
  type Role,
} from "../job-roles";

function skillsFromRole(role: Role) {
  const levels = selectedLevels(role);
  const index = levels[Math.max(0, Math.floor(levels.length / 2) - 1)] ?? levels[0] ?? 2;
  return role.common
    .filter((skill) => skill.name.trim())
    .map((skill) => ({
      name: skill.name,
      targetLevel: skill.t[index] > 0 ? skill.t[index] : 3,
    }));
}

function roleFromRequest(row: LeadRequestRow, competency: string): Role {
  if (row.roleDefinition) {
    const definition = typeof row.roleDefinition === "string"
      ? JSON.parse(row.roleDefinition) as Role
      : row.roleDefinition as Role;
    return definition;
  }
  const role = blankRole();
  role.name = row.title;
  role.variants = [{
    comp: competency,
    status: "draft",
    version: 1,
    off: [],
    ov: [],
    excluded: [],
    extras: [],
    notes: "",
  }];
  if (row.skills?.length) {
    role.common = row.skills.map((skill) => ({
      id: skill.name,
      name: skill.name,
      core: true,
      pick: false,
      t: [0, 0, skill.targetLevel, skill.targetLevel, skill.targetLevel],
    }));
  }
  return role;
}

export function LeadJobRoleDraftPage() {
  useTitle("Draft job role");
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const requestId = params.get("request")?.trim() || "";
  const [competency, setCompetency] = useState("");
  const [role, setRole] = useState<Role | null>(null);
  const [catalog, setCatalog] = useState<JobRoleListItem[]>([]);
  const [taxonomy, setTaxonomy] = useState<SkillLanguageCatalogue | null>(null);
  const [step, setStep] = useState(0);
  const [pending, setPending] = useState(false);
  const [problem, setProblem] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [savedRequestId, setSavedRequestId] = useState(requestId);
  const [picker, setPicker] = useState<{ target: string; query: string; selected: string[]; open: string[] } | null>(null);
  const [openVariants, setOpenVariants] = useState<Record<string, boolean>>({});
  const [crOpen, setCrOpen] = useState<Record<string, boolean>>({});
  const [codeTouched, setCodeTouched] = useState(false);

  const bootstrap = useCallback(async () => {
    setProblem(null);
    const [ctx, roles, language, requests] = await Promise.all([
      getLeadContext(),
      getJobRoles(),
      getSkillLanguage(),
      requestId ? getLeadRequests() : Promise.resolve(null),
    ]);
    setCompetency(ctx.competencyName);
    setCatalog(roles.items);
    setTaxonomy(language);
    if (requestId && requests) {
      const row = requests.items.find((item) => item.id === requestId);
      if (!row) {
        setProblem("That draft request was not found.");
        return;
      }
      setRole(roleFromRequest(row, ctx.competencyName));
      setSavedRequestId(requestId);
      return;
    }
    setRole({
      ...blankRole(),
      variants: [{
        comp: ctx.competencyName,
        status: "draft",
        version: 1,
        off: [],
        ov: [],
        excluded: [],
        extras: [],
        notes: "",
      }],
    });
  }, [requestId]);

  useEffect(() => {
    void bootstrap().catch((error: unknown) => {
      setProblem(error instanceof Error ? error.message : "The builder could not be opened.");
    });
  }, [bootstrap]);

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

  async function persist(asDraft: boolean) {
    if (!role) return;
    const draft = roleForWrite(role, codeTouched);
    if (!draft.name.trim()) {
      setProblem("Give the role a name on step 1.");
      setStep(0);
      return;
    }
    const report = guard(draft, false);
    if (!asDraft && report.blockers.length) {
      setProblem(report.blockers[0]);
      return;
    }
    if (!asDraft && draft.variants.length === 0) {
      setProblem("Link your competency on the Competencies step.");
      setStep(4);
      return;
    }
    setPending(true);
    setProblem(null);
    try {
      const { requestId: id } = await createLeadCatalogRequest({
        flow: "role-self",
        requestId: savedRequestId || undefined,
        title: draft.name.trim(),
        track: draft.tracks[0]?.name,
        draft: asDraft,
        skills: skillsFromRole(draft),
        roleDefinition: draft,
      });
      setSavedRequestId(id);
      setCodeTouched(true);
      if (asDraft) {
        setNotice("Draft saved to your requests.");
      } else {
        setNotice("Role submitted and added to your practice.");
        window.setTimeout(() => navigate("/workspace/requests"), 1200);
      }
      window.dispatchEvent(new Event("skillhorizon-lead-nav"));
    } catch (error: unknown) {
      setProblem(error instanceof Error ? error.message : "That draft could not be saved.");
    } finally {
      setPending(false);
    }
  }

  async function cloneFrom(id: string) {
    setProblem(null);
    const detail = await getJobRole(id);
    const next = fromDetail(detail);
    next.id = undefined;
    next.code = "";
    next.status = "Draft";
    next.version = 1;
    next.variants = competency
      ? [{
          comp: competency,
          status: "draft",
          version: 1,
          off: [],
          ov: [],
          excluded: [],
          extras: [],
          notes: "",
        }]
      : [];
    setRole(next);
    setCodeTouched(false);
    setStep(0);
  }

  if (!role) {
    return (
      <section className="cl-wrap" data-screen="roles">
        {problem ? <p className="gate-alert" role="alert">{problem}</p> : <p className="cl-sub">Loading job role builder…</p>}
      </section>
    );
  }

  return (
    <section className="cl-wrap cl-jr-draft" data-screen="roles">
      <div className="jr-canvas">
        <Builder
          role={role}
          mode="new"
          step={step}
          names={names}
          groups={groups}
          catalog={catalog}
          pending={pending}
          blockFairness={false}
          openVariants={openVariants}
          crOpen={crOpen}
          problem={problem}
          notice={notice}
          versionNote={null}
          codeTouched={codeTouched}
          onChange={setRole}
          onCodeTouched={() => setCodeTouched(true)}
          onStep={setStep}
          onBack={() => navigate("/workspace/requests")}
          onBackLabel="← Back to requests"
          onSave={() => void persist(true)}
          onSubmit={() => void persist(false)}
          onCloneFrom={(id) => void cloneFrom(id).catch((error: unknown) => setProblem(error instanceof Error ? error.message : "That role could not be cloned."))}
          onToggleVariant={(name) => setOpenVariants((current) => ({ ...current, [name]: !current[name] }))}
          onPick={(target) => setPicker({ target, query: "", selected: [], open: [] })}
          onToggleCr={(name) => setCrOpen((current) => ({ ...current, [name]: !current[name] }))}
          onRefreshRole={() => undefined}
          competencyScope={competency ? [competency] : undefined}
          reviewLede="Use the same steps as L&D job role creation — basics, skills, tracks, benchmarks, then add to your practice."
          reviewSubmitLabel="Add to practice"
          reviewLeadPractice
        />
      </div>
      {picker ? (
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