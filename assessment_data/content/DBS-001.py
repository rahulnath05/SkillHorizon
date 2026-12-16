from dsl import L, S, M, R, J
SKILL = 'DBS-001'  # PostgreSQL

L(1,
  know="Clusters, databases and schemas; MVCC (readers don't block writers); core types (integer, numeric, text, timestamptz, jsonb, identity columns); roles; psql basics; what VACUUM and pg_dump do.",
  do="Connects with psql, explores objects, runs prepared queries, creates simple tables and grants read access under guidance.",
  indep="Needs guidance for anything beyond read-only work or simple DDL in a dev database.",
  scope="A single development or test database.",
  oos="Indexes beyond the default, constraints and online schema change, backup/restore procedures, access configuration (L2).",
  mistakes=["Using serial and float out of habit", "Thinking a schema is a separate database", "Confusing users with roles", "Believing VACUUM is only optional cleanup", "Assuming pg_dump is a continuous backup"],
  subs=[("Objects and architecture", "Cluster, database, schema; MVCC."),
        ("Connecting and psql", "Ports, connection strings, meta-commands."),
        ("Data types", "Identity columns, jsonb, timestamptz, numeric."),
        ("Roles and privileges", "Roles as users and groups; GRANT."),
        ("Backup and maintenance basics", "pg_dump and VACUUM.")])

S(1, 1, 'recall', "In PostgreSQL, what is a schema?", [
  ("A namespace for objects inside a database", "Correct: one database can hold many schemas, e.g. public."),
  ("A separate PostgreSQL server process with its own port", "That would be a separate cluster/instance."),
  ("The diagram of tables drawn by a modelling tool", "Common usage, but in PostgreSQL a schema is a database object."),
  ("A backup file containing only table definitions", "That is a schema-only dump, not a schema.")],
  k="schema namespace", d=0.3, s=35)
S(1, 1, 'recall', "PostgreSQL uses MVCC. What does that mean for a long SELECT running while other sessions update rows?", [
  ("It reads a snapshot and doesn't block the updates", "Correct: readers and writers don't block each other."),
  ("The updates wait until the SELECT finishes, then run in order", "That is lock-based behaviour, not MVCC."),
  ("The SELECT fails with a serialization error immediately", "Plain SELECTs under READ COMMITTED don't fail this way."),
  ("The SELECT shows half-old and half-new values in one row", "Each row version is consistent within the snapshot.")],
  k="MVCC readers writers", d=0.4)
S(1, 2, 'recall', "What TCP port does a default PostgreSQL installation listen on?", [
  ("5432", "Correct: the default port."),
  ("3306", "That is MySQL's default port."),
  ("1433", "That is SQL Server's default port."),
  ("27017", "That is MongoDB's default port.")],
  k="default port", d=0.2, s=25, fact=False)
S(1, 2, 'recall', "In psql, which meta-command lists the tables in the current schema search path?", [
  ("\\dt", "Correct: \\dt lists tables; \\d name describes one."),
  ("SHOW TABLES;", "That is MySQL syntax, not psql."),
  ("\\list tables", "\\l lists databases; there is no '\\list tables'."),
  ("SELECT * FROM tables;", "There is no 'tables' table; use information_schema.tables or \\dt.")],
  k="psql dt", d=0.3, s=30)
S(1, 3, 'recall', "Which column definition is the modern, standard way to get an auto-generated integer key?", [
  ("id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY", "Correct: SQL-standard identity columns, preferred over serial."),
  ("id serial AUTO_INCREMENT PRIMARY KEY", "AUTO_INCREMENT is MySQL syntax and is invalid here."),
  ("id integer DEFAULT RANDOM() PRIMARY KEY", "Random values are not sequential and can collide."),
  ("id uuid GENERATED ALWAYS AS IDENTITY PRIMARY KEY", "Identity columns must be integer types.")],
  k="identity column", d=0.4)
S(1, 3, 'recall', "Why is jsonb usually preferred over json for storing JSON documents?", [
  ("It is stored parsed and can be GIN-indexed", "Correct: json keeps the raw text; jsonb supports GIN indexes."),
  ("jsonb keeps the exact original text, including whitespace and key order", "That describes json, not jsonb."),
  ("jsonb is the only type that accepts nested objects", "Both accept nested JSON."),
  ("json is deprecated and will be removed", "json is still supported.")],
  k="json vs jsonb", d=0.35)
S(1, 4, 'recall', "In PostgreSQL, how are 'users' and 'groups' represented?", [
  ("Both are roles; LOGIN makes a role a user", "Correct: one concept, roles."),
  ("Users live in pg_hba.conf and groups live in postgresql.conf", "Those files configure authentication and settings, not identities."),
  ("Users are operating-system accounts only", "Database roles are separate from OS accounts."),
  ("Groups do not exist, so privileges must be granted to each user", "Group roles exist exactly for this.")],
  k="roles users groups", d=0.35)
