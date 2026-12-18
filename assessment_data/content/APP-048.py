from dsl import L, S, M, R, J
SKILL = 'APP-048'  # ORM & data access

L(1,
  know="What an ORM does; entities and mappings; primary keys; basic CRUD through an ORM; migrations; connection strings; parameterised queries.",
  do="Performs basic reads and writes through an ORM and runs migrations.",
  indep="Uses an existing data layer with guidance.",
  scope="Simple CRUD features.",
  oos="Loading strategies, transactions, performance (L2+).",
  mistakes=["Building SQL by string concatenation", "Editing the database by hand instead of migrations", "Forgetting to save changes"],
  subs=[("ORM concepts", "Mapping objects to tables."),
        ("CRUD", "Basic operations."),
        ("Migrations", "Schema changes."),
        ("Safe queries", "Parameters and connections.")])

S(1, 1, 'recall', "What does an ORM do?", [
  ("Maps objects to database tables", "Correct."),
  ("Replaces the database so no SQL engine is needed at all", "The database still runs."),
  ("Draws schema diagrams", "Not its job."),
  ("Encrypts data", "Not its job.")],
  k="orm meaning", d=0.2, s=35)
S(1, 1, 'recall', "In an ORM, what is an entity?", [
  ("A class mapped to a table", "Correct."),
  ("A stored procedure that the ORM calls for every query", "Not an entity."),
  ("A database user", "Users are security principals."),
  ("An index", "Indexes speed lookups.")],
  k="entity", d=0.2, s=35)
S(1, 2, 'recall', "In EF Core, you add a new Order to the context. What persists it?", [
  ("SaveChanges()", "Correct."),
  ("Add() alone, which writes to the database immediately", "Add only tracks it."),
  ("Commit()", "Not an EF Core context method."),
  ("Flush()", "That's Hibernate.")],
  k="savechanges", d=0.3, s=35, fact=True)
S(1, 2, 'recall', "In SQLAlchemy, which object tracks changes and commits them?", [
  ("Session", "Correct."),
  ("Engine, which records each object's changes", "Manages connections."),
  ("Table", "Metadata."),
  ("Column", "Metadata.")],
  k="sqlalchemy session", d=0.35, s=35, fact=True)
S(1, 3, 'recall', "What is a database migration?", [
  ("A versioned schema change script", "Correct."),
  ("Moving the database to a new data centre over a weekend", "Different meaning here."),
  ("A backup", "Backups copy data, not schema steps."),
  ("A query plan", "Plans describe execution.")],
  k="migration meaning", d=0.25, s=35)
S(1, 3, 'recall', "You added a property to an entity. What do you do next?", [
  ("Create and apply a migration", "Correct."),
  ("Edit the production table by hand to add the column", "Untracked."),
  ("Nothing; the ORM changes the schema at runtime silently", "Not by default."),
  ("Drop the table", "Loses data.")],
  k="add migration", d=0.3, s=35)
S(1, 4, 'recall', "Why use parameters instead of concatenating user input into SQL?", [
  ("Prevents SQL injection", "Correct."),
  ("Parameters make every query run ten times faster", "Not guaranteed."),
  ("Concatenation is not allowed by databases", "It's allowed, just unsafe."),
  ("Parameters compress data", "They don't change data size.")],
  k="parameterise", d=0.25, s=35)
S(1, 4, 'recall', "Where should a production connection string's password live?", [
  ("A secret store or environment config", "Correct."),
  ("Hard-coded in the source code checked into Git", "Leaks."),
  ("In the README", "Leaks."),
  ("In a comment", "Leaks.")],
  k="connection secret", d=0.2, s=35)
S(1, 2, 'recall', "Which ORM operation removes an entity?", [
  ("Remove/delete then save", "Correct."),
  ("Set the entity variable to null in your code", "Doesn't delete rows."),
  ("Drop the class", "Doesn't delete data."),
  ("Detach it", "Stops tracking only.")],
  k="delete entity", d=0.3, s=35)
