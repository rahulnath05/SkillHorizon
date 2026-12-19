import { useEffect, useState } from "react";
import { getLeadPeople, getLeadPerson, type LeadPersonRow } from "../api";
import { useTitle } from "../ui";
import { Drawer } from "./shared";

export function LeadPeoplePage() {
  useTitle("People");
  const [rows, setRows] = useState<LeadPersonRow[]>([]);
  const [summary, setSummary] = useState<Record<string, number>>({});
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [q, setQ] = useState("");
  const [picked, setPicked] = useState<LeadPersonRow | null>(null);
  const [detailSkills, setDetailSkills] = useState<Array<{ code: string; name: string; verifiedLevel: number; status: string }>>([]);

  useEffect(() => {
    void getLeadPeople({ q, page, pageSize: 12 }).then((body) => {
      setRows(body.people);
      setSummary(body.summary);
      setTotal(body.total);
    });
  }, [q, page]);

  useEffect(() => {
    if (!picked) return;
    void getLeadPerson(picked.employeeId).then((body) => setDetailSkills(body.skills));
  }, [picked]);

  return (
    <section className="cl-wrap" data-screen="people">
      <h1 className="cl-title">People</h1>
      <PeopleFilters q={q} setQ={setQ} />
      <div className="cl-summary-cards">
        <SummaryCard label="Total people" value={summary.total} sub="across roles" />
        <SummaryCard label="At or above benchmark" value={summary.atBenchmark} />
        <SummaryCard label="Close or needs dev" value={(summary.close ?? 0) + (summary.needsDevelopment ?? 0)} />
        <SummaryCard label="Not yet assessed" value={summary.notAssessed} />
      </div>
      <table className="cl-card cl-table" style={{ display: "block", overflowX: "auto" }}>
        <thead><tr><th>Person</th><th>Assigned role</th><th>Status</th><th>Role skills met</th><th>Top skill gap</th><th>Last assessed</th><th /></tr></thead>
        <tbody>
          {rows.map((row) => (
            <tr key={row.employeeId}>
              <td><strong>{row.displayName}</strong><br /><span className="cl-sub">{row.managerLine}</span></td>
              <td><strong>{row.roleTitle}</strong><br /><span className="cl-sub">{row.roleSubtitle}</span></td>
              <td>{row.status}</td>
              <td>{row.skillsTotal ? `${row.skillsMet} / ${row.skillsTotal}` : "—"}</td>
              <td>{row.topGap}</td>
              <td>{row.lastAssessed ? new Date(row.lastAssessed).toLocaleDateString() : "Not yet"}</td>
              <td><button type="button" className="cl-btn-ghost" onClick={() => setPicked(row)}>View →</button></td>
            </tr>
          ))}
        </tbody>
      </table>
      <footer style={{ display: "flex", justifyContent: "space-between", marginTop: 12 }}>
        <span>Showing {rows.length} of {total} people</span>
        <span>
          <button type="button" className="cl-btn-ghost" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>Previous</button>{" "}
          <button type="button" className="cl-btn-ghost" disabled={page * 12 >= total} onClick={() => setPage((p) => p + 1)}>Next</button>
        </span>
      </footer>
      <Drawer open={Boolean(picked)} title={picked?.displayName ?? ""} onClose={() => setPicked(null)}>
        {picked ? (
          <>
            <p className="cl-sub">{picked.roleTitle} · {picked.status}</p>
            <p>AI-verified skills (read-only)</p>
            <ul>{detailSkills.map((s) => <li key={s.code}>{s.name} · L{s.verifiedLevel}</li>)}</ul>
          </>
        ) : null}
      </Drawer>
    </section>
  );
}

function PeopleFilters({ q, setQ }: { q: string; setQ: (value: string) => void }) {
  return <input value={q} onChange={(e) => setQ(e.target.value)} placeholder="Search name, role, or skill" style={{ marginTop: 12 }} />;
}

function SummaryCard({ label, value, sub }: { label: string; value?: number; sub?: string }) {
  return (
    <div className="cl-card">
      <strong>{value ?? "—"}</strong>
      <span>{label}</span>
      {sub ? <span className="cl-sub">{sub}</span> : null}
    </div>
  );
}