S(1, 4, 'recall', "Which statement lets the role 'analyst' read the table sales.orders?", [
  ("GRANT SELECT ON sales.orders TO analyst;", "Correct (the role also needs USAGE on schema sales)."),
  ("GRANT READ ON sales.orders TO analyst;", "READ is not a PostgreSQL table privilege."),
  ("ALTER ROLE analyst SELECT sales.orders;", "ALTER ROLE does not grant table privileges."),
  ("GIVE SELECT TO analyst FROM sales.orders;", "GIVE is not SQL.")],
  k="grant select", d=0.25, s=30)
S(1, 5, 'recall', "What does pg_dump produce?", [
  ("A logical export of one database at a point in time", "Correct: SQL or archive format, consistent snapshot."),
  ("A continuous copy of every change for point-in-time recovery", "That is WAL archiving."),
  ("A copy of the whole cluster's data directory files", "That is a physical base backup (pg_basebackup)."),
  ("A compressed log of slow queries", "Unrelated to pg_dump.")],
  k="pg_dump meaning", d=0.3, s=35)
S(1, 5, 'recall', "What is the main job of VACUUM in PostgreSQL?", [
  ("Clean up dead row versions", "Correct: MVCC leaves dead tuples that VACUUM cleans up (and it freezes old XIDs)."),
  ("Delete rows older than the retention setting", "VACUUM never deletes live rows."),
  ("Compress the WAL files on disk", "WAL management is separate."),
  ("Rebuild every index from scratch each night", "That is REINDEX, used only when needed.")],
  k="vacuum purpose", d=0.35)

L(2,
  know="B-tree, GIN and partial indexes; CREATE INDEX CONCURRENTLY; constraints and fast ALTERs; INSERT ... ON CONFLICT and RETURNING; pg_dump/pg_restore formats; pg_hba.conf and SCRAM; pg_stat_activity.",
  do="Designs indexes for known queries, makes routine schema changes safely, writes upserts, restores from dumps, and checks what sessions are doing.",
  indep="Handles routine development and operations tasks alone; asks before production-impacting changes.",
  scope="Application databases up to hundreds of GB with a known workload.",
  oos="Diagnosing plans, blocking chains, bloat, wraparound and replication problems (L3).",
  mistakes=["Building indexes without CONCURRENTLY on busy tables", "Writing select-then-insert instead of ON CONFLICT", "Restoring custom-format dumps with psql", "Leaving trust authentication in pg_hba.conf", "Unique constraints that ignore soft-deleted rows"],
  subs=[("Indexing", "Choosing index types; building without blocking."),
        ("Schema changes and constraints", "Fast ALTERs and conditional uniqueness."),
        ("Writing data", "Upserts and RETURNING."),
        ("Backup and restore", "pg_dump formats and selective restore."),
        ("Access and monitoring", "pg_hba.conf and pg_stat_activity.")])

S(2, 1, 'apply', "Queries filter a jsonb column with WHERE attrs @> '{\"color\": \"red\"}'. Which index helps most?", [
  ("CREATE INDEX ON products USING gin (attrs);", "Correct: GIN supports jsonb containment (@>)."),
  ("CREATE INDEX ON products USING btree (attrs);", "B-tree compares whole values; it can't serve @> on keys."),
  ("CREATE INDEX ON products USING hash (attrs);", "Hash indexes only support equality on the whole value."),
  ("CREATE INDEX ON products ((attrs::text));", "A text cast index can't answer containment queries.")],
  k="gin jsonb", d=0.45)
S(2, 1, 'apply', "You must add an index to a busy 200 GB orders table without blocking writes. Which command?", [
  ("CREATE INDEX CONCURRENTLY ix_orders_cust ON orders (customer_id);", "Correct: builds without holding a write-blocking lock (slower, can't run in a transaction)."),
  ("CREATE INDEX ix_orders_cust ON orders (customer_id) WITH (online = on);", "That option does not exist in PostgreSQL."),
  ("BEGIN; CREATE INDEX CONCURRENTLY ...; COMMIT;", "CONCURRENTLY cannot run inside a transaction block."),
  ("LOCK TABLE orders IN SHARE MODE; CREATE INDEX ...;", "SHARE mode blocks writes, which is what you must avoid.")],
  k="create index concurrently", d=0.4)
S(2, 2, 'apply', "On PostgreSQL 16 you run ALTER TABLE events ADD COLUMN source text NOT NULL DEFAULT 'web'; on 300 million rows. What happens?", [
  ("It finishes almost instantly", "Correct: since PG 11 a non-volatile default avoids a table rewrite."),
  ("It rewrites all 300 million rows while holding an exclusive lock", "That was true before PG 11 or for volatile defaults like random()."),
  ("It fails, because NOT NULL columns cannot have defaults", "NOT NULL with DEFAULT is valid."),
  ("It adds the column but leaves existing rows NULL despite NOT NULL", "Existing rows read the default value.")],
  k="fast add column default", d=0.55)
S(2, 2, 'apply', "Email must be unique among active users, but soft-deleted users (deleted_at set) may reuse an email. Which definition?", [
  ("CREATE UNIQUE INDEX ON users (email) WHERE deleted_at IS NULL;", "Correct: a partial unique index applies only to active rows."),
  ("ALTER TABLE users ADD UNIQUE (email, deleted_at);", "NULLs are distinct by default, so active duplicates would still be allowed."),
  ("ALTER TABLE users ADD UNIQUE (email);", "This blocks reuse by soft-deleted users too."),
  ("CREATE INDEX ON users (email) WHERE deleted_at IS NULL;", "A plain index doesn't enforce uniqueness.")],
  k="partial unique index", d=0.5)
