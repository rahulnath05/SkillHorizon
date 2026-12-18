from dsl import L, S, M, R, J
SKILL = 'DNG-016'  # ELT design

L(1,
  know="ETL versus ELT; raw, staging and mart layers; full versus incremental loads; watermarks; change data capture; idempotency; transformation tools such as dbt; managed extract-load connectors.",
  do="Follows an existing ELT pipeline, adds simple staging models and explains what each layer is for.",
  indep="Works with guidance on an existing project.",
  scope="One source system's pipeline.",
  oos="Incremental models, source handling, snapshots and tests (L2).",
  mistakes=["Transforming in place in the raw layer", "Full reloads of huge tables every run", "Missing deletes with watermark loads", "Hard-coding table names"],
  subs=[("Concepts", "ELT versus ETL and idempotency."),
        ("Layers", "Raw and staging layers."),
        ("Loading patterns", "Full, incremental and CDC."),
        ("Tools", "Transformation and connector tools.")])

S(1, 1, 'recall', "What does ELT mean?", [
  ("Load raw data first, transform in the platform", "Correct: transformations run inside the warehouse or lakehouse."),
  ("Transform data on a separate server, then load the results", "That's ETL."),
  ("Extract data and leave it in files without loading", "Nothing gets loaded."),
  ("Encrypt, label and transfer files between clouds", "Not what the letters stand for.")],
  k="elt meaning", d=0.2, s=35)
S(1, 1, 'recall', "Why did ELT become common with cloud data platforms?", [
  ("Warehouse compute became cheap and elastic", "Correct: the platform can do the transformation work."),
  ("Cloud warehouses can't accept transformed data", "They can."),
  ("ETL tools were banned by data regulators", "No regulation bans ETL."),
  ("Raw data is always smaller than transformed data", "Not true in general.")],
  k="why elt", d=0.3, s=35)
S(1, 1, 'recall', "What does it mean for a load to be idempotent?", [
  ("Running it twice gives the same result", "Correct: reruns don't duplicate or corrupt data."),
  ("It runs exactly once per day, never more", "Frequency isn't idempotency."),
  ("It can only insert, never update", "Unrelated."),
  ("It finishes in the same time each run", "Runtime isn't the point.")],
  k="idempotent meaning", d=0.3, s=35)
S(1, 2, 'recall', "What is the raw (landing) layer for?", [
  ("Keeping source data as received", "Correct: allows replay and audit."),
  ("Holding the final business-ready tables for reports", "That's the mart layer."),
  ("Storing dashboard images", "Not data layers."),
  ("Running ad hoc analyst experiments", "Sandboxes, not raw.")],
  k="raw layer", d=0.25, s=35)
S(1, 2, 'recall', "What do staging models usually do?", [
  ("Light cleanup, one per source", "Correct: no business joins yet."),
  ("Join every source into one big table", "Done later, in marts."),
  ("Delete the raw data after reading it", "Raw is kept."),
  ("Build the dashboards", "BI tools do that.")],
  k="staging models", d=0.3, s=35)
S(1, 3, 'recall', "What is an incremental load?", [
  ("Loading only new or changed rows", "Correct."),
  ("Reloading the whole table each run", "That's a full load."),
  ("Loading data a little more slowly each day", "Speed isn't what incremental means."),
  ("Loading rows in a random order to spread load", "Order isn't the point; change detection is.")],
  k="incremental load", d=0.2, s=30)
S(1, 3, 'recall', "What is a watermark column in incremental extraction?", [
  ("A change-tracking column like updated_at", "Correct: extract rows changed since the last high value."),
  ("A column that hides personal data", "That's masking."),
  ("A logo added to exported files", "Not a data concept here."),
  ("The table's primary key", "Not necessarily.")],
  k="watermark", d=0.3, s=35)
