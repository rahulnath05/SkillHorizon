from dsl import L, S, M, R, J
SKILL = 'DMG-030'  # Data lineage

L(1,
  know="What lineage is; upstream and downstream; table vs column level; impact analysis and root-cause uses; where lineage comes from (tools, code, manual).",
  do="Reads lineage graphs to find sources and consumers of a dataset.",
  indep="Uses lineage tools with guidance.",
  scope="Datasets used by own team.",
  oos="Capturing and validating lineage (L2+).",
  mistakes=["Confusing upstream and downstream", "Assuming lineage is complete", "Ignoring transformations between nodes"],
  subs=[("Concepts", "What lineage shows."),
        ("Direction", "Upstream and downstream."),
        ("Granularity", "Table and column level."),
        ("Uses", "Impact and root cause.")])

S(1, 1, 'recall', "What does data lineage describe?", [
  ("How data flows and changes, source to use", "Correct."),
  ("Who is allowed to read each table in the warehouse", "That's access control."),
  ("How fast queries run", "Performance."),
  ("Backup schedules", "Operations.")],
  k="lineage meaning", d=0.2, s=35)
S(1, 2, 'recall', "A dashboard reads from a sales table built from an orders feed. Relative to the dashboard, the orders feed is:", [
  ("Upstream", "Correct."),
  ("Downstream, because it appears later in the lineage graph", "Opposite."),
  ("Unrelated", "It feeds it."),
  ("A sibling", "Not a lineage term.")],
  k="upstream", d=0.25, s=35)
S(1, 2, 'recall', "Which assets are downstream of a table?", [
  ("Everything that reads from it", "Correct."),
  ("The sources it was built from, such as feeds and raw files", "Upstream."),
  ("Only its backups", "Not lineage."),
  ("Its owners", "People, not assets.")],
  k="downstream", d=0.25, s=35)
S(1, 3, 'recall', "What extra does column-level lineage show over table-level?", [
  ("Which source columns feed each column", "Correct."),
  ("Only the names of tables connected to each other in the graph", "That's table-level."),
  ("Row counts", "Not lineage."),
  ("Owner names", "Metadata, not lineage.")],
  k="column level", d=0.3, s=35)
S(1, 3, 'recall', "Why might table-level lineage be too coarse for a privacy review?", [
  ("Can't show which columns carry personal data", "Correct."),
  ("Table-level lineage never shows any connections between assets", "It shows tables."),
  ("It's too detailed", "Opposite."),
  ("It's illegal", "No such rule.")],
  k="coarse lineage", d=0.35)
S(1, 4, 'recall', "You plan to drop a column. How does lineage help?", [
  ("Shows what will break", "Correct: impact analysis."),
  ("It automatically rewrites every report that uses the column", "It doesn't change assets."),
  ("It backs up the column", "Lineage doesn't copy data."),
  ("Speeds the drop", "Lineage has no effect on DDL speed.")],
  k="impact analysis", d=0.25, s=35)
S(1, 4, 'recall', "A KPI is wrong. How does lineage help?", [
  ("Traces back to find where it went wrong", "Correct: root cause."),
  ("It fixes the KPI value automatically without any investigation", "It doesn't fix."),
  ("It hides the KPI", "Lineage doesn't change reports."),
  ("It alerts the CEO", "Not its role.")],
  k="root cause", d=0.25, s=35)
S(1, 1, 'recall', "Where can lineage information come from?", [
  ("Parsed SQL, tool logs and manual entry", "Correct."),
  ("Only from interviews with data owners held once a year", "Too limited."),
  ("Only from backups", "Backups hold data, not flows."),
  ("Only from dashboards", "Partial.")],
  k="lineage sources", d=0.35)
S(1, 1, 'recall', "A lineage graph shows no consumers for a table. Can you safely delete it?", [
  ("Not yet; lineage may be incomplete", "Correct: check usage logs too."),
  ("Yes; an empty downstream view always proves the table is unused", "Lineage gaps exist."),
  ("Yes, always", "Risky."),
  ("Only on Fridays", "Irrelevant.")],
  k="incomplete lineage", d=0.4)
