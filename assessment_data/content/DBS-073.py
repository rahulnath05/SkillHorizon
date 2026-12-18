from dsl import L, S, M, R, J
SKILL = 'DBS-073'  # Databricks

L(1,
  know="Workspaces, notebooks, all-purpose versus job compute, SQL warehouses, DBUs, auto-termination; Delta Lake ACID tables, history and time travel; Unity Catalog's three-level namespace and volumes.",
  do="Runs notebooks on existing compute, queries Delta tables, and looks at a table's history with guidance.",
  indep="Works with guidance in a shared workspace.",
  scope="Development notebooks and tables.",
  oos="MERGE, ingestion, jobs, grants and table maintenance (L2).",
  mistakes=["Running scheduled work on all-purpose clusters", "Leaving clusters running", "Using two-level names under Unity Catalog", "Thinking Delta is a separate database"],
  subs=[("Platform and compute", "Compute types, billing and termination."),
        ("Delta Lake basics", "ACID tables, history and time travel."),
        ("Unity Catalog basics", "Namespace and volumes."),
        ("Notebooks", "Languages and cells.")])

S(1, 1, 'recall', "Which compute type suits a nightly scheduled pipeline best?", [
  ("Job compute", "Correct: created for the run and cheaper per DBU."),
  ("An all-purpose cluster kept running all day", "Costs more and stays up."),
  ("A SQL warehouse for every Python task", "SQL warehouses run SQL, not Python notebooks."),
  ("Your laptop connected by remote desktop", "Not Databricks compute.")],
  k="job compute", d=0.3)
S(1, 1, 'recall', "What is a DBU?", [
  ("A Databricks Unit of billed processing", "Correct: usage is metered in DBUs per hour."),
  ("A Delta backup utility", "No such tool."),
  ("A database user account", "Not what DBU means."),
  ("A unit of disk storage in DBFS", "Storage is billed by your cloud provider.")],
  k="dbu meaning", d=0.25, s=30, fact=True)
S(1, 1, 'recall', "What compute does Databricks provide specifically for SQL and BI queries?", [
  ("SQL warehouses", "Correct: serve Databricks SQL and BI tools."),
  ("Delta Live warehouses", "Not a compute type."),
  ("Notebook kernels", "Not a separate compute product."),
  ("MLflow servers", "MLflow tracks ML experiments.")],
  k="sql warehouse", d=0.3, s=30)
S(1, 1, 'recall', "What does auto-termination on a cluster do?", [
  ("Shuts it down after idle minutes", "Correct: stops paying for idle compute."),
  ("Kills jobs that run past a time limit", "That's a job timeout."),
  ("Deletes the cluster's notebooks", "Notebooks aren't stored on clusters."),
  ("Restarts the cluster every night", "Not what it does.")],
  k="auto termination", d=0.25, s=30)
S(1, 2, 'recall', "What does Delta Lake add on top of Parquet files?", [
  ("ACID transactions via a transaction log", "Correct: plus time travel and schema enforcement."),
  ("A proprietary file format replacing Parquet", "Data files stay Parquet."),
  ("A separate database server process", "No server; it's a table format."),
  ("Automatic encryption of every column", "Not what Delta adds.")],
  k="delta lake meaning", d=0.3, s=35)
S(1, 2, 'recall', "Which command lists a Delta table's versions and the operations that made them?", [
  ("DESCRIBE HISTORY", "Correct."),
  ("SHOW VERSIONS", "Not valid."),
  ("SELECT * FROM delta_log", "Not a queryable table."),
  ("EXPLAIN TABLE", "Not valid.")],
  k="describe history", d=0.3, s=30)
S(1, 2, 'recall', "How do you query a Delta table as of version 5?", [
  ("SELECT * FROM t VERSION AS OF 5", "Correct: Delta time travel."),
  ("SELECT * FROM t AT(VERSION => 5)", "Snowflake-style syntax."),
  ("SELECT * FROM t WHERE _version = 5", "No such column."),
  ("SELECT * FROM HISTORY(t, 5)", "Not valid.")],
  k="delta version as of", d=0.35, s=35)
S(1, 3, 'recall', "What naming pattern does Unity Catalog use for tables?", [
  ("catalog.schema.table", "Correct: three-level namespace."),
  ("database.table", "Legacy Hive two-level naming."),
  ("workspace.table", "Not valid."),
  ("schema.catalog.table", "Wrong order.")],
  k="uc namespace", d=0.25, s=30)