S(1, 3, 'recall', "What does change data capture (CDC) capture?", [
  ("Inserts, updates and deletes", "Correct."),
  ("Screenshots of the source application's screens", "CDC reads data changes, not screens."),
  ("Only new rows, never deletes", "CDC includes deletes."),
  ("Changes to the target warehouse's configuration", "CDC reads the source database log.")],
  k="cdc meaning", d=0.3, s=35)
S(1, 4, 'recall', "What is dbt mainly used for in ELT?", [
  ("SQL transformations in the warehouse", "Correct: with dependencies, tests and docs."),
  ("Extracting data from SaaS APIs", "That's the EL tool's job."),
  ("Hosting the data warehouse", "dbt runs SQL on your platform."),
  ("Drawing dashboards", "BI tools do that.")],
  k="dbt role", d=0.25, s=35)
S(1, 4, 'recall', "What do managed connectors (for example Fivetran or Airbyte) typically handle?", [
  ("Extract and load from sources", "Correct: the E and L."),
  ("Business logic in data marts", "That's transformation."),
  ("Data visualisation", "BI tools."),
  ("Database backups", "Not their purpose.")],
  k="managed connectors", d=0.3, s=35)

L(2,
  know="dbt incremental models, merge strategy and unique keys; lookback windows; source freshness; deletes and schema drift; ref(); tests; snapshots; materialisations.",
  do="Builds incremental, tested transformation pipelines that handle late data, deletes and drift.",
  indep="Works alone on routine ELT development.",
  scope="A domain's ELT project.",
  oos="Diagnosing duplicates, missed rows, drift breaks and cost (L3).",
  mistakes=["Incremental models without a unique key", "Ignoring late updates", "Selecting * from raw into marts", "No tests on keys"],
  subs=[("Incremental processing", "Filters, merge and lookback."),
        ("Source handling", "Freshness, deletes and drift."),
        ("Modelling in dbt", "ref, snapshots and materialisations."),
        ("Quality", "Tests.")])

S(2, 1, 'apply', "In a dbt incremental model, how do you process only rows newer than what's already loaded?", [
  ("An is_incremental() filter on max(updated_at)", "Correct."),
  ("Filter on the current date in every run", "Misses late rows and breaks backfills."),
  ("Use a view so only new rows appear", "Views compute everything."),
  ("Delete the table at the start of each run and reload it", "That's a full refresh.")],
  k="is_incremental", d=0.45)
S(2, 1, 'apply', "Source rows can be updated up to three days after creation. How do you keep the incremental model correct?", [
  ("A three-day lookback with merge", "Correct."),
  ("Process only rows created today", "Misses updates."),
  ("Run a full refresh of the model every hour", "Expensive."),
  ("Ignore updates that arrive after the first load", "Stale data.")],
  k="lookback window", d=0.45)
S(2, 1, 'apply', "Updated rows must replace their earlier versions in an incremental model. What do you configure?", [
  ("Merge strategy with unique_key", "Correct."),
  ("materialized='view'", "Not incremental."),
  ("A larger warehouse size for the model", "Doesn't change logic."),
  ("append strategy with no key", "Duplicates versions.")],
  k="merge unique key", d=0.4)
S(2, 2, 'apply', "You want a warning if the orders source hasn't loaded for 12 hours. What do you add?", [
  ("A source freshness check", "Correct: dbt source freshness."),
  ("A not_null test on order_id", "Tests values, not freshness."),
  ("A row-count dashboard checked by hand", "Manual."),
  ("Retries on the orders model when it fails", "Unrelated to freshness.")],
  k="source freshness", d=0.4)
S(2, 2, 'apply', "The source hard-deletes cancelled orders; your loads use updated_at watermarks. How do you capture deletes?", [
  ("CDC, or periodic key reconciliation", "Correct: watermarks never see deleted rows."),
  ("A larger watermark window", "Deleted rows still don't appear."),
  ("Nothing; deletes are automatic", "They aren't."),
  ("Ask users to ignore cancelled orders", "Not a fix.")],
  k="capture deletes", d=0.5)