S(1, 3, 'recall', "What is a 'transformation' node in a lineage graph?", [
  ("A process that changes data", "Correct: e.g. a job or SQL model."),
  ("A dashboard that displays data in a new colour scheme", "Not a transform."),
  ("A user", "Not a node type here."),
  ("A backup", "Backups aren't processing steps.")],
  k="transformation node", d=0.3, s=35)

L(2,
  know="Automated lineage capture (SQL parsing, query logs, OpenLineage events); dbt lineage; BI lineage; manual lineage for gaps; documenting transformations.",
  do="Sets up lineage capture for pipelines and fills gaps manually.",
  indep="Implements lineage for a domain.",
  scope="A domain's pipelines and reports.",
  oos="Diagnosing lineage gaps and errors (L3).",
  mistakes=["Manual lineage only", "No business-level lineage", "Forgetting non-SQL code"],
  subs=[("Automated capture", "Parsing and events."),
        ("Pipeline tools", "dbt, Airflow, Spark."),
        ("BI lineage", "Reports and models."),
        ("Manual lineage", "Gaps and processes."),
        ("Documentation", "Describing transformations.")])

S(2, 1, 'apply', "What is OpenLineage?", [
  ("An open standard for lineage events", "Correct."),
  ("A commercial dashboard tool that draws charts from lineage data", "It's a spec."),
  ("A database", "It's a specification, not storage."),
  ("A privacy law", "It's a technical standard.")],
  k="openlineage", d=0.35, s=35, fact=True)
S(2, 1, 'apply', "Your warehouse logs every query. How can you derive lineage from it?", [
  ("Parse INSERT/CREATE AS SELECT queries", "Correct."),
  ("Count how many times each table was queried by analysts", "Usage, not lineage."),
  ("Read table sizes", "Size shows nothing about flows."),
  ("Ask users", "Manual.")],
  k="query log parsing", d=0.4)
S(2, 2, 'apply', "In dbt, what creates lineage between models automatically?", [
  ("ref() and source() calls", "Correct."),
  ("Hard-coded schema.table names in the SQL of each model file", "Breaks dbt lineage."),
  ("YAML descriptions", "Docs only."),
  ("Tags", "Grouping.")],
  k="dbt ref", d=0.3, s=35)
S(2, 2, 'apply', "An Airflow task runs a Spark job. How do you get its lineage?", [
  ("Emit lineage events from the job", "Correct: e.g. OpenLineage integration."),
  ("Draw it by hand once and never update it as code changes", "Goes stale."),
  ("Spark can't have lineage", "It can."),
  ("Check the DAG colour", "Colour shows status, not data lineage.")],
  k="spark lineage", d=0.45, fact=True)
S(2, 3, 'apply', "Lineage stops at the warehouse; reports aren't linked. What do you add?", [
  ("BI tool scanning into the catalogue", "Correct."),
  ("A note in each report saying which tables it probably uses", "Manual, unreliable."),
  ("More warehouse tables", "Doesn't link reports."),
  ("Nothing", "Gap remains.")],
  k="bi scan", d=0.35)
S(2, 4, 'apply', "A monthly spreadsheet is manually uploaded into a pipeline. How do you represent it?", [
  ("Add a manual lineage node with owner", "Correct."),
  ("Leave it out because only automated sources count as lineage", "Leaves a lineage gap."),
  ("Delete the step", "Breaks process."),
  ("Rename it", "Naming doesn't record lineage.")],
  k="manual node", d=0.35)
S(2, 5, 'apply', "Users see 'job_42 -> tbl_x' but don't know what it does. What do you add?", [
  ("Descriptions of the transformation logic", "Correct."),
  ("A larger font on the graph so names are easier to read", "Doesn't explain."),
  ("More nodes", "Adds clutter, not meaning."),
  ("Hide it", "Loses info.")],
  k="describe transforms", d=0.3, s=35)
