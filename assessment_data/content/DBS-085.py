from dsl import L, S, M, R, J
SKILL = 'DBS-085'  # Microsoft Fabric

L(1,
  know="OneLake, shortcuts and Delta Parquet tables; workspaces and roles; capacities (F SKUs) and capacity units; Lakehouse, Warehouse, SQL analytics endpoint, notebooks, Data pipelines, Dataflow Gen2; Direct Lake for Power BI.",
  do="Finds and opens Fabric items, queries lakehouse tables through the SQL endpoint and runs existing pipelines with guidance.",
  indep="Works in a prepared workspace with help.",
  scope="One development workspace.",
  oos="Building ingestion, choosing items, deployment and sharing (L2).",
  mistakes=["Thinking each workspace has its own lake", "Expecting to write through the SQL analytics endpoint", "Copying data that a shortcut could reference", "Treating capacity as unlimited"],
  subs=[("Platform and OneLake", "OneLake, shortcuts, table format."),
        ("Fabric items", "Lakehouse, Warehouse, endpoint, pipelines, dataflows."),
        ("Capacity and administration", "Capacities and workspace roles."),
        ("Power BI integration", "Direct Lake.")])

S(1, 1, 'recall', "What is OneLake?", [
  ("One logical data lake for the whole tenant", "Correct: every workspace stores data in it."),
  ("A separate storage account each user must create", "OneLake is provided automatically."),
  ("A Power BI report gallery shared across teams", "That's not storage."),
  ("An on-premises file server used by Fabric", "OneLake is cloud storage.")],
  k="onelake meaning", d=0.25, s=35)
S(1, 1, 'recall', "What does a OneLake shortcut do?", [
  ("Points to data elsewhere without copying it", "Correct: e.g. ADLS, S3 or another lakehouse."),
  ("Copies data nightly from the source to OneLake", "Shortcuts don't copy."),
  ("Creates a desktop icon for a report", "Not that kind of shortcut."),
  ("Compresses files in a lakehouse to save space", "Not what it does.")],
  k="shortcut meaning", d=0.3, s=35)
S(1, 1, 'recall', "In what format are Fabric lakehouse and warehouse tables stored in OneLake?", [
  ("Delta Parquet", "Correct: an open format other engines can read."),
  ("CSV files with a header row", "Not the table format."),
  ("A proprietary .fab binary format", "Doesn't exist."),
  ("Excel workbooks in a hidden folder", "Tables aren't stored as workbooks.")],
  k="delta parquet", d=0.3, s=30)
S(1, 2, 'recall', "Which Fabric item gives full T-SQL with INSERT, UPDATE and multi-table transactions?", [
  ("Warehouse", "Correct."),
  ("SQL analytics endpoint of a lakehouse", "That endpoint is read-only for tables."),
  ("Dataflow Gen2", "A Power Query transformation tool."),
  ("Eventstream", "For streaming events.")],
  k="warehouse tsql", d=0.35)
S(1, 2, 'recall', "What can you do through a lakehouse's SQL analytics endpoint?", [
  ("Query its Delta tables with T-SQL", "Correct: read-only for the tables; views can be created."),
  ("Write new rows into lakehouse tables with INSERT", "Not supported through the endpoint."),
  ("Run Spark notebooks", "Notebooks use Spark, not the endpoint."),
  ("Upload files to the Files folder", "Done through the lakehouse UI or APIs.")],
  k="sql endpoint readonly", d=0.4, fact=True)
S(1, 2, 'recall', "Which Fabric tool offers low-code, Power Query-based data transformation?", [
  ("Dataflow Gen2", "Correct."),
  ("KQL queryset", "For Kusto queries."),
  ("Spark job definition", "Code-based."),
  ("Deployment pipeline", "For promoting content.")],
  k="dataflow gen2", d=0.25, s=30)
S(1, 2, 'recall', "Which Fabric item orchestrates copy and activity steps, much like Azure Data Factory?", [
  ("Data pipeline", "Correct."),
  ("Semantic model", "For BI models."),
  ("Warehouse", "Stores data."),
  ("Notebook", "Runs code; can be called by a pipeline.")],
  k="data pipeline", d=0.25, s=30)