S(2, 3, 'apply', "Insert a customer, or update the name if the email already exists. Which statement?", [
  ("INSERT INTO customers(email, name) VALUES ($1, $2) ON CONFLICT (email) DO UPDATE SET name = EXCLUDED.name;", "Correct: atomic upsert on the unique email."),
  ("INSERT INTO customers(email, name) VALUES ($1, $2) ON DUPLICATE KEY UPDATE name = $2;", "That is MySQL syntax."),
  ("MERGE customers USING ($1, $2) ON email WHEN MATCHED UPDATE;", "MERGE exists in PG 15+ but this syntax is invalid."),
  ("INSERT INTO customers(email, name) VALUES ($1, $2) ON CONFLICT DO NOTHING;", "This skips the row; the name is never updated.")],
  k="on conflict upsert", d=0.4)
S(2, 3, 'apply', "Your app inserts an order and needs the generated id in the same round trip. What do you use?", [
  ("INSERT INTO orders(...) VALUES (...) RETURNING id;", "Correct: RETURNING gives back generated values."),
  ("SELECT max(id) FROM orders; right after the insert", "Races with other sessions' inserts."),
  ("SELECT currval('orders') after a separate COMMIT", "Wrong sequence name, and it's an extra round trip."),
  ("SELECT LAST_INSERT_ID();", "That is a MySQL function.")],
  k="returning id", d=0.3)
S(2, 4, 'apply', "You took pg_dump -Fc -f shop.dump shop. How do you restore it into an empty database 'shop_test'?", [
  ("pg_restore -d shop_test shop.dump", "Correct: custom-format archives are restored with pg_restore."),
  ("psql -d shop_test -f shop.dump", "psql reads plain SQL; a custom archive is binary."),
  ("pg_basebackup -D shop_test -f shop.dump", "pg_basebackup takes physical backups; it doesn't restore dumps."),
  ("COPY shop_test FROM 'shop.dump';", "COPY loads table data in text/csv/binary row formats, not archives.")],
  k="pg_restore custom", d=0.35)
S(2, 4, 'apply', "From a custom-format dump of the whole database, you need to restore only the table 'invoices'. Which command?", [
  ("pg_restore -d target -t invoices full.dump", "Correct: -t selects a table from the archive."),
  ("pg_restore -d target --only invoices full.dump", "--only is not a pg_restore option."),
  ("pg_dump -t invoices full.dump | psql target", "pg_dump reads a live database, not an archive file."),
  ("psql target -c 'RESTORE TABLE invoices FROM full.dump'", "There is no RESTORE TABLE SQL command.")],
  k="restore one table", d=0.45)
S(2, 5, 'apply', "Remote app servers in 10.20.0.0/16 must log in to database 'shop' with passwords. Which pg_hba.conf line fits best?", [
  ("hostssl shop app_user 10.20.0.0/16 scram-sha-256", "Correct: TLS-only, scoped network and SCRAM password auth."),
  ("host all all 0.0.0.0/0 trust", "Lets anyone connect without a password."),
  ("local shop app_user md5", "'local' covers Unix sockets only, not remote servers."),
  ("hostssl shop app_user 10.20.0.0/16 password", "'password' sends the password in clear text form to the server.")],
  k="pg_hba scram", d=0.45)
S(2, 5, 'apply', "Users report slowness. Which query shows the currently running statements and how long they have run?", [
  ("SELECT pid, now() - query_start, query FROM pg_stat_activity WHERE state = 'active';", "Correct: pg_stat_activity shows live sessions."),
  ("SELECT query, calls, total_exec_time FROM pg_stat_statements ORDER BY calls DESC;", "That shows cumulative statistics, not what is running now."),
  ("SELECT * FROM pg_locks WHERE granted;", "Shows locks held, not statement runtimes."),
  ("SHOW running_queries;", "No such setting exists.")],
  k="pg_stat_activity", d=0.35)

L(3,
  know="Reading EXPLAIN (ANALYZE, BUFFERS); planner statistics and extended statistics; lock modes and lock queues; autovacuum tuning and transaction ID wraparound; connection limits and pooling; replication slots, WAL retention and standby conflicts; work_mem and sorts; deadlocks.",
  do="Diagnoses slow plans, blocking chains, bloat, wraparound risk, connection exhaustion and replication problems, and fixes them safely.",
  indep="Owns PostgreSQL troubleshooting for production systems; escalates architecture changes.",
  scope="Busy production clusters with replicas and hundreds of connections.",
  oos="HA architecture, partitioning strategy, upgrade strategy and security baselines (L4).",
  mistakes=["Running ALTER TABLE without lock_timeout", "Leaving sessions idle in transaction", "Raising max_connections instead of pooling", "Forgetting inactive replication slots", "Trusting estimates without checking actual rows"],
  subs=[("Plans and statistics", "Misestimates and memory-bound sorts."),
        ("Locking", "Lock queues and deadlocks."),
        ("Vacuum, bloat and wraparound", "Autovacuum tuning and XID age."),
        ("Connections", "Idle transactions and connection exhaustion."),
        ("WAL and replication", "Slots and standby conflicts.")])

