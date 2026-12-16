from dsl import L, S, M, R, J
SKILL = 'DNG-026'  # Apache Airflow

L(1,
  know="DAGs, tasks, operators and sensors; dependencies with >>; scheduler, executor, workers and metadata database; logical date and data intervals; catchup; task states.",
  do="Reads and triggers existing DAGs, follows task logs in the UI and makes small edits to DAG files with review.",
  indep="Works with guidance on existing DAGs.",
  scope="A development Airflow environment.",
  oos="TaskFlow, XCom, connections, retries, pools and dynamic mapping (L2).",
  mistakes=["Treating a DAG as a data flow that holds data", "Misreading the logical date as the run time", "Leaving catchup on by accident", "Putting heavy work in DAG files' top-level code"],
  subs=[("Core concepts", "DAGs, tasks, operators, sensors."),
        ("Scheduling", "Logical dates and catchup."),
        ("Components", "Scheduler, executor, metadata database."),
        ("Task states", "Run states in the UI.")])

S(1, 1, 'recall', "In Airflow, what is a DAG?", [
  ("A set of tasks with ordered dependencies and no cycles", "Correct: a directed acyclic graph that Airflow schedules."),
  ("A database table where Airflow stores the data being moved", "Airflow orchestrates; it doesn't store pipeline data."),
  ("A Python package that has to be installed on every worker", "A DAG is defined in a DAG file, not installed as a package."),
  ("A single SQL statement scheduled by cron", "A DAG can hold many tasks of any kind.")],
  k="dag meaning", d=0.2, s=35)
S(1, 1, 'recall', "What is an operator in Airflow?", [
  ("A template that defines one kind of task", "Correct: e.g. BashOperator or PythonOperator."),
  ("The person on call who restarts failed DAGs", "Not the technical meaning."),
  ("A comparison sign such as >= used inside DAG files", "Not Airflow's meaning of operator."),
  ("The database user that Airflow connects with", "That's a connection or credential.")],
  k="operator meaning", d=0.25, s=35)
S(1, 1, 'recall', "How do you make task 'load' run after task 'extract'?", [
  ("extract >> load", "Correct: the bitshift operator sets downstream dependencies."),
  ("load >> extract, which runs extract first", "That makes extract run after load."),
  ("extract + load inside the same with-block", "'+' doesn't set dependencies."),
  ("Give the tasks names in alphabetical order", "Names don't control order.")],
  k="set dependency", d=0.2, s=30)
S(1, 1, 'recall', "What does a sensor do?", [
  ("Waits until a condition is true", "Correct: e.g. a file arrives or another DAG finishes."),
  ("Measures CPU temperature on the worker machines", "Not Airflow's meaning."),
  ("Sends an alert email when any task fails", "That's a callback or alerting."),
  ("Scans DAG files for syntax errors before deployment", "That's DAG parsing or tests.")],
  k="sensor meaning", d=0.25, s=35)
S(1, 2, 'recall', "For a daily DAG, the run that processes 15 December's data has which logical date?", [
  ("15 December, the start of the data interval", "Correct: it actually runs after the interval ends, on 16 December."),
  ("16 December, because that is when it actually starts", "That's the run time, not the logical date."),
  ("The date on which the DAG file was first deployed", "Unrelated to the run's interval."),
  ("Whatever date the scheduler's host clock shows at midnight", "Logical dates come from the schedule.")],
  k="logical date", d=0.5, fact=True)
S(1, 2, 'recall', "What does catchup=True do when a DAG's start_date is 60 days ago?", [
  ("Schedules a run for each missed interval", "Correct: about 60 daily runs get created."),
  ("Runs only today's interval and skips older ones", "That's catchup=False."),
  ("Re-runs every task that has ever failed", "That's clearing tasks."),
  ("Speeds tasks up to catch up with a deadline", "Not what it means.")],
  k="catchup", d=0.4)
S(1, 3, 'recall', "Which component decides when task instances should run?", [
  ("The scheduler", "Correct: it checks schedules and dependencies and queues tasks."),
  ("The web server that shows the UI", "The UI shows state; it doesn't schedule."),
  ("The metadata database", "It stores state; it doesn't decide."),
  ("Each operator, by checking the clock itself", "Operators run when scheduled.")],
  k="scheduler role", d=0.25, s=35)