S(1, 3, 'recall', "What is a Fabric capacity?", [
  ("A pool of compute that workspaces use", "Correct: sized by F SKU, measured in capacity units."),
  ("The maximum number of users per tenant", "Not what capacity means."),
  ("The storage quota of one workspace", "Storage is billed separately."),
  ("A licence needed to view reports", "Licensing is separate.")],
  k="capacity meaning", d=0.35, fact=True)
S(1, 3, 'recall', "Which workspace role can view content but not edit it?", [
  ("Viewer", "Correct."),
  ("Contributor", "Can edit items."),
  ("Member", "Can edit and share."),
  ("Admin", "Full control.")],
  k="workspace viewer", d=0.2, s=30)
S(1, 4, 'recall', "What does Direct Lake mode give a Power BI semantic model?", [
  ("Reads Delta tables without import refreshes", "Correct: near-import speed without copying data in."),
  ("Sends every visual as a query to the source database", "That's DirectQuery."),
  ("Imports all data into the model each night", "That's Import mode."),
  ("Runs reports offline on laptops", "Not related.")],
  k="direct lake", d=0.4)

L(2,
  know="Shortcuts versus copies; pipelines with the on-premises data gateway; mirroring; Eventstream and Eventhouse; writing Delta tables from notebooks; Lakehouse versus Warehouse writes; Direct Lake models; item sharing; deployment pipelines; Git integration.",
  do="Builds ingestion and transformation into lakehouses and warehouses, publishes semantic models and promotes content between environments.",
  indep="Works alone on routine Fabric engineering.",
  scope="A team's workspaces.",
  oos="Diagnosing capacity, fallback, sync and ingestion issues (L3).",
  mistakes=["Copying data a shortcut could reference", "Writing through the SQL endpoint", "Giving workspace roles when item sharing is enough", "Promoting by manual copy"],
  subs=[("Ingestion", "Shortcuts, pipelines, mirroring, streaming."),
        ("Storage and transformation", "Writing tables."),
        ("Semantic models", "Direct Lake models."),
        ("Security and lifecycle", "Sharing, deployment and Git.")])

S(2, 1, 'apply', "Parquet data already sits in ADLS Gen2 and must be usable in a lakehouse without duplication. What do you do?", [
  ("Create a OneLake shortcut", "Correct: no copy; data stays in ADLS."),
  ("Copy it nightly with a pipeline", "Duplicates data and adds delay."),
  ("Export it to CSV and upload it", "Loses types; duplicates."),
  ("Mirror the storage account", "Mirroring targets databases.")],
  k="shortcut adls", d=0.3)
S(2, 1, 'apply', "You need 50 tables from an on-premises SQL Server copied into a lakehouse daily. What do you use?", [
  ("A pipeline Copy activity through a gateway", "Correct: the on-premises data gateway reaches private sources."),
  ("A shortcut to the SQL Server", "Shortcuts point to storage, not SQL Server."),
  ("Direct Lake on SQL Server", "Direct Lake reads Delta in OneLake."),
  ("Upload backups to the Files folder", "Backups aren't tables.")],
  k="gateway copy", d=0.4)
S(2, 1, 'apply', "An Azure SQL Database must be replicated into OneLake continuously with little effort. What do you use?", [
  ("Mirroring", "Correct: near-real-time replica as Delta tables."),
  ("A daily full-copy pipeline", "Not continuous."),
  ("A shortcut to the database", "Not supported."),
  ("Dataflow Gen2 on refresh every minute", "Not built for this.")],
  k="mirroring", d=0.45, fact=True)
S(2, 1, 'apply', "IoT events must be queryable within seconds for operations dashboards. What do you build?", [
  ("Eventstream into an Eventhouse (KQL)", "Correct: the Real-Time Intelligence path."),
  ("A pipeline polling every hour", "Too slow."),
  ("Dataflow Gen2 on a schedule", "Batch."),
  ("Import mode semantic model refreshed nightly", "Far too slow.")],
  k="eventstream eventhouse", d=0.45, fact=True)