S(3, 1, 'analyse_debug', "A nested loop is slow. EXPLAIN ANALYZE shows 'rows=1' estimated but 'actual rows=1,840,000' for a scan filtering city = 'Pune' AND country = 'IN'. What is the most likely cause and fix?", [
  ("Correlated columns misestimated; add extended statistics", "Correct: correlated columns cause severe underestimates."),
  ("The table has too many indexes, so the planner gives up and guesses one row", "Index count doesn't create a row misestimate."),
  ("Nested loops are always wrong; disable them globally", "A global switch hurts other queries; fix the estimate."),
  ("EXPLAIN ANALYZE inflates actual row counts", "Actual counts are measured, not estimated.")],
  k="correlated columns estimate", d=0.65)
S(3, 1, 'analyse_debug', "A report query's plan shows 'Sort Method: external merge  Disk: 612000kB'. What does this tell you?", [
  ("The sort spilled to disk; work_mem is too small", "Correct: external merge means a disk spill."),
  ("The table lives in a tablespace on slow external storage", "It's about sort memory, not table storage."),
  ("The index used for ORDER BY is corrupted", "No index sort was used here."),
  ("shared_buffers is too large", "Sorts use work_mem, not shared_buffers.")],
  k="sort spill work_mem", d=0.5,
  code="Sort  (actual time=4120.3..5201.8 rows=9000000 loops=1)\n  Sort Key: created_at\n  Sort Method: external merge  Disk: 612000kB", lang="text")
S(3, 2, 'analyse_debug', "A deploy ran ALTER TABLE orders ADD CONSTRAINT ... and the whole app froze, even simple SELECTs on orders. pg_locks shows the ALTER waiting. Why did reads freeze?", [
  ("New queries queued behind the ALTER's pending lock", "Correct: set lock_timeout on DDL and retry."),
  ("ALTER TABLE always deletes the table's data temporarily", "It doesn't delete data."),
  ("SELECTs need an exclusive lock on the table, so they always wait for any DDL", "SELECTs take ACCESS SHARE, which only conflicts with ACCESS EXCLUSIVE."),
  ("The table ran out of transaction IDs", "That gives a different, explicit error.")],
  k="lock queue alter", d=0.6)
S(3, 2, 'analyse_debug', "The log shows 'ERROR: deadlock detected'. Two jobs update the same accounts table: job A updates ids 1 then 2; job B updates ids 2 then 1. What is the fix?", [
  ("Update rows in the same order in both jobs", "Correct: a consistent lock order prevents the cycle."),
  ("Raise deadlock_timeout to 10 minutes", "That only delays detection."),
  ("Switch both jobs to READ UNCOMMITTED", "Isolation level doesn't change row-lock ordering."),
  ("Add more CPU so the jobs finish before they collide", "Speed doesn't remove the lock cycle.")],
  k="deadlock ordering", d=0.45)
S(3, 3, 'analyse_debug', "A small 'job_queue' table (50k live rows) has grown to 40 GB and queries keep slowing down. It gets thousands of updates per second. What is the likely problem?", [
  ("Autovacuum is falling behind; tune it for this table", "Correct: high-churn tables need more aggressive autovacuum."),
  ("The table's fillfactor is too low, so each page wastes most of its space", "100 is already the default; that doesn't clear dead rows."),
  ("jsonb columns always grow over time", "Growth comes from dead row versions."),
  ("The primary key index is missing", "A missing index doesn't make a table 40 GB.")],
  k="autovacuum high churn", d=0.5)
S(3, 3, 'analyse_debug', "Logs warn: 'database \"shop\" must be vacuumed within 9,000,000 transactions'. Autovacuum is running but age(datfrozenxid) keeps climbing. What should you check first?", [
  ("What is holding back the xmin horizon", "Correct: these stop VACUUM from freezing old rows."),
  ("Whether the disk is more than 50% full", "Disk usage doesn't block freezing."),
  ("Whether shared_buffers is above 25% of RAM", "Not related to XID wraparound."),
  ("Whether pg_stat_statements is installed", "Statistics extensions don't affect freezing.")],
  k="wraparound xmin horizon", d=0.7)
S(3, 4, 'analyse_debug', "pg_stat_activity shows 40 sessions in state 'idle in transaction' for hours, and vacuum isn't removing dead rows. What should you do?", [
  ("Fix the app and set idle_in_transaction_session_timeout", "Correct: open transactions hold locks and block cleanup."),
  ("Schedule a nightly restart to clear the stuck sessions", "Hides the bug and causes outages."),
  ("Increase autovacuum_max_workers", "Workers still can't remove rows those transactions may need."),
  ("Set statement_timeout to 1 second", "Idle sessions are not running a statement.")],
  k="idle in transaction", d=0.45)
