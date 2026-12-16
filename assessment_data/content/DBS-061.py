from dsl import L, S, M, R, J
SKILL = 'DBS-061'  # Google BigQuery

L(1,
  know="Serverless, columnar warehouse; projects, datasets and tables; on-demand bytes-processed pricing; partitioned tables; dry runs; ARRAY and STRUCT; loading from Cloud Storage; basic IAM roles.",
  do="Writes and runs standard SQL queries, checks the cost estimate before running, and loads a file into a table with guidance.",
  indep="Works from examples; asks before creating datasets or granting access.",
  scope="A sandbox project and a few datasets.",
  oos="Table design with partitioning/clustering, MERGE, ingestion choices and sharing (L2).",
  mistakes=["Using SELECT * with LIMIT to 'save cost'", "Forgetting the project in table names", "Assuming BigQuery has servers to size", "Granting broad project roles"],
  subs=[("Architecture and pricing", "Serverless model, bytes billed, dry runs."),
        ("Resources", "Projects, datasets, tables and partitions."),
        ("Querying basics", "Columnar reads and nested types."),
        ("Loading basics", "Loading files."),
        ("Access basics", "IAM roles for data.")])

S(1, 1, 'recall', "What does 'serverless' mean for BigQuery users?", [
  ("Google runs the compute; you size no servers", "Correct: you run queries; capacity is managed for you."),
  ("Queries run on your laptop and only results go to the cloud", "Queries run in Google's infrastructure."),
  ("There are no tables, only files in buckets", "BigQuery has managed tables."),
  ("Queries are free because there are no servers", "You pay for processing or capacity.")],
  k="serverless meaning", d=0.25, s=35)
S(1, 1, 'recall', "Under on-demand pricing, what mainly drives a query's cost?", [
  ("Bytes processed by the query", "Correct: columns read across the scanned partitions."),
  ("The number of rows in the result", "Result size isn't the billing basis."),
  ("How long the query text is", "Irrelevant."),
  ("The number of users in the project", "Not how query cost works.")],
  k="on-demand bytes", d=0.3, s=35, fact=True)
S(1, 1, 'recall', "How can you see how much data a query will process before running it?", [
  ("Do a dry run", "Correct: the console validator or --dry_run shows bytes estimated."),
  ("Run it with LIMIT 1 first", "LIMIT doesn't reduce bytes scanned in most cases."),
  ("Check the table's row count", "Columns and partitions matter, not row count alone."),
  ("Ask the billing team after the month ends", "Too late.")],
  k="dry run", d=0.3, s=35)
S(1, 2, 'recall', "What is the BigQuery resource hierarchy, from top to bottom?", [
  ("Project, dataset, table", "Correct."),
  ("Dataset, project, table", "Projects contain datasets."),
  ("Database, schema, table", "That's typical RDBMS naming."),
  ("Bucket, folder, table", "Those are Cloud Storage terms.")],
  k="resource hierarchy", d=0.2, s=30)
S(1, 2, 'recall', "How do you write a fully qualified table name in a query?", [
  ("`my-proj.sales.orders`", "Correct: project.dataset.table, in backticks when needed."),
  ("[my-proj].[sales].[orders]", "SQL Server style brackets."),
  ("my-proj::sales::orders", "Not valid."),
  ("sales.orders@my-proj", "Not valid.")],
  k="qualified name", d=0.25, s=30)
S(1, 2, 'recall', "What is a partitioned table in BigQuery?", [
  ("A table split into segments, often by date", "Correct: queries that filter on the partition column scan less."),
  ("A table copied across several regions", "That isn't partitioning."),
  ("A table broken into many datasets", "Partitions are inside one table."),
  ("A view that hides some columns", "That's a view.")],
  k="partition meaning", d=0.3, s=35)
S(1, 3, 'recall', "Why does SELECT * on a wide table cost more than selecting three columns?", [
  ("Storage is columnar; you pay per column read", "Correct: unread columns aren't scanned."),
  ("SELECT * locks the whole table", "No locking cost model."),
  ("BigQuery charges per character of SQL", "Query text length isn't billed."),
  ("SELECT * disables the query cache", "Not the reason.")],
  k="columnar select star", d=0.3)