S(2, 2, 'apply', "A notebook has a cleaned DataFrame df. How do you save it as a lakehouse table?", [
  ("df.write.format('delta').saveAsTable('sales')", "Correct: appears under Tables."),
  ("df.to_csv('Files/sales.csv')", "Writes a file, not a table."),
  ("df.show() with save=True", "No such option."),
  ("INSERT INTO via the SQL endpoint", "The endpoint is read-only.")],
  k="notebook save table", d=0.35)
S(2, 2, 'apply', "A SQL-skilled team needs stored procedures and multi-table transactions to maintain tables. Where should the tables live?", [
  ("A Fabric Warehouse", "Correct: full T-SQL DML and transactions."),
  ("A lakehouse, updated through its SQL endpoint", "The endpoint can't write tables."),
  ("A Dataflow Gen2 staging area", "Not a store for this."),
  ("A KQL database", "Different engine and purpose.")],
  k="warehouse for tsql team", d=0.4)
S(2, 3, 'apply', "A 1-billion-row lakehouse table must back a report without a nightly import. Which storage mode?", [
  ("Direct Lake", "Correct: reads Delta files directly."),
  ("Import with daily refresh", "Copies data and needs refresh."),
  ("Live connection to Excel", "Not applicable."),
  ("Dual mode on a CSV", "Not applicable.")],
  k="direct lake choice", d=0.4)
S(2, 4, 'apply', "Analysts need read access to one warehouse, but not to the rest of the workspace. What do you do?", [
  ("Share the warehouse item with read permission", "Correct: item permissions without a workspace role."),
  ("Make them workspace Contributors", "Too much access."),
  ("Make them workspace Admins", "Far too much."),
  ("Export the data to Excel for them", "Copies and goes stale.")],
  k="item sharing", d=0.4)
S(2, 4, 'apply', "Content must move from dev to test to prod workspaces with controlled steps. What Fabric feature fits?", [
  ("Deployment pipelines", "Correct: stage-by-stage promotion with rules."),
  ("Copy items by hand", "Error-prone."),
  ("Shortcuts between workspaces", "Not a promotion tool."),
  ("Capacity reassignment", "Not related.")],
  k="deployment pipelines", d=0.35)
S(2, 4, 'apply', "Developers want version control and pull requests for workspace items. What do you set up?", [
  ("Git integration for the workspace", "Correct: Azure DevOps or GitHub."),
  ("A shared OneDrive folder", "No version control of items."),
  ("Daily export of item definitions to email", "Not version control."),
  ("Sensitivity labels on items", "Unrelated.")],
  k="git integration", d=0.35, fact=True)

L(3,
  know="Capacity Metrics app, smoothing and throttling; Direct Lake fallback and guardrails; SQL endpoint metadata sync; Tables versus Files areas; gateway connectivity; Spark pools and startup; file layout and V-Order; query folding; idempotent loads; OneLake permissions.",
  do="Diagnoses slow, failing, stale or duplicated data in Fabric and fixes the cause.",
  indep="Owns troubleshooting for a team's Fabric workloads.",
  scope="Production workspaces.",
  oos="Architecture and capacity strategy (L4-L5).",
  mistakes=["Buying a bigger SKU before finding the item", "Writing tables to Files", "Re-running append loads", "Breaking query folding early"],
  subs=[("Capacity and performance", "Throttling, Spark start and layout."),
        ("BI and SQL endpoint", "Fallback, sync and visibility."),
        ("Ingestion", "Gateways, folding and duplicates."),
        ("Access", "Permissions on data.")])

S(3, 1, 'analyse_debug', "Reports slow down every afternoon and users see throttling messages. How do you find the cause?", [
  ("Find top items in the Capacity Metrics app", "Correct: see which jobs use the capacity units."),
  ("Buy the next SKU straight away", "May just mask an inefficient item."),
  ("Restart the gateway", "Unrelated to capacity."),
  ("Delete old reports", "Not evidence-based.")],
  k="capacity metrics", d=0.4)
S(3, 1, 'analyse_debug', "Notebooks take several minutes to start in one workspace but seconds in others. What is a likely cause?", [
  ("It uses a custom pool, not the starter pool", "Correct: custom pools often need a cold start."),
  ("The lakehouse has too many tables", "Doesn't affect session start."),
  ("Direct Lake is enabled", "Unrelated."),
  ("Git integration is turned on", "Unrelated.")],
  k="spark pool start", d=0.5, fact=True)