S(1, 3, 'recall', "Where should non-tabular files such as CSVs and images live under Unity Catalog?", [
  ("In a Unity Catalog volume", "Correct: governed file storage."),
  ("Inside a notebook cell", "Not storage."),
  ("In the cluster's local disk", "Lost on termination."),
  ("In the SQL warehouse cache", "Not storage.")],
  k="uc volumes", d=0.35, s=35, fact=True)
S(1, 4, 'recall', "In a Python notebook, how do you run one cell as SQL?", [
  ("Start the cell with %sql", "Correct: a magic command switches the cell's language."),
  ("Rename the notebook to .sql", "Changes the default language, not one cell."),
  ("Write SQL; Python runs it automatically", "Python would error."),
  ("Install a SQL plugin on the cluster", "Not needed.")],
  k="sql magic", d=0.2, s=30)

L(2,
  know="MERGE INTO; Auto Loader; liquid clustering and OPTIMIZE; VACUUM and retention; schema evolution; declarative pipelines with expectations; jobs with task dependencies; Unity Catalog grants; secrets; cluster policies.",
  do="Builds incremental pipelines and jobs, maintains Delta tables and sets up team access.",
  indep="Works alone on routine data engineering in Databricks.",
  scope="A team's catalogs, jobs and compute.",
  oos="Diagnosing skew, file problems, conflicts and access errors (L3).",
  mistakes=["Full overwrites instead of MERGE", "VACUUM with tiny retention", "Secrets in code", "Unrestricted cluster creation"],
  subs=[("Delta operations", "MERGE, layout, VACUUM and schema."),
        ("Ingestion and pipelines", "Auto Loader and expectations."),
        ("Orchestration", "Jobs with tasks."),
        ("Governance and security", "Grants, secrets and policies.")])

S(2, 1, 'apply', "Upsert today's changes from 'updates' into the Delta table 'customers' by id. Which statement?", [
  ("MERGE INTO customers USING updates ON id match", "Correct: WHEN MATCHED UPDATE, WHEN NOT MATCHED INSERT."),
  ("INSERT OVERWRITE customers SELECT * FROM updates", "Replaces the whole table with today's changes."),
  ("UPDATE customers FROM updates", "Not valid Delta SQL."),
  ("COPY INTO customers FROM updates", "COPY INTO loads files.")],
  k="delta merge", d=0.35)
S(2, 1, 'apply', "A new 3 TB Delta table is filtered mostly by customer_id and event_date. What layout do you choose?", [
  ("Liquid clustering on those columns", "Correct: CLUSTER BY (customer_id, event_date); adapts as data grows."),
  ("Partition by customer_id", "Too many tiny partitions."),
  ("Partition by event_date and customer_id together", "Explodes partition count."),
  ("No layout; Delta sorts automatically", "It doesn't, unless configured.")],
  k="liquid clustering", d=0.5, fact=True)
S(2, 1, 'apply', "What happens after running VACUUM on a Delta table with the default retention?", [
  ("Files older than 7 days that aren't current are deleted", "Correct: time travel beyond that window stops working."),
  ("Every old version is kept forever for time travel", "VACUUM removes them."),
  ("Current data files are compacted", "That's OPTIMIZE."),
  ("The table's statistics are recalculated", "That's ANALYZE.")],
  k="vacuum retention", d=0.45, fact=True)
S(2, 1, 'apply', "A source added a new column and your append should accept it. What do you set?", [
  ("option('mergeSchema', 'true')", "Correct: adds new columns on write."),
  ("option('overwriteSchema', 'true') on an append", "For replacing schemas on overwrite."),
  ("Drop and recreate the table daily", "Loses history."),
  ("Cast every column to string", "Loses typing.")],
  k="merge schema", d=0.4)
S(2, 2, 'apply', "New JSON files land in cloud storage all day. How do you ingest only new files incrementally?", [
  ("Auto Loader (cloudFiles) with a checkpoint", "Correct: tracks processed files."),
  ("spark.read.json on the folder every hour", "Rereads everything."),
  ("A notebook that lists files and compares names manually", "Fragile."),
  ("dbutils.fs.cp the folder into a table", "Copying files isn't loading.")],
  k="auto loader", d=0.35)