S(1, 1, 'recall', "What does the primary key mapping tell the ORM?", [
  ("How to identify each row", "Correct."),
  ("Which column to sort results by in every query", "Not its role."),
  ("Which column is encrypted", "Keys don't define encryption."),
  ("Which table to back up", "Backups are separate.")],
  k="pk mapping", d=0.25, s=35)

L(2,
  know="Relationships and navigation properties; eager vs lazy loading; projections; filtering in the database; transactions; change tracking and no-tracking queries; async data access; repository and unit of work.",
  do="Builds efficient data access with correct loading, projections and transactions.",
  indep="Builds data layers independently.",
  scope="Feature-level data access.",
  oos="Diagnosing performance and concurrency issues (L3).",
  mistakes=["Loading whole tables then filtering in memory", "Lazy loading in loops", "Missing transactions on multi-step writes"],
  subs=[("Relationships", "Navigation and loading."),
        ("Query shaping", "Projections and filtering."),
        ("Transactions", "Atomic changes."),
        ("Tracking", "Change tracking."),
        ("Patterns", "Repository and unit of work.")])

S(2, 1, 'apply', "You need orders with their lines in one query in EF Core. What do you use?", [
  ("Include(o => o.Lines)", "Correct: eager loading."),
  ("Lazy loading, accessing Lines in a loop over each order", "One query per order."),
  ("Two separate contexts", "Unnecessary."),
  ("Raw ADO.NET only", "Not needed.")],
  k="include", d=0.3, s=35)
S(2, 2, 'apply', "A list page needs only id, name and total. What should the query do?", [
  ("Project to just those columns", "Correct: e.g. Select into a DTO."),
  ("Load full entities with all relationships and pick fields later", "Wastes I/O."),
  ("Load all rows", "Wasteful."),
  ("Use lazy loading", "Doesn't reduce columns.")],
  k="projection", d=0.3, s=35)
S(2, 2, 'apply', "Which filters in the database rather than in memory?", [
  ("db.Orders.Where(o => o.Status == \"Paid\").ToList()", "Correct: Where before ToList."),
  ("db.Orders.ToList().Where(o => o.Status == \"Paid\")", "Loads all then filters."),
  ("db.Orders.AsEnumerable().Where(...)", "Switches to memory."),
  ("foreach over all orders with an if", "Loads all.")],
  k="filter in db", d=0.4)
S(2, 3, 'apply', "Transferring stock between warehouses updates two rows. What ensures both or neither apply?", [
  ("A transaction", "Correct."),
  ("Two separate saves with a log message in between", "Partial updates possible."),
  ("A retry loop", "Doesn't make it atomic."),
  ("A cache", "Unrelated.")],
  k="transaction", d=0.3, s=35)
S(2, 4, 'apply', "A read-only report query is slow due to change tracking overhead. What helps in EF Core?", [
  ("AsNoTracking()", "Correct."),
  ("Calling SaveChanges() after the query finishes", "Nothing to save."),
  ("Lazy loading", "Adds queries."),
  ("A bigger context", "Context size isn't a setting for this.")],
  k="asnotracking", d=0.4, s=35, fact=True)
S(2, 4, 'apply', "How long should an EF Core DbContext usually live in a web app?", [
  ("One per request (scoped)", "Correct."),
  ("One for the whole application lifetime as a singleton", "Not thread-safe, grows."),
  ("One per query", "Loses unit of work."),
  ("Forever per user", "Leaks.")],
  k="context lifetime", d=0.35, s=35)
S(2, 5, 'apply', "What does the unit of work pattern provide?", [
  ("Commits related changes together", "Correct."),
  ("A cache that stores query results for repeated reads", "Different pattern."),
  ("Database backups", "Not part of the pattern."),
  ("Schema migrations", "Handled by migration tooling.")],
  k="unit of work", d=0.35, s=35)
S(2, 5, 'apply', "A team wraps EF Core in a generic repository exposing IQueryable everywhere. What's a common concern?", [
  ("It adds little over DbContext", "Correct: leaky and redundant."),
  ("EF Core can't be used without a repository layer", "It can."),
  ("Repositories make queries faster", "Not inherently."),
  ("No concern", "Commonly debated.")],
  k="generic repo", d=0.5)