S(3, 4, 'analyse_debug', "After a traffic spike, apps fail with 'FATAL: sorry, too many clients already'. max_connections is 300 and each app pod opens a pool of 50. What is the best fix?", [
  ("Add a pooler such as PgBouncer and shrink app pools", "Correct: few server connections can serve many clients."),
  ("Set max_connections to 5000", "Each backend uses memory; thousands of processes hurt performance."),
  ("Lower shared_buffers to free memory for connections", "This degrades caching and doesn't fix the design."),
  ("Make every query use a new connection and close it", "Connection setup cost makes this worse.")],
  k="too many clients pooling", d=0.45)
S(3, 5, 'analyse_debug', "The primary's pg_wal directory filled the disk overnight. pg_replication_slots shows a slot 'old_cdc' with active = false. What happened?", [
  ("The inactive slot retained WAL; drop or reconnect it", "Correct: slots retain WAL until consumed (consider max_slot_wal_keep_size)."),
  ("WAL is never deleted automatically, so it always grows until an admin removes it", "Old WAL is recycled once no longer needed."),
  ("archive_mode must be off for WAL to be removed", "Archiving can retain WAL if failing, but the slot is the evident cause."),
  ("The standby was promoted automatically", "Promotion doesn't fill the primary's disk.")],
  k="inactive replication slot", d=0.5)
S(3, 5, 'analyse_debug', "Long reports on a hot standby fail with 'canceling statement due to conflict with recovery'. What is happening?", [
  ("Replay conflicts with rows the query still needs", "Correct: tune max_standby_streaming_delay or hot_standby_feedback, accepting their trade-offs."),
  ("The standby ran out of connections because the reports hold them too long", "That gives a 'too many clients' error."),
  ("Reports cannot run on standbys at all", "Read-only queries are allowed on hot standbys."),
  ("The primary is down", "Replay is ongoing, so the primary is up.")],
  k="standby recovery conflict", d=0.6)

L(4,
  know="Streaming and synchronous replication, failover tooling (e.g. Patroni) and managed services; physical backups with WAL archiving and PITR (e.g. pgBackRest); declarative partitioning; pg_upgrade and logical replication upgrades; security baselines; capacity and monitoring.",
  do="Designs HA, backup and partitioning for important databases, plans major upgrades, hardens configuration and reviews other engineers' changes.",
  indep="Leads PostgreSQL design for a product or platform and coaches DBAs and developers.",
  scope="Business-critical clusters with strict RPO/RTO, multi-TB data and audit needs.",
  oos="Organisation-wide database platform strategy (covered by architecture and cloud database skills).",
  mistakes=["Relying only on nightly pg_dump for big databases", "Never testing restores", "max_connections in the thousands", "trust authentication or apps running as superuser", "Partitioning without the partition key in queries"],
  subs=[("HA, backup and recovery", "Replication, PITR and backup design."),
        ("Partitioning and data design", "Declarative partitioning trade-offs."),
        ("Performance and capacity", "Connections, indexes and monitoring."),
        ("Security hardening", "Authentication, privileges and TLS."),
        ("Upgrades and migrations", "Major version upgrades.")])

S(4, 1, 'tradeoff_scenario', "A payments database needs zero data loss if the primary fails (RPO = 0). What do you design, and what is the cost?", [
  ("Synchronous replication, accepting extra write latency", "Correct: the standby confirms every commit before success."),
  ("Asynchronous streaming replication with fast failover", "Async can lose the last committed transactions."),
  ("Hourly pg_dump to object storage", "Up to an hour of data could be lost."),
  ("A larger primary with RAID 10 disks", "Disk redundancy doesn't cover server or site loss.")],
  k="sync replication rpo0", d=0.5)
S(4, 2, 'tradeoff_scenario', "A 2-billion-row events table keeps 13 months of data; most queries filter on recent dates. What do you propose and what is the main trade-off?", [
  ("Monthly range partitions; queries must filter on the date", "Correct: cheap retention and pruning, but queries must use the key."),
  ("Hash-partition by event id into 64 parts", "Hash partitions don't help date pruning or retention."),
  ("One table with a BRIN index and nightly DELETEs", "BRIN helps scans but DELETEs still create huge churn."),
  ("Split into one database per month", "Cross-month queries and management become painful.")],
  k="monthly range partitioning", d=0.5)
S(4, 5, 'tradeoff_scenario', "A 3 TB PostgreSQL 13 cluster must move to 17 with at most 30 minutes downtime. Which approach fits?", [
  ("Rehearsed pg_upgrade --link with a fallback copy", "Correct: link mode takes minutes; once started, the old cluster can't be reused."),
  ("pg_dump and pg_restore of all 3 TB during the window", "Takes many hours for 3 TB."),
  ("Install 17 binaries and start them on the 13 data directory", "Major versions use incompatible data formats."),
  ("Upgrade one version at a time with dump/restore each time", "Several long outages instead of one short one.")],
  k="major upgrade method", d=0.55, fact=True)