S(3, 1, 'analyse_debug', "A lakehouse table written by many small appends has thousands of tiny files and slow queries. What helps?", [
  ("Run OPTIMIZE to compact files", "Correct: V-Order also helps reads."),
  ("Move the table into Files", "Then it isn't a table."),
  ("Switch the report to Import", "Hides the table problem."),
  ("Add a workspace Admin", "Unrelated.")],
  k="fabric optimize", d=0.4)
S(3, 2, 'analyse_debug', "A Direct Lake report becomes slow; trace shows queries running in DirectQuery mode. What is happening?", [
  ("It fell back to DirectQuery", "Correct: e.g. SQL views used or guardrails exceeded."),
  ("Direct Lake always runs as DirectQuery", "It normally reads files directly."),
  ("The gateway is offline", "Direct Lake doesn't use a gateway."),
  ("The report has too many pages", "Page count isn't the trigger.")],
  k="direct lake fallback", d=0.6, fact=True)
S(3, 2, 'analyse_debug', "A notebook updated a table, but queries through the SQL analytics endpoint show old data for a short time. Why?", [
  ("Endpoint metadata sync lags behind", "Correct: it catches up after sync."),
  ("Notebook writes are rolled back", "They committed."),
  ("Delta doesn't support updates", "It does."),
  ("The endpoint caches results for a day", "Not the behaviour.")],
  k="endpoint sync lag", d=0.55, fact=True)
S(3, 2, 'analyse_debug', "A team wrote data to Files/sales/ as Parquet but it doesn't appear in the SQL endpoint or semantic model. Why?", [
  ("Only Delta tables under Tables appear", "Correct: load it as a Delta table."),
  ("Parquet files are blocked in Fabric", "They're allowed in Files."),
  ("The endpoint needs a restart", "Not the cause."),
  ("The workspace is on the wrong capacity", "Unrelated.")],
  k="files vs tables", d=0.4)
S(3, 3, 'analyse_debug', "A pipeline copying from on-premises SQL fails with a connection error since last night. What do you check first?", [
  ("Whether the gateway is online", "Correct: and that the connection uses it."),
  ("Whether OneLake is full", "Storage isn't the issue."),
  ("Whether Direct Lake is enabled", "Unrelated."),
  ("Whether the notebook kernel crashed", "Pipeline copy doesn't use a notebook.")],
  k="gateway offline", d=0.35)
S(3, 3, 'analyse_debug', "A Dataflow Gen2 refresh got much slower after someone added a custom column step early in the query. What is likely?", [
  ("Query folding broke", "Correct: later steps now run in the mashup engine."),
  ("Dataflows can't add columns", "They can."),
  ("The capacity was deleted", "It would fail."),
  ("OneLake throttles dataflows", "Not the cause.")],
  k="folding broken", d=0.55)
S(3, 3, 'analyse_debug', "After a failed run was retried, the sales table has duplicate rows for that day. The Copy activity appends. What is the fix?", [
  ("Make the load idempotent", "Correct: overwrite the day or upsert by key."),
  ("Retry less often", "Duplicates still happen."),
  ("Add DISTINCT to every report", "Hides the issue."),
  ("Increase the capacity SKU", "Unrelated.")],
  k="idempotent load", d=0.4)
S(3, 4, 'analyse_debug', "A workspace Viewer can query the SQL endpoint but can't read the lakehouse with Spark. Why?", [
  ("Viewer doesn't grant OneLake read access", "Correct: grant ReadAll or a data access role."),
  ("Spark is switched off for every Viewer", "There's no such switch; data access is the gap."),
  ("The lakehouse is in another region", "Not the cause."),
  ("The table has no rows", "Would still be readable.")],
  k="onelake read access", d=0.6, fact=True)