S(2, 2, 'apply', "In a declarative (DLT/Lakeflow) pipeline, rows with a null order_id must be dropped and counted. What do you use?", [
  ("An expectation with expect_or_drop", "Correct: drops failing rows and records metrics."),
  ("A try/except around the table definition", "Doesn't filter rows."),
  ("A WHERE clause with no metrics", "Drops rows silently."),
  ("expect_or_fail on order_id", "Fails the whole update.")],
  k="expectations drop", d=0.45, fact=True)
S(2, 3, 'apply', "Ingest, transform and publish must run in order nightly, and publish only if transform succeeds. What do you build?", [
  ("One job with three dependent tasks", "Correct: task dependencies and retries."),
  ("Three separate jobs scheduled ten minutes apart", "Breaks if a step runs long."),
  ("One notebook that calls the others with sleep()", "Fragile."),
  ("A SQL alert that starts the next step", "Alerts aren't orchestration.")],
  k="multi task job", d=0.35)
S(2, 4, 'apply', "The group 'analysts' must read main.sales.orders. Which grants are needed?", [
  ("USE CATALOG, USE SCHEMA, then SELECT", "Correct: access needs all three levels."),
  ("SELECT on the table, nothing else", "Missing USE CATALOG and USE SCHEMA."),
  ("ALL PRIVILEGES on the metastore", "Far too much."),
  ("Workspace admin for the group", "Not data access.")],
  k="uc grants", d=0.4)
S(2, 4, 'apply', "A notebook needs a database password. How should it get it?", [
  ("dbutils.secrets.get(scope, key)", "Correct: secrets are redacted in output."),
  ("Hard-code it in the first cell", "Leaks in source control."),
  ("Store it in a widget default value", "Visible to users."),
  ("Put it in a Delta table", "Not a secret store.")],
  k="secrets", d=0.3)
S(2, 4, 'apply', "Teams keep creating huge GPU clusters for simple ETL. How do you limit what they can create?", [
  ("Cluster policies", "Correct: restrict node types, sizes and settings."),
  ("A wiki page of recommended sizes", "Not enforced."),
  ("Delete large clusters every Friday", "Reactive."),
  ("Revoke notebook access", "Blocks work.")],
  k="cluster policies", d=0.35)

L(3,
  know="Spark UI stages and tasks; skew and AQE; shuffle partitions; driver memory; small files and compaction; write conflicts; VACUUM impact; checkpoints; Unity Catalog privilege errors; compute cost causes.",
  do="Diagnoses slow, failing, costly or incorrect Databricks workloads and fixes them.",
  indep="Owns troubleshooting for a team's workloads.",
  scope="Production jobs and tables.",
  oos="Platform design and migration strategy (L4-L5).",
  mistakes=["Throwing bigger clusters at skew", "collect() on big data", "Deleting checkpoints", "VACUUM RETAIN 0 HOURS"],
  subs=[("Spark performance", "Skew, memory and partitions."),
        ("Delta table health", "Files, conflicts and schemas."),
        ("Ingestion", "Checkpoints."),
        ("Access and cost", "Privilege errors and spend.")])

S(3, 1, 'analyse_debug', "In the Spark UI, one task in a join stage runs 40 minutes while 199 finish in a minute. What is likely wrong?", [
  ("Data skew on the join key", "Correct: one key has most rows; use AQE skew handling or salting."),
  ("The cluster has too many workers", "More workers don't fix one hot task."),
  ("Delta time travel is enabled", "Irrelevant."),
  ("The notebook language is Python", "Language doesn't cause this.")],
  k="skew task", d=0.45)
S(3, 1, 'analyse_debug', "A notebook fails with driver out of memory on this line. Why?", [
  ("toPandas pulls all rows to the driver", "Correct: aggregate or sample in Spark first."),
  ("Pandas can't read Delta tables", "That's not the error."),
  ("The workers are too small", "The driver failed."),
  ("Unity Catalog blocks pandas conversions", "There is no such block; the driver ran out of memory.")],
  k="driver oom", d=0.4,
  code="pdf = spark.table('main.web.events').toPandas()   # 900 million rows", lang="python")