S(4, 4, 'spot_the_flaw', "Review this configuration for a database on a cloud VM. What is the most serious flaw?", [
  ("Anyone reaching the port logs in without a password", "Correct: 'trust' from 0.0.0.0/0 disables authentication."),
  ("listen_addresses should list only IPv6 addresses", "Address family isn't the issue."),
  ("ssl = on adds too much CPU overhead", "TLS cost is small and it's needed."),
  ("Port 5432 should be changed to hide the service", "Obscurity doesn't fix open authentication.")],
  k="trust from anywhere flaw", d=0.3,
  code="# postgresql.conf\nlisten_addresses = '*'\nssl = on\n# pg_hba.conf\nhost  all  all  0.0.0.0/0  trust", lang="text")
S(4, 3, 'spot_the_flaw', "Review this tuning change for a 16 GB server with 60 app pods. What is the main flaw?", [
  ("Thousands of backends × work_mem can exhaust RAM", "Correct: per-connection memory multiplies."),
  ("shared_buffers should be exactly 50% of RAM", "There is no such rule; ~25% is a common start."),
  ("work_mem should always be 4MB", "It depends on workload; the connection count is the problem."),
  ("effective_cache_size allocates 12 GB at startup", "It's only a planner hint; nothing is allocated.")],
  k="max connections memory flaw", d=0.5,
  code="max_connections = 4000\nshared_buffers = 4GB\nwork_mem = 64MB\neffective_cache_size = 12GB", lang="text")
R(4, 1, "Someone ran DELETE FROM customers without a WHERE at 14:32. You have base backups and WAL archives. Order the recovery steps.", [
  ("Find the exact time or transaction just before the DELETE from logs", "You need a precise recovery target."),
  ("Restore the latest base backup before that time to a separate instance", "Never overwrite production first."),
  ("Replay WAL with recovery_target_time set just before 14:32", "Point-in-time recovery stops before the mistake."),
  ("Verify the data, then copy the rows back or switch over", "Check before touching production.")],
  k="PITR steps", d=0.5)
R(4, 3, "Order the steps to add a new index safely to a busy production table.", [
  ("Test the query and index on a production-like copy with EXPLAIN ANALYZE", "Prove the benefit first."),
  ("Run CREATE INDEX CONCURRENTLY off-peak", "Avoids blocking writes."),
  ("Check the index is valid (pg_index.indisvalid) and the plan uses it", "Failed concurrent builds leave invalid indexes."),
  ("Watch pg_stat_user_indexes over time and drop indexes that stay unused", "Unused indexes cost writes.")],
  k="safe index rollout", d=0.4)
M(4, 4, "Which settings belong in a PostgreSQL security baseline? Select all that apply.", ok=[
  ("scram-sha-256 password authentication", "Correct: stronger than md5."),
  ("hostssl rules so remote connections require TLS", "Correct: encrypts traffic."),
  ("Revoke CREATE on the public schema and give apps least-privilege roles", "Correct: limits what a compromised app can do.")], bad=[
  ("Applications connect as the postgres superuser for simplicity", "A breach then owns the whole cluster."),
  ("trust authentication on the internal network", "Internal networks get breached too."),
  ("Grant ALL on all tables to PUBLIC", "Everyone gets every privilege.")],
  k="pg security baseline", d=0.4, s=110)
M(4, 1, "A 5 TB database needs RPO of 5 minutes and restores that are proven to work. Which elements belong in the design? Select all that apply.", ok=[
  ("Physical base backups plus continuous WAL archiving (e.g. pgBackRest)", "Correct: enables PITR within minutes of data loss."),
  ("Regular automated restore tests to a scratch instance", "Correct: an untested backup is a hope."),
  ("Backup copies in a separate location or account", "Correct: protects against site loss or ransomware.")], bad=[
  ("A nightly pg_dump as the only backup", "Up to 24 hours of loss and very slow restores."),
  ("Backups stored on the same disk as the data directory", "One failure loses both."),
  ("Replicas instead of backups, since they hold the same data", "Replicas faithfully copy mistakes like DELETEs.")],
  k="backup design 5TB", d=0.45, s=110)
M(4, 3, "Which should a production PostgreSQL monitoring setup track? Select all that apply.", ok=[
  ("Top queries by total time from pg_stat_statements", "Correct: shows where time goes."),
  ("Replication lag and replication slot WAL retention", "Correct: catches replica and disk problems."),
  ("Transaction ID age and autovacuum activity per table", "Correct: early warning for wraparound and bloat.")], bad=[
  ("Only host CPU usage", "Misses most database-specific failures."),
  ("Nightly restarts instead of alerts", "Restarts hide problems."),
  ("The number of rows in pg_class", "Not a useful health signal.")],
  k="pg monitoring", d=0.35, s=100)