S(2, 3, 'apply', "Which lineage view suits business users?", [
  ("Simplified business-level view", "Correct: hide technical steps."),
  ("Every temporary table and staging step shown in full detail", "Overwhelming."),
  ("No lineage", "Loses value."),
  ("Raw SQL", "Too technical.")],
  k="business view", d=0.3, s=35)
S(2, 1, 'apply', "Python scripts write tables without SQL. How do you capture their lineage?", [
  ("Instrument scripts or declare inputs/outputs", "Correct."),
  ("SQL parsers will pick up Python automatically from the warehouse", "They won't."),
  ("Ignore them", "Gaps."),
  ("Rewrite in Excel", "A step backwards.")],
  k="python lineage", d=0.45)
S(2, 5, 'apply', "A derived column applies a currency conversion. What should lineage record?", [
  ("Source columns and the logic", "Correct."),
  ("Only the target column's name with no reference to its sources", "Incomplete."),
  ("The analyst's name", "Not enough."),
  ("Nothing", "Leaves a lineage gap.")],
  k="column logic", d=0.35, s=35)

L(3,
  know="Lineage gaps and errors; dynamic SQL; views and stored procedures; cross-platform breaks; stale lineage; validating lineage.",
  do="Diagnoses incomplete or wrong lineage and fixes capture.",
  indep="Leads lineage quality for a domain.",
  scope="Cross-platform data flows.",
  oos="Lineage strategy (L4-L5).",
  mistakes=["Trusting parsed lineage blindly", "Ignoring dynamic SQL", "Not validating against reality"],
  subs=[("Gaps", "Missing edges."),
        ("Errors", "Wrong edges."),
        ("Cross-platform", "Breaks between tools."),
        ("Validation", "Checking accuracy.")])

S(3, 1, 'analyse_debug', "Lineage is missing for tables built by stored procedures using dynamic SQL. Why?", [
  ("Parsers can't see runtime SQL", "Correct: use runtime capture."),
  ("Stored procedures are not allowed to create tables in warehouses", "They can."),
  ("Tables are too big", "Size doesn't stop parsing."),
  ("Wrong owner", "Ownership doesn't affect capture.")],
  k="dynamic sql", d=0.5)
S(3, 3, 'analyse_debug', "Lineage breaks where data moves from Snowflake to Databricks via files. Why?", [
  ("No shared IDs across the file hop", "Correct: link with events or naming."),
  ("Files can never be represented in any lineage tool or graph", "They can."),
  ("Databricks hides lineage", "It records lineage in Unity Catalog."),
  ("Too many columns", "Width isn't the cause.")],
  k="cross platform break", d=0.5)
S(3, 2, 'analyse_debug', "Lineage shows a report using a table that was replaced last year. What's wrong?", [
  ("Stale lineage not refreshed", "Correct."),
  ("The report secretly still uses the old table in every refresh", "Check, but likely stale."),
  ("Lineage is always right", "Not always."),
  ("Theme", "Visual themes don't affect lineage.")],
  k="stale lineage", d=0.4)
S(3, 2, 'analyse_debug', "A SELECT * view makes column lineage show every source column feeding every output. Why?", [
  ("SELECT * hides column mapping", "Correct: list columns."),
  ("Views always produce perfect column-level lineage in every tool", "Not with *."),
  ("Too few columns", "Column count isn't the cause."),
  ("Nothing wrong", "It's misleading.")],
  k="select star", d=0.45)
S(3, 4, 'analyse_debug', "How can you validate that lineage is accurate?", [
  ("Compare with runtime logs and owners", "Correct."),
  ("Assume it's correct because the tool generated it automatically", "Blind trust."),
  ("Count nodes", "Not accuracy."),
  ("Check colours", "Colours say nothing about accuracy.")],
  k="validate lineage", d=0.4, s=35)
