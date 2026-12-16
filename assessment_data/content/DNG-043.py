from dsl import L, S, M, R, J
SKILL = 'DNG-043'  # Apache Spark

L(1,
  know="Driver, executors and cluster managers; DataFrames versus RDDs; lazy evaluation; transformations versus actions; narrow versus wide transformations; partitions; reading files; Spark SQL temp views; caching.",
  do="Reads data into DataFrames, applies simple transformations and runs Spark SQL in an existing environment with guidance.",
  indep="Works from examples and asks for help with performance.",
  scope="Small development jobs.",
  oos="Joins strategy, windows, partitioned output, schemas and streaming (L2).",
  mistakes=["Expecting transformations to run immediately", "Calling collect() on large data", "Using RDDs where DataFrames fit", "Ignoring shuffles"],
  subs=[("Architecture", "Driver and executors."),
        ("DataFrames and lazy evaluation", "Plans, optimiser and caching."),
        ("Transformations and actions", "Actions and shuffles."),
        ("Partitions", "Units of parallelism."),
        ("APIs and input/output", "Reading files and Spark SQL.")])

S(1, 1, 'recall', "What does the Spark driver do?", [
  ("Plans the job and schedules tasks", "Correct: it builds the plan and coordinates executors."),
  ("Stores all of the data being processed in its memory", "Data is spread across executors."),
  ("Runs every task itself while executors stay idle", "Executors run the tasks."),
  ("Manages the network cards of the cluster's machines", "Not Spark's role.")],
  k="driver role", d=0.25, s=35)
S(1, 1, 'recall', "What runs the tasks of a Spark job?", [
  ("Executors on worker nodes", "Correct."),
  ("The Hive metastore service", "Stores table metadata only."),
  ("The client laptop that submitted the job", "Only in local mode, not on a cluster."),
  ("The storage service holding the files", "Storage doesn't run tasks.")],
  k="executors", d=0.2, s=30)
S(1, 2, 'recall', "What does lazy evaluation mean in Spark?", [
  ("Nothing runs until an action is called", "Correct: transformations only build a plan."),
  ("Spark waits for an idle cluster before starting any work", "Not what lazy means."),
  ("Each transformation runs as soon as it is written", "That's eager evaluation."),
  ("Slow jobs are paused automatically", "Spark has no such behaviour.")],
  k="lazy evaluation", d=0.3, s=35)
S(1, 2, 'recall', "Why are DataFrames usually preferred over RDDs?", [
  ("They have a schema and an optimiser", "Correct: Catalyst can optimise DataFrame plans."),
  ("RDDs can't hold more than a million rows", "No such limit."),
  ("DataFrames don't need a cluster to run", "Both run on clusters."),
  ("RDDs were removed in Spark 3", "RDDs still exist.")],
  k="dataframe vs rdd", d=0.35)
S(1, 2, 'recall', "What does df.cache() do?", [
  ("Keeps df in memory once computed", "Correct: later actions reuse it instead of recomputing."),
  ("Writes df to a permanent table", "That's saveAsTable."),
  ("Deletes df from memory", "That's unpersist()."),
  ("Runs df immediately and prints it", "cache() is lazy too.")],
  k="cache", d=0.3, s=35)
S(1, 3, 'recall', "Which of these is an action?", [
  ("count()", "Correct: it returns a result and triggers execution."),
  ("filter()", "A transformation."),
  ("select()", "A transformation."),
  ("withColumn()", "A transformation.")],
  k="action example", d=0.25, s=30)
S(1, 3, 'recall', "Which operation causes a shuffle?", [
  ("groupBy().agg()", "Correct: rows with the same key must meet on one partition."),
  ("filter() on a single column", "Narrow: works within each partition."),
  ("withColumn()", "Narrow."),
  ("select()", "Narrow.")],
  k="wide transformation", d=0.35)
S(1, 4, 'recall', "What is a partition in Spark?", [
  ("A chunk of data handled by one task", "Correct: partitions set the parallelism."),
  ("A folder on disk named after a date", "That's a storage partition, a different idea."),
  ("A separate Spark cluster for one job", "Partitions are pieces of data, not clusters."),
  ("A column that holds the primary key", "Partitions aren't columns.")],
  k="partition meaning", d=0.3, s=35)