S(2, 2, 'apply', "Sources add columns without notice. How should the layers respond?", [
  ("Absorb drift in raw; name columns in staging", "Correct: raw absorbs drift; staging stays stable."),
  ("SELECT * through every layer", "Drift breaks marts."),
  ("Reject any load that contains new columns", "Blocks data."),
  ("Drop the raw layer", "Loses history.")],
  k="schema drift layers", d=0.5)
S(2, 3, 'apply', "A mart reads a staging model. How should it reference it in dbt?", [
  ("{{ ref('stg_orders') }}", "Correct: builds the dependency graph and resolves the environment."),
  ("analytics_prod.staging.stg_orders hard-coded", "Breaks dev environments and lineage."),
  ("{{ source('stg_orders') }}", "source() is for raw sources."),
  ("A comment saying it depends on staging", "Not enforced.")],
  k="dbt ref", d=0.35)
S(2, 3, 'apply', "You must keep the history of customer tier changes from a source that overwrites values. What dbt feature fits?", [
  ("A snapshot", "Correct: records Type 2 history with valid dates."),
  ("An ephemeral model", "Not stored."),
  ("A seed file", "For static CSVs."),
  ("A macro that runs once", "Doesn't keep history.")],
  k="dbt snapshot", d=0.45)
S(2, 3, 'apply', "Which materialisation suits a light staging model over a small source?", [
  ("view", "Correct: cheap to build; reads stay fast for small data."),
  ("incremental with merge", "Overkill for small, light models."),
  ("table rebuilt every five minutes", "Wasteful."),
  ("snapshot", "For history, not staging.")],
  k="materialisation choice", d=0.4)
S(2, 4, 'apply', "Which dbt tests belong on a model's primary key?", [
  ("unique and not_null", "Correct."),
  ("accepted_values only", "For enumerations."),
  ("No tests; keys are always fine", "Keys break often."),
  ("relationships only", "Checks references, not uniqueness.")],
  k="key tests", d=0.3)

L(3,
  know="Duplicates from append strategies; boundary conditions in watermarks; stale logic in incremental tables; hard-coded references; upstream renames; deletes; CDC ordering; recomputation cost; freshness configuration.",
  do="Diagnoses ELT pipelines that duplicate, miss or misorder data, break on source changes or cost too much, and fixes them.",
  indep="Owns ELT troubleshooting for a domain.",
  scope="Production ELT projects.",
  oos="Approach, platform and ownership strategy (L4-L5).",
  mistakes=["Strict > on timestamps", "Changing incremental logic without full refresh", "Ordering CDC by arrival time", "Views over huge raw tables everywhere"],
  subs=[("Incremental issues", "Duplicates, gaps and stale logic."),
        ("Dependencies and environments", "References and build order."),
        ("Source changes", "Renames, deletes and CDC order."),
        ("Cost and monitoring", "Recomputation and freshness.")])

S(3, 1, 'analyse_debug', "An incremental model with the append strategy shows two rows per order after updates. Why?", [
  ("Append adds each new version; no unique key", "Correct: use merge with unique_key."),
  ("The warehouse duplicates rows on insert", "It doesn't."),
  ("Tests created the duplicates", "Tests only read."),
  ("The source has a primary key", "That's normal.")],
  k="append duplicates", d=0.4)
S(3, 1, 'analyse_debug', "Rows that share the target's max updated_at are sometimes missing. Why?", [
  ("Strict > skips rows with the boundary timestamp", "Correct: use >= with merge to dedupe."),
  ("max() ignores timestamps", "It doesn't."),
  ("Incremental models can't use timestamps", "They usually do."),
  ("The warehouse rounds timestamps to days", "Not the cause.")],
  k="watermark boundary", d=0.55,
  code="{% if is_incremental() %}\n  WHERE updated_at > (SELECT max(updated_at) FROM {{ this }})\n{% endif %}", lang="sql")