S(1, 3, 'recall', "What is kept in Airflow's metadata database?", [
  ("DAG runs, task states, connections and variables", "Correct."),
  ("All of the data that pipelines extract from sources", "Pipeline data lives in your own stores."),
  ("The Python source code of every operator", "Code lives in DAG files and packages."),
  ("Only the scheduler's log files", "Logs are stored separately.")],
  k="metadata db", d=0.3, s=35)
S(1, 3, 'recall', "What does the executor setting control?", [
  ("How and where task instances are run", "Correct: e.g. Local, Celery or Kubernetes executors."),
  ("Who may log in to the Airflow UI", "That's authentication."),
  ("The order in which tasks appear in the graph view", "Display only."),
  ("Which Python version DAG files are written in", "Not the executor's job.")],
  k="executor role", d=0.35)
S(1, 4, 'recall', "A task shows the state 'up_for_retry'. What does that mean?", [
  ("It failed and will be retried", "Correct: retries remain and it is waiting for the retry delay."),
  ("It finished successfully and is waiting to be archived", "That would be success."),
  ("It is waiting for an upstream task to start", "That's 'scheduled' or 'none'."),
  ("It was manually marked as skipped by a user", "That's 'skipped'.")],
  k="up for retry", d=0.3, s=35)

L(2,
  know="TaskFlow API; XCom for small values; connections and secrets backends; retries; Jinja templating such as {{ ds }}; dynamic task mapping; cron, timedelta and dataset (asset) schedules; backfills; pools; sensor reschedule mode.",
  do="Writes production-style DAGs that pass small values, use connections, retry safely, process the right interval and respect shared resources.",
  indep="Works alone on routine DAG development.",
  scope="A team's DAGs in a shared Airflow.",
  oos="Diagnosing parse, scheduling and resource problems (L3).",
  mistakes=["Passing big data through XCom", "Hard-coding credentials", "Using datetime.now() instead of the data interval", "Sensors in poke mode for hours"],
  subs=[("Authoring", "TaskFlow, templating and mapping."),
        ("Data passing and connections", "XCom and connections."),
        ("Reliability", "Retries and backfills."),
        ("Scheduling and concurrency", "Schedules, pools and sensors.")])

S(2, 1, 'apply', "With the TaskFlow API, how does one task pass a small result to the next?", [
  ("Return it from an @task function", "Correct: the return value goes to XCom and is passed as an argument."),
  ("Write it to a global variable in the DAG file", "Tasks run in separate processes; globals aren't shared."),
  ("Print it, then parse the log of the earlier task", "Fragile and unsupported."),
  ("Store it in the scheduler's memory with a decorator", "There's no such mechanism.")],
  k="taskflow return", d=0.35)
S(2, 1, 'apply', "A BashOperator must process the run's own date partition. What do you put in the command?", [
  ("{{ ds }}", "Correct: templated logical date as YYYY-MM-DD."),
  ("$(date +%F) evaluated by the shell", "Gives the run time, not the interval date."),
  ("datetime.now() pasted as a string", "Fixed at parse time and wrong for reruns."),
  ("The start_date of the DAG", "Same every run.")],
  k="ds template", d=0.35)
S(2, 1, 'apply', "One task should run once per file in a list that is only known at run time. What do you use?", [
  ("Dynamic task mapping with .expand()", "Correct: creates one mapped task instance per item."),
  ("A for loop at the top level of the DAG file over the files", "The list isn't known at parse time."),
  ("One task that sleeps until all files are processed", "No parallelism or retries per file."),
  ("A separate DAG copied for each file", "Unmanageable.")],
  k="dynamic mapping", d=0.45)
S(2, 2, 'apply', "A task produces a 2 GB DataFrame for the next task. How should it be passed?", [
  ("Write it to storage; pass the path via XCom", "Correct: XCom is for small metadata."),
  ("Return the DataFrame so XCom stores it", "Bloats the metadata database or fails."),
  ("Pickle it into an Airflow Variable", "Variables are for small config."),
  ("Keep it in memory until the next task starts", "Tasks don't share memory.")],
  k="xcom size", d=0.4)
S(2, 2, 'apply', "How should a DAG get the password for the warehouse?", [
  ("Through a connection id, ideally from a secrets backend", "Correct: no secrets in code."),
  ("Hard-coded in the DAG file for simplicity", "Leaks through source control."),
  ("Typed into the task's log output at start", "Exposes it."),
  ("Stored in an XCom by the first task", "Visible in the UI and database.")],
  k="connections secrets", d=0.3)