S(2, 1, 'apply', "Customer has many Orders. How is the relationship usually mapped?", [
  ("Foreign key on Order", "Correct: plus navigation properties."),
  ("A list of order IDs stored as text in the Customer table", "Not relational."),
  ("A join table", "For many-to-many."),
  ("No mapping", "Needed.")],
  k="one to many map", d=0.3, s=35)
S(2, 3, 'apply', "Which should be async in a web API's data access?", [
  ("Database I/O calls", "Correct: e.g. ToListAsync."),
  ("Pure in-memory calculations on small lists", "No I/O."),
  ("Nothing", "Blocks threads."),
  ("Only logging", "Too narrow.")],
  k="async db", d=0.3, s=35)

L(3,
  know="N+1 queries; cartesian explosion; inspecting generated SQL; client evaluation; lost updates and optimistic concurrency; deadlocks; connection pool exhaustion; bulk operations.",
  do="Diagnoses ORM performance and concurrency problems and fixes causes.",
  indep="Troubleshoots data access independently.",
  scope="Production services.",
  oos="Data access strategy (L4-L5).",
  mistakes=["Never looking at generated SQL", "Loading thousands of entities to update one column", "Leaking connections"],
  subs=[("Query problems", "N+1 and explosion."),
        ("Concurrency", "Lost updates and locks."),
        ("Resources", "Connections and pools."),
        ("Bulk work", "Large updates.")])

S(3, 1, 'analyse_debug', "A page listing 100 orders runs 101 queries. What is this and a fix?", [
  ("N+1; eager load or project", "Correct."),
  ("Normal ORM behaviour that can't be changed", "It can."),
  ("A database bug", "The ORM issues each query."),
  ("Missing migration", "Unrelated.")],
  k="n plus one orm", d=0.35, s=35)
S(3, 1, 'analyse_debug', "Including two collections returns millions of rows for few orders. Why?", [
  ("Cartesian explosion from joins", "Correct: use split queries."),
  ("The ORM duplicates rows on purpose for caching", "Joins multiply rows, not caching."),
  ("Too many indexes", "Not the cause."),
  ("Wrong time zone", "Unrelated.")],
  k="cartesian", d=0.55, fact=True)
S(3, 1, 'analyse_debug', "A query is slow and you don't know what SQL runs. What first?", [
  ("Log the generated SQL", "Correct: e.g. ToQueryString or logging."),
  ("Rewrite the entire data layer in raw SQL right away", "Premature."),
  ("Add caching", "May hide it."),
  ("Restart the database", "Doesn't diagnose.")],
  k="inspect sql", d=0.3, s=35)
S(3, 2, 'analyse_debug', "Two admins edit a product; the second save silently overwrites the first. Fix?", [
  ("Optimistic concurrency token", "Correct: e.g. rowversion."),
  ("Lock the products table for the whole day", "Blocks everyone."),
  ("Disable saves", "Absurd."),
  ("More logging", "Doesn't prevent.")],
  k="optimistic concurrency", d=0.45)
S(3, 3, 'analyse_debug', "Requests time out waiting for a DB connection; contexts are created but never disposed. Why?", [
  ("Connections leak; the pool runs out", "Correct."),
  ("The database only allows one connection per server", "Not typical."),
  ("Migrations are pending", "Different error."),
  ("Too many indexes", "Unrelated.")],
  k="pool leak", d=0.4)
S(3, 4, 'analyse_debug', "Updating a status on 200,000 rows loads all entities and takes minutes. Fix?", [
  ("Set-based bulk update", "Correct: e.g. ExecuteUpdate."),
  ("Load them in batches of one row at a time", "Slower."),
  ("Add lazy loading", "Unrelated."),
  ("More memory", "Doesn't fix the approach.")],
  k="bulk update", d=0.45, fact=True)
