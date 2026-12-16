from dsl import L, S, M, R, J
SKILL = 'DBS-060'  # Snowflake

L(1,
  know="Separate storage and compute; virtual warehouses and credits; databases, schemas, stages; VARIANT; COPY INTO; Time Travel and UNDROP; zero-copy cloning; role-based access.",
  do="Runs queries in a given warehouse, loads files from a stage with an existing file format, and restores a recently dropped table with help.",
  indep="Works from guides and examples; asks before changing warehouses or grants.",
  scope="A development schema and a small warehouse.",
  oos="File formats, semi-structured querying, sizing, grants and sharing (L2).",
  mistakes=["Thinking warehouses store data", "Leaving warehouses running with no auto-suspend", "Assuming a clone duplicates storage", "Granting privileges directly to users"],
  subs=[("Architecture and compute", "Warehouses, credits, auto-suspend."),
        ("Objects and data types", "VARIANT and cloning."),
        ("Loading basics", "Stages and COPY INTO."),
        ("Time Travel basics", "Querying the past and UNDROP."),
        ("Access basics", "Role-based access control.")])

S(1, 1, 'recall', "In Snowflake, what is a virtual warehouse?", [
  ("A compute cluster that runs queries", "Correct: warehouses provide compute and burn credits while running."),
  ("The storage area where table data is kept", "Storage is separate from warehouses."),
  ("A logical database that groups schemas together", "That is a database object."),
  ("A data mart built for one department's reports", "A business term, not the Snowflake object.")],
  k="virtual warehouse", d=0.25, s=35)
S(1, 1, 'recall', "What does Snowflake's separation of storage and compute allow?", [
  ("Several warehouses can query the same data independently", "Correct: e.g. ELT and BI don't compete for compute."),
  ("Data is copied into each warehouse before it is queried", "No copy: all warehouses read shared storage."),
  ("Storage costs disappear while warehouses are suspended", "Storage is billed regardless."),
  ("Each table can be queried by only one warehouse at a time", "Many warehouses can query a table concurrently.")],
  k="storage compute separation", d=0.35)
S(1, 1, 'recall', "What does AUTO_SUSPEND = 60 on a warehouse do?", [
  ("Suspends it after 60 seconds idle", "Correct: it stops using credits until the next query resumes it."),
  ("Stops any query that runs longer than 60 seconds", "That's STATEMENT_TIMEOUT_IN_SECONDS."),
  ("Restarts the warehouse every 60 minutes to clear its cache", "No such behaviour."),
  ("Limits the warehouse to 60 credits per day in total", "Spending limits use resource monitors.")],
  k="auto suspend", d=0.3, s=35)
S(1, 2, 'recall', "Which Snowflake data type stores semi-structured data such as JSON?", [
  ("VARIANT", "Correct: VARIANT holds JSON, Avro, Parquet and similar data."),
  ("JSONB", "That's a PostgreSQL type."),
  ("BLOB", "Not a Snowflake type; binary data uses BINARY."),
  ("STRUCT", "Not a Snowflake column type (OBJECT exists, VARIANT is the general one).")],
  k="variant type", d=0.25, s=30)
S(1, 2, 'recall', "What happens when you run CREATE TABLE orders_test CLONE orders;?", [
  ("A copy is made instantly without duplicating storage", "Correct: zero-copy clone; only later changes use new storage."),
  ("Every micro-partition is physically copied before it returns", "Clones share micro-partitions."),
  ("A view is created that always reads from orders", "A clone is an independent table."),
  ("The table structure is copied without any rows at all", "That is CREATE TABLE ... LIKE.")],
  k="zero copy clone", d=0.35)
S(1, 3, 'recall', "In Snowflake, what is a stage?", [
  ("A location holding files to load or unload", "Correct: internal (Snowflake-managed) or external (cloud storage)."),
  ("A step in a CI/CD pipeline for deploying SQL", "Not a Snowflake object."),
  ("A temporary table that only lasts for one session", "That's a temporary table."),
  ("A warehouse size between Small and Medium", "Sizes are XS, S, M, L and so on.")],
  k="stage meaning", d=0.25, s=35)
S(1, 3, 'recall', "Which command bulk-loads files from a stage into a table?", [
  ("COPY INTO", "Correct: COPY INTO <table> FROM @stage."),
  ("INSERT FROM STAGE", "Not valid syntax."),
  ("LOAD DATA INFILE", "That's MySQL."),
  ("BULK INSERT", "That's SQL Server.")],
  k="copy into", d=0.2, s=30)