S(2, 3, 'apply', "API calls fail now and then for a minute. How do you make tasks resilient?", [
  ("retries and retry_delay in default_args", "Correct: e.g. retries=3, retry_delay=5 minutes."),
  ("Wrap each task in an infinite while loop", "Can hang forever."),
  ("Set catchup=True", "Unrelated to retries."),
  ("Run the DAG every minute instead of daily", "Doesn't retry the failed interval.")],
  k="retries", d=0.3)
S(2, 3, 'apply', "After fixing a bug, you must reprocess 1-10 December for one DAG. What do you do?", [
  ("Run a backfill for that date range", "Correct: creates runs for each interval in the range."),
  ("Edit start_date to 1 December and delete the DAG history", "Loses history and is risky."),
  ("Trigger the DAG ten times by hand today", "All runs get today's logical date."),
  ("Change the schedule to every minute until it catches up", "Wrong intervals.")],
  k="backfill", d=0.45, fact=True)
S(2, 4, 'apply', "A DAG should run when an upstream DAG updates a table, not at a fixed time. What schedule do you use?", [
  ("A dataset (asset) schedule", "Correct: the consumer runs when the producer updates the dataset."),
  ("A cron schedule every five minutes", "Polls even when nothing changed."),
  ("schedule=None with someone triggering it", "Manual."),
  ("A sensor that pokes forever in a daily DAG", "Wastes slots.")],
  k="dataset schedule", d=0.5, fact=True)
S(2, 4, 'apply', "Fifty tasks hit the same database, which accepts only 5 concurrent connections. What do you configure?", [
  ("A pool with 5 slots for those tasks", "Correct: limits concurrent tasks against that resource."),
  ("max_active_runs = 5 on every DAG", "Limits runs, not tasks against the database."),
  ("Fewer workers for the whole Airflow", "Starves everything else."),
  ("Retries on the database tasks", "Retries after failure, doesn't prevent overload.")],
  k="pools", d=0.45)
S(2, 4, 'apply', "A sensor may wait six hours for a file. How do you stop it holding a worker slot the whole time?", [
  ("mode='reschedule'", "Correct: frees the slot between checks (or use a deferrable sensor)."),
  ("mode='poke' with a long poke_interval", "Still holds the slot."),
  ("retries=100", "Not the same thing."),
  ("A bigger worker machine", "Still wastes a slot.")],
  k="sensor reschedule", d=0.45)

L(3,
  know="DAG parsing and import errors; top-level code cost; data interval correctness; queued tasks and slot limits; XCom bloat; sensor deadlocks; idempotency; unintended catchup; worker OOM and zombie tasks; time zones.",
  do="Diagnoses why DAGs don't appear, run late, process wrong data or fail, and fixes the cause.",
  indep="Owns troubleshooting for a team's DAGs.",
  scope="Production Airflow environments.",
  oos="Platform architecture and standards (L4-L5).",
  mistakes=["Database calls at import time", "datetime.now() for data selection", "Appending on rerun", "Assuming the schedule is local time"],
  subs=[("Parsing", "DAGs missing or slow to parse."),
        ("Correctness", "Wrong data, duplicates and time zones."),
        ("Scheduling issues", "Queued tasks, sensors and catchup."),
        ("Resources", "XCom and worker memory.")])

S(3, 1, 'analyse_debug', "A new DAG file was deployed but the DAG doesn't appear in the UI. What do you check first?", [
  ("Import errors for that file", "Correct: e.g. 'airflow dags list-import-errors' or the UI banner."),
  ("Whether the metadata database needs more disk space", "Unlikely to hide one DAG."),
  ("Whether the DAG's tasks have retries set", "Retries don't affect visibility."),
  ("Whether the web server has the newest browser", "Unrelated.")],
  k="import errors", d=0.3)
S(3, 1, 'analyse_debug', "Scheduling has slowed for all DAGs. One DAG file queries a database at the top level to build its task list. Why does that matter?", [
  ("The query runs at every parse, slowing all scheduling", "Correct: move it into a task or use mapping."),
  ("Top-level code runs only once a year", "It runs on every parse."),
  ("Databases can't be queried from Python", "They can."),
  ("It makes the DAG's graph view prettier", "Irrelevant.")],
  k="top level code", d=0.5)