S(3, 1, 'analyse_debug', "A small daily job (2 GB) spends most time on 200 tiny shuffle tasks. AQE is off. What do you change?", [
  ("Enable AQE to coalesce shuffle partitions", "Correct: or lower spark.sql.shuffle.partitions."),
  ("Increase shuffle partitions to 2000", "Makes it worse."),
  ("Switch to a GPU cluster", "Wrong problem."),
  ("Run VACUUM before each run of the job", "VACUUM doesn't affect shuffle tasks.")],
  k="shuffle partitions", d=0.5)
S(3, 2, 'analyse_debug', "A table has 2 million files averaging 50 KB, and queries are slow. What is the fix?", [
  ("Compact with OPTIMIZE or auto-compaction", "Correct: fewer, larger files."),
  ("Run VACUUM to remove small files", "VACUUM removes old unreferenced files only."),
  ("Add more partitions", "Usually makes small files worse."),
  ("Convert the table to CSV files", "Loses Delta features and is slower.")],
  k="small files", d=0.4)
S(3, 2, 'analyse_debug', "Two jobs MERGE into the same table at the same time and one fails with ConcurrentAppendException. What is happening?", [
  ("Both wrote to the same files; one conflicted", "Correct: separate their data ranges, serialise, or retry."),
  ("The table's transaction log is corrupted", "Delta's optimistic concurrency prevented corruption."),
  ("MERGE isn't allowed on Delta", "It is."),
  ("The cluster ran out of memory", "Different error.")],
  k="write conflict", d=0.55)
S(3, 2, 'analyse_debug', "After someone ran VACUUM ... RETAIN 0 HOURS, VERSION AS OF queries fail with file-not-found. Why?", [
  ("Old versions' files were deleted", "Correct: history beyond retention is gone."),
  ("Time travel needs a cluster restart", "Restarting doesn't restore deleted files."),
  ("The version numbers were reset to zero", "Versions remain in the log."),
  ("The table moved catalogs", "No evidence.")],
  k="vacuum zero retention", d=0.45)
S(3, 2, 'analyse_debug', "An append fails with: A schema mismatch detected when writing to the Delta table. What does it mean?", [
  ("Incoming columns or types differ from the table", "Correct: fix the source or allow evolution deliberately."),
  ("The table is locked by a reader", "Readers don't lock."),
  ("Delta tables can't be appended to", "Appends are standard."),
  ("Auto Loader is required", "Not for this.")],
  k="schema mismatch", d=0.35)
S(3, 3, 'analyse_debug', "Someone deleted an Auto Loader stream's checkpoint folder. On restart, row counts doubled. Why?", [
  ("The stream forgot processed files and reread all", "Correct: never delete checkpoints casually."),
  ("Auto Loader duplicates rows by design", "It doesn't."),
  ("The table's schema changed", "Not the cause."),
  ("The cluster restarted twice during the run", "Restarts alone don't duplicate with a checkpoint.")],
  k="checkpoint deleted", d=0.45)
S(3, 4, 'analyse_debug', "A user has SELECT on main.hr.salaries but gets PERMISSION_DENIED. What is missing?", [
  ("USE CATALOG or USE SCHEMA", "Correct: needed on the parents."),
  ("Workspace admin rights", "Not needed for data access."),
  ("A bigger SQL warehouse", "Not a permission."),
  ("A Hive metastore grant", "UC tables use UC grants.")],
  k="uc denied parents", d=0.4)
S(3, 4, 'analyse_debug', "Compute costs tripled. Billing shows a large all-purpose cluster running 24/7 that runs four scheduled jobs. What fixes it?", [
  ("Move the jobs to job compute", "Correct: and set auto-termination on interactive clusters."),
  ("Make the cluster bigger so jobs finish sooner", "Still runs 24/7."),
  ("Delete the jobs", "Breaks pipelines."),
  ("Switch notebooks to SQL", "Language isn't the cost driver.")],
  k="all purpose cost", d=0.35)