S(1, 5, 'recall', "Which call reads Parquet files into a DataFrame?", [
  ("spark.read.parquet(path)", "Correct."),
  ("spark.load_parquet(path)", "Not a Spark API."),
  ("pd.read_parquet(path) on the driver", "That's pandas on one machine."),
  ("sc.textFile(path).toParquet()", "Not valid.")],
  k="read parquet", d=0.2, s=30)
S(1, 5, 'recall', "How do you query a DataFrame with SQL?", [
  ("Register a temp view, then spark.sql()", "Correct: df.createOrReplaceTempView('t')."),
  ("Pass the DataFrame into a JDBC driver", "Not needed."),
  ("Convert it to an RDD first", "Not needed."),
  ("SQL can't query DataFrames", "It can.")],
  k="spark sql view", d=0.25, s=35)

L(2,
  know="Broadcast joins; window functions; partitioned writes; explicit schemas; built-in functions versus Python UDFs; repartition versus coalesce; null handling; deduplication; Structured Streaming from Kafka; spark-submit.",
  do="Writes production-style batch jobs and simple streaming jobs with sensible performance choices.",
  indep="Works alone on routine Spark jobs.",
  scope="A team's pipelines.",
  oos="Diagnosing memory, skew, file and streaming failures (L3).",
  mistakes=["Python UDFs for simple logic", "Schema inference on large JSON", "repartition(1) for small outputs", "Forgetting broadcast for small tables"],
  subs=[("Joins and aggregation", "Broadcast, windows and dedupe."),
        ("Input, output and schemas", "Partitioned writes and schemas."),
        ("Performance basics", "Functions and partition counts."),
        ("Data cleaning", "Nulls."),
        ("Streaming and deployment", "Kafka input and spark-submit.")])

S(2, 1, 'apply', "A 2 TB events table joins a 5 MB country lookup. How do you avoid shuffling the big table?", [
  ("Broadcast the lookup: join(F.broadcast(countries))", "Correct: each executor gets the small table."),
  ("Repartition both tables to 10,000 partitions first", "Still shuffles both."),
  ("Collect events to the driver and join in pandas", "Far too large."),
  ("Use a cross join and filter afterwards", "Explodes rows.")],
  k="broadcast join", d=0.4)
S(2, 1, 'apply', "You need each customer's most recent order. What do you use?", [
  ("row_number() over a window, keep 1", "Correct: partitionBy customer, orderBy date desc."),
  ("groupBy(customer).max(order_date) and nothing else", "Gives the date but loses other order columns."),
  ("dropDuplicates(['customer_id'])", "Keeps an arbitrary row, not the latest."),
  ("orderBy(date).first()", "Gives one row overall.")],
  k="latest per group", d=0.45)
S(2, 1, 'apply', "A feed repeats identical records with the same id. How do you keep one per id?", [
  ("df.dropDuplicates(['id'])", "Correct: fine when duplicates are identical."),
  ("df.distinct('id')", "distinct takes no column list."),
  ("df.groupBy('id').count()", "Returns counts, not records."),
  ("df.filter('id is unique')", "Not valid.")],
  k="drop duplicates", d=0.3)
S(2, 2, 'apply', "Output must be queryable by date with pruning. How do you write it?", [
  ("df.write.partitionBy('event_date').parquet(path)", "Correct: one folder per date."),
  ("df.write.bucketBy('event_date').csv(path)", "CSV and bucketBy don't fit here."),
  ("df.coalesce(1).write.parquet(path)", "One file, no pruning."),
  ("df.write.json(path)", "No partitioning; row format.")],
  k="partitioned write", d=0.35)
S(2, 2, 'apply', "Reading 500 GB of JSON with schema inference is slow and types vary between runs. What do you do?", [
  ("Supply an explicit StructType schema", "Correct: no inference pass and stable types."),
  ("Set samplingRatio to 1.0", "Scans everything to infer."),
  ("Read as text and parse later by hand", "More work, same problem."),
  ("Convert JSON to CSV first", "Loses structure.")],
  k="explicit schema", d=0.4)