S(1, 4, 'recall', "Which query reads a table as it was one hour ago using Time Travel?", [
  ("SELECT * FROM orders AT(OFFSET => -3600);", "Correct: OFFSET is in seconds."),
  ("SELECT * FROM orders AS OF NOW() - 1 HOUR;", "Not Snowflake syntax."),
  ("SELECT * FROM orders WHERE _time = -3600;", "There's no such hidden column."),
  ("SELECT * FROM HISTORY(orders, '1 hour');", "There is no HISTORY function like this.")],
  k="time travel at offset", d=0.4)
S(1, 4, 'recall', "A table was dropped by mistake 20 minutes ago. Which command restores it?", [
  ("UNDROP TABLE orders;", "Correct: works within the Time Travel retention period."),
  ("RESTORE TABLE orders;", "No such command."),
  ("ROLLBACK DROP orders;", "DDL can't be rolled back this way."),
  ("CREATE TABLE orders FROM RECYCLE BIN;", "That's an Oracle-style idea, not Snowflake.")],
  k="undrop", d=0.25, s=30)
S(1, 5, 'recall', "How does Snowflake's access control model grant privileges?", [
  ("Privileges go to roles; roles go to users", "Correct: role-based access control."),
  ("Privileges are granted directly to each user", "Snowflake grants object privileges to roles."),
  ("Access is controlled only by network IP address rules", "Network policies add to RBAC; they don't replace it."),
  ("Every user can read everything unless a table is encrypted", "Access is denied unless granted.")],
  k="rbac model", d=0.3, s=35)

L(2,
  know="File formats and COPY options; Snowpipe; dot/colon notation and FLATTEN for VARIANT; scale up versus multi-cluster scale out; future grants; Secure Data Sharing; cloning for environments.",
  do="Builds load pipelines, queries semi-structured data, picks warehouse settings for a workload and sets up access for a team.",
  indep="Works alone on routine data tasks; asks before account-level changes.",
  scope="A team's databases, warehouses and roles.",
  oos="Diagnosing performance, credit spikes, load and access errors (L3).",
  mistakes=["Scaling up when the problem is concurrency", "Forgetting future grants", "Copying data to share it", "Loading without checking errors first"],
  subs=[("Loading and ingestion", "File formats, Snowpipe, validation."),
        ("Semi-structured data", "Path notation and FLATTEN."),
        ("Warehouse sizing", "Scale up versus scale out."),
        ("Access management", "Grants and future grants."),
        ("Sharing and cloning", "Data sharing and environments.")])

S(2, 1, 'apply', "CSV files in @raw_stage have a header row. Which COPY option makes Snowflake skip it?", [
  ("FILE_FORMAT = (TYPE = CSV SKIP_HEADER = 1)", "Correct."),
  ("FILE_FORMAT = (TYPE = CSV HEADER = FALSE)", "HEADER isn't the load option for skipping."),
  ("ON_ERROR = SKIP_FIRST_ROW", "Not a valid ON_ERROR value."),
  ("PATTERN = '.*header.*'", "PATTERN filters file names.")],
  k="skip header", d=0.3, s=45)
S(2, 1, 'apply', "Files land in cloud storage all day and should be in a table within minutes, without a scheduled job. What do you use?", [
  ("Snowpipe with auto-ingest", "Correct: storage event notifications trigger loads."),
  ("A COPY INTO run by hand whenever someone remembers", "Not automatic or timely."),
  ("A zero-copy clone of the storage bucket", "Clones apply to Snowflake objects, not buckets."),
  ("A materialized view defined over the external stage", "Not how continuous loading works.")],
  k="snowpipe", d=0.35)
S(2, 1, 'apply', "Before loading a new supplier's files, you want to see which rows would fail without loading anything. Which option?", [
  ("VALIDATION_MODE = RETURN_ERRORS", "Correct: checks files and returns errors only."),
  ("ON_ERROR = CONTINUE", "This loads the good rows."),
  ("PURGE = TRUE", "Deletes files after load."),
  ("FORCE = TRUE with ON_ERROR = CONTINUE", "FORCE reloads already-loaded files; nothing is previewed.")],
  k="validation mode", d=0.4, s=45)