L(4,
  know="Serverless versus classic compute; metastore, catalog and workspace layout; liquid clustering versus partitioning; incremental write patterns; Hive metastore to Unity Catalog migration; cost controls; Asset Bundles and CI/CD; pipeline data quality.",
  do="Designs Databricks platforms and pipelines for teams and reviews others' code and designs.",
  indep="Leads Databricks design for a domain and coaches others.",
  scope="Production workspaces for several teams.",
  oos="Organisation-wide platform strategy (L5).",
  mistakes=["Overwrite instead of incremental writes", "Secrets in notebooks", "Resizing before diagnosing", "Editing production notebooks by hand"],
  subs=[("Compute and cost", "Compute choices and cost controls."),
        ("Governance", "Catalog layout and migration."),
        ("Performance", "Layout and tuning order."),
        ("Engineering practice", "Writes, CI/CD and quality.")])

S(4, 1, 'tradeoff_scenario', "Short, frequent jobs spend more time starting clusters than running. Serverless job compute, or classic job clusters?", [
  ("Serverless: fast start, less control", "Correct: you give up some configuration options."),
  ("Classic, with bigger nodes to start faster", "Node size doesn't cut start time."),
  ("One all-purpose cluster for all of them", "Costs more and shares failures."),
  ("Run them on a SQL warehouse", "Not for Python jobs.")],
  k="serverless jobs", d=0.45, fact=True)
S(4, 2, 'tradeoff_scenario', "How should catalogs be laid out for 10 domains with dev, test and prod?", [
  ("Catalogs per environment and domain", "Correct: e.g. prod_sales; clean grants and isolation."),
  ("One catalog per developer", "Sprawl."),
  ("One catalog for everything", "Weak isolation."),
  ("A separate metastore per team in one region", "One metastore per region is the model.")],
  k="catalog layout", d=0.5, fact=True)
S(4, 3, 'tradeoff_scenario', "A 5 TB table is partitioned by date, but most days are tiny and a few are huge. What do you change to?", [
  ("Liquid clustering instead of partitions", "Correct: avoids skewed partitions; costs some clustering compute."),
  ("Partition by hour", "More tiny partitions."),
  ("Keep it; partition skew is harmless", "It isn't."),
  ("Split into one table per day", "Unmanageable.")],
  k="liquid vs partition", d=0.55, fact=True)
S(4, 4, 'spot_the_flaw', "This runs daily to add yesterday's orders. What is the flaw?", [
  ("Overwrite replaces the whole table", "Correct: use MERGE or replaceWhere for the date."),
  ("saveAsTable can't write Delta", "It can."),
  ("Filtering by date is slow", "Not the flaw."),
  ("Spark can't read the 'orders_raw' table", "It can.")],
  k="overwrite flaw", d=0.35,
  code="(spark.table('orders_raw')\n   .where(\"order_date = current_date() - 1\")\n   .write.mode('overwrite')\n   .saveAsTable('prod.sales.orders'))", lang="python")
S(4, 2, 'spot_the_flaw', "Review this notebook cell. What is the flaw?", [
  ("The storage key is in plain code", "Correct: use secrets or UC storage credentials."),
  ("spark.conf can't set storage keys", "It can; that's the issue."),
  ("abfss paths aren't supported", "They are."),
  ("The key should be written in uppercase", "Case is irrelevant; exposure is the flaw.")],
  k="hardcoded key flaw", d=0.3,
  code="spark.conf.set(\n  'fs.azure.account.key.mylake.dfs.core.windows.net',\n  'Zm9vYmFyMTIzNDU2Nzg5MA==EXAMPLEKEY')", lang="python")
R(4, 2, "Order the steps to migrate from the Hive metastore to Unity Catalog.", [
  ("Inventory tables, jobs and permissions", "Know the estate first."),
  ("Create catalogs and storage credentials", "Prepare the target."),
  ("Upgrade tables and grants", "Move data objects."),
  ("Switch jobs, then retire the old metastore", "Cut over last.")],
  k="hms to uc", d=0.5)
R(4, 3, "Order the steps to fix a slow Spark job.", [
  ("Find the slow stage in the Spark UI", "Locate."),
  ("Check skew and spill there", "Diagnose."),
  ("Check file layout of the inputs", "Data layout."),
  ("Resize compute only if still needed", "Last resort.")],
  k="perf order", d=0.4)
M(4, 1, "Which controls keep Databricks compute costs in check? Select all that apply.", ok=[
  ("Cluster policies with size limits", "Correct."),
  ("Auto-termination on interactive clusters", "Correct."),
  ("Job compute for scheduled work", "Correct.")], bad=[
  ("One big always-on cluster for everyone", "Pays for idle."),
  ("Disabling usage tags", "Hides cost owners.")],
  k="compute cost controls", d=0.35, s=100)