S(2, 3, 'apply', "A Python UDF only upper-cases a column and trims spaces. How do you make it faster?", [
  ("Use F.upper(F.trim(col))", "Correct: built-ins run in the JVM without Python serialisation."),
  ("Add more executors for the UDF", "Overhead remains."),
  ("Convert the DataFrame to pandas", "Not distributed."),
  ("Cache the DataFrame before the UDF", "Doesn't remove UDF cost.")],
  k="builtin over udf", d=0.35)
S(2, 3, 'apply', "A final DataFrame has 2,000 small partitions and you want about 20 output files. Which is cheapest?", [
  ("coalesce(20)", "Correct: merges partitions without a full shuffle."),
  ("repartition(20)", "Works but forces a full shuffle."),
  ("repartition(2000)", "No change."),
  ("cache() then write", "Same number of files.")],
  k="coalesce", d=0.4)
S(2, 4, 'apply', "Replace null discount values with 0 and null region with 'UNKNOWN'. Which call?", [
  ("df.na.fill({'discount': 0, 'region': 'UNKNOWN'})", "Correct."),
  ("df.dropna()", "Drops rows instead."),
  ("df.replace(None, 0) on the whole DataFrame", "Can't set different values per column this way."),
  ("df.fillna(0) and leave region as it is", "Region stays null (types differ).")],
  k="na fill", d=0.35)
S(2, 5, 'apply', "How do you read a Kafka topic as a stream in Structured Streaming?", [
  ("spark.readStream.format('kafka')", "Correct: with kafka.bootstrap.servers and subscribe options."),
  ("spark.read.kafka(topic)", "Not an API."),
  ("sc.kafkaStream(topic)", "Old DStream-style idea, not Structured Streaming."),
  ("spark.read.format('kafka').stream()", "Not valid.")],
  k="kafka readstream", d=0.4)
S(2, 5, 'apply', "How do you run a PySpark job on YARN with the driver inside the cluster?", [
  ("spark-submit --master yarn --deploy-mode cluster job.py", "Correct."),
  ("python job.py --master yarn --cluster-mode", "Plain python doesn't submit to YARN."),
  ("spark-submit --deploy-mode local job.py", "Not a valid mode."),
  ("yarn application -submit job.py --spark", "Not how Spark jobs are submitted.")],
  k="spark submit", d=0.35)

L(3,
  know="Executor memory and overhead; spills; broadcast limits; UDF costs; lineage recomputation; small output files; streaming checkpoints and watermarks; ambiguous columns; timestamp parsing.",
  do="Diagnoses failing, slow or wrong Spark jobs and fixes them.",
  indep="Owns troubleshooting for a team's Spark jobs.",
  scope="Production batch and streaming jobs.",
  oos="Platform and architecture choices (L4-L5).",
  mistakes=["More executors for skew", "Forcing broadcast of big tables", "Changing checkpoint paths", "Streaming aggregations without watermarks"],
  subs=[("Memory and performance", "OOM, spills, broadcast, UDFs, recomputation."),
        ("Output layout", "File counts."),
        ("Streaming", "Checkpoints and state."),
        ("Correctness", "Joins and parsing.")])

S(3, 1, 'analyse_debug', "PySpark executors die with: Container killed by YARN for exceeding memory limits. What do you adjust first?", [
  ("Raise spark.executor.memoryOverhead", "Correct: Python workers and off-heap use overhead memory."),
  ("Lower spark.sql.shuffle.partitions to 1", "Makes partitions bigger."),
  ("Increase driver cores", "The executors failed."),
  ("Disable the Parquet reader", "Unrelated.")],
  k="memory overhead", d=0.55)
S(3, 1, 'analyse_debug', "After a groupBy, a stage spills hundreds of GB and runs for hours with 200 tasks over 4 TB. What helps?", [
  ("More shuffle partitions, or AQE", "Correct: smaller partitions fit in memory."),
  ("Fewer shuffle partitions", "Bigger partitions spill more."),
  ("Calling collect() before groupBy", "Crashes the driver."),
  ("Switching output to CSV", "Unrelated.")],
  k="spill partitions", d=0.5)