S(2, 2, 'apply', "Column v (VARIANT) holds {\"customer\": {\"name\": \"Asha\"}}. Which expression returns the name as text?", [
  ("v:customer.name::string", "Correct: colon for the first level, dots below, then cast."),
  ("v->'customer'->>'name'", "PostgreSQL JSON operators."),
  ("JSON_VALUE(v, '$.customer.name')", "SQL Server/standard function, not Snowflake's usual syntax."),
  ("v[customer][name] AS TEXT", "Not valid syntax.")],
  k="variant path", d=0.35)
S(2, 2, 'apply', "Each order row's VARIANT column holds an 'items' array. You need one row per item. What do you use?", [
  ("LATERAL FLATTEN(input => o.v:items)", "Correct: FLATTEN turns array elements into rows."),
  ("UNNEST(o.v:items) WITH ORDINALITY", "BigQuery/PostgreSQL style."),
  ("SPLIT_PART on v:items cast to a string", "Fragile and wrong for JSON."),
  ("PIVOT the items column into new columns", "PIVOT goes rows-to-columns.")],
  k="lateral flatten", d=0.4)
S(2, 3, 'apply', "At 9 a.m., 200 analysts open dashboards and queries queue, though each query is small. What do you change?", [
  ("Make it a multi-cluster warehouse", "Correct: scale out for concurrency (Enterprise edition feature)."),
  ("Increase it from Medium to 4X-Large", "Bigger helps big queries, not many small concurrent ones as efficiently."),
  ("Lower AUTO_SUSPEND to 10 seconds", "Doesn't add capacity."),
  ("Turn off the result cache for these dashboards", "Makes things slower.")],
  k="multi-cluster concurrency", d=0.45, fact=True)
S(2, 3, 'apply', "One heavy monthly transformation spills to disk and runs for 2 hours on a Small warehouse. What do you try first?", [
  ("Run it on a larger warehouse size", "Correct: more memory and compute per query; cost may be similar if runtime drops."),
  ("Make the Small warehouse multi-cluster", "Extra clusters don't speed up a single query."),
  ("Add more users to the warehouse", "Irrelevant."),
  ("Set AUTO_RESUME = FALSE before the run", "Only stops the warehouse starting.")],
  k="scale up single query", d=0.4)
S(2, 4, 'apply', "Analysts must read every table in schema SALES.MART, including tables created later. Which grant handles new tables?", [
  ("GRANT SELECT ON FUTURE TABLES IN SCHEMA sales.mart TO ROLE analyst;", "Correct (plus ALL TABLES for existing ones and USAGE on db/schema)."),
  ("GRANT SELECT ON ALL TABLES IN SCHEMA sales.mart TO ROLE analyst;", "Covers existing tables only."),
  ("GRANT OWNERSHIP ON SCHEMA sales.mart TO ROLE analyst;", "Far too much privilege."),
  ("GRANT SELECT ON SCHEMA sales.mart TO USER analyst;", "Wrong privilege target and grants to a user.")],
  k="future grants", d=0.45)
S(2, 5, 'apply', "A partner on another Snowflake account needs live read access to a few tables without copies. What do you set up?", [
  ("A share with the tables, added to their account", "Correct: Secure Data Sharing gives read access without copying."),
  ("A nightly export of CSV files to an email inbox", "Creates copies and delay."),
  ("Create a user for them in your account with ACCOUNTADMIN", "Massive over-privilege."),
  ("Clone the database into their account each day", "Clones can't cross accounts.")],
  k="secure data sharing", d=0.35)
S(2, 5, 'apply', "Testers need a full copy of production's database to test a migration today. What is the fastest, cheapest option?", [
  ("CREATE DATABASE prod_test CLONE prod;", "Correct: instant, and storage is only used for changed data."),
  ("Export every table to files and reload them", "Slow and duplicates storage."),
  ("Point the migration at production in a transaction", "Too risky."),
  ("CREATE DATABASE prod_test LIKE prod;", "LIKE isn't valid for databases here.")],
  k="clone environment", d=0.3)