M(4, 4, "Which practices belong in Databricks CI/CD? Select all that apply.", ok=[
  ("Asset Bundles to deploy jobs as code", "Correct."),
  ("Git folders for notebook source", "Correct."),
  ("Automated tests before promotion", "Correct.")], bad=[
  ("Editing production notebooks in place", "No review or rollback."),
  ("Copying notebooks between workspaces by hand", "Error-prone.")],
  k="cicd practices", d=0.4, s=100, fact=True)
M(4, 4, "Which make pipeline data quality visible and safe? Select all that apply.", ok=[
  ("Expectations on key columns", "Correct."),
  ("Quarantine tables for bad rows", "Correct."),
  ("Alerts on quality metric drops", "Correct.")], bad=[
  ("Dropping bad rows with no record", "Hides problems."),
  ("Fixing data by hand in production", "Not repeatable.")],
  k="pipeline quality", d=0.4, s=100)

L(5,
  know="Platform choices across Databricks and warehouses; Unity Catalog as an organisation-wide control plane; workspace topology; DBU FinOps; ML and GenAI on the platform; Delta Sharing; deployment standards.",
  do="Sets Databricks platform strategy, governance and cost model and defends trade-offs to leadership.",
  indep="Sets direction across many teams.",
  scope="An organisation's Databricks estate.",
  oos="Building individual pipelines (L2-L4).",
  mistakes=["Workspace sprawl without governance", "Tool choices on fashion", "Unowned spend", "Sharing data by copying files"],
  subs=[("Platform strategy", "Platform choices and topology."),
        ("Governance", "Organisation-wide control."),
        ("Cost", "FinOps."),
        ("ML and AI", "Where ML runs."),
        ("Sharing and standards", "Sharing and delivery standards.")])

J(5, 1, 'tradeoff_scenario', "The company runs both Databricks and Snowflake. The CFO wants one. What do you recommend? Choose and justify.", [
  ("Decide by workload evidence", "Correct: compare cost, skills and needs per workload."),
  ("Keep whichever has more users", "Popularity isn't fit."),
  ("Drop Databricks; warehouses do everything", "Ignores ML and engineering needs."),
  ("Keep both forever without review", "Ignores duplicated cost.")],
  rubric=[("Evidence", 2, "Workload, cost and skills analysis", "Opinion", "None"),
          ("Interoperability", 2, "Open formats reduce switching cost", "Partial", "None"),
          ("Plan", 1, "Migration and exit criteria", "Brief", "None")],
  strong="I'd map workloads, cost and skills on each platform. ML and engineering may favour Databricks, SQL BI may favour Snowflake. Delta or Iceberg keeps data portable, so consolidation can follow evidence.",
  weak="Pick one.", k="platform consolidation", d=0.6)
J(5, 2, 'case_study', "Forty workspaces each have their own Hive metastore and permissions. Audit found inconsistent access to PII. What do you do? Choose and justify.", [
  ("Unity Catalog as the single governance layer", "Correct: one place for grants, lineage and audit."),
  ("Write a policy document for each workspace", "Not enforced."),
  ("Merge everything into one workspace", "Doesn't fix governance by itself."),
  ("Remove PII from the lakehouse", "Blocks legitimate use.")],
  rubric=[("Central control", 2, "Unity Catalog grants, lineage, audit", "Partial", "None"),
          ("Migration plan", 2, "Phased by risk (PII first)", "Partial", "None"),
          ("Ownership", 1, "Domain owners and stewards", "Brief", "None")],
  strong="Unity Catalog gives one grant model, lineage and audit across workspaces. I'd migrate PII-bearing catalogs first, with owners approving grants.",
  weak="Write policies.", k="uc rollout", d=0.55)
J(5, 3, 'case_study', "DBU spend tripled in a year with no owner per team. What cost model do you set? Choose and justify.", [
  ("Tagged compute, policies, showback and budgets", "Correct: visibility, ownership and guardrails."),
  ("Cap every cluster at two workers", "Breaks big workloads."),
  ("Negotiate discounts and change nothing", "Waste remains."),
  ("Ban notebooks", "Blocks work.")],
  rubric=[("Visibility", 2, "Tags, system tables billing, showback", "Partial", "None"),
          ("Guardrails", 2, "Policies, auto-termination, budgets", "Partial", "None"),
          ("Optimisation", 1, "Regular review of top spenders", "Brief", "None")],
  strong="Mandatory tags via policies, showback from billing system tables, budgets per team, and monthly reviews of the top jobs.",
  weak="Spend less.", k="dbu finops", d=0.5, fact=True)