S(1, 3, 'recall', "Which BigQuery types store nested and repeated data, such as an order with many line items?", [
  ("STRUCT and ARRAY", "Correct: e.g. ARRAY<STRUCT<sku STRING, qty INT64>>."),
  ("JSONB and HSTORE", "PostgreSQL types."),
  ("VARIANT and OBJECT", "Snowflake types."),
  ("BLOB and CLOB", "Not BigQuery types.")],
  k="struct array", d=0.3, s=35)
S(1, 4, 'recall', "You have CSV files in Cloud Storage. Which is a standard way to load them into a table?", [
  ("bq load, or a LOAD DATA statement", "Correct: batch load jobs (free of query charges)."),
  ("COPY INTO table FROM @stage", "Snowflake syntax."),
  ("Paste the files into the query editor", "Not practical or supported for loads."),
  ("BULK INSERT from the bucket path", "SQL Server syntax.")],
  k="bq load", d=0.3, s=35)
S(1, 5, 'recall', "Which predefined role lets someone read tables in a dataset?", [
  ("BigQuery Data Viewer", "Correct (they also need Job User somewhere to run queries)."),
  ("BigQuery Admin", "Far more than needed."),
  ("Storage Object Viewer", "That's for Cloud Storage objects."),
  ("Project Billing Manager", "Billing only.")],
  k="data viewer", d=0.3, s=35)

L(2,
  know="Partitioning and clustering DDL; require_partition_filter; UNNEST; MERGE; approximate aggregates; wildcard tables; external and BigLake tables; Storage Write API; scheduled queries; authorized views.",
  do="Designs tables for known query patterns, writes analytical SQL over nested data, sets up ingestion and scheduled transformations and shares data safely.",
  indep="Works alone on routine analytics engineering; asks before changes affecting cost or access broadly.",
  scope="A team's datasets and pipelines.",
  oos="Diagnosing slow, costly or failing jobs and data errors (L3).",
  mistakes=["Partitioned tables queried without a partition filter", "Cross joins instead of UNNEST", "Sharing base tables instead of views", "Re-running INSERTs instead of MERGE"],
  subs=[("Table design", "Partitioning, clustering and guards."),
        ("Analytical SQL", "UNNEST, MERGE, approximate and wildcard queries."),
        ("Ingestion", "External tables and streaming."),
        ("Automation", "Scheduled queries."),
        ("Sharing and security", "Authorized views.")])

S(2, 1, 'apply', "Most queries filter by order date and often by customer. Which DDL fits?", [
  ("PARTITION BY DATE(created_at) CLUSTER BY customer_id", "Correct: prune by date, then cluster within partitions."),
  ("PARTITION BY customer_id CLUSTER BY created_at", "Partitioning needs a date/time or integer range; customer ids are poor partitions."),
  ("CLUSTER BY every column used in any query", "Clustering allows up to four columns; order matters."),
  ("PRIMARY KEY (created_at) for faster scans", "PK constraints aren't enforced and don't partition.")],
  k="partition cluster ddl", d=0.45)
S(2, 1, 'apply', "People keep scanning a 40 TB events table without a date filter. What table option stops this?", [
  ("require_partition_filter = TRUE", "Correct: queries without a partition filter fail."),
  ("max_bytes_billed in the table options", "That's a per-query setting, not a table option."),
  ("default_table_expiration_days = 1", "Deletes data; doesn't enforce filters."),
  ("enable_scan_protection = TRUE", "No such option.")],
  k="require partition filter", d=0.4)
S(2, 2, 'apply', "The 'items' column is ARRAY<STRUCT<sku STRING, qty INT64>>. How do you get one row per item?", [
  ("FROM orders, UNNEST(items) AS item", "Correct: the comma is an implicit CROSS JOIN with UNNEST."),
  ("FROM orders LATERAL FLATTEN(items)", "Snowflake syntax."),
  ("FROM orders EXPLODE(items)", "Spark syntax."),
  ("FROM orders JOIN items ON TRUE", "items isn't a separate table.")],
  k="unnest", d=0.4)