L(3,
  know="Query Profile (spilling, pruning, queuing); result cache; warehouse metering and idle time; load metadata and file format errors; privilege errors and role context; Time Travel retention.",
  do="Diagnoses slow queries, credit spikes, failed or silent loads, access errors and Time Travel failures, and fixes them.",
  indep="Handles Snowflake troubleshooting for a team; escalates account-wide changes.",
  scope="Production workloads for several teams.",
  oos="Clustering strategy, cost governance, policies and DR design (L4).",
  mistakes=["Wrapping filter columns in functions", "Huge AUTO_SUSPEND values", "Using FORCE=TRUE to fix 'no files loaded'", "Assuming everyone has 90-day Time Travel"],
  subs=[("Query performance", "Spilling, pruning and caching."),
        ("Cost and concurrency", "Idle credits and queuing."),
        ("Loading issues", "Load metadata and parse errors."),
        ("Access errors", "Role context and ownership."),
        ("Time Travel issues", "Retention limits.")])

S(3, 1, 'analyse_debug', "Query Profile shows 'Bytes spilled to remote storage: 180 GB' for a large join. What does it mean?", [
  ("Memory and local disk ran out; size up or cut the data", "Correct: remote spilling is very slow."),
  ("The result was written to an external stage", "Spilling isn't unloading."),
  ("The query read 180 GB from Time Travel", "Unrelated to spilling."),
  ("The result cache is full and evicting older results", "Not what spilling measures.")],
  k="remote spill", d=0.5)
S(3, 1, 'analyse_debug', "A filter scans 98,000 of 100,000 partitions. Why does pruning fail?", [
  ("The function on event_date blocks pruning", "Correct: compare the raw column, e.g. event_date = '2026-12-01'."),
  ("VARCHAR comparisons are disabled for pruning by default", "The issue is the function on the column."),
  ("The warehouse is too small to prune", "Pruning uses metadata, not warehouse size."),
  ("The table needs a primary key constraint", "Snowflake doesn't enforce or prune on PKs.")],
  k="pruning function", d=0.55,
  code="SELECT count(*) FROM events\nWHERE TO_VARCHAR(event_date, 'YYYY-MM-DD') = '2026-12-01';", lang="sql")
S(3, 1, 'analyse_debug', "The same dashboard query sometimes returns in 0.2 s and sometimes takes 40 s. The table is loaded every 15 minutes. What explains it?", [
  ("Result cache hits until each load changes the table", "Correct: cached results are reused only if data hasn't changed."),
  ("The warehouse randomly picks a slower CPU", "Not how it works."),
  ("Snowflake throttles queries from dashboards", "No such throttling."),
  ("Time Travel is slowing down every second query", "Time Travel isn't involved.")],
  k="result cache variance", d=0.45)
S(3, 2, 'analyse_debug', "A BI warehouse uses 24 credits a day though dashboards run only during office hours. AUTO_SUSPEND is 3600 and a monitor pings every 30 minutes. What's wrong?", [
  ("The pings keep it awake all night; cut AUTO_SUSPEND", "Correct: lower to 60-300 s and stop pointless pings."),
  ("Storage costs are being billed as warehouse credits", "Credits here are compute."),
  ("The warehouse needs to be multi-cluster to save credits", "Extra clusters don't reduce idle time."),
  ("The dashboards are using too many columns", "Not the driver here.")],
  k="idle credits auto suspend", d=0.45)
S(3, 2, 'analyse_debug', "At 9 a.m. queries on the shared warehouse show long 'queued' time while a big ELT job runs. What is the best fix?", [
  ("Give ELT and BI separate warehouses", "Correct: isolates workloads and makes costs visible."),
  ("Run ELT and BI with fewer columns per query", "Doesn't stop contention."),
  ("Disable auto-resume during business hours", "Would block queries entirely."),
  ("Drop and recreate the warehouse each morning", "Changes nothing about contention.")],
  k="queue workload isolation", d=0.4)
S(3, 3, 'analyse_debug', "A rerun of COPY INTO for the same files reports '0 files loaded' and no error. Why?", [
  ("Snowflake skips files it has already loaded", "Correct: load metadata prevents duplicates; FORCE = TRUE reloads, risking duplicates."),
  ("The stage was emptied by Time Travel retention", "Time Travel applies to tables, not stage files."),
  ("The warehouse was suspended during the COPY", "It would auto-resume or error."),
  ("COPY INTO only works once per table", "It can run many times for new files.")],
  k="copy load metadata", d=0.45, fact=True)
S(3, 3, 'analyse_debug', "COPY fails with: Numeric value 'N/A' is not recognized. The supplier uses 'N/A' for missing amounts. What is the fix?", [
  ("Add NULL_IF = ('N/A') to the file format", "Correct: treats N/A as NULL."),
  ("Change the amount column to VARIANT", "Loses typing."),
  ("Set ON_ERROR = ABORT_STATEMENT", "Already failing; doesn't fix it."),
  ("Use a bigger warehouse for the load", "Not a capacity problem.")],
  k="null_if", d=0.35)