S(3, 1, 'analyse_debug', "Someone set autoBroadcastJoinThreshold to 10 GB. Jobs now fail with driver OOM or broadcast timeouts. Why?", [
  ("Big tables get broadcast", "Correct: keep broadcasts for small tables."),
  ("Broadcast joins are deprecated", "They're standard."),
  ("10 GB is below the minimum", "There's no such minimum."),
  ("Executors can't receive broadcasts", "They can.")],
  k="broadcast threshold", d=0.55)
S(3, 1, 'analyse_debug', "A Python UDF scoring rows takes 3 hours; the rest takes minutes. What should you try?", [
  ("Built-ins or a vectorised pandas UDF", "Correct: avoids row-by-row Python serialisation."),
  ("Increase the number of stages", "Not a lever."),
  ("Repartition to 1 partition", "Removes parallelism."),
  ("Collect and score on the driver", "Not distributed.")],
  k="slow udf", d=0.45)
S(3, 1, 'analyse_debug', "Each loop iteration calls count() on a DataFrame built from a long chain of joins, and the job gets slower every iteration. Why?", [
  ("Each action recomputes the lineage", "Correct: cache or checkpoint the reused DataFrame."),
  ("count() deletes the DataFrame", "It doesn't."),
  ("Loops aren't allowed in PySpark", "They are."),
  ("The cluster is shrinking", "No evidence.")],
  k="recompute lineage", d=0.5)
S(3, 2, 'analyse_debug', "A daily job writes partitionBy('country') and produces 40,000 tiny files. Why?", [
  ("Each task writes a file per country it holds", "Correct: repartition by country before writing."),
  ("Parquet always writes one file per row", "Parquet files hold many rows."),
  ("Countries have too many columns", "Unrelated."),
  ("The output folder is on S3", "Storage isn't the cause.")],
  k="tiny files partitionBy", d=0.55)
S(3, 3, 'analyse_debug', "After a deploy, a streaming job reprocessed the whole Kafka topic and duplicated rows. The new config changed checkpointLocation. Why?", [
  ("A new checkpoint means no stored offsets", "Correct: keep the same checkpoint across deploys."),
  ("Kafka resets offsets daily", "It doesn't."),
  ("Streaming always replays on restart", "Not with a checkpoint."),
  ("The sink is idempotent", "Then there'd be no duplicates.")],
  k="checkpoint changed", d=0.5)
S(3, 3, 'analyse_debug', "A streaming count by 10-minute window keeps growing in memory for days. What is missing?", [
  ("A watermark on event time", "Correct: lets Spark drop old window state."),
  ("A larger trigger interval", "Doesn't drop state."),
  ("A broadcast join", "Unrelated."),
  ("More shuffle partitions", "Spreads state, doesn't drop it.")],
  k="watermark state", d=0.55)
S(3, 4, 'analyse_debug', "After joining orders and customers, selecting 'id' fails with: Reference 'id' is ambiguous. What is the fix?", [
  ("Alias the DataFrames and qualify the column", "Correct: e.g. o.id versus c.id, or join on a column name."),
  ("Drop both id columns from the result", "Loses keys."),
  ("Use a cross join instead of the equi-join", "Doesn't fix naming."),
  ("Restart the Spark session and rerun the join", "Doesn't change the plan.")],
  k="ambiguous column", d=0.35)
S(3, 4, 'analyse_debug', "to_timestamp(col, 'yyyy-MM-dd HH:mm') returns null for values like 2026-12-16T09:30:00. Why?", [
  ("The pattern doesn't match the data", "Correct: use \"yyyy-MM-dd'T'HH:mm:ss\"."),
  ("Spark can't parse ISO timestamps", "It can."),
  ("The column must be cast to int first", "Casting to int would destroy the timestamp."),
  ("Time zones block parsing", "Not the cause.")],
  k="timestamp pattern", d=0.4)

L(4,
  know="When not to use Spark; dynamic allocation; batch versus streaming freshness; code and config review; join strategies; skew mitigation; testing Spark code; productionising jobs; file and table formats.",
  do="Designs Spark solutions and standards for teams and reviews others' code and configs.",
  indep="Leads Spark engineering for a domain.",
  scope="Production Spark estates for several teams.",
  oos="Organisation-wide platform strategy (L5).",
  mistakes=["Spark for tiny data", "Fat executors with no headroom", "Tests only in production", "CSV as an analytics format"],
  subs=[("Architecture choices", "When and how to run Spark."),
        ("Code and config review", "Spotting flaws."),
        ("Performance strategy", "Joins and skew."),
        ("Engineering practice", "Delivery and tests."),
        ("Storage formats", "Formats and tables.")])