L(5,
  know="Managed versus self-hosted PostgreSQL economics; version support policy; resilience tiers mapped to RPO/RTO; migration standards (expand/contract, lock_timeout); role models; extensions such as pgvector, PostGIS and TimescaleDB versus specialised databases; licence-driven migrations from commercial databases.",
  do="Sets the PostgreSQL platform strategy and standards for an organisation, decides when PostgreSQL is or isn't the right store, and justifies the trade-offs to leadership.",
  indep="Sets direction across many teams; is consulted on the hardest incidents and designs.",
  scope="An organisation-wide fleet of PostgreSQL databases across products and environments.",
  oos="Day-to-day DBA work and single-database tuning (L3-L4).",
  mistakes=["Promising multi-region active-active without a conflict model", "Letting every team pick versions and extensions freely", "Big-bang migrations off commercial databases", "Adding a new specialised database for every feature", "Resilience tiers that are never tested"],
  subs=[("Platform strategy", "Managed versus self-hosted, versions and fleet standards."),
        ("Standards and governance", "Schema-change and access standards."),
        ("Resilience strategy", "Tiers, regions and failover."),
        ("Cost and migration", "Licence-driven migrations and cost levers."),
        ("Technology choices and extensions", "When PostgreSQL plus extensions is enough.")])

J(5, 1, 'case_study', "You run 150 self-managed PostgreSQL VMs with a DBA team of three. Patching lags and two outages came from failed manual failovers. What platform direction do you set? Choose and justify.", [
  ("Managed service by default, with exception criteria", "Correct: hands patching, backups and failover to the provider; exceptions need a stated reason (extensions, cost at scale, sovereignty)."),
  ("Hire more DBAs so the current VMs can be patched on time", "Scales cost linearly and keeps failover manual."),
  ("Move all 150 databases into one large shared cluster to cut overhead", "Creates a huge blast radius and noisy neighbours."),
  ("Keep VMs but stop patching minor versions to reduce risk", "Unpatched databases carry security and bug risk.")],
  rubric=[("Diagnoses the real problem", 2, "Links outages and lag to toil and manual failover at this fleet/team ratio", "Mentions workload only", "None"),
          ("Balanced direction", 2, "Managed by default with explicit exception criteria", "All-or-nothing with no criteria", "None"),
          ("Execution", 1, "Waves, migration method, success measures", "Brief", "None")],
  strong="Three people can't safely run 150 instances; the outages were manual failovers. I'd make a managed service the default, keep self-hosting only where an extension, sovereignty rule or proven cost case needs it, and migrate in waves using logical replication, starting with low-risk databases.",
  weak="Use the cloud.", k="managed vs self-hosted fleet", d=0.55)
J(5, 3, 'tradeoff_scenario', "Product asks for 'active-active PostgreSQL in two regions' so either region can take writes. What do you recommend? Choose and justify.", [
  ("Single writer plus tested cross-region failover", "Correct: multi-writer needs conflict handling most apps don't have; most needs are met by fast regional failover."),
  ("Two primaries with bidirectional logical replication for all tables", "Concurrent writes to the same rows conflict and silently diverge."),
  ("Synchronous replication across regions for every commit", "Adds cross-region latency to every write and couples availability."),
  ("Refuse any multi-region design", "Ignores a legitimate resilience requirement.")],
  rubric=[("Understands multi-writer risk", 2, "Explains conflicts, divergence and ordering problems", "Mentions complexity vaguely", "None"),
          ("Meets the actual need", 2, "Uncovers the RPO/RTO behind the ask and meets it", "Generic answer", "None"),
          ("Honest about cost", 1, "States latency/failover time trade-offs", "Brief", "None")],
  strong="I'd ask what the business needs: usually it's surviving a region loss within minutes. A single writer with an async cross-region replica and rehearsed failover gives that. True multi-writer only makes sense if data is partitioned by region or conflicts are designed for; otherwise rows silently diverge.",
  weak="Yes, set up replication both ways.", k="multi-region active-active", d=0.65)
J(5, 2, 'case_study', "Schema migrations caused four production outages this quarter (table locks, long rewrites). What standard do you introduce? Choose and justify.", [
  ("CI-checked online migrations with lock_timeout", "Correct: prevents the known lock and rewrite failures while keeping teams shipping."),
  ("Only DBAs may run migrations, in a monthly window", "Creates a bottleneck and big risky batches."),
  ("Ban ALTER TABLE in production", "Schemas must evolve; this just moves risk."),
  ("Run migrations on Friday nights when traffic is low", "Timing alone doesn't stop lock queues.")],
  rubric=[("Addresses root causes", 2, "Names lock queues and table rewrites and the specific guards", "General 'be careful'", "None"),
          ("Keeps teams fast", 2, "Automated checks and patterns rather than gatekeeping", "Manual approval only", "None"),
          ("Adoption", 1, "Linting, templates, examples", "Brief", "None")],
  strong="The outages had two causes: DDL waiting for locks and blocking everything, and rewrites of big tables. I'd require migrations through CI with a linter, lock_timeout and retries, CREATE INDEX CONCURRENTLY, NOT VALID constraints, and expand/contract across releases.",
  weak="Be careful with migrations.", k="migration standard", d=0.5)