S(3, 4, 'analyse_debug', "A user gets: Object 'SALES.PUBLIC.ORDERS' does not exist or not authorized, but the table exists. What do you check first?", [
  ("Whether the user's current role has access", "Correct: needs USAGE on db and schema plus SELECT."),
  ("Whether the table name has trailing spaces", "Unlikely; the message is about authorisation."),
  ("Whether the warehouse is large enough", "Size doesn't affect authorisation."),
  ("Whether Time Travel is enabled on the table", "Unrelated.")],
  k="not authorized role", d=0.35)
S(3, 4, 'analyse_debug', "Tables a team creates are owned by each person's own role, so colleagues can't query them. What fixes this going forward?", [
  ("A managed access schema with future grants", "Correct: centralises grant control and covers new tables."),
  ("Give every analyst ACCOUNTADMIN", "Massive over-privilege."),
  ("Ask people to email table names to each other", "Not a fix."),
  ("Clone every new table into a shared schema", "Creates copies to maintain.")],
  k="ownership future grants", d=0.5)
S(3, 5, 'analyse_debug', "On a Standard edition account, a query AT(OFFSET => -432000) (5 days) fails: Time travel data is not available. Why?", [
  ("Standard edition retention is at most 1 day", "Correct: longer retention needs Enterprise or higher."),
  ("OFFSET must be given in minutes", "It's in seconds."),
  ("Time Travel only works on views", "Works on tables."),
  ("The table needs to be cloned first", "Cloning doesn't extend history.")],
  k="time travel retention", d=0.5, fact=True)

L(4,
  know="Clustering keys and automatic reclustering; dynamic tables, materialized views and search optimization; workload isolation; resource monitors and metering views; masking and row access policies; system roles; replication and failover groups.",
  do="Designs warehouses, performance features, cost controls and security policies for a Snowflake account and reviews others' designs.",
  indep="Leads Snowflake design for a domain or account and coaches others.",
  scope="Production accounts serving several departments.",
  oos="Organisation-wide platform and FinOps strategy (L5).",
  mistakes=["Clustering keys everywhere", "Resource monitors that only notify", "Hard-coding user names in policies", "Treating Time Travel as DR"],
  subs=[("Workload design", "Warehouses and serving patterns."),
        ("Cost control", "Monitors, metering and investigation."),
        ("Performance features", "Clustering and related features."),
        ("Security and governance", "Policies and role hierarchy."),
        ("Resilience and sharing", "Replication and failover.")])

S(4, 1, 'tradeoff_scenario', "ELT, BI dashboards and data science all share one 2X-Large warehouse. Should you split it, and what is the trade-off?", [
  ("Split by workload; you manage more warehouses", "Correct: isolation and chargeback, at the cost of more configuration."),
  ("Keep one warehouse, because one bill is always cheaper", "Contention and oversizing usually cost more."),
  ("Give each user their own warehouse to avoid any waiting", "Unmanageable and wasteful."),
  ("Make the shared warehouse 6X-Large", "Pays for peak all day.")],
  k="workload warehouses", d=0.4)
S(4, 1, 'tradeoff_scenario', "A dashboard needs fast aggregates over a 5 TB table; data up to an hour old is fine. Which design fits?", [
  ("A dynamic table with a one-hour target lag", "Correct: precomputed and refreshed automatically; trades freshness for speed."),
  ("Query the 5 TB table live on a 4X-Large warehouse", "Expensive for every refresh."),
  ("Rely on the result cache for every user", "Each load invalidates it."),
  ("Export the aggregates to a spreadsheet each hour by hand", "Manual and fragile.")],
  k="dynamic table aggregate", d=0.5, fact=True)
S(4, 3, 'tradeoff_scenario', "A 20 TB events table is mostly filtered by event_date; loads arrive out of order. Should you add a clustering key?", [
  ("Yes, on event_date, watching reclustering credits", "Correct: better pruning; automatic clustering costs credits."),
  ("Yes, on the high-cardinality event_id column", "Rarely filtered and expensive to maintain."),
  ("No, clustering keys never help tables this large", "They're aimed at large tables."),
  ("Add clustering keys on every column", "Not possible usefully; very costly.")],
  k="clustering key choice", d=0.55)