S(3, 1, 'analyse_debug', "A revenue formula changed in an incremental model last week. New rows use it, old rows don't. Why?", [
  ("Old rows keep old logic until full refresh", "Correct."),
  ("dbt applies code changes only on scheduled days", "dbt has no such rule."),
  ("The formula has a syntax error", "It runs."),
  ("Incremental models can't change", "They can, with a rebuild.")],
  k="logic change refresh", d=0.45)
S(3, 2, 'analyse_debug', "Developers running in dev overwrite a production table. The model selects from analytics_prod.staging.orders. What is wrong?", [
  ("Hard-coded names skip environment resolution", "Correct: use ref() and source()."),
  ("Dev should use a larger warehouse", "Irrelevant."),
  ("The model needs more tests", "Tests won't fix targeting."),
  ("Staging should be a table", "Not the cause.")],
  k="hardcoded env", d=0.45)
S(3, 2, 'analyse_debug', "A mart sometimes reads yesterday's staging data. Both build in the same run and the mart uses a hard-coded table name. Why?", [
  ("No ref(), so no dependency; it may run first", "Correct."),
  ("Staging is always a day behind", "Not inherently."),
  ("Marts can't read staging", "They do."),
  ("The warehouse caches every table for a day", "Warehouses don't serve day-old table copies.")],
  k="missing dependency", d=0.45)
S(3, 3, 'analyse_debug', "Overnight the staging model failed: column cust_id not found. Upstream renamed it to customer_id. How do you avoid surprise next time?", [
  ("Source contracts or schema tests", "Correct: catch changes before models break."),
  ("SELECT * everywhere", "Moves breakage downstream."),
  ("Disable failing models", "Hides data loss."),
  ("Rename it back in the raw table by hand", "Edits raw data.")],
  k="upstream rename", d=0.45)
S(3, 3, 'analyse_debug', "Customers deleted in the CRM still appear in the mart months later. The loader uses updated_at watermarks. Why?", [
  ("Watermarks never see hard deletes", "Correct: use CDC or reconciliation."),
  ("The mart caches customer rows forever", "Marts hold what loads put there."),
  ("dbt ignores deletes by design", "dbt can't see what never arrived."),
  ("The CRM never really deleted them", "Possible but not the usual cause.")],
  k="deletes missing", d=0.4)
S(3, 3, 'analyse_debug', "Applying CDC events sometimes leaves old values. Events are merged ordered by arrival time. What is wrong?", [
  ("Order by source log sequence", "Correct: arrival order isn't commit order."),
  ("CDC can't capture updates", "It can."),
  ("Merges must be single-threaded", "Not the point."),
  ("Old values are expected", "Not correct data.")],
  k="cdc ordering", d=0.6)
S(3, 4, 'analyse_debug', "Warehouse costs tripled. Twelve marts select from a staging view over a 5 TB raw table. Why?", [
  ("Each mart recomputes the view over 5 TB", "Correct: materialise it incrementally."),
  ("Views are billed per character of SQL", "Billing is for compute or bytes scanned."),
  ("Twelve marts is above the limit", "No such limit."),
  ("Raw tables cost more than marts by rule", "Not a rule.")],
  k="view recompute cost", d=0.45)
S(3, 4, 'analyse_debug', "Freshness keeps warning although data arrived on time. loaded_at_field points to order_date. What is wrong?", [
  ("Business date, not load timestamp, is used", "Correct: use the load timestamp column."),
  ("Freshness checks only work on hourly sources", "They work on any schedule."),
  ("Warnings mean the source is down", "Not here."),
  ("order_date is a string", "Possible but not the main problem.")],
  k="freshness field", d=0.45)

L(4,
  know="ETL versus ELT for sensitive data; CDC versus batch; build versus buy connectors; layering; incremental change management; idempotency principles; cost controls; delete handling.",
  do="Designs ELT approaches and standards for domains and reviews others' pipelines.",
  indep="Leads ELT design for a domain.",
  scope="Several sources and data products.",
  oos="Organisation-wide platform strategy (L5).",
  mistakes=["Landing raw PII without need", "Custom connectors for standard SaaS", "Unreviewed full refreshes", "No delete strategy"],
  subs=[("Approach", "Choosing patterns."),
        ("Code review", "Spotting flaws."),
        ("Operations", "Change and cost management."),
        ("Principles", "Layering and robustness.")])