S(2, 2, 'apply', "You load daily changes into staging and must insert new customers and update existing ones in dim_customer. Which statement?", [
  ("MERGE dim_customer USING staging ON key", "Correct: WHEN MATCHED THEN UPDATE, WHEN NOT MATCHED THEN INSERT."),
  ("INSERT INTO dim_customer SELECT * FROM staging", "Duplicates existing customers."),
  ("TRUNCATE dim_customer, then insert only staging", "Loses customers not in today's changes."),
  ("UPSERT INTO dim_customer FROM staging", "Not BigQuery syntax.")],
  k="merge upsert", d=0.4)
S(2, 2, 'apply', "A dashboard shows unique visitors over billions of rows; 1% error is fine and speed matters. Which function?", [
  ("APPROX_COUNT_DISTINCT(visitor_id)", "Correct: HyperLogLog-based estimate."),
  ("COUNT(DISTINCT visitor_id) with LIMIT 1000", "LIMIT doesn't make the count cheaper."),
  ("COUNT(*) GROUP BY visitor_id", "Returns a row per visitor."),
  ("SUM(DISTINCT visitor_id)", "Sums ids; meaningless.")],
  k="approx count distinct", d=0.35)
S(2, 2, 'apply', "Sharded tables events_20261201, events_20261202 ... exist. How do you query only December 2026?", [
  ("FROM `p.d.events_*` WHERE _TABLE_SUFFIX BETWEEN '20261201' AND '20261231'", "Correct: wildcard table with suffix filter."),
  ("FROM p.d.events_% WHERE suffix LIKE '202612%'", "Not valid syntax."),
  ("UNION ALL of all 31 daily tables, written out by hand", "Works but error-prone."),
  ("FROM p.d.events PARTITION ('202612')", "These are shards, not partitions.")],
  k="wildcard table suffix", d=0.5)
S(2, 3, 'apply', "Analysts need to query Parquet files in Cloud Storage now, without loading them. What do you create?", [
  ("An external (or BigLake) table on the files", "Correct: queries read the files in place."),
  ("A scheduled query copying the files each minute", "That loads data repeatedly."),
  ("A view over the bucket URL", "Views reference tables, not URLs."),
  ("A materialized view on the bucket", "Not supported this way.")],
  k="external table", d=0.35)
S(2, 3, 'apply', "An app must write events into BigQuery continuously with low latency. What is the recommended API?", [
  ("The Storage Write API", "Correct: the current recommended streaming path."),
  ("A load job per event", "Load jobs have quotas and per-job overhead."),
  ("Hourly CSV uploads through the console", "Not continuous."),
  ("A DML INSERT for every single event", "DML quotas and cost make this unsuitable.")],
  k="storage write api", d=0.45, fact=True)
S(2, 4, 'apply', "A daily summary table must be rebuilt at 06:00 from SQL, with no other tooling. What do you use?", [
  ("A scheduled query", "Correct: built in, with a destination table and write mode."),
  ("A cron job on a developer laptop", "Fragile."),
  ("A materialized view refreshed by hand", "Manual."),
  ("Table expiration set to 24 hours", "Deletes data; doesn't rebuild.")],
  k="scheduled query", d=0.3)
S(2, 5, 'apply', "Partners may see some columns of 'customers' but not the table itself. What do you set up?", [
  ("An authorized view in a separate dataset", "Correct: grant the view access to the source; share only its dataset."),
  ("Give partners Data Viewer on the source dataset", "Exposes everything."),
  ("Copy the columns to a new table each night", "Stale copies to maintain."),
  ("A view in the same dataset with Data Viewer for partners", "They'd also see the base table.")],
  k="authorized view", d=0.5)

L(3,
  know="Execution details and stages; pruning conditions; resource errors from global sorts; join fan-out; slot contention with reservations; INFORMATION_SCHEMA.JOBS; IAM for jobs; streaming buffer limits; schema autodetect; time zones; cache rules.",
  do="Finds why queries are slow, expensive, failing or giving wrong numbers and fixes the cause.",
  indep="Handles BigQuery troubleshooting for a team; escalates organisation-wide capacity issues.",
  scope="Production datasets and pipelines.",
  oos="Pricing models, governance and data design strategy (L4).",
  mistakes=["Dynamic filters that defeat pruning", "Big ORDER BY without LIMIT", "Joining to non-unique keys", "Trusting autodetected schemas", "Using UTC dates for local reports"],
  subs=[("Query performance", "Pruning and resource errors."),
        ("Result correctness", "Fan-out and time zones."),
        ("Cost and capacity", "Slots, top spenders, caching."),
        ("Access errors", "IAM for jobs."),
        ("Ingestion issues", "Streaming buffer and schemas.")])