S(3, 2, 'analyse_debug', "Two services update rows in opposite order and occasionally deadlock. Fix?", [
  ("Consistent order; short transactions", "Correct."),
  ("Increase the timeout so deadlocks resolve themselves", "Deadlocks don't resolve by waiting."),
  ("Disable transactions", "Data integrity risk."),
  ("Add indexes randomly", "Not targeted.")],
  k="deadlock order", d=0.5)
S(3, 1, 'analyse_debug', "A LINQ query with a custom C# method in Where throws a translation error in EF Core. Why?", [
  ("The method can't become SQL", "Correct: rewrite or evaluate after filtering."),
  ("EF Core doesn't support Where clauses at all", "It does."),
  ("Missing migration", "Unrelated."),
  ("Database offline", "Different error.")],
  k="untranslatable", d=0.5, fact=True)
S(3, 3, 'analyse_debug', "A long-lived context slows down and uses more memory over hours. Why?", [
  ("It tracks ever more entities", "Correct: keep contexts short-lived."),
  ("The database grows and the ORM downloads it all", "ORMs only load what's queried."),
  ("Migrations run repeatedly", "Migrations run once."),
  ("GC is off", "GC can't free tracked entities.")],
  k="long context", d=0.45)
S(3, 4, 'analyse_debug', "Lazy loading inside a JSON serialiser triggers hundreds of queries. What's wrong?", [
  ("Serialising entities triggers lazy loads", "Correct: return DTOs."),
  ("JSON serialisers always run database queries by design", "Only via lazy proxies."),
  ("Too many columns", "Not the cause."),
  ("Wrong encoding", "Unrelated.")],
  k="lazy serialise", d=0.5)