J(5, 4, 'tradeoff_scenario', "Should ML and GenAI work run on Databricks or a separate ML platform? Choose and justify.", [
  ("Near governed data, with exceptions", "Correct: shared governance and less data movement."),
  ("Always on a separate platform", "Moves data and splits governance."),
  ("Always on laptops", "No governance."),
  ("Let each team choose with no criteria", "Sprawl.")],
  rubric=[("Data gravity", 2, "Governance and movement costs", "Partial", "None"),
          ("Exceptions", 2, "Criteria for a separate platform", "Partial", "None"),
          ("Lifecycle", 1, "Registry, serving, monitoring", "Brief", "None")],
  strong="Training and serving near governed data reuses Unity Catalog permissions and lineage. A separate platform needs a reason, such as special serving needs or an existing cloud ML investment.",
  weak="Use Databricks.", k="ml placement", d=0.55)
J(5, 5, 'case_study', "Partners need daily access to curated tables; today you send files. What do you set? Choose and justify.", [
  ("Delta Sharing from governed tables", "Correct: live, revocable, audited access."),
  ("Email files", "Insecure, unaudited."),
  ("Workspace accounts for partners", "Over-exposes your platform."),
  ("Public cloud bucket links", "Uncontrolled.")],
  rubric=[("Mechanism", 2, "Delta Sharing recipients and shares", "Partial", "None"),
          ("Governance", 2, "Scoped data, revocation, audit", "Partial", "None"),
          ("Partner fit", 1, "Open protocol for non-Databricks partners", "Brief", "None")],
  strong="Delta Sharing gives partners live read access to specific tables, revocable and audited, without workspace accounts, and partners not on Databricks can use the open protocol.",
  weak="Keep files.", k="delta sharing", d=0.5)
S(5, 5, 'strategy_standards', "How should jobs and pipelines be promoted between environments?", [
  ("Asset Bundles through CI/CD", "Correct: versioned, repeatable deployments."),
  ("Copy-paste notebooks between workspaces", "Error-prone."),
  ("Developers edit production directly", "No control."),
  ("Export and import JSON by hand monthly", "Slow and fragile.")],
  k="promotion standard", d=0.35, fact=True)
S(5, 1, 'strategy_standards', "What should the compute standard default to?", [
  ("Policies enforcing tags, sizes and termination", "Correct: predictable cost by default."),
  ("Unrestricted cluster creation for all users", "Cost sprawl."),
  ("The largest node type for speed", "Wasteful."),
  ("Manual approval for every cluster", "Bottleneck.")],
  k="compute standard", d=0.35)
S(5, 2, 'strategy_standards', "Who should own catalog permissions?", [
  ("Catalog owners, granting to groups", "Correct: accountable and scalable."),
  ("Every user, for their own tables", "Inconsistent."),
  ("Account admins for every grant", "Bottleneck."),
  ("Nobody; open access by default", "Unsafe.")],
  k="catalog ownership", d=0.35)
M(5, 3, "Which signals belong in a Databricks FinOps review? Select all that apply.", ok=[
  ("DBUs by tag and team", "Correct."),
  ("Idle all-purpose cluster hours", "Correct."),
  ("Top jobs by cost", "Correct.")], bad=[
  ("Number of notebooks created", "Not a cost driver."),
  ("Count of users who logged in", "Weak proxy.")],
  k="databricks finops signals", d=0.4, s=110)
M(5, 2, "Which belong in an organisation-wide lakehouse governance standard? Select all that apply.", ok=[
  ("All production data in Unity Catalog", "Correct."),
  ("Grants to groups, not individuals", "Correct."),
  ("Lineage and audit logs reviewed", "Correct.")], bad=[
  ("Per-workspace Hive metastores for flexibility", "Fragments governance."),
  ("Personal access tokens with no expiry", "Security risk.")],
  k="lakehouse governance", d=0.4, s=110)