S(3, 1, 'analyse_debug', "This query on a table partitioned by event_date scans every partition. Why?", [
  ("The subquery filter blocks partition pruning", "Correct: compute the date first (e.g. DECLARE a variable) and filter on it."),
  ("BETWEEN is not supported on partition columns", "It is."),
  ("The table must also be clustered", "Clustering isn't required for pruning."),
  ("Partition pruning only works in legacy SQL", "Works in GoogleSQL.")],
  k="dynamic filter pruning", d=0.6,
  code="SELECT * FROM ev.events\nWHERE event_date > (SELECT MAX(load_date) FROM ev.load_log);", lang="sql")
S(3, 1, 'analyse_debug', "A query ending in ORDER BY created_at over 3 billion rows fails with 'Resources exceeded during query execution'. What is the likely cause?", [
  ("A global sort of every row on one worker", "Correct: add LIMIT, drop the ORDER BY, or sort within groups."),
  ("The project ran out of storage for temporary results", "Storage isn't the issue."),
  ("created_at has too many NULLs", "NULLs don't cause this."),
  ("The table is partitioned", "Partitioning doesn't cause this.")],
  k="order by resources", d=0.5)
S(3, 2, 'analyse_debug', "Revenue doubles after joining orders to customers on customer_id. What do you check?", [
  ("Duplicate customer_id rows in customers", "Correct: a non-unique join key fans out the orders."),
  ("Whether revenue is stored as FLOAT64", "Floats don't double totals."),
  ("Whether the join should be a CROSS JOIN", "That would multiply far more."),
  ("Whether the query cache is stale", "Cache doesn't change join results.")],
  k="join fanout", d=0.4)
S(3, 2, 'analyse_debug', "Daily order counts for India differ from the app's report around midnight. The query groups by DATE(order_ts). What is wrong?", [
  ("DATE(order_ts) uses UTC; pass 'Asia/Kolkata'", "Correct: DATE(order_ts, 'Asia/Kolkata')."),
  ("TIMESTAMP columns can't be grouped", "They can."),
  ("The table needs DATETIME instead of DATE", "The fix is the time zone."),
  ("BigQuery rounds timestamps to the hour", "It doesn't.")],
  k="timezone date", d=0.45)
S(3, 3, 'analyse_debug', "On a 100-slot reservation, analysts' queries crawl every night while ELT runs. What fix fits?", [
  ("Separate reservations or autoscaling for ELT and BI", "Correct: stops ELT starving interactive work."),
  ("Rewrite analysts' queries to use SELECT *", "Makes it worse."),
  ("Move ELT to on-demand in the same project automatically", "Assignment is per project/folder; needs design, not automatic."),
  ("Increase the dataset's default table expiration", "Unrelated.")],
  k="slot contention", d=0.55, fact=True)
S(3, 3, 'analyse_debug', "Costs jumped. INFORMATION_SCHEMA.JOBS shows one service account billing 80% of bytes, running the same SELECT * every 5 minutes on an unpartitioned table. What do you do?", [
  ("Fix that job: partition, and read fewer columns", "Correct: also consider a materialized view or BI Engine."),
  ("Delete the service account immediately", "Breaks something without understanding it."),
  ("Buy more storage", "Storage isn't the cost."),
  ("Turn off INFORMATION_SCHEMA logging", "Hides evidence; not possible anyway.")],
  k="top spender jobs", d=0.45)
S(3, 3, 'analyse_debug', "A report query reruns hourly but is never served from cache. It contains WHERE ts > TIMESTAMP_SUB(CURRENT_TIMESTAMP(), INTERVAL 1 DAY). Why?", [
  ("CURRENT_TIMESTAMP() makes it non-cacheable", "Correct: non-deterministic functions skip the cache."),
  ("Cached results expire after one minute", "They last about 24 hours."),
  ("Partitioned tables are never cached", "They can be."),
  ("Only the console uses the cache", "API queries use it too.")],
  k="cache nondeterministic", d=0.5)