J(5, 4, 'tradeoff_scenario', "Commercial database licences cost a lot. Leadership wants 'all 40 apps on PostgreSQL within 6 months'. What do you advise? Choose and justify.", [
  ("Assess each app and migrate in risk-ordered waves", "Correct: cost-driven but risk-ordered; some apps may stay or be retired."),
  ("Migrate all 40 in one cut-over weekend to save licences fastest", "Huge risk; PL/SQL-style code and features rarely convert cleanly."),
  ("Reject the idea because PostgreSQL lacks enterprise features", "PostgreSQL covers most enterprise workloads."),
  ("Run both databases forever with dual writes", "Doubles cost and adds consistency risk.")],
  rubric=[("Assessment-led", 2, "Inventories features, code and dependencies per app", "Generic", "None"),
          ("Sequencing and risk", 2, "Waves by value and complexity, with rollback", "No sequencing", "None"),
          ("Realistic timeline", 1, "Challenges 6 months where needed, with evidence", "Accepts blindly", "None")],
  strong="I'd inventory the 40 apps by licence cost and how much proprietary code and features they use. Simple, high-cost apps go first and prove tooling and patterns; complex packaged apps may stay or be retired. Six months is realistic for the first waves, not all 40.",
  weak="Yes, PostgreSQL is free.", k="commercial db migration", d=0.6)
J(5, 5, 'case_study', "Teams want to add a dedicated vector database, a time-series database and a search engine, each for one feature. Data volumes are modest. What do you decide? Choose and justify.", [
  ("PostgreSQL extensions first, with thresholds for exceptions", "Correct: fewer systems to run while the scale is modest; thresholds make the exception objective."),
  ("Approve all three, because specialised tools are always faster", "Adds three platforms to operate, secure and back up."),
  ("Reject specialised databases permanently", "Some scales and features truly need them."),
  ("Let each team choose and run whatever it wants", "Leads to sprawl and unsupported systems.")],
  rubric=[("Operational cost reasoning", 2, "Weighs ops, security and data sync cost of extra systems", "Partly", "None"),
          ("Objective thresholds", 2, "Defines volume/latency/feature triggers for specialised stores", "Vague", "None"),
          ("Fit of extensions", 1, "Names relevant extensions correctly", "Brief", "None")],
  strong="At modest volumes, pgvector, time partitioning and full-text search cover these features inside databases we already run. I'd publish thresholds (e.g. vector count, query latency, ingest rate) that justify a specialised store, so the decision isn't about taste.",
  weak="Use the best tool for each job.", k="extensions vs specialised db", d=0.55)
S(5, 1, 'strategy_standards', "What PostgreSQL version policy should a fleet standard set?", [
  ("Upgrade every database before its major version's end of life", "Correct: each major version gets about 5 years of community fixes."),
  ("Stay on the version first installed until the hardware is replaced", "Leads to unsupported versions with no security fixes."),
  ("Upgrade every database to each new major on release day", "Too risky; let early bugs shake out."),
  ("Let each team choose, provided they patch minor versions", "Ignores end-of-life risk and support cost.")],
  k="version support policy", d=0.4, fact=True)
S(5, 2, 'strategy_standards', "Which role model should the standard require for each application database?", [
  ("Separate migration and runtime roles", "Correct: least privilege; a compromised app can't drop tables."),
  ("One superuser shared by app and DBAs, for simple troubleshooting", "Any compromise becomes full control."),
  ("A personal role for each developer used by the application", "Ties production to people and breaks on leavers."),
  ("The default postgres role with a long password", "Still a superuser for routine traffic.")],
  k="role model standard", d=0.4)
S(5, 3, 'strategy_standards', "How should resilience requirements be set across a fleet of databases?", [
  ("Impact tiers with RPO/RTO targets, tested per tier", "Correct: spend matches impact, and tests prove the claims."),
  ("Give every database synchronous replication across regions", "Over-spends on low-impact systems and adds latency."),
  ("Let each team choose RPO/RTO when an incident happens", "Too late to design for it."),
  ("Rely on the provider's SLA for all tiers", "Provider SLAs don't cover your own mistakes or data loss.")],
  k="resilience tiers", d=0.4)
M(5, 4, "Which levers reduce PostgreSQL fleet cost without hurting critical services? Select all that apply.", ok=[
  ("Right-size instances using measured CPU, memory and I/O", "Correct: most fleets are over-provisioned."),
  ("Commit to reserved capacity for steady databases", "Correct: large discounts for predictable use."),
  ("Move cold partitions to cheaper storage or archive", "Correct: reduces storage on the hot tier.")], bad=[
  ("Remove replicas from tier-1 databases", "Breaks the resilience those tiers need."),
  ("Buy the largest instance once so nothing ever needs resizing", "Pays for unused capacity."),
  ("Turn off backups on production to save storage", "Saves little and risks everything.")],
  k="fleet cost levers", d=0.4, s=110)
M(5, 5, "Which criteria should decide whether an extension is approved for the fleet? Select all that apply.", ok=[
  ("Supported by the managed services you use", "Correct: otherwise it blocks platform choices."),
  ("Active maintenance and compatibility with upcoming major versions", "Correct: avoids upgrade blockers."),
  ("Security review of what the extension can access", "Correct: some extensions run code with high privilege.")], bad=[
  ("Popularity measured only by repository stars", "Stars don't show maintenance or safety."),
  ("Whether one developer already used it in a prototype", "Prototype use isn't fleet readiness.")],
  k="extension approval criteria", d=0.45, s=110)