S(3, 1, 'analyse_debug', "An ML feature store's tables show no upstream. What's likely?", [
  ("Pipelines don't emit lineage", "Correct."),
  ("Feature stores never have any upstream data sources at all", "They do."),
  ("Tables are encrypted", "Not the cause."),
  ("Wrong time zone", "Time zones don't remove edges.")],
  k="feature store gap", d=0.4)
S(3, 2, 'analyse_debug', "Lineage links a report to a dev table, not prod. Why?", [
  ("Scanner mixed environments", "Correct: scope or label."),
  ("The report really uses dev data and must be deleted right now", "Check first."),
  ("Prod doesn't exist", "The prod table exists."),
  ("Fonts", "Display has no effect on scanning.")],
  k="env mix", d=0.45)
S(3, 3, 'analyse_debug', "An extract to a vendor via SFTP isn't in lineage. Why does it matter?", [
  ("Outbound flows matter for privacy", "Correct: record them."),
  ("It doesn't matter; external flows are never relevant to lineage", "They are."),
  ("SFTP is too slow", "Irrelevant."),
  ("Vendors handle lineage", "Not yours.")],
  k="outbound flow", d=0.45)
S(3, 4, 'analyse_debug', "Engineers distrust lineage after finding errors and stop using it. What restores trust?", [
  ("Fix capture and show accuracy", "Correct."),
  ("Make lineage mandatory without changing anything about its quality", "Doesn't fix."),
  ("Remove lineage", "Loses value."),
  ("Blame engineers", "Unproductive.")],
  k="restore trust", d=0.4)
S(3, 1, 'analyse_debug', "A Kafka stream feeds tables, but lineage starts at the tables. What's missing?", [
  ("Streaming source capture", "Correct."),
  ("Kafka topics are copies of tables and need no lineage at all", "They're sources."),
  ("Tables are wrong", "The tables are fine; capture is missing."),
  ("Too many partitions", "Partitions don't block lineage.")],
  k="stream gap", d=0.45)