S(4, 4, 'spot_the_flaw', "Review this masking policy. What is the flaw?", [
  ("It's tied to one user, not a role", "Correct: use role checks such as IS_ROLE_IN_SESSION."),
  ("Masking policies can't return strings", "They can."),
  ("CASE expressions aren't allowed in policies", "They're the usual pattern."),
  ("The mask should be applied in every view", "Column policies follow the column everywhere.")],
  k="masking policy user flaw", d=0.45,
  code="CREATE MASKING POLICY mask_email AS (val string) RETURNS string ->\n  CASE WHEN CURRENT_USER() = 'JSMITH' THEN val\n       ELSE '***MASKED***' END;", lang="sql")
S(4, 2, 'spot_the_flaw', "Review this resource monitor for a warehouse with a strict monthly budget. What is the flaw?", [
  ("Nothing stops spending; it only notifies", "Correct: add SUSPEND or SUSPEND_IMMEDIATE triggers."),
  ("CREDIT_QUOTA must be in dollars", "It's in credits."),
  ("Monitors can't be attached to warehouses", "They can."),
  ("Monthly frequency isn't allowed", "It is.")],
  k="monitor notify only", d=0.4,
  code="CREATE RESOURCE MONITOR bi_budget WITH CREDIT_QUOTA = 500\n  FREQUENCY = MONTHLY START_TIMESTAMP = IMMEDIATELY\n  TRIGGERS ON 100 PERCENT DO NOTIFY;\nALTER WAREHOUSE bi_wh SET RESOURCE_MONITOR = bi_budget;", lang="sql")
R(4, 2, "Credits doubled this month. Order the investigation steps.", [
  ("Find which warehouses grew in WAREHOUSE_METERING_HISTORY", "Start broad."),
  ("List the costliest queries on them from QUERY_HISTORY", "Then narrow down."),
  ("Identify the cause: idle time, size, spills or new jobs", "Diagnose before fixing."),
  ("Fix it and add a resource monitor with suspend", "Then guard against repeats.")],
  k="credit investigation", d=0.45)
R(4, 4, "Order these system roles from most to least privileged.", [
  ("ACCOUNTADMIN", "Top-level role."),
  ("SECURITYADMIN", "Manages grants; inherits USERADMIN."),
  ("USERADMIN", "Creates users and roles."),
  ("PUBLIC", "Granted to everyone.")],
  k="system role hierarchy", d=0.45)
M(4, 4, "Which controls protect PII columns in shared Snowflake data? Select all that apply.", ok=[
  ("Masking policies on sensitive columns", "Correct."),
  ("Row access policies for region-limited data", "Correct."),
  ("Tagging PII columns and attaching tag-based masking", "Correct: scales across many tables.")], bad=[
  ("Copying unmasked data into a separate 'trusted' database", "Spreads PII."),
  ("Sharing the ACCOUNTADMIN role with data stewards", "Over-privilege.")],
  k="pii controls", d=0.45, s=100)
M(4, 2, "Which changes reduce credit spend without harming users? Select all that apply.", ok=[
  ("AUTO_SUSPEND of 60-300 seconds on most warehouses", "Correct."),
  ("Right-sizing warehouses from query history", "Correct."),
  ("Resource monitors that suspend at the quota", "Correct.")], bad=[
  ("Disabling the result cache", "Increases compute."),
  ("Setting every warehouse to X-Large for consistency", "Overspends."),
  ("Removing auto-resume so warehouses stay off", "Breaks users.")],
  k="credit reduction", d=0.35, s=100)
M(4, 5, "Which belong in a cross-region disaster recovery design? Select all that apply.", ok=[
  ("Replicating databases to an account in another region", "Correct."),
  ("Failover groups that include roles and warehouses", "Correct (failover needs Business Critical or higher)."),
  ("Client redirect via connection objects", "Correct: apps follow the failover.")], bad=[
  ("Time Travel as the DR plan", "Same region and account."),
  ("Zero-copy clones in the same account", "Same failure domain.")],
  k="snowflake dr", d=0.55, s=110, fact=True)