S(3, 4, 'analyse_debug', "A user can read tables but gets: User does not have bigquery.jobs.create permission in project analytics-prod. What is missing?", [
  ("BigQuery Job User in the project running the query", "Correct: reading data and running jobs are separate permissions."),
  ("BigQuery Data Owner on every table in the dataset", "Too much and not the missing permission."),
  ("A Cloud Storage bucket for results", "Not required."),
  ("A larger slot reservation", "Not a permission issue.")],
  k="jobs.create", d=0.4)
S(3, 5, 'analyse_debug', "A DELETE fails: UPDATE or DELETE statement over table would affect rows in the streaming buffer. Rows were streamed with the legacy insertAll API. What is happening?", [
  ("Recently streamed rows can't be changed by DML yet", "Correct: wait, filter them out, or use the Storage Write API."),
  ("DELETE is not supported on partitioned tables", "It is."),
  ("The table is locked by another DELETE", "Different error."),
  ("The streaming API deletes rows automatically", "It doesn't.")],
  k="streaming buffer dml", d=0.55, fact=True)
S(3, 5, 'analyse_debug', "After a load with schema autodetect, postcodes like 0110 appear as 110. Why?", [
  ("Autodetect typed the column as INTEGER", "Correct: give an explicit schema with STRING."),
  ("BigQuery trims leading zeros from all strings", "It doesn't."),
  ("The CSV used the wrong delimiter", "Would cause other errors."),
  ("Clustering reordered the digits", "Not possible.")],
  k="autodetect zeros", d=0.35)

L(4,
  know="On-demand versus capacity (editions) pricing; partition limits; nested versus star designs; BI Engine and materialized views; policy tags and row access policies; VPC Service Controls; time travel and snapshots; custom quotas.",
  do="Designs cost, performance, data and security approaches for BigQuery workloads and reviews others' designs.",
  indep="Leads BigQuery design for a domain and coaches others.",
  scope="Production analytics platforms for several teams.",
  oos="Organisation-wide strategy, residency and platform choices (L5).",
  mistakes=["Daily partitions for decades of small data", "Broad admin roles for analysts", "No cost guardrails", "Normalising everything as in OLTP"],
  subs=[("Cost and capacity", "Pricing models and cost work."),
        ("Data design", "Partition granularity and nesting."),
        ("Performance", "BI acceleration and query habits."),
        ("Security", "IAM and fine-grained controls."),
        ("Reliability", "Recoverability and idempotent loads.")])

S(4, 1, 'tradeoff_scenario', "Query spend is steady and high all month, and teams want predictable bills. Which pricing approach fits?", [
  ("Capacity reservations with autoscaling", "Correct: predictable cost for steady use; must manage slots."),
  ("Stay on on-demand and hope usage drops", "Unpredictable bills remain."),
  ("Move all workloads into one dataset", "Datasets don't change pricing."),
  ("Turn on table expiration everywhere", "Affects storage, not compute pricing.")],
  k="pricing model choice", d=0.5, fact=True)
S(4, 2, 'tradeoff_scenario', "A table holds 30 years of daily readings, about 1 GB a year. How should it be partitioned?", [
  ("Monthly or yearly partitions, plus clustering", "Correct: daily would exceed the per-table partition limit and make tiny partitions."),
  ("Daily partitions, as always", "Over 10,000 partitions and tiny files."),
  ("Hourly partitions for finer pruning", "Even worse."),
  ("No design needed for any table under 1 PB", "Design still matters for cost and limits.")],
  k="partition granularity", d=0.55, fact=True)
S(4, 2, 'tradeoff_scenario', "Order lines are almost always read with their order. Nested ARRAY<STRUCT> in orders, or a separate lines table?", [
  ("Nest the lines; updates to lines get harder", "Correct: fewer joins and less shuffle; DML on nested items is clumsier."),
  ("Separate tables, because BigQuery can't store arrays well", "It stores them well."),
  ("A JSON string column, parsed in every query", "Loses typing and costs more."),
  ("Duplicate the order fields into one row per line and drop orders", "Repeats data and complicates order-level metrics.")],
  k="nested vs separate", d=0.5)