S(4, 1, 'tradeoff_scenario', "Card numbers must never be stored raw in the warehouse. Pure ELT, or transform before load?", [
  ("Mask or tokenise before load", "Correct: a little ETL for regulated fields."),
  ("Load raw and mask in staging", "Raw copies already exist."),
  ("Load raw and restrict access", "Still stored."),
  ("Skip loading the whole table", "Loses useful data.")],
  k="mask before load", d=0.5)
S(4, 1, 'tradeoff_scenario', "A 2 TB OLTP table changes 1% a day and deletes matter. Nightly batch, or CDC?", [
  ("CDC, despite more setup", "Correct: captures changes and deletes efficiently."),
  ("Nightly full extract", "2 TB every night."),
  ("Watermark batch on updated_at", "Misses deletes."),
  ("Monthly full extract", "Stale.")],
  k="cdc vs batch", d=0.5)
S(4, 1, 'tradeoff_scenario', "You need data from 15 common SaaS apps. Build connectors, or buy managed ones?", [
  ("Buy standard ones; build the gaps", "Correct: API maintenance is costly."),
  ("Build all 15 in-house", "Ongoing API change burden."),
  ("Export CSVs by hand", "Manual."),
  ("Wait for vendors to push data", "Unrealistic.")],
  k="build vs buy", d=0.45)
S(4, 2, 'spot_the_flaw', "Review this model config and filter. What is the main flaw?", [
  ("Append with no key duplicates updated rows", "Correct: use merge with unique_key."),
  ("Incremental models can't use config()", "They do."),
  ("{{ this }} isn't allowed", "It's standard."),
  ("updated_at can't be filtered", "It can.")],
  k="append flaw", d=0.45,
  code="{{ config(materialized='incremental') }}\nSELECT * FROM {{ ref('stg_orders') }}\n{% if is_incremental() %}\n  WHERE updated_at >= (SELECT max(updated_at) FROM {{ this }})\n{% endif %}", lang="sql")
S(4, 2, 'spot_the_flaw', "Review this mart model. What is the flaw?", [
  ("It reads raw, with hard-coded names", "Correct: use staging via ref()."),
  ("Marts can't use joins", "They can."),
  ("Lower-case table names are invalid in SQL", "They're valid."),
  ("SUM is not allowed in dbt", "It is.")],
  k="raw in mart flaw", d=0.4,
  code="SELECT c.region, SUM(o.amount)\nFROM raw_prod.shopify.orders o\nJOIN raw_prod.crm.customers c ON c.id = o.customer_id\nGROUP BY 1", lang="sql")
R(4, 4, "Order the usual ELT layers from source to consumer.", [
  ("Raw", "As received."),
  ("Staging", "Cleaned, one per source."),
  ("Intermediate", "Reusable joins."),
  ("Marts", "Business-ready.")],
  k="layer order", d=0.25)
R(4, 3, "You changed logic in a large incremental model. Order the safe rollout steps.", [
  ("Change and review the code", "Start with the change."),
  ("Full-refresh and test it in dev", "Prove it."),
  ("Run a full refresh in prod off-peak", "Apply to history."),
  ("Reconcile key metrics against before", "Confirm.")],
  k="logic rollout", d=0.45)
M(4, 4, "Which are sound ELT design principles? Select all that apply.", ok=[
  ("Raw data is immutable", "Correct."),
  ("Every load is idempotent", "Correct."),
  ("Tests at each layer", "Correct.")], bad=[
  ("Business logic in the extract step", "Hard to change and test."),
  ("Editing raw tables to fix data", "Breaks replay.")],
  k="elt principles", d=0.35, s=100)