S(3, 2, 'analyse_debug', "A backfill for 1 December loaded today's data instead. What is the likely bug?", [
  ("It used datetime.now(), not the interval", "Correct: use data_interval_start/end or {{ ds }}."),
  ("Backfills always use today's data", "They use each run's interval."),
  ("The pool was full", "Pools don't change which data is read."),
  ("The DAG has too many tasks", "Unrelated.")],
  k="now vs interval", d=0.4,
  code="@task\ndef extract():\n    day = datetime.now().date()\n    return query(f\"SELECT * FROM orders WHERE order_date = '{day}'\")", lang="python")
S(3, 2, 'analyse_debug', "After clearing and rerunning yesterday's load, the target table has duplicates for that day. Why?", [
  ("The load appends, so it isn't idempotent", "Correct: overwrite the partition or upsert by key."),
  ("Airflow duplicates data on every retry", "Airflow doesn't touch your data."),
  ("Clearing a task corrupts the table", "Clearing only resets task state."),
  ("XCom stored the rows twice", "Not where rows live.")],
  k="idempotent rerun", d=0.4)
S(3, 2, 'analyse_debug', "A DAG with schedule '0 6 * * *' runs at 11:30 IST, not 06:00 IST. Why?", [
  ("The schedule is in UTC", "Correct: set a timezone-aware start_date or default timezone."),
  ("Cron always adds 5.5 hours", "Cron has no such rule."),
  ("The scheduler is overloaded every morning", "Would be random, not exactly 5.5 h."),
  ("Daylight saving time in India", "India has no daylight saving.")],
  k="timezone schedule", d=0.4)
S(3, 3, 'analyse_debug', "Tasks sit in 'queued' for a long time though workers look idle. What is a likely cause?", [
  ("No free slots in the task's pool", "Correct: or parallelism and concurrency limits are reached."),
  ("The tasks have too many retries configured", "Retries don't keep tasks queued."),
  ("The DAG file has comments", "Irrelevant."),
  ("The logical date is in the past", "Normal for scheduled runs.")],
  k="stuck queued", d=0.5)
S(3, 3, 'analyse_debug', "All worker slots are taken by poke-mode sensors waiting on tasks that can't start for lack of slots. What is happening?", [
  ("A deadlock: sensors block the tasks they wait for", "Correct: use reschedule mode, deferrable sensors or a separate pool."),
  ("Sensors finished but didn't report it", "They're still poking."),
  ("The scheduler crashed silently", "Tasks are being held, not lost."),
  ("XCom is full", "Unrelated.")],
  k="sensor deadlock", d=0.55)
S(3, 3, 'analyse_debug', "Deploying a new DAG created 400 runs at once and overloaded the warehouse. What caused it?", [
  ("An old start_date with catchup on", "Correct: set catchup=False or a recent start_date."),
  ("A cron typo that made it run every second", "Would create runs over time, not 400 at once."),
  ("A pool with 400 slots", "Pools don't create runs."),
  ("Too many tasks in the DAG", "Runs, not tasks, were created.")],
  k="unexpected catchup", d=0.4)
S(3, 4, 'analyse_debug', "The metadata database grew to 200 GB and the UI is slow. One DAG returns full query results from tasks. What is wrong?", [
  ("Large XComs bloat the metadata database", "Correct: return paths; clean up old XComs."),
  ("Too many DAG runs are kept in the UI cache", "The size points to XCom content."),
  ("The database needs more indexes on logs", "Doesn't explain the growth source."),
  ("Task logs are stored in XCom", "Logs aren't XCom.")],
  k="xcom bloat", d=0.5)
S(3, 4, 'analyse_debug', "A memory-hungry task ends up 'failed' with no useful log line, and the worker log shows it was killed. What is likely?", [
  ("The worker ran out of memory", "Correct: give it more memory, a pod with limits, or push work to external compute."),
  ("Airflow limits tasks to 1 minute", "No such default limit."),
  ("The task's operator is deprecated", "Wouldn't kill it."),
  ("The DAG has catchup on", "Unrelated.")],
  k="worker oom", d=0.45)