L(4,
  know="Lakehouse versus Warehouse; Direct Lake versus Import; workspace and capacity layout; incremental load patterns; workspace role design; capacity triage; Git-based CI/CD with deployment pipelines; OneLake security, RLS/OLS and sensitivity labels; cost controls; migration from Synapse and ADF.",
  do="Designs Fabric solutions for teams and reviews others' designs.",
  indep="Leads Fabric design for a domain.",
  scope="Production Fabric estates for several teams.",
  oos="Tenant-wide strategy (L5).",
  mistakes=["Full reloads every night", "Everyone as Admin", "Prod and dev on one capacity", "No promotion process"],
  subs=[("Architecture choices", "Items, modes and layout."),
        ("Design review", "Spotting flaws."),
        ("Operations", "Capacity triage and cost."),
        ("Lifecycle and security", "CI/CD, security, migration.")])

S(4, 1, 'tradeoff_scenario', "A team of T-SQL developers needs multi-table transactions; another team uses Spark. Where should each work?", [
  ("Warehouse for T-SQL; lakehouse for Spark", "Correct: both store Delta in OneLake, so data is shared."),
  ("Everyone in a lakehouse, writing T-SQL through the endpoint", "The endpoint can't write."),
  ("Everyone in a Warehouse, including Spark jobs", "Spark writes to lakehouses."),
  ("Separate tenants for each team", "Loses sharing.")],
  k="lakehouse vs warehouse", d=0.45)
S(4, 1, 'tradeoff_scenario', "A 2-billion-row model needs fresh data hourly and fast visuals. Direct Lake or Import?", [
  ("Direct Lake, watching guardrails and fallback", "Correct: no hourly imports; must stay within limits."),
  ("Import with hourly full refresh", "Heavy refreshes on this size."),
  ("DirectQuery to the source system", "Slow visuals."),
  ("Export the table to Excel each hour", "Manual, stale and can't hold 2 billion rows.")],
  k="direct lake vs import", d=0.55, fact=True)
S(4, 1, 'tradeoff_scenario', "Dev experiments keep throttling production reports on a shared capacity. What layout do you choose?", [
  ("Separate capacities for prod and non-prod", "Correct: isolates prod; pause dev capacity when idle."),
  ("One bigger capacity for everything", "Dev can still crowd out prod."),
  ("Ban notebooks in dev", "Blocks development."),
  ("Move prod to Import mode", "Doesn't stop contention.")],
  k="capacity layout", d=0.45)
S(4, 2, 'spot_the_flaw', "Review this nightly pipeline design for a 500 GB source table. What is the flaw?", [
  ("It reloads all 500 GB every night", "Correct: use a watermark or CDC for incremental loads."),
  ("Copy activity can't write to lakehouses", "It can."),
  ("Overwrite isn't allowed on tables", "It is."),
  ("Nightly is too often for any pipeline", "Nightly schedules are normal.")],
  k="full reload flaw", d=0.35,
  code="Copy activity\n  source: SELECT * FROM dbo.Transactions   -- 500 GB, grows daily\n  sink:   Lakehouse table Transactions, mode = Overwrite\n  schedule: daily 01:00", lang="text")
S(4, 2, 'spot_the_flaw', "Review this workspace access list. What is the flaw?", [
  ("Everyone has Admin", "Correct: least privilege; most need Viewer or Contributor."),
  ("Groups can't be added to workspaces", "They can."),
  ("Admins can't use notebooks", "They can."),
  ("Workspaces may only have one member", "Workspaces can have many members.")],
  k="all admin flaw", d=0.3,
  code="Workspace: Sales-Prod\n  Admin: All-Sales-Staff (420 people)\n  Admin: Contractors-Group", lang="text")
R(4, 3, "Order the steps to deal with a throttled capacity.", [
  ("Check the Capacity Metrics app", "Measure first."),
  ("Find the top-consuming items", "Narrow down."),
  ("Optimise or reschedule those items", "Fix the cause."),
  ("Scale the SKU only if still needed", "Last resort.")],
  k="throttle triage", d=0.4)
R(4, 4, "Order a Git-based release flow for Fabric items.", [
  ("Develop in a feature workspace synced to a branch", "Isolated work."),
  ("Open a pull request for review", "Quality gate."),
  ("Deploy to test and validate", "Prove it works."),
  ("Promote to production", "Release.")],
  k="release flow", d=0.4)