M(4, 3, "Which reduce ELT compute cost? Select all that apply.", ok=[
  ("Incremental models for large tables", "Correct."),
  ("Materialising widely reused models", "Correct."),
  ("Partitioning or clustering big tables", "Correct.")], bad=[
  ("Full refresh of everything hourly", "Expensive."),
  ("Views over huge raw tables for every mart", "Recomputes.")],
  k="elt cost", d=0.4, s=100)
M(4, 4, "Which approaches handle source deletes? Select all that apply.", ok=[
  ("Log-based CDC", "Correct."),
  ("Soft-delete flags in the source", "Correct."),
  ("Periodic key reconciliation", "Correct.")], bad=[
  ("Watermarks on updated_at alone", "Misses hard deletes."),
  ("Ignoring deletes permanently", "Wrong data.")],
  k="delete approaches", d=0.4, s=100)

L(5,
  know="Standard tooling for ELT; latency strategies; raw retention and privacy; ownership models; compute cost governance; layering, testing and naming standards.",
  do="Sets the organisation's ELT strategy and standards and justifies trade-offs.",
  indep="Sets direction across data teams.",
  scope="Organisation-wide ELT.",
  oos="Building individual models (L2-L4).",
  mistakes=["Custom tooling everywhere", "Streaming for everything", "Keeping raw PII forever", "No owner for transformations"],
  subs=[("Tooling strategy", "Standard tools."),
        ("Latency strategy", "Batch versus streaming."),
        ("Retention and privacy", "Raw data lifecycle."),
        ("Ownership", "Who builds what."),
        ("Standards", "Layering, testing and naming.")])

J(5, 1, 'case_study', "Teams run custom Python ETL scripts, all different. Failures are common. What do you standardise? Choose and justify.", [
  ("Managed connectors plus SQL models in CI", "Correct: less custom code, tested transformations."),
  ("Keep the scripts and add more on-call staff", "Keeps fragility."),
  ("One giant shared Python script", "Single point of failure."),
  ("Ban Python entirely", "Some work needs code.")],
  rubric=[("Root cause", 2, "Custom, untested code", "Partial", "None"),
          ("Standard stack", 2, "Connectors, dbt-style models, CI tests", "Partial", "None"),
          ("Exceptions", 1, "Where custom code remains", "Brief", "None")],
  strong="Most failures come from bespoke extraction code. Managed connectors handle common sources; transformations move to version-controlled SQL with tests in CI. Custom Python stays for unusual sources.",
  weak="Use dbt.", k="elt tooling standard", d=0.5)
J(5, 2, 'tradeoff_scenario', "Leaders ask for 'real-time everything'. What latency strategy do you set? Choose and justify.", [
  ("Latency tiers by need, batch by default", "Correct: pay for low latency only where it adds value."),
  ("Stream every source immediately", "Costly and complex."),
  ("Keep everything daily", "Ignores real needs."),
  ("Let each team decide with no criteria", "Inconsistent.")],
  rubric=[("Value-based", 2, "Ties latency to decisions", "Partial", "None"),
          ("Cost and complexity", 2, "Streaming ops cost", "Partial", "None"),
          ("Tiers", 1, "Defined tiers and criteria", "Brief", "None")],
  strong="Most decisions don't change minute to minute. Batch or micro-batch is the default; streaming is for cases like fraud or operations with a clear payoff.",
  weak="Stream everything.", k="latency strategy", d=0.5)
J(5, 3, 'case_study', "Raw layers hold seven years of personal data nobody uses. What policy do you set? Choose and justify.", [
  ("Retention by data class; minimise raw PII", "Correct: keep what's needed, purge or pseudonymise the rest."),
  ("Keep all raw data forever just in case", "Privacy and cost risk."),
  ("Delete the raw layer entirely", "Loses replay and audit."),
  ("Encrypt it and forget about it", "Still retained.")],
  rubric=[("Privacy", 2, "Minimisation and legal basis", "Partial", "None"),
          ("Operational need", 2, "Replay and audit needs balanced", "Partial", "None"),
          ("Enforcement", 1, "Automated purge", "Brief", "None")],
  strong="Raw data needs a purpose. Each data class gets a retention period; personal fields are pseudonymised early and automated jobs purge expired data.",
  weak="Keep it.", k="raw retention", d=0.55)