L(4,
  know="Lineage architecture; static vs runtime capture; standards (OpenLineage); regulatory lineage (e.g. BCBS 239); prioritising coverage; integration with catalogue and quality.",
  do="Designs lineage approaches for a business area and reviews others.",
  indep="Leads lineage for an area.",
  scope="Multiple platforms.",
  oos="Enterprise strategy (L5).",
  mistakes=["Trying to capture everything at once", "Lineage disconnected from quality alerts", "No standard events"],
  subs=[("Capture approach", "Static vs runtime."),
        ("Coverage", "Where to start."),
        ("Integration", "Quality and catalogue."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "Static SQL parsing or runtime lineage events?", [
  ("Both: parsing broadly, events where precise", "Correct."),
  ("Static parsing only, since it covers every kind of code in the company", "Misses dynamic code."),
  ("Runtime only", "Needs instrumentation everywhere."),
  ("Neither", "No lineage.")],
  k="static vs runtime", d=0.5)
S(4, 2, 'tradeoff_scenario', "Limited time: where do you build lineage first?", [
  ("Regulatory and critical KPIs", "Correct."),
  ("Every table in alphabetical order until the budget runs out", "Ignores value."),
  ("Newest tables", "Not value."),
  ("Smallest tables", "Not value.")],
  k="coverage priority", d=0.4)
S(4, 3, 'tradeoff_scenario', "Should quality alerts use lineage?", [
  ("Yes, to flag affected downstream assets", "Correct."),
  ("No; quality alerts and lineage should stay in separate tools forever", "Misses impact."),
  ("Only manually", "Slow."),
  ("Never", "Missed value.")],
  k="lineage quality", d=0.45)
S(4, 4, 'spot_the_flaw', "Review this lineage plan. What is the main flaw?", [
  ("Manual, one-off, no upkeep", "Correct."),
  ("Spreadsheets can never record any information", "They can, poorly."),
  ("Three months is too short", "Not the main issue."),
  ("Nothing", "It goes stale.")],
  k="manual plan flaw", d=0.4,
  code="Plan: interns document lineage for 600 pipelines in a spreadsheet over 3 months; no update process", lang="text")
S(4, 4, 'spot_the_flaw', "Review this regulatory lineage claim. What is the flaw?", [
  ("Table-level only for a column-level need", "Correct."),
  ("Regulators never ask about lineage in any industry", "They do."),
  ("Too many tables", "Not the issue."),
  ("Nothing", "Insufficient.")],
  k="regulatory flaw", d=0.5,
  code="Claim: 'Our risk report lineage is complete.'\nEvidence: table-level graph; no column mapping for the capital ratio calculation", lang="text")
R(4, 1, "Order the lineage rollout steps.", [
  ("Pick critical flows", "Focus."),
  ("Enable automated capture", "Scale."),
  ("Fill gaps manually", "Complete."),
  ("Validate and monitor", "Trust.")],
  k="rollout order", d=0.4)
R(4, 2, "Order by lineage detail, coarsest first.", [
  ("System-level", "Coarsest."),
  ("Table-level", "Finer."),
  ("Column-level", "Finer."),
  ("Column-level with transformation logic", "Finest.")],
  k="detail order", d=0.35)
M(4, 3, "Which integrations make lineage more useful? Select all that apply.", ok=[
  ("Catalogue search", "Correct."),
  ("Quality alert impact", "Correct."),
  ("Change review in CI", "Correct.")], bad=[
  ("Printing graphs monthly", "Low value."),
  ("Hiding lineage from engineers", "Opposite.")],
  k="lineage integrations", d=0.4, s=100)
M(4, 1, "Which are runtime lineage sources? Select all that apply.", ok=[
  ("OpenLineage events", "Correct."),
  ("Query history logs", "Correct.")], bad=[
  ("Interview notes", "Manual."),
  ("Design documents", "Static."),
  ("Org charts", "Not lineage.")],
  k="runtime sources", d=0.45, s=100)
M(4, 2, "Which flows deserve column-level lineage first? Select all that apply.", ok=[
  ("Regulatory reports", "Correct."),
  ("Personal data flows", "Correct.")], bad=[
  ("Scratch tables", "Low value."),
  ("Archived data", "Low value."),
  ("Test fixtures", "Low value.")],
  k="column priority", d=0.45, s=100)

L(5,
  know="Lineage strategy; regulatory expectations; standards; ownership; value measurement.",
  do="Sets enterprise lineage strategy.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise lineage.",
  oos="Building lineage (L1-L3).",
  mistakes=["Lineage as a project", "No value case", "Vendor lock-in"],
  subs=[("Strategy", "Why lineage."),
        ("Standards", "Open formats."),
        ("Ownership", "Who maintains."),
        ("Value", "Measuring benefit.")])

J(5, 1, 'case_study', "Leadership asks why to fund lineage. How do you justify it? Choose and justify.", [
  ("Faster incident fixes, safer change, compliance", "Correct."),
  ("Because every large company has a lineage tool these days", "Weak."),
  ("Pretty graphs", "Weak."),
  ("Vendor recommended it", "Weak.")],
  rubric=[("Benefits", 2, "Incidents, change, compliance", "Partial", "None"),
          ("Evidence", 2, "Examples or estimates", "Partial", "None"),
          ("Plan", 1, "Phased", "Brief", "None")],
  strong="Lineage cuts incident time, prevents breaking changes and meets regulatory needs; I'd show past incidents it would have shortened.",
  weak="Everyone has it.", k="fund lineage", d=0.5)
J(5, 2, 'tradeoff_scenario', "Adopt a vendor's proprietary lineage format or an open standard? Choose and justify.", [
  ("Open standard where possible", "Correct: avoids lock-in."),
  ("Proprietary, because it's the fastest path for the first project", "Lock-in."),
  ("Both, randomly", "Inconsistent."),
  ("Neither", "No lineage.")],
  rubric=[("Portability", 2, "Avoid lock-in", "Partial", "None"),
          ("Ecosystem", 2, "Tool support", "Partial", "None"),
          ("Pragmatism", 1, "Mix where needed", "Brief", "None")],
  strong="Prefer OpenLineage so tools can change, using vendor connectors where no open option exists.",
  weak="Vendor format.", k="open standard", d=0.5, fact=True)
J(5, 3, 'case_study', "Who should maintain lineage? Choose and justify.", [
  ("Pipeline owners, platform automates", "Correct."),
  ("A separate documentation team that updates graphs every quarter", "Stale."),
  ("No one", "Decays."),
  ("Auditors", "Not their role.")],
  rubric=[("Ownership", 2, "Pipeline owners", "Partial", "None"),
          ("Automation", 2, "Platform capture", "Partial", "None"),
          ("Checks", 1, "Validation", "Brief", "None")],
  strong="Pipeline owners are accountable; the platform automates capture so upkeep is mostly free.",
  weak="Doc team.", k="lineage ownership", d=0.5)
J(5, 4, 'tradeoff_scenario', "How do you measure lineage value? Choose and justify.", [
  ("Incident time, prevented breaks, audit effort", "Correct."),
  ("Number of nodes captured in the lineage graph each month", "Output."),
  ("Tool logins", "Weak."),
  ("Don't measure", "No case.")],
  rubric=[("Outcomes", 2, "Time and risk", "Partial", "None"),
          ("Baseline", 2, "Before/after", "Partial", "None"),
          ("Reporting", 1, "Regular", "Brief", "None")],
  strong="Track mean time to find root cause, changes caught by impact checks, and audit preparation effort.",
  weak="Count nodes.", k="lineage value", d=0.5)
J(5, 1, 'case_study', "Lineage was a one-off project and is now stale. What do you change? Choose and justify.", [
  ("Make it continuous and automated", "Correct."),
  ("Run the same one-off project again every two years with consultants", "Stale between."),
  ("Abandon it", "Loses value."),
  ("Blame the project", "Unproductive.")],
  rubric=[("Continuity", 2, "Automated capture", "Partial", "None"),
          ("Process", 2, "Part of change workflow", "Partial", "None"),
          ("Ownership", 1, "Owners", "Brief", "None")],
  strong="Automate capture in pipelines and make lineage checks part of change review, with owners.",
  weak="Redo project.", k="stale project", d=0.5)
S(5, 2, 'strategy_standards', "What should the lineage standard require for new pipelines?", [
  ("Emit lineage by default", "Correct."),
  ("Document lineage in a wiki page after the pipeline goes live", "Goes stale."),
  ("Nothing", "Gaps."),
  ("Annual review", "Too slow.")],
  k="new pipeline standard", d=0.35)
S(5, 3, 'strategy_standards', "Where should lineage gaps be tracked?", [
  ("A gap register with owners", "Correct."),
  ("Nowhere, since lineage gaps will fix themselves over time", "They won't."),
  ("Personal notes", "Hidden."),
  ("Email", "Lost.")],
  k="gap register", d=0.35)
S(5, 1, 'strategy_standards', "Which business outcome best justifies lineage?", [
  ("Faster, safer change", "Correct."),
  ("A more impressive architecture diagram for the board presentation", "Weak."),
  ("More tools", "Not outcome."),
  ("More meetings", "Not an outcome.")],
  k="lineage outcome", d=0.3)
M(5, 1, "Which regulatory needs depend on lineage? Select all that apply.", ok=[
  ("Explaining report figures", "Correct."),
  ("Tracing personal data", "Correct.")], bad=[
  ("Choosing office locations", "Unrelated."),
  ("Setting salaries", "Unrelated."),
  ("Picking logos", "Unrelated.")],
  k="regulatory needs", d=0.4, s=110)
M(5, 4, "Which indicate lineage is delivering value? Select all that apply.", ok=[
  ("Faster root-cause analysis", "Correct."),
  ("Fewer breaking changes", "Correct."),
  ("Less audit effort", "Correct.")], bad=[
  ("More nodes", "Output."),
  ("More licences", "Input.")],
  k="value indicators", d=0.4, s=110)