L(4,
  know="Celery versus Kubernetes executors; orchestration versus processing; managed versus self-hosted Airflow; DAG code review; secrets; major upgrades; failure triage; DAG practices; testing; observability.",
  do="Designs Airflow platforms and DAG standards for teams and reviews others' DAGs.",
  indep="Leads orchestration design for a domain.",
  scope="Shared Airflow serving several teams.",
  oos="Organisation-wide orchestration strategy (L5).",
  mistakes=["Heavy processing inside workers", "Secrets in DAG code", "Upgrading without testing providers", "No DAG tests"],
  subs=[("Architecture", "Executors, hosting and role of Airflow."),
        ("DAG review", "Spotting flaws."),
        ("Operations", "Upgrades, triage and observability."),
        ("Practices", "DAG design and tests.")])

S(4, 1, 'tradeoff_scenario', "Teams need different Python dependencies and resources per task. Celery or Kubernetes executor?", [
  ("Kubernetes executor, with pod start-up cost", "Correct: isolated images and resources per task."),
  ("Celery, installing every library on every worker", "Dependency conflicts grow."),
  ("Local executor on one big machine", "No isolation or scale."),
  ("Sequential executor in production", "One task at a time.")],
  k="executor choice", d=0.5)
S(4, 1, 'tradeoff_scenario', "A team transforms 500 GB inside a PythonOperator on Airflow workers. What do you advise?", [
  ("Orchestrate external compute; keep workers light", "Correct: e.g. trigger Spark, dbt or the warehouse."),
  ("Buy bigger Airflow workers", "Mixes orchestration and processing."),
  ("Split it into 500 PythonOperators", "Still processing on workers."),
  ("Run it in the scheduler", "Worse.")],
  k="orchestrate not process", d=0.45)
S(4, 1, 'tradeoff_scenario', "A small platform team runs self-hosted Airflow with frequent upgrade pain. Managed service or keep self-hosting?", [
  ("A managed service, accepting some limits", "Correct: e.g. MWAA, Cloud Composer or Astronomer."),
  ("Keep self-hosting and skip upgrades", "Security and support risk."),
  ("Replace Airflow with cron on one server", "Loses orchestration features."),
  ("Run one Airflow per developer", "Sprawl.")],
  k="managed airflow", d=0.45)
S(4, 2, 'spot_the_flaw', "Review this DAG file. What is the main flaw?", [
  ("Database query and now() run at parse time", "Correct: slows parsing and fixes dates at parse time."),
  ("DAG ids can't contain underscores", "They can."),
  ("Tasks can't be created in a loop", "They can, from static lists."),
  ("PythonOperator is deprecated", "It isn't.")],
  k="parse time flaw", d=0.45,
  code="tables = db.fetch_all('SELECT name FROM etl_config')   # runs on every parse\nrun_day = datetime.now().date()\nwith DAG('load_tables', schedule='@daily', start_date=datetime(2026, 1, 1)) as dag:\n    for t in tables:\n        PythonOperator(task_id=f'load_{t}', python_callable=load, op_args=[t, run_day])", lang="python")
S(4, 2, 'spot_the_flaw', "Review this task. What is the flaw?", [
  ("The password is in the DAG code", "Correct: use a connection or secrets backend."),
  ("BashOperator can't run psql", "It can."),
  ("task_id must be uppercase", "No such rule."),
  ("Bash commands must end with a semicolon", "Not required.")],
  k="secret in dag", d=0.3,
  code="BashOperator(task_id='export',\n  bash_command='PGPASSWORD=Example-Only-123 psql -h dw -U etl -c \"\\\\copy sales TO /tmp/s.csv CSV\"')", lang="python")
R(4, 3, "Order the steps for a major Airflow upgrade.", [
  ("Check DAGs and providers for incompatible changes", "Find breaking changes."),
  ("Test in a staging copy with real DAGs", "Prove it works."),
  ("Back up and migrate the metadata database", "Schema changes."),
  ("Deploy to production and watch runs", "Cut over carefully.")],
  k="upgrade steps", d=0.45, fact=True)
R(4, 3, "Order the steps when a production DAG run fails.", [
  ("Read the failed task's log", "Find the error."),
  ("Check inputs and upstream tasks", "Find the cause."),
  ("Fix code, data or config", "Remove the cause."),
  ("Clear and rerun the affected tasks", "Recover the run.")],
  k="failure triage", d=0.3)
M(4, 4, "Which are good DAG design practices? Select all that apply.", ok=[
  ("Idempotent tasks that can be rerun safely", "Correct."),
  ("Small, single-purpose tasks", "Correct: easier retries."),
  ("No heavy work in top-level code", "Correct.")], bad=[
  ("Passing large datasets through XCom", "Bloats the database."),
  ("Using datetime.now() to pick data", "Breaks reruns.")],
  k="dag practices", d=0.35, s=100)