M(4, 4, "Which controls secure Fabric data? Select all that apply.", ok=[
  ("Least-privilege workspace roles", "Correct."),
  ("Row-level security in semantic models", "Correct."),
  ("Sensitivity labels on items", "Correct.")], bad=[
  ("Sharing one service account's password", "No accountability."),
  ("Giving all users Admin to avoid tickets", "Over-privilege.")],
  k="fabric security", d=0.4, s=100)
M(4, 3, "Which reduce Fabric capacity cost? Select all that apply.", ok=[
  ("Pause non-prod capacity when idle", "Correct."),
  ("Spread heavy jobs out of peak hours", "Correct."),
  ("Reserved pricing for steady capacity", "Correct.")], bad=[
  ("Run all refreshes at 9 a.m.", "Creates peaks."),
  ("Always size for the busiest minute", "Overpays.")],
  k="fabric cost", d=0.4, s=100, fact=True)
M(4, 4, "Moving from Synapse and ADF to Fabric, what should you check? Select all that apply.", ok=[
  ("Which pipeline activities and connectors are supported", "Correct."),
  ("How Spark code and libraries carry over", "Correct."),
  ("How security maps to workspaces and items", "Correct.")], bad=[
  ("Nothing; migration is automatic", "It isn't fully automatic."),
  ("Only report colours", "Irrelevant.")],
  k="synapse migration", d=0.5, s=110, fact=True)

L(5,
  know="Fabric versus existing Azure data services; capacity strategy; domains, endorsement and Purview; data mesh with OneLake; tenant settings; workspace and environment standards.",
  do="Sets Fabric adoption strategy, capacity and governance model and defends trade-offs.",
  indep="Sets direction for the organisation's analytics platform.",
  scope="Tenant-wide Fabric estate.",
  oos="Building individual items (L2-L4).",
  mistakes=["Adopting without a migration case", "One capacity for everything", "Open tenant settings", "Copying data between domains"],
  subs=[("Adoption strategy", "Whether and how to adopt."),
        ("Capacity strategy", "Sizing and allocation."),
        ("Governance", "Domains, endorsement, catalog."),
        ("Self-service", "Tenant settings and enablement."),
        ("Standards", "Naming and environments.")])

J(5, 1, 'tradeoff_scenario', "You run Synapse, ADF and Power BI Premium. Should you move to Fabric? Choose and justify.", [
  ("Phase in Fabric where it adds value", "Correct: new work first; migrate when the case is proven."),
  ("Move everything this quarter", "High risk; feature gaps possible."),
  ("Never adopt; current tools work", "Ignores platform direction and benefits."),
  ("Run everything twice in both", "Doubles cost.")],
  rubric=[("Value case", 2, "OneLake, Direct Lake, unified capacity", "Partial", "None"),
          ("Risk", 2, "Feature parity, migration effort", "Partial", "None"),
          ("Plan", 1, "Phasing and success criteria", "Brief", "None")],
  strong="New projects start on Fabric. Existing Synapse and ADF move when a feature or cost case is proven.",
  weak="Move now.", k="fabric adoption", d=0.55, fact=True)
J(5, 2, 'case_study', "Eight business units share one F64 and fight over throttling. What capacity strategy do you set? Choose and justify.", [
  ("Capacities split by criticality", "Correct: isolates critical work; owners see cost."),
  ("Buy a bigger shared capacity", "Contention returns."),
  ("One capacity per report", "Unmanageable."),
  ("First come, first served", "Unfair and unpredictable.")],
  rubric=[("Isolation", 2, "Separates critical from experimental work", "Partial", "None"),
          ("Cost ownership", 2, "Chargeback by unit", "Partial", "None"),
          ("Monitoring", 1, "Metrics app and reviews", "Brief", "None")],
  strong="Critical prod workloads get their own capacity, units share a non-prod capacity that pauses overnight, and each pays its share.",
  weak="Buy more.", k="capacity strategy", d=0.5)