S(4, 3, 'spot_the_flaw', "An analyst's habit for exploring a 50 TB table is shown. What is the flaw?", [
  ("LIMIT doesn't cut bytes billed", "Correct: use table preview or select needed columns with partition filters."),
  ("LIMIT 10 is too small to be useful", "Size of output isn't the issue."),
  ("Backticks aren't allowed in table names", "They are."),
  ("SELECT * is forbidden on partitioned tables", "It's allowed, just costly.")],
  k="limit cost flaw", d=0.35,
  code="SELECT * FROM `p.raw.clickstream` LIMIT 10;", lang="sql")
S(4, 4, 'spot_the_flaw', "To unblock analysts quickly, an admin made this change. What is the flaw?", [
  ("Analysts got full admin over every dataset", "Correct: use Data Viewer on datasets plus Job User."),
  ("Groups can't be granted roles", "They can and should be."),
  ("Admin roles don't include query rights", "They include far more."),
  ("Project-level roles expire after 30 days", "They don't.")],
  k="admin role flaw", d=0.35,
  code="gcloud projects add-iam-policy-binding analytics-prod \\\n  --member=group:analysts@example.com --role=roles/bigquery.admin", lang="bash")
R(4, 1, "Order the steps to cut BigQuery query costs.", [
  ("Find the costliest jobs in INFORMATION_SCHEMA.JOBS", "Measure first."),
  ("Partition and cluster their big tables; require filters", "Biggest structural lever."),
  ("Materialize repeated heavy aggregates", "Stops recomputation."),
  ("Set custom quotas and budget alerts", "Guardrails last, once the baseline is fixed.")],
  k="cost reduction order", d=0.45)
R(4, 4, "Order the steps to roll out column-level security on sensitive columns.", [
  ("Create a policy tag taxonomy", "Defines categories."),
  ("Tag the sensitive columns", "Links columns to categories."),
  ("Grant Fine-Grained Reader on tags to allowed groups", "Defines who can read."),
  ("Enforce, then test with a restricted user", "Proves it works.")],
  k="policy tag rollout", d=0.5)
M(4, 4, "Which controls limit who sees sensitive BigQuery data? Select all that apply.", ok=[
  ("Policy tags for column-level security", "Correct."),
  ("Row-level access policies", "Correct."),
  ("Authorized views or datasets for curated sharing", "Correct.")], bad=[
  ("Sharing a service account key with the team", "Keys leak and break accountability."),
  ("Telling users which columns not to query", "Not a control.")],
  k="bq data controls", d=0.4, s=100)
M(4, 3, "Which options speed up a heavily used BI dashboard? Select all that apply.", ok=[
  ("BI Engine reservation for in-memory serving", "Correct."),
  ("Materialized views for repeated aggregates", "Correct."),
  ("Clustering on the dashboard's filter columns", "Correct.")], bad=[
  ("Adding SELECT DISTINCT to every query", "Adds work."),
  ("Removing partition filters to simplify SQL", "Scans more."),
  ("Exporting data to CSV before each refresh", "Slower.")],
  k="bi acceleration", d=0.4, s=100)
M(4, 5, "Which practices make BigQuery pipelines recoverable? Select all that apply.", ok=[
  ("Idempotent MERGE-based loads", "Correct: reruns don't duplicate."),
  ("Table snapshots before risky changes", "Correct."),
  ("Knowing the dataset time travel window", "Correct: lets you restore recent states.")], bad=[
  ("Relying on cached query results as backup", "Cache isn't storage."),
  ("Appending the same file again after a failure", "Duplicates rows.")],
  k="pipeline recoverability", d=0.45, s=100, fact=True)