M(4, 4, "Which belong in automated DAG testing? Select all that apply.", ok=[
  ("A DagBag test that all DAGs import without errors", "Correct."),
  ("Unit tests of the Python callables", "Correct."),
  ("A test run of a DAG with 'airflow dags test'", "Correct.")], bad=[
  ("Waiting for production failures", "Too late."),
  ("Checking only that file names are unique", "Too shallow.")],
  k="dag testing", d=0.4, s=100)
M(4, 3, "Which give good visibility of Airflow in production? Select all that apply.", ok=[
  ("Failure callbacks or alerts to the owning team", "Correct."),
  ("Scheduler and pool metrics (e.g. StatsD)", "Correct."),
  ("Remote task logs kept for investigation", "Correct.")], bad=[
  ("Checking the UI only when users complain", "Reactive."),
  ("Disabling logs to save storage", "Blinds you.")],
  k="airflow observability", d=0.35, s=100)

L(5,
  know="Orchestrator choices (Airflow, Dagster, Prefect, cloud-native); multi-team tenancy; data-aware scheduling; major version migrations; data pipeline SLOs; DAG and secrets standards.",
  do="Sets the organisation's orchestration strategy and standards and justifies trade-offs.",
  indep="Sets direction across data engineering.",
  scope="Organisation-wide orchestration.",
  oos="Writing individual DAGs (L2-L4).",
  mistakes=["Switching orchestrators on fashion", "One giant shared environment without isolation", "Time-based chains across teams", "No pipeline SLOs"],
  subs=[("Orchestration strategy", "Tool choice."),
        ("Tenancy", "Teams and environments."),
        ("Scheduling strategy", "Cross-team dependencies."),
        ("Lifecycle", "Migrations."),
        ("Reliability and standards", "SLOs, code and secrets standards.")])

J(5, 1, 'tradeoff_scenario', "Some teams want to move from Airflow to a newer orchestrator. What do you decide? Choose and justify.", [
  ("Decide on measured pain and migration cost", "Correct: switch only with evidence; pilot first."),
  ("Switch everything now to the newest tool", "Big cost without proven value."),
  ("Forbid any discussion of other tools", "Ignores real problems."),
  ("Let each team run its own orchestrator", "Fragments operations.")],
  rubric=[("Problem framing", 2, "Names the concrete pain points", "Vague", "None"),
          ("Cost-benefit", 2, "Migration effort versus gains", "Partial", "None"),
          ("Path", 1, "Pilot and exit criteria", "Brief", "None")],
  strong="I'd list what hurts today (testing, data awareness, ops load) and check whether Airflow's newer features or a managed service fix it. If not, a pilot on one domain measures the gain before any wider move.",
  weak="Switch.", k="orchestrator choice", d=0.55)
J(5, 2, 'case_study', "Thirty teams share one Airflow. One team's bad DAG slowed everyone last month. What model do you set? Choose and justify.", [
  ("Isolation by team with shared standards", "Correct: separate environments or strong quotas, common tooling."),
  ("Keep one shared environment and ask teams to be careful", "Nothing prevents repeats."),
  ("Give every developer their own production Airflow", "Sprawl."),
  ("Ban Python tasks", "Blocks legitimate work.")],
  rubric=[("Blast radius", 2, "Explains noisy-neighbour risk", "Partial", "None"),
          ("Mechanism", 2, "Separate deployments or pools, quotas, executors", "Partial", "None"),
          ("Consistency", 1, "Shared templates, CI, standards", "Brief", "None")],
  strong="One bad DAG shouldn't stall 30 teams. I'd give larger domains their own managed environments and use pools, quotas and Kubernetes execution elsewhere, with the same CI checks for every team.",
  weak="Be careful.", k="multi team airflow", d=0.55)