L(5,
  know="FinOps and chargeback models; account topology and organisations; open table formats (Iceberg) and lock-in; Snowflake versus lakehouse platforms; central governance with tags and policies; data sharing and marketplace models; infrastructure as code.",
  do="Sets the Snowflake platform strategy, cost model and governance for an organisation and defends the trade-offs to leadership.",
  indep="Sets direction across many teams and owns the platform roadmap.",
  scope="An organisation's Snowflake estate across accounts, regions and business units.",
  oos="Day-to-day administration and query tuning (L2-L4).",
  mistakes=["No cost ownership by team", "One giant account for everything", "Governance by spreadsheet", "Platform choices made on hype"],
  subs=[("Platform strategy", "Account topology and platform choices."),
        ("Cost and FinOps", "Chargeback and budgets."),
        ("Governance", "Central policies and ownership."),
        ("Open formats and lock-in", "Iceberg and interoperability."),
        ("Data sharing strategy", "Sharing data products.")])

J(5, 2, 'case_study', "The Snowflake bill doubled in a year. No one knows which teams drive it. What cost model do you introduce? Choose and justify.", [
  ("Team-owned warehouses with chargeback and budgets", "Correct: makes spend visible and owned, with guardrails."),
  ("Freeze all new warehouses until the bill drops by half", "Blocks the business and ignores waste causes."),
  ("Move everything to the smallest warehouse size", "Slows heavy jobs and may cost more."),
  ("Let finance negotiate a bigger discount and change nothing", "Discounts don't fix waste.")],
  rubric=[("Visibility and ownership", 2, "Tags/warehouses per team, showback or chargeback", "Mentions reports only", "None"),
          ("Guardrails", 2, "Budgets, resource monitors, standards for auto-suspend and sizes", "Partial", "None"),
          ("Continuous optimisation", 1, "Regular reviews of top spenders", "Brief", "None")],
  strong="Spend without owners grows. I'd give each team its own warehouses and tags, publish monthly showback then chargeback, and add budgets with resource monitors. Standards for auto-suspend and sizes come from the platform, and a monthly review targets the top ten cost drivers.",
  weak="Tell teams to use less.", k="finops chargeback", d=0.5)
J(5, 4, 'tradeoff_scenario', "Leadership fears lock-in and asks whether to move off Snowflake to an open lakehouse. What do you recommend? Choose and justify.", [
  ("Use open table formats where they matter; keep Snowflake", "Correct: reduces lock-in risk without a costly migration."),
  ("Migrate everything to a lakehouse this year", "Big cost and risk without clear value."),
  ("Ignore lock-in; switching is never needed", "Dismisses a real risk."),
  ("Export all data to CSV nightly as an exit plan", "A weak exit; loses governance and performance.")],
  rubric=[("Frames lock-in precisely", 2, "Separates data format, compute and code lock-in", "Vague", "None"),
          ("Evidence-based choice", 2, "Uses workloads, cost and skills to decide", "Opinion only", "None"),
          ("Practical path", 1, "Iceberg tables, portable SQL/dbt, exit plan", "Brief", "None")],
  strong="Lock-in is mostly about data format and code. Storing key datasets as Iceberg tables and keeping transformations in portable SQL with dbt lets other engines read the data. Snowflake stays where it serves SQL and BI well; a full migration needs a business case, not fear.",
  weak="Move to open source.", k="lock-in open formats", d=0.6, fact=True)
J(5, 3, 'case_study', "30 teams create tables with PII and each team masks it differently, or not at all. What governance model do you set? Choose and justify.", [
  ("Central tags and tag-based policies, with domain data owners", "Correct: consistent controls with clear accountability."),
  ("Each team writes its own masking rules as it sees fit", "That's the current inconsistency."),
  ("Ban PII from Snowflake entirely", "Blocks legitimate uses."),
  ("Review all tables manually once a year", "Too slow and unreliable.")],
  rubric=[("Central, automatic controls", 2, "Tags drive policies so new tables are covered", "Central rules without automation", "None"),
          ("Ownership", 2, "Domain owners classify and approve access", "Vague ownership", "None"),
          ("Assurance", 1, "Access history and audits", "Brief", "None")],
  strong="The platform owns a classification tag set and tag-based masking and row policies, so a column tagged PII is masked everywhere. Domain owners classify and approve access, and access history audits show who read what.",
  weak="Train people on PII.", k="tag based governance", d=0.5)