S(4, 1, 'tradeoff_scenario', "A daily job processes 5 GB on a 20-node cluster. Is Spark the right tool?", [
  ("Probably not; one node may do", "Correct: cluster overhead outweighs benefit at this size."),
  ("Yes; Spark is always fastest", "Not at small sizes."),
  ("Add more nodes to be safe", "Wasteful."),
  ("Rewrite it in MapReduce", "Slower and older.")],
  k="spark vs single node", d=0.45)
S(4, 1, 'tradeoff_scenario', "On a shared cluster, jobs either hog executors or wait. Fixed executor counts, or dynamic allocation?", [
  ("Dynamic allocation with sensible limits", "Correct: releases idle executors; startup can lag."),
  ("Fixed maximum executors for every job", "Hogs resources."),
  ("One executor per job", "Too slow."),
  ("Run jobs one at a time", "Wastes capacity.")],
  k="dynamic allocation", d=0.45)
S(4, 1, 'tradeoff_scenario', "Data must be 15 minutes fresh. Always-on streaming, or batch every 15 minutes?", [
  ("Scheduled incremental batch, e.g. availableNow", "Correct: meets freshness without 24/7 compute."),
  ("Always-on streaming at 1-second triggers", "Pays for constant compute."),
  ("Daily batch", "Misses freshness."),
  ("Manual runs when someone asks", "Unreliable.")],
  k="batch vs streaming freshness", d=0.5)
S(4, 2, 'spot_the_flaw', "Review this code. What is the flaw?", [
  ("Collecting all rows to loop on the driver", "Correct: use DataFrame operations."),
  ("Python loops are forbidden", "They aren't."),
  ("filter() should come after collect()", "Makes it worse."),
  ("print is slow", "Minor; not the flaw.")],
  k="collect loop flaw", d=0.35,
  code="rows = spark.table('sales').collect()   # 300 million rows\nfor r in rows:\n    if r.amount > 1000:\n        big.append(r)", lang="python")
S(4, 2, 'spot_the_flaw', "Nodes have 64 GB RAM and 16 cores. Review this executor config. What is the flaw?", [
  ("No headroom for overhead or the OS", "Correct: leave memory for overhead; ~5 cores per executor."),
  ("Executors need at least 100 GB each", "No such minimum exists."),
  ("Cores must equal memory in GB", "No such rule."),
  ("Driver memory must match executors", "Not required.")],
  k="fat executor flaw", d=0.5,
  code="spark.executor.memory=62g\nspark.executor.cores=16\nspark.executor.instances=10", lang="properties")
R(4, 3, "Order these join strategies from least to most data movement for a big table joined to a small one.", [
  ("Broadcast hash join", "Small side copied; big side stays."),
  ("Shuffle hash join", "Both shuffled, no sort."),
  ("Sort-merge join", "Both shuffled and sorted."),
  ("Cartesian product", "Every pair combined.")],
  k="join strategy order", d=0.55)
R(4, 4, "Order the steps to productionise a notebook-built Spark job.", [
  ("Refactor into a parameterised package", "Testable code."),
  ("Add unit tests with a local SparkSession", "Prove logic."),
  ("Build and test in CI", "Repeatable."),
  ("Deploy with per-environment config and monitoring", "Run safely.")],
  k="productionise order", d=0.4)
M(4, 3, "Which mitigate join skew? Select all that apply.", ok=[
  ("AQE skew join handling", "Correct."),
  ("Salting the hot keys", "Correct."),
  ("Broadcasting the small side", "Correct: no shuffle of the big side.")], bad=[
  ("Only adding more cores", "One task still holds the hot key."),
  ("Lowering shuffle partitions to 1", "Worse.")],
  k="skew mitigation", d=0.45, s=100)