J(5, 3, 'case_study', "Hundreds of workspaces exist and nobody knows which datasets are trustworthy. What governance do you set? Choose and justify.", [
  ("Domains, endorsement and a catalog", "Correct: findable, owned, trusted data."),
  ("Delete half the workspaces", "Loses work."),
  ("A spreadsheet of good datasets", "Goes stale."),
  ("Ban new workspaces", "Blocks teams.")],
  rubric=[("Structure", 2, "Domains and ownership", "Partial", "None"),
          ("Trust signals", 2, "Endorsement and certification process", "Partial", "None"),
          ("Discovery", 1, "Catalog and lineage", "Brief", "None")],
  strong="Group workspaces into domains with owners, certify datasets through a light review, and use the catalog and lineage so people find certified data first.",
  weak="Clean up.", k="fabric governance", d=0.5, fact=True)
J(5, 4, 'tradeoff_scenario', "Who should be allowed to create Fabric items? Choose and justify.", [
  ("Enabled groups with training, under guardrails", "Correct: self-service with control."),
  ("Everyone in the tenant", "Sprawl and cost."),
  ("Only the central BI team", "Bottleneck."),
  ("Nobody until a full policy is written", "Blocks value.")],
  rubric=[("Balance", 2, "Self-service versus control", "Partial", "None"),
          ("Mechanism", 2, "Tenant settings scoped to groups", "Partial", "None"),
          ("Enablement", 1, "Training and templates", "Brief", "None")],
  strong="Tenant settings allow creation for trained groups, with templates and capacity guardrails.",
  weak="Everyone.", k="self service scope", d=0.45)
J(5, 3, 'case_study', "Domains want each other's data. Copy it between workspaces, or use shortcuts? Choose and justify.", [
  ("Shortcuts to owned data products", "Correct: one copy, clear ownership."),
  ("Copy everything nightly", "Duplicates and drift."),
  ("One workspace for all domains", "Loses ownership."),
  ("Email extracts between domains", "Uncontrolled copies with no lineage.")],
  rubric=[("Single source", 2, "Avoids copies", "Partial", "None"),
          ("Ownership", 2, "Domains publish products", "Partial", "None"),
          ("Security", 1, "Access through shortcuts and roles", "Brief", "None")],
  strong="Domains publish curated tables as products and consumers shortcut to them, so there's one copy and one owner.",
  weak="Copy.", k="shortcuts mesh", d=0.5)
S(5, 5, 'strategy_standards', "What should the workspace standard define?", [
  ("Naming, environment split and owners", "Correct: e.g. Sales-Dev, Sales-Prod with owners."),
  ("Colours of report themes", "Cosmetic."),
  ("One workspace per person", "Sprawl."),
  ("No standard; let names emerge", "Chaos.")],
  k="workspace standard", d=0.3)
S(5, 4, 'strategy_standards', "How should tenant settings be managed?", [
  ("Reviewed changes, scoped to groups", "Correct: deliberate and auditable."),
  ("Defaults left as shipped forever", "May not fit policy."),
  ("Changed by any admin when asked", "No control."),
  ("Everything enabled for everyone", "Risky.")],
  k="tenant settings", d=0.35)
S(5, 5, 'strategy_standards', "Which environment standard should production content follow?", [
  ("Promotion through Git and deployment pipelines", "Correct: no direct edits in prod."),
  ("Edits directly in prod workspaces", "No review."),
  ("Copy-paste from personal workspaces", "Uncontrolled."),
  ("Monthly manual exports", "Slow.")],
  k="environment standard", d=0.35)
M(5, 2, "Which metrics guide Fabric capacity planning? Select all that apply.", ok=[
  ("CU use and throttling events", "Correct."),
  ("Top items by consumption", "Correct."),
  ("Growth in users and workloads", "Correct.")], bad=[
  ("Number of report pages", "Not a driver."),
  ("Workspace name length", "Irrelevant.")],
  k="capacity planning metrics", d=0.4, s=110)
M(5, 3, "Which belong in Fabric data governance? Select all that apply.", ok=[
  ("Domains with named owners", "Correct."),
  ("Endorsement and certification", "Correct."),
  ("Sensitivity labels and lineage", "Correct.")], bad=[
  ("Unrestricted export to personal storage", "Data leaks."),
  ("No ownership for shared datasets", "No accountability.")],
  k="fabric governance standard", d=0.4, s=110)