L(5,
  know="Editions and reservation strategy; project and folder topology; Analytics Hub and data sharing; data residency and organisation policies; BigQuery ML versus Vertex AI; streaming analytics trade-offs; workload identity.",
  do="Sets the BigQuery platform strategy, cost model, data sharing and residency approach for an organisation and justifies the trade-offs.",
  indep="Sets direction across many teams.",
  scope="An organisation's Google Cloud analytics estate.",
  oos="Writing individual pipelines and queries (L2-L4).",
  mistakes=["One project for everything", "No residency controls", "Service account keys everywhere", "Unbounded on-demand spend"],
  subs=[("Cost strategy", "Capacity and budgets."),
        ("Platform topology", "Projects, environments and domains."),
        ("Compliance and residency", "Locations and policies."),
        ("Analytics and ML scope", "What runs in the warehouse."),
        ("Security standards", "Identity and keys.")])

J(5, 1, 'case_study', "On-demand BigQuery spend swings between 20k and 90k a month and finance wants predictability. What do you set up? Choose and justify.", [
  ("Reservations per workload, autoscaling, budgets for ad hoc", "Correct: steady work on capacity; experiments capped."),
  ("Ban ad hoc queries until spend stabilises", "Blocks analysis."),
  ("Stay on on-demand and report the bill monthly", "No predictability."),
  ("Buy the largest commitment possible for all projects", "Over-commits without usage evidence.")],
  rubric=[("Uses usage evidence", 2, "Sizes capacity from JOBS/slot history", "Generic", "None"),
          ("Workload separation", 2, "Different treatment for ELT, BI and ad hoc", "Single bucket", "None"),
          ("Guardrails", 1, "Quotas, budgets, alerts", "Brief", "None")],
  strong="I'd size baseline slots from job history and put ELT and BI on reservations with autoscaling for peaks. Ad hoc exploration stays capped by custom quotas and budget alerts. Spend becomes mostly fixed and the rest is bounded.",
  weak="Buy reservations.", k="spend predictability", d=0.55, fact=True)
J(5, 2, 'tradeoff_scenario', "Twelve domains share one giant project. Should data move to per-domain projects with shared data products? Choose and justify.", [
  ("Per-domain projects with curated, shared datasets", "Correct: clear ownership and cost, sharing via datasets or Analytics Hub."),
  ("Keep one project; permissions can be set per table", "Ownership and cost stay blurred."),
  ("One project per analyst", "Sprawl."),
  ("Copy all data into each domain's project", "Duplication and drift.")],
  rubric=[("Ownership and cost", 2, "Explains billing and accountability by domain", "Partial", "None"),
          ("Sharing design", 2, "Curated shared datasets or exchange listings", "Vague", "None"),
          ("Migration", 1, "Phased moves, IAM via groups", "Brief", "None")],
  strong="Per-domain projects make ownership and cost obvious. Each domain publishes curated datasets that others subscribe to through Analytics Hub or authorized datasets, so nothing is copied. We'd move domains one by one, with IAM through groups.",
  weak="Split everything.", k="project topology", d=0.55)
J(5, 3, 'case_study', "EU customer data must stay in the EU, but the warehouse sits in a US multi-region. What do you decide? Choose and justify.", [
  ("EU datasets for EU data, enforced by location policy", "Correct: residency enforced by organisation policy, not just habit."),
  ("Keep US storage but encrypt EU data with EU keys", "Data still sits in the US."),
  ("Ask EU teams to avoid uploading personal data", "Unenforced."),
  ("Mask EU data in US reports", "Still stored in the US.")],
  rubric=[("Residency mechanics", 2, "Dataset location and org policy resource locations", "Partial", "None"),
          ("Analytics impact", 2, "Cross-region joins not allowed; plan aggregates or separate processing", "Vague", "None"),
          ("Migration", 1, "Moving existing data and validating", "Brief", "None")],
  strong="Residency is about where data is stored, so EU data goes into EU-located datasets and an organisation policy restricts resource locations. Cross-region joins won't work, so global reports use aggregates that are allowed to move.",
  weak="Encrypt it.", k="data residency", d=0.6)