M(4, 4, "Which practices test Spark code well? Select all that apply.", ok=[
  ("pytest with a local SparkSession", "Correct."),
  ("Small fixture DataFrames for edge cases", "Correct."),
  ("DataFrame equality assertions", "Correct: e.g. assertDataFrameEqual.")], bad=[
  ("Testing only in production", "Too late."),
  ("Manual checks of printed rows", "Not repeatable.")],
  k="spark testing", d=0.4, s=100)
M(4, 5, "Which are good storage choices for Spark analytics? Select all that apply.", ok=[
  ("Parquet or ORC columnar files", "Correct."),
  ("A table format such as Delta or Iceberg", "Correct: ACID and schema evolution."),
  ("Sensible file sizes (roughly 128 MB-1 GB)", "Correct.")], bad=[
  ("CSV for large analytical tables", "Slow and untyped."),
  ("Millions of tiny files", "Slow listing and reads.")],
  k="storage formats", d=0.4, s=100)

L(5,
  know="Managed Spark services versus self-managed; SQL-first ELT versus Spark code; Spark versus Flink for streaming; FinOps for clusters; major version upgrades; table format standards; coding standards.",
  do="Sets the organisation's Spark strategy and standards and justifies trade-offs.",
  indep="Sets direction across data engineering.",
  scope="An organisation's Spark estate.",
  oos="Writing and tuning individual jobs (L2-L4).",
  mistakes=["Self-managing clusters without need", "Spark for everything", "No upgrade plan", "Mixed table formats"],
  subs=[("Platform strategy", "Where Spark runs."),
        ("Transformation strategy", "Spark versus SQL-first."),
        ("Streaming strategy", "Engine choice."),
        ("Cost and lifecycle", "Spend and upgrades."),
        ("Standards", "Formats, code and config.")])

J(5, 1, 'case_study', "You run a self-managed Hadoop/YARN cluster for Spark with a small ops team and frequent outages. What direction do you set? Choose and justify.", [
  ("Move to a managed Spark service", "Correct: less ops toil, elastic capacity."),
  ("Hire more Hadoop admins", "Scales cost, keeps fragility."),
  ("Freeze changes to stop outages", "Stagnation."),
  ("Run Spark on developer laptops instead", "No shared capacity or reliability.")],
  rubric=[("Toil and risk", 2, "Links outages to self-management", "Partial", "None"),
          ("Choice", 2, "Managed options compared on cost and fit", "Partial", "None"),
          ("Migration", 1, "Phased, storage decoupled", "Brief", "None")],
  strong="A small team running YARN is the outage cause. Managed Spark (EMR, Dataproc, Databricks or similar) with object storage separates compute from data; we migrate jobs in waves.",
  weak="Use the cloud.", k="managed spark", d=0.5)
J(5, 2, 'tradeoff_scenario', "Analysts want SQL-first ELT (dbt) while engineers write PySpark for everything. What standard do you set? Choose and justify.", [
  ("SQL-first, Spark where needed", "Correct: right tool, wider contributor base."),
  ("PySpark for everything", "Excludes SQL-skilled staff."),
  ("SQL for everything, including ML features", "Some work needs code."),
  ("No standard", "Inconsistent pipelines.")],
  rubric=[("Fit criteria", 2, "When SQL versus Spark", "Partial", "None"),
          ("People", 2, "Skills and ownership", "Partial", "None"),
          ("Consistency", 1, "Shared testing and deployment", "Brief", "None")],
  strong="Most transformations are joins and aggregates that SQL in dbt handles well and analysts can own. Spark code stays for complex parsing, ML features and very large or custom logic, with the same tests and CI for both.",
  weak="Use Spark.", k="sql first vs spark", d=0.5)
J(5, 3, 'tradeoff_scenario', "A fraud team needs per-event processing under 100 ms with complex state. Spark Structured Streaming or Flink? Choose and justify.", [
  ("Consider Flink for low-latency, stateful work", "Correct: true event-at-a-time; Spark micro-batches add latency."),
  ("Spark micro-batch at 1 ms triggers", "Micro-batches can't reliably hit this."),
  ("Nightly batch", "Far too slow."),
  ("A cron job polling every second", "Not stateful streaming.")],
  rubric=[("Latency model", 2, "Micro-batch versus record-at-a-time", "Partial", "None"),
          ("Ops cost", 2, "Running another engine", "Partial", "None"),
          ("Decision", 1, "Criteria and pilot", "Brief", "None")],
  strong="Sub-100 ms per event with rich state fits Flink. Spark's micro-batches usually land in hundreds of ms or more. Adding Flink adds ops cost, so I'd limit it to this use case.",
  weak="Spark is fine.", k="spark vs flink", d=0.6)