J(5, 1, 'tradeoff_scenario', "Should prod, test and dev for 12 business units live in one Snowflake account or several? Choose and justify.", [
  ("Separate prod and non-prod accounts under one organisation", "Correct: isolates production while keeping central management."),
  ("Everything in one account, separated only by database names", "Weak isolation; one mistake hits production."),
  ("One account per developer", "Unmanageable."),
  ("A separate organisation for each business unit", "Loses central governance and discounts.")],
  rubric=[("Isolation reasoning", 2, "Explains blast radius and admin separation", "Partial", "None"),
          ("Manageability", 2, "Org-level management, IaC, shared standards", "Partial", "None"),
          ("Data movement", 1, "How data flows between accounts (replication, sharing)", "Brief", "None")],
  strong="Production should be isolated from experiments, so separate prod and non-prod accounts under one organisation, managed with Terraform. Business units become databases and roles inside them unless regulation demands more, and data reaches test via sharing or replication with masking.",
  weak="One account is simpler.", k="account topology", d=0.55)
J(5, 5, 'case_study', "Sales wants to sell a data product to 50 customers, most of whom use Snowflake. What delivery model do you choose? Choose and justify.", [
  ("Secure sharing or a marketplace listing, with files for others", "Correct: live, governed access without copies for Snowflake customers."),
  ("Nightly CSV files over SFTP for all 50 customers", "Copies, delays and support load."),
  ("Give customers logins to your production account", "Security and isolation risk."),
  ("Email Excel extracts on request", "Doesn't scale.")],
  rubric=[("Fit to customers", 2, "Uses sharing for Snowflake users and a fallback for others", "One method for all", "None"),
          ("Governance", 2, "Secure views, row-level entitlements per customer", "Partial", "None"),
          ("Commercial/operational", 1, "Usage tracking, SLAs, versioning", "Brief", "None")],
  strong="Most customers already use Snowflake, so secure shares or a marketplace listing give live data with no copies. Secure views and row-level entitlements limit each customer to their data. The rest get files from the same curated tables.",
  weak="Send files.", k="data product sharing", d=0.5)
S(5, 3, 'strategy_standards', "Which role design should be the standard?", [
  ("Access roles on objects, granted to functional roles for people", "Correct: clean separation; easy to audit and change."),
  ("One role per user with all of that person's grants", "Hard to audit; breaks on leavers."),
  ("SYSADMIN granted to every analyst for simplicity", "Over-privilege."),
  ("PUBLIC role holds read access to all data", "Everyone gets everything.")],
  k="role design standard", d=0.4)
S(5, 1, 'strategy_standards', "How should warehouses, roles and databases be created across accounts?", [
  ("Through infrastructure as code with reviewed changes", "Correct: repeatable, auditable and consistent."),
  ("Manually in the UI by whoever needs them first", "Leads to drift and sprawl."),
  ("Only by ACCOUNTADMIN on request by email", "Bottleneck and no audit trail of intent."),
  ("By copying settings from another account's screenshots", "Error-prone.")],
  k="iac standard", d=0.35)
S(5, 4, 'strategy_standards', "Which standard most reduces future migration cost?", [
  ("Keep transformations in version-controlled, portable SQL", "Correct: e.g. dbt models, minimal proprietary procedures."),
  ("Write all logic in vendor-specific stored procedures", "Raises lock-in."),
  ("Keep transformation logic in BI tool calculated fields", "Hard to reuse or move."),
  ("Avoid documentation so models stay flexible", "Makes migration harder.")],
  k="portable transformations", d=0.4)
M(5, 2, "Which metrics belong in a Snowflake FinOps review? Select all that apply.", ok=[
  ("Credits by warehouse and team over time", "Correct."),
  ("Idle versus active warehouse time", "Correct."),
  ("Storage growth including Time Travel and fail-safe", "Correct.")], bad=[
  ("Number of tables created per day", "Not a cost driver by itself."),
  ("Count of users who logged in", "Weak proxy for cost.")],
  k="finops metrics", d=0.4, s=110)
M(5, 3, "Which practices belong in an organisation-wide Snowflake governance standard? Select all that apply.", ok=[
  ("Classification tags applied to sensitive columns", "Correct."),
  ("Named data owners approving access requests", "Correct."),
  ("Regular reviews of ACCESS_HISTORY and grants", "Correct.")], bad=[
  ("Shared service users for humans", "Breaks accountability."),
  ("Granting ACCOUNTADMIN for urgent requests", "Over-privilege."),
  ("Governance rules kept only in a slide deck", "Not enforced.")],
  k="governance standard", d=0.45, s=110)