J(5, 4, 'tradeoff_scenario', "Analysts want to build churn models in SQL with BigQuery ML; the ML team prefers Vertex AI. What standard do you set? Choose and justify.", [
  ("BigQuery ML for SQL-friendly models; Vertex AI for complex ones", "Correct: fits the tool to the model and team, with shared governance."),
  ("Ban BigQuery ML; only the ML team builds models", "Blocks useful, simple models."),
  ("Use BigQuery ML for everything", "Some models need custom training and serving."),
  ("Let each team pick whichever tool it likes, with no criteria", "Leads to sprawl.")],
  rubric=[("Clear criteria", 2, "When each tool fits (model type, scale, serving)", "Vague", "None"),
          ("Governance", 2, "Model registry, review, monitoring", "Partial", "None"),
          ("Team enablement", 1, "Training, templates", "Brief", "None")],
  strong="Simple models close to data, like logistic regression for churn, fit BigQuery ML. Custom deep learning or online serving goes to Vertex AI. Both register models in one registry with the same review and monitoring.",
  weak="Use Vertex.", k="bqml vs vertex", d=0.5)
J(5, 1, 'tradeoff_scenario', "Operations wants live dashboards with under 10 seconds of delay. Use BigQuery streaming, or add a separate real-time analytics database? Choose and justify.", [
  ("BigQuery streaming first; another store only if sub-second is needed", "Correct: seconds of latency is within reach without another platform."),
  ("Buy a dedicated real-time OLAP database straight away", "Adds a platform before proving need."),
  ("Hourly batch loads are always enough", "Doesn't meet 10 seconds."),
  ("Have dashboards query production OLTP directly", "Risks the operational system.")],
  rubric=[("Matches requirement", 2, "Compares the latency need to what BigQuery streaming gives", "Partial", "None"),
          ("Cost and ops", 2, "Weighs running a second platform", "Partial", "None"),
          ("Exit criteria", 1, "Defines when to add a specialised store", "Brief", "None")],
  strong="Under 10 seconds is achievable with the Storage Write API or Pub/Sub BigQuery subscriptions plus BI Engine. A second database adds cost and ops, so I'd add one only if we need sub-second or very high-concurrency serving.",
  weak="Get a real-time database.", k="realtime choice", d=0.55)
S(5, 2, 'strategy_standards', "What should the project layout standard be?", [
  ("Separate projects by environment and domain, with labels", "Correct: isolation and cost tracking."),
  ("One project per company for simplicity", "No isolation or cost clarity."),
  ("One project per table, so each table has its own permissions", "Unmanageable."),
  ("Projects named after whoever created them", "Breaks when people leave.")],
  k="project layout standard", d=0.35)
S(5, 1, 'strategy_standards', "Which default should apply to staging and scratch datasets?", [
  ("Default table expiration", "Correct: temporary data cleans itself up."),
  ("No expiration so nothing is ever lost", "Storage grows forever."),
  ("Maximum time travel and snapshots daily", "Costs for disposable data."),
  ("Public read access for convenience", "Security risk.")],
  k="scratch expiration", d=0.35)
S(5, 5, 'strategy_standards', "How should pipelines authenticate to BigQuery?", [
  ("Attached service accounts or workload identity; no keys", "Correct: avoids long-lived, leakable keys."),
  ("Downloaded service account keys in each repo", "Keys leak."),
  ("A shared human account's password", "No accountability."),
  ("Owner-role keys stored in a shared drive", "Worst of both.")],
  k="keyless auth", d=0.4)
M(5, 1, "Which belong in a BigQuery cost governance model? Select all that apply.", ok=[
  ("Spend by project and label, reviewed monthly", "Correct."),
  ("Custom quotas for ad hoc users", "Correct."),
  ("Slot utilisation of reservations", "Correct: catches over- and under-commitment.")], bad=[
  ("Number of datasets per project", "Not a cost driver."),
  ("Lines of SQL written", "Not a cost driver.")],
  k="bq cost governance", d=0.4, s=110)
M(5, 3, "Which controls enforce data residency on Google Cloud analytics? Select all that apply.", ok=[
  ("Organisation policy restricting resource locations", "Correct."),
  ("Dataset locations chosen in the required region", "Correct."),
  ("Customer-managed keys stored in the same region", "Correct: supports sovereignty requirements.")], bad=[
  ("A wiki page asking teams to pick EU", "Unenforced."),
  ("Renaming datasets with an _eu suffix", "Names don't control location.")],
  k="residency controls", d=0.5, s=110)