J(5, 4, 'case_study', "300 jobs still run on Spark 2.4 and support has ended. What plan do you set? Choose and justify.", [
  ("Phased upgrade with tests and parallel runs", "Correct: compare outputs before cut-over."),
  ("Upgrade all 300 in one weekend", "Too risky."),
  ("Stay on 2.4 forever", "No fixes or support."),
  ("Rewrite everything in another engine", "Huge cost.")],
  rubric=[("Risk control", 2, "Testing and output comparison", "Partial", "None"),
          ("Prioritisation", 2, "Critical or simple jobs first", "Partial", "None"),
          ("Known changes", 1, "Behaviour changes in Spark 3", "Brief", "None")],
  strong="I'd inventory jobs, add tests, run each on Spark 3 in parallel and compare outputs, fix behaviour changes such as datetime parsing, then cut over in waves.",
  weak="Upgrade.", k="spark upgrade", d=0.55, fact=True)
J(5, 4, 'case_study', "Spark compute costs doubled in a year. What do you introduce? Choose and justify.", [
  ("Cost per job, owners and right-sizing", "Correct: visibility leads to action."),
  ("Cap every job at two executors", "Breaks large jobs."),
  ("Cut the platform budget with no analysis", "Arbitrary."),
  ("Run everything at night only", "Doesn't cut total compute.")],
  rubric=[("Visibility", 2, "Cost by job and team", "Partial", "None"),
          ("Levers", 2, "Spot, autoscaling, right-sizing, tuning", "Partial", "None"),
          ("Governance", 1, "Budgets, reviews", "Brief", "None")],
  strong="Tag every job, report cost by team, review the top 20 jobs monthly, and use autoscaling and spot workers.",
  weak="Cut costs.", k="spark finops", d=0.5)
S(5, 5, 'strategy_standards', "Which table format standard should the organisation pick?", [
  ("One open table format across platforms", "Correct: e.g. Iceberg or Delta, consistently."),
  ("Plain CSV for portability", "No ACID; slow."),
  ("Whatever each team prefers", "Fragmentation."),
  ("A proprietary format per vendor", "Lock-in.")],
  k="table format standard", d=0.35)
S(5, 5, 'strategy_standards', "What should the Spark coding standard require?", [
  ("DataFrame API, built-ins, tests", "Correct."),
  ("RDD API for all new code", "Loses optimisation."),
  ("Python UDFs for readability", "Slow."),
  ("No tests for small jobs", "Small jobs break too.")],
  k="coding standard", d=0.35)
S(5, 5, 'strategy_standards', "Which default configuration should shared Spark jobs use?", [
  ("AQE on, dynamic allocation with limits", "Correct: sensible defaults; tune exceptions."),
  ("Maximum executors for every job", "Hogs clusters."),
  ("No defaults; each job sets everything", "Inconsistent."),
  ("AQE off for predictability", "Loses easy wins.")],
  k="config defaults", d=0.4)
M(5, 4, "Which metrics show a healthy Spark platform? Select all that apply.", ok=[
  ("Cost per job trend", "Correct."),
  ("Job failure and retry rates", "Correct."),
  ("Share of jobs meeting SLAs", "Correct.")], bad=[
  ("Number of notebooks", "Not an outcome."),
  ("Lines of Spark code", "Irrelevant.")],
  k="platform metrics", d=0.4, s=110)
M(5, 1, "Which belong in a Spark platform governance model? Select all that apply.", ok=[
  ("Supported versions with upgrade timelines", "Correct."),
  ("Job owners and on-call", "Correct."),
  ("Approved libraries and security scanning", "Correct.")], bad=[
  ("Unpinned library versions", "Breaks reproducibility."),
  ("Shared admin credentials", "No accountability.")],
  k="spark governance", d=0.4, s=110)