J(5, 3, 'tradeoff_scenario', "Cross-team pipelines are chained by clock times ('run at 07:00, hope upstream is done'). What do you change? Choose and justify.", [
  ("Data-aware triggers on published datasets", "Correct: consumers start when producers finish."),
  ("Push all schedules an hour later", "Still guesses."),
  ("One giant DAG for all teams", "Couples everyone."),
  ("Sensors that poll every team's tables", "Wasteful and fragile.")],
  rubric=[("Problem", 2, "Explains clock coupling failures", "Partial", "None"),
          ("Mechanism", 2, "Datasets/assets or events with contracts", "Partial", "None"),
          ("Ownership", 1, "Producers publish, consumers subscribe", "Brief", "None")],
  strong="Clock chains break whenever upstream runs late. Producers should publish datasets when they finish and consumers subscribe, so runs start on data, not time.",
  weak="Add buffers.", k="data aware scheduling", d=0.5, fact=True)
J(5, 4, 'case_study', "A new Airflow major version changes APIs, and 600 DAGs exist. What migration approach do you set? Choose and justify.", [
  ("Automated checks, fixes, then staged cut-over", "Correct: lint for breaking changes and move in waves."),
  ("Upgrade production directly and fix what breaks", "Large outage risk."),
  ("Never upgrade", "Falls out of support."),
  ("Rewrite every DAG from scratch", "Huge effort.")],
  rubric=[("Risk control", 2, "Testing, staging and waves", "Partial", "None"),
          ("Automation", 2, "Linters or upgrade checks for breaking changes", "Partial", "None"),
          ("Timeline", 1, "Support dates drive plan", "Brief", "None")],
  strong="Run the upgrade checks across all 600 DAGs, fix with scripted changes, test in staging and move teams in waves before support ends.",
  weak="Upgrade.", k="major migration", d=0.55, fact=True)
J(5, 5, 'case_study', "Business users complain that dashboards are often stale but nobody knows until they notice. What do you introduce? Choose and justify.", [
  ("Freshness SLOs per data product, with alerts", "Correct: measure and alert before users notice."),
  ("More retries on every task", "Doesn't measure freshness."),
  ("A daily email listing all DAG runs", "Noise."),
  ("Ask users to report staleness", "Reactive.")],
  rubric=[("SLO design", 2, "Freshness targets tied to consumers", "Partial", "None"),
          ("Detection", 2, "Monitoring and alerting to owners", "Partial", "None"),
          ("Improvement loop", 1, "Reviews of misses", "Brief", "None")],
  strong="Each critical dataset gets a freshness SLO agreed with its users, monitored from pipeline end times, alerting the owner when it's at risk.",
  weak="Add retries.", k="pipeline slo", d=0.5)
S(5, 5, 'strategy_standards', "What should a DAG repository standard require?", [
  ("Owners, CI import tests, idempotent tasks", "Correct."),
  ("Any style, as long as DAGs run", "Inconsistent and fragile."),
  ("One file containing all DAGs", "Unmaintainable."),
  ("No tests required for small or simple DAGs", "Small DAGs fail too.")],
  k="dag repo standard", d=0.35)
S(5, 5, 'strategy_standards', "What should the secrets standard for orchestration be?", [
  ("Secrets backend only; none in code or variables", "Correct."),
  ("Encrypted strings inside DAG files", "Still in code."),
  ("Shared passwords in a team wiki", "Leaks."),
  ("Plain Airflow Variables for convenience", "Weak control.")],
  k="secrets standard", d=0.35)
S(5, 2, 'strategy_standards', "Which environment rule should apply to production DAGs?", [
  ("Deployed from main via CI; no UI edits", "Correct: reviewed and reproducible."),
  ("Developers copy files onto prod servers", "Uncontrolled."),
  ("Edits allowed in production for urgent fixes only, without review", "Bypasses control."),
  ("Prod and dev share one environment", "Risky.")],
  k="deploy standard", d=0.35)
M(5, 5, "Which metrics show orchestration health? Select all that apply.", ok=[
  ("Freshness SLO attainment", "Correct."),
  ("Task failure rates by owner", "Correct."),
  ("Scheduling delay (queued time)", "Correct.")], bad=[
  ("Number of DAG files", "Not an outcome."),
  ("Lines of Python in DAGs", "Irrelevant.")],
  k="orchestration metrics", d=0.4, s=110)
M(5, 1, "Which criteria matter when choosing an orchestrator? Select all that apply.", ok=[
  ("Fit with team skills and existing pipelines", "Correct."),
  ("Managed hosting options and support", "Correct."),
  ("Testing and data-awareness features", "Correct.")], bad=[
  ("Conference talk popularity", "Not a fit criterion."),
  ("Logo design", "Irrelevant.")],
  k="orchestrator criteria", d=0.4, s=110)