L(4,
  know="ORM vs micro-ORM vs raw SQL; CQRS read models; data access layering; migration strategy for zero downtime; multi-tenancy; testing data access.",
  do="Designs data access approaches and reviews others' code.",
  indep="Leads data access design for a team.",
  scope="Services and shared data.",
  oos="Organisation strategy (L5).",
  mistakes=["One tool for all workloads", "Breaking migrations", "Tests against in-memory fakes only"],
  subs=[("Tool choice", "ORM vs alternatives."),
        ("Migrations at scale", "Zero downtime."),
        ("Testing", "Realistic tests."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "A reporting endpoint needs a complex, hand-tuned SQL query. Full ORM or something else?", [
  ("Raw SQL or a micro-ORM here", "Correct: e.g. Dapper; keep the ORM for CRUD."),
  ("Force it through the full ORM's LINQ even if the SQL is poor", "Hurts performance."),
  ("Stored procedures for everything", "Overreach."),
  ("Excel", "Not data access.")],
  k="micro orm", d=0.45)
S(4, 2, 'tradeoff_scenario', "You must rename a column with zero downtime. How?", [
  ("Expand, migrate, contract", "Correct: add new, dual-write, backfill, remove old."),
  ("Rename it in one migration during business hours", "Breaks running code."),
  ("Delete the column", "Loses data."),
  ("Never rename", "Debt.")],
  k="expand contract", d=0.55)
S(4, 3, 'tradeoff_scenario', "Data access tests use an in-memory provider; production bugs slip through. Change?", [
  ("Test against a real engine in containers", "Correct: e.g. Testcontainers."),
  ("Add more in-memory tests to cover the gaps", "Still unrealistic."),
  ("Test in production", "Unsafe."),
  ("Remove tests", "No safety net.")],
  k="real db tests", d=0.45)
S(4, 4, 'spot_the_flaw', "Review this code. What is the main flaw?", [
  ("Loads every order to count paid ones", "Correct: CountAsync with a filter."),
  ("Count() can't be used on lists", "It can."),
  ("Status should be an integer", "Not the issue."),
  ("Nothing", "Wasteful.")],
  k="count flaw", d=0.35,
  code="var paid = db.Orders.ToList().Count(o => o.Status == \"Paid\");", lang="csharp")
S(4, 4, 'spot_the_flaw', "Review this query. What is the main flaw?", [
  ("SQL built by concatenation", "Correct: injection risk."),
  ("FromSqlRaw can't be used with LIKE", "It can, with parameters."),
  ("Customers table name is wrong", "Not the issue."),
  ("Nothing", "Injectable.")],
  k="injection flaw", d=0.35,
  code="db.Customers.FromSqlRaw(\"SELECT * FROM Customers WHERE Name LIKE '%\" + term + \"%'\")", lang="csharp")
R(4, 2, "Order the steps for a zero-downtime column rename.", [
  ("Add the new column", "Expand."),
  ("Write to both; backfill", "Migrate."),
  ("Switch reads to the new column", "Cut over."),
  ("Drop the old column", "Contract.")],
  k="rename order", d=0.5)
R(4, 1, "Order these by abstraction level, highest first.", [
  ("Full ORM with LINQ", "Highest."),
  ("Micro-ORM mapping", "Lighter."),
  ("Parameterised raw SQL", "Lower."),
  ("Driver-level commands", "Lowest.")],
  k="abstraction order", d=0.4)
M(4, 1, "When is a full ORM a good fit? Select all that apply.", ok=[
  ("Rich domain CRUD", "Correct."),
  ("Teams wanting migrations and tracking", "Correct.")], bad=[
  ("Hand-tuned analytical SQL", "Raw SQL fits."),
  ("Bulk ETL of millions of rows", "Set-based tools fit."),
  ("Database-specific features only", "Raw SQL fits.")],
  k="orm fit", d=0.45, s=100)
M(4, 3, "Which make data access tests realistic? Select all that apply.", ok=[
  ("Real database engine in containers", "Correct."),
  ("Applied migrations", "Correct."),
  ("Representative seed data", "Correct.")], bad=[
  ("Mocks returning anything", "Unrealistic."),
  ("Shared test database across runs", "Flaky.")],
  k="realistic tests", d=0.4, s=100)
M(4, 2, "Which are migration best practices? Select all that apply.", ok=[
  ("Versioned in source control", "Correct."),
  ("Backward-compatible steps", "Correct.")], bad=[
  ("Manual prod edits", "Drift."),
  ("Destructive changes in one step", "Breaks code."),
  ("Skipping review", "Risky.")],
  k="migration practices", d=0.4, s=100)

L(5,
  know="Data access standards; ORM selection; database ownership per service; performance governance; security of data access.",
  do="Sets organisation data access strategy.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise data access.",
  oos="Writing queries (L1-L3).",
  mistakes=["Shared databases across services", "No query performance oversight", "Inconsistent tooling"],
  subs=[("Ownership", "Database per service."),
        ("Tooling", "Standard choices."),
        ("Performance governance", "Oversight."),
        ("Standards", "Rules.")])

J(5, 1, 'case_study', "Ten services share one database and break each other on schema changes. What do you do? Choose and justify.", [
  ("Move toward service-owned data via APIs", "Correct."),
  ("Freeze the schema permanently so nothing breaks again", "Blocks change."),
  ("Add more DBAs", "Doesn't fix coupling."),
  ("Ignore", "Keeps breaking.")],
  rubric=[("Ownership", 2, "Per-service data", "Partial", "None"),
          ("Migration", 2, "Incremental split", "Partial", "None"),
          ("Interim", 1, "Contracts, views", "Brief", "None")],
  strong="Give each service ownership of its data, expose it via APIs or events, and split incrementally using views as interim contracts.",
  weak="Freeze schema.", k="shared db", d=0.55)
J(5, 2, 'tradeoff_scenario', "Teams use five different ORMs in the same language. What do you set? Choose and justify.", [
  ("One default plus a micro-ORM option", "Correct."),
  ("Let each team keep choosing freely", "Fragmented."),
  ("Ban ORMs", "Loses productivity."),
  ("Rewrite all now", "Costly.")],
  rubric=[("Default", 2, "Clear choice", "Partial", "None"),
          ("Exceptions", 2, "When raw SQL fits", "Partial", "None"),
          ("Migration", 1, "Opportunistic", "Brief", "None")],
  strong="Standardise on one ORM plus a micro-ORM for tuned queries; migrate opportunistically.",
  weak="Free choice.", k="orm standard", d=0.5)
J(5, 3, 'case_study', "Slow ORM queries cause frequent incidents. What governance do you add? Choose and justify.", [
  ("Query monitoring and review of hot paths", "Correct."),
  ("Ban ORMs company-wide after the next incident", "Overreaction."),
  ("Buy bigger databases", "Treats symptoms."),
  ("Nothing", "Incidents continue.")],
  rubric=[("Monitoring", 2, "Slow query tracking", "Partial", "None"),
          ("Review", 2, "Hot path checks", "Partial", "None"),
          ("Enablement", 1, "Training", "Brief", "None")],
  strong="Monitor slow queries per service, review hot paths before release, and train teams on N+1 and projections.",
  weak="Bigger DB.", k="query governance", d=0.5)
J(5, 4, 'tradeoff_scenario', "What data access security standard do you set? Choose and justify.", [
  ("Parameterised queries, least privilege, secrets", "Correct."),
  ("Trust developers to remember security case by case", "Inconsistent."),
  ("One shared admin login", "Excess privilege."),
  ("No rules", "Risk.")],
  rubric=[("Injection", 2, "Parameters", "Partial", "None"),
          ("Privilege", 2, "Least privilege accounts", "Partial", "None"),
          ("Secrets", 1, "Vaulted", "Brief", "None")],
  strong="Require parameterised queries, per-service least-privilege accounts, and vaulted credentials.",
  weak="Trust devs.", k="data access security", d=0.5)
J(5, 1, 'case_study', "Should every service have its own database? Choose and justify.", [
  ("Own its data; share infrastructure", "Correct."),
  ("Yes, each on its own physical server", "Costly."),
  ("No, one database for all", "Couples."),
  ("Let teams decide", "Inconsistent.")],
  rubric=[("Ownership", 2, "Logical separation", "Partial", "None"),
          ("Cost", 2, "Shared infra", "Partial", "None"),
          ("Access", 1, "Via APIs", "Brief", "None")],
  strong="Each service owns its schema; physical servers can be shared to control cost.",
  weak="One DB.", k="db per service", d=0.5)
S(5, 4, 'strategy_standards', "What should the standard say about raw SQL?", [
  ("Allowed, parameterised and reviewed", "Correct."),
  ("Banned completely in every service", "Too rigid."),
  ("Allowed with concatenation if inputs look safe", "Injection risk."),
  ("No rule", "Inconsistent.")],
  k="raw sql standard", d=0.35)
S(5, 2, 'strategy_standards', "How should schema migrations be deployed?", [
  ("Automated in the pipeline", "Correct."),
  ("By DBAs running scripts by hand when they have time", "Slow, error-prone."),
  ("Never", "Blocks change."),
  ("By users", "End users never run migrations.")],
  k="migration deploy", d=0.35)
S(5, 3, 'strategy_standards', "Which metric best shows data access health?", [
  ("Slow query count per service", "Correct."),
  ("Number of entity classes in the codebase", "Size."),
  ("ORM version", "Not health."),
  ("Lines of SQL", "Volume.")],
  k="health metric", d=0.35)
M(5, 1, "Which are costs of a shared database across services? Select all that apply.", ok=[
  ("Schema changes break others", "Correct."),
  ("Unclear ownership", "Correct."),
  ("Scaling conflicts", "Correct.")], bad=[
  ("Faster independent releases", "Opposite."),
  ("Clear boundaries", "Opposite.")],
  k="shared db costs", d=0.4, s=110)
M(5, 4, "Which belong in a data access standard? Select all that apply.", ok=[
  ("Parameterised queries", "Correct."),
  ("Migration process", "Correct.")], bad=[
  ("Admin logins for apps", "Excess privilege."),
  ("Passwords in code", "Leaks."),
  ("Manual prod edits", "Drift.")],
  k="standard contents", d=0.4, s=110)