J(5, 4, 'tradeoff_scenario', "Should transformations be built by a central data team or by domain teams? Choose and justify.", [
  ("Domains own models; central team owns platform", "Correct: domain knowledge plus consistent tooling."),
  ("Central team builds every model", "Bottleneck."),
  ("Each team picks its own tools", "Sprawl."),
  ("Analysts build models in BI tools only", "Logic scattered.")],
  rubric=[("Ownership", 2, "Domain accountability", "Partial", "None"),
          ("Platform", 2, "Shared tooling, CI, standards", "Partial", "None"),
          ("Enablement", 1, "Training and templates", "Brief", "None")],
  strong="Domain teams know their data, so they build and own their models; a central platform team provides tooling, templates and CI.",
  weak="Central team.", k="elt ownership", d=0.5)
J(5, 5, 'case_study', "ELT compute costs are growing 10% a month. What do you put in place? Choose and justify.", [
  ("Cost per model, owners and targeted fixes", "Correct: find and fix the big consumers."),
  ("Cut every team's budget by 30%", "Arbitrary."),
  ("Move to a cheaper warehouse immediately", "Big migration without analysis."),
  ("Run models weekly instead of daily", "May break needs.")],
  rubric=[("Visibility", 2, "Per-model and per-team cost", "Partial", "None"),
          ("Levers", 2, "Incremental, materialisation, scheduling", "Partial", "None"),
          ("Governance", 1, "Budgets and reviews", "Brief", "None")],
  strong="Tag queries by model and owner, review the top 20 models monthly, and fix them with incremental builds, better materialisation or less frequent schedules where freshness allows.",
  weak="Cut budgets.", k="elt cost governance", d=0.5)
S(5, 5, 'strategy_standards', "What layering standard should all ELT projects follow?", [
  ("Raw, staging, intermediate, marts", "Correct."),
  ("Any structure each team prefers", "Inconsistent."),
  ("One layer with everything", "Unmaintainable."),
  ("Layers named after people", "Unclear.")],
  k="layering standard", d=0.3)
S(5, 5, 'strategy_standards', "What minimum testing standard should every model meet?", [
  ("Key tests plus freshness on its sources", "Correct."),
  ("No tests for small models", "Small models break too."),
  ("Manual checks before releases", "Not repeatable."),
  ("Tests only on dashboards", "Too late.")],
  k="testing standard", d=0.35)
S(5, 5, 'strategy_standards', "Which naming standard helps most?", [
  ("Layer prefixes such as stg_, int_, fct_, dim_", "Correct: shows a model's role."),
  ("Names chosen freely by each author", "Hard to navigate."),
  ("Numbered models (m001, m002)", "Meaningless."),
  ("Names in source system codes", "Unclear to users.")],
  k="naming standard", d=0.3)
M(5, 1, "Which belong in ELT governance? Select all that apply.", ok=[
  ("Owners for each model", "Correct."),
  ("CI checks before deployment", "Correct."),
  ("Documentation of models and columns", "Correct.")], bad=[
  ("Direct edits in production", "Uncontrolled."),
  ("Unowned shared models", "No accountability.")],
  k="elt governance", d=0.35, s=110)
M(5, 2, "Which signs show an ELT platform is healthy? Select all that apply.", ok=[
  ("Freshness SLOs met", "Correct."),
  ("Low test failure rate in production", "Correct."),
  ("Cost per model stable or falling", "Correct.")], bad=[
  ("More models every month", "Volume isn't health."),
  ("Long SQL files", "Irrelevant.")],
  k="elt health", d=0.4, s=110)
