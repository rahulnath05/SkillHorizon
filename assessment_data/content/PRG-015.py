from dsl import L, S, M, R, J
SKILL = 'PRG-015'  # SQL

# ---------------- L1 Awareness ----------------
L(1,
  know="Tables, rows, columns and data types; primary and foreign keys; the basic SELECT ... FROM ... WHERE ... ORDER BY shape; what INNER and LEFT JOIN return; COUNT, SUM, AVG, MIN, MAX; that NULL means 'unknown'.",
  do="Reads a simple query and says what it returns; writes single-table SELECTs with a filter and sort; runs a prepared query against a reporting database.",
  indep="Works from examples or a colleague's query; needs help as soon as more than one table or grouping is involved.",
  scope="One or two tables, small result sets, read-only work in a sandbox or reporting copy.",
  oos="Writing multi-table joins and GROUP BY/HAVING from scratch, subqueries and CTEs, changing data safely (L2).",
  mistakes=["Writing '= NULL' instead of IS NULL", "Thinking COUNT(column) counts NULLs", "Confusing WHERE with HAVING", "Running UPDATE or DELETE without a WHERE clause", "Assuming rows come back in a fixed order without ORDER BY"],
  subs=[("Relational basics and keys", "Tables, rows, columns, data types, primary and foreign keys, DDL vs DML."),
        ("Selecting, filtering and sorting", "SELECT, WHERE, ORDER BY, DISTINCT and simple comparison operators."),
        ("Aggregates and grouping", "COUNT, SUM, AVG, MIN, MAX and what GROUP BY does."),
        ("Join concepts", "What INNER JOIN and LEFT JOIN return."),
        ("NULLs and changing data", "NULL meaning, IS NULL, and the effect of INSERT, UPDATE and DELETE.")])

S(1, 1, 'recall', "What does a primary key guarantee for a table?", [
  ("Every row has a value in the key column(s) that is unique and not NULL", "Correct: uniqueness plus NOT NULL is the definition of a primary key."),
  ("Rows are stored on disk in key order", "Physical order is an engine detail (e.g. a clustered index in SQL Server), not what a primary key guarantees."),
  ("The key column is automatically a foreign key in related tables", "Foreign keys must be declared separately in the child table."),
  ("The key must be an auto-incrementing integer", "Keys can be any type, e.g. a UUID, a code or several columns together.")],
  k="primary key meaning", d=0.25, s=35)
S(1, 1, 'recall', "CREATE TABLE, ALTER TABLE and DROP TABLE belong to which category of SQL statements?", [
  ("Data Definition Language (DDL)", "Correct: DDL defines or changes database structure."),
  ("Data Manipulation Language (DML)", "DML is SELECT, INSERT, UPDATE and DELETE, which work on the rows, not the structure."),
  ("Data Control Language (DCL)", "DCL is GRANT and REVOKE, which handle permissions."),
  ("Transaction Control Language (TCL)", "TCL is COMMIT, ROLLBACK and SAVEPOINT.")],
  k="DDL vs DML categories", d=0.3, s=30)
S(1, 2, 'recall', "Which clause filters individual rows before any grouping happens?", [
  ("WHERE", "Correct: WHERE removes rows before GROUP BY runs."),
  ("HAVING", "HAVING filters groups after aggregation, not individual rows."),
  ("ORDER BY", "ORDER BY only sorts the result; it removes nothing."),
  ("GROUP BY", "GROUP BY collapses rows into groups; it does not filter.")],
  k="WHERE filters rows", d=0.3, s=30)
S(1, 2, 'recall', "Which keyword removes duplicate rows from a query result?", [
  ("DISTINCT, as in SELECT DISTINCT city FROM customers", "Correct: SELECT DISTINCT returns each different row once."),
  ("UNIQUE, as in SELECT UNIQUE city FROM customers", "UNIQUE is a table constraint; SELECT UNIQUE is not standard SQL."),
  ("LIMIT, as in SELECT city FROM customers LIMIT 1", "LIMIT caps how many rows come back; duplicates can remain."),
  ("ONLY, as in SELECT ONLY city FROM customers", "There is no ONLY modifier on SELECT for de-duplication.")],
  k="DISTINCT", d=0.2, s=30)
S(1, 3, 'recall', "A column 'phone' has 100 rows, 20 of which are NULL. What do COUNT(*) and COUNT(phone) return?", [
  ("COUNT(*) = 100 and COUNT(phone) = 80", "Correct: COUNT(*) counts rows; COUNT(column) skips NULLs."),
  ("Both return 100", "COUNT(column) ignores NULL values, so it cannot be 100 here."),
  ("Both return 80", "COUNT(*) counts every row, NULLs included."),
  ("COUNT(*) = 80 and COUNT(phone) = 100", "This is the reverse of how the two forms behave.")],
  k="COUNT star vs column", d=0.4, s=40)
S(1, 3, 'recall', "What does SELECT department, SUM(salary) FROM employees GROUP BY department return?", [
  ("One row per department with the total salary for that department", "Correct: GROUP BY makes one group per department and SUM adds within each group."),
  ("One row per employee with the company-wide salary total repeated", "That is what a window function SUM(salary) OVER () would do."),
  ("A single row with the total salary of all employees", "That happens without GROUP BY."),
  ("An error, because SUM cannot be used with GROUP BY", "Aggregates are exactly what GROUP BY is designed for.")],
  k="GROUP BY result shape", d=0.3, s=40)
S(1, 4, 'recall', "What does an INNER JOIN between customers and orders on customer_id return?", [
  ("Only customers that have at least one matching order, one row per match", "Correct: INNER JOIN keeps only rows with a match on both sides."),
  ("All customers, with NULLs where there is no order", "That is a LEFT JOIN from customers."),
  ("Every customer combined with every order", "That is a CROSS JOIN (a Cartesian product)."),
  ("One row per customer, no matter how many orders they have", "A customer with three orders appears three times.")],
  k="INNER JOIN meaning", d=0.3, s=40)
S(1, 4, 'recall', "In customers LEFT JOIN orders, what happens to a customer with no orders?", [
  ("The customer appears once, with NULL in all the order columns", "Correct: LEFT JOIN keeps every left-side row and fills in NULLs."),
  ("The customer is left out of the result", "That is INNER JOIN behaviour."),
  ("The customer appears with zeros in the order columns", "Missing matches give NULL, not zero."),
  ("The query fails, because every customer must have an order", "A LEFT JOIN does not require matches.")],
  k="LEFT JOIN unmatched rows", d=0.3, s=40)
S(1, 5, 'recall', "Which condition correctly finds rows where 'email' has no value?", [
  ("WHERE email IS NULL", "Correct: IS NULL is the only reliable test for NULL."),
  ("WHERE email = NULL", "Comparing anything with NULL using = gives UNKNOWN, so no rows match."),
  ("WHERE email = ''", "An empty string is a value, not NULL (except in Oracle)."),
  ("WHERE email == NULL", "== is not a SQL operator, and it would still not test for NULL.")],
  k="IS NULL test", d=0.25, s=30)
S(1, 5, 'recall', "What happens if you run UPDATE products SET price = 0; with no WHERE clause?", [
  ("Every row in products gets price 0", "Correct: without WHERE, UPDATE changes every row."),
  ("Nothing, because a WHERE clause is required", "SQL does not require WHERE on UPDATE, which is why this mistake is costly."),
  ("Only the first row is updated", "SQL has no 'first row' rule for UPDATE."),
  ("The database asks for confirmation first", "The engine does not prompt; some client tools might, but SQL itself does not.")],
  k="UPDATE without WHERE", d=0.2, s=30)

# ---------------- L2 Working ----------------
L(2,
  know="Joins across several tables including self-joins, GROUP BY with HAVING, subqueries and simple CTEs, LIKE and IN patterns, LIMIT/FETCH FIRST, and the INSERT/UPDATE/DELETE syntax with transactions.",
  do="Writes correct multi-table queries for everyday reporting questions; filters groups with HAVING; changes data inside a transaction and checks the affected row count before COMMIT.",
  indep="Works independently on familiar, well-specified requests; asks for help with performance problems or unclear data.",
  scope="Typical business schemas of 5-15 tables; queries a person can check by reading the result.",
  oos="Diagnosing wrong results caused by join fan-out or NULL logic, window functions, reading query plans (L3).",
  mistakes=["Putting an aggregate condition in WHERE instead of HAVING", "Leaving a non-aggregated column out of GROUP BY", "Getting a self-join condition backwards", "Using LIKE without a wildcard", "Running a destructive change without a transaction or a row-count check"],
  subs=[("Filtering, patterns and top-N", "LIKE, IN, BETWEEN, ORDER BY with LIMIT or FETCH FIRST."),
        ("Multi-table and self joins", "Joining several tables, finding unmatched rows, self-joins."),
        ("Grouping with HAVING", "Multi-column GROUP BY and filtering groups with HAVING."),
        ("Subqueries and CTEs", "Scalar and IN subqueries; WITH clauses for readable steps."),
        ("Safe data changes", "INSERT, UPDATE, DELETE inside a transaction with checks.")])

S(2, 1, 'apply', "You need customers whose last_name starts with 'Mc'. Which WHERE clause works?", [
  ("WHERE last_name LIKE 'Mc%'", "Correct: % matches any trailing characters."),
  ("WHERE last_name LIKE '%Mc'", "This matches names ending in 'Mc'."),
  ("WHERE last_name = 'Mc%'", "= compares literally; % is only a wildcard with LIKE."),
  ("WHERE last_name LIKE 'Mc_'", "_ matches exactly one character, so only three-letter names like 'McX' match.")],
  k="LIKE prefix pattern", d=0.3)
S(2, 1, 'apply', "Which query returns the 5 highest-paid employees (PostgreSQL)?", [
  ("SELECT name, salary FROM employees ORDER BY salary DESC LIMIT 5;", "Correct: sort high to low, then keep 5 rows."),
  ("SELECT name, salary FROM employees ORDER BY salary LIMIT 5;", "Ascending order returns the 5 lowest-paid."),
  ("SELECT name, salary FROM employees WHERE salary = MAX(salary) LIMIT 5;", "Aggregates are not allowed in WHERE; this raises an error."),
  ("SELECT name, salary FROM employees GROUP BY salary LIMIT 5;", "Grouping by salary is invalid with a non-aggregated name and does not sort.")],
  k="top-N query", d=0.3)
S(2, 2, 'apply', "Which query lists customers who have never placed an order?", [
  ("SELECT c.id FROM customers c LEFT JOIN orders o ON o.customer_id = c.id WHERE o.id IS NULL;", "Correct: the anti-join keeps customers with no matching order."),
  ("SELECT c.id FROM customers c JOIN orders o ON o.customer_id = c.id WHERE o.id IS NULL;", "An INNER JOIN only keeps matches, so o.id is never NULL and nothing comes back."),
  ("SELECT c.id FROM customers c LEFT JOIN orders o ON o.customer_id = c.id WHERE o.id IS NOT NULL;", "This returns customers who do have orders."),
  ("SELECT c.id FROM customers c CROSS JOIN orders o WHERE o.customer_id <> c.id;", "This pairs every customer with other people's orders; it does not find missing orders.")],
  k="anti-join customers without orders", d=0.45)
S(2, 2, 'apply', "employees(employee_id, name, manager_id). Which join lists each employee next to their manager's name?", [
  ("FROM employees e JOIN employees m ON e.manager_id = m.employee_id", "Correct: the employee's manager_id points at the manager's employee_id."),
  ("FROM employees e JOIN employees m ON e.employee_id = m.employee_id", "This joins every row to itself."),
  ("FROM employees e JOIN employees m ON e.manager_id = m.manager_id", "This pairs colleagues who share a manager."),
  ("FROM employees e JOIN employees m ON m.manager_id = e.employee_id", "This is the reverse: it lists each person's direct reports.")],
  k="self-join manager", d=0.45)
S(2, 3, 'apply', "Which query returns departments with more than 10 employees?", [
  ("SELECT dept_id FROM employees GROUP BY dept_id HAVING COUNT(*) > 10;", "Correct: HAVING filters groups by an aggregate."),
  ("SELECT dept_id FROM employees WHERE COUNT(*) > 10 GROUP BY dept_id;", "Aggregates cannot be used in WHERE."),
  ("SELECT dept_id FROM employees GROUP BY dept_id WHERE COUNT(*) > 10;", "WHERE cannot come after GROUP BY, and it cannot hold aggregates."),
  ("SELECT dept_id, COUNT(*) > 10 FROM employees GROUP BY dept_id;", "This returns a true/false column for every department instead of filtering.")],
  k="HAVING count filter", d=0.3)
S(2, 3, 'apply', "You need total sales per region per year from orders(region, order_date, amount). Which GROUP BY is correct?", [
  ("SELECT region, EXTRACT(YEAR FROM order_date) AS yr, SUM(amount) FROM orders GROUP BY region, EXTRACT(YEAR FROM order_date);", "Correct: every non-aggregated expression in SELECT is grouped."),
  ("SELECT region, EXTRACT(YEAR FROM order_date) AS yr, SUM(amount) FROM orders GROUP BY region;", "The year expression is not grouped, so most engines reject this."),
  ("SELECT region, EXTRACT(YEAR FROM order_date) AS yr, SUM(amount) FROM orders GROUP BY region, order_date;", "Grouping by the full date gives one row per day, not per year."),
  ("SELECT region, EXTRACT(YEAR FROM order_date) AS yr, SUM(amount) FROM orders GROUP BY SUM(amount);", "You cannot group by an aggregate.")],
  k="multi-column GROUP BY", d=0.4)
S(2, 4, 'apply', "Which query lists employees who earn more than the company average salary?", [
  ("SELECT name FROM employees WHERE salary > (SELECT AVG(salary) FROM employees);", "Correct: a scalar subquery works out the average once."),
  ("SELECT name FROM employees WHERE salary > AVG(salary);", "Aggregates are not allowed directly in WHERE."),
  ("SELECT name FROM employees HAVING salary > AVG(salary);", "Without GROUP BY this treats the table as one group, and name and salary are not aggregated."),
  ("SELECT name FROM employees WHERE salary > ALL (SELECT AVG(salary) FROM employees GROUP BY dept_id);", "This finds people above every department's average, which is a different question.")],
  k="scalar subquery vs average", d=0.4)
S(2, 4, 'apply', "Which statement correctly uses a CTE to count orders placed in the last 30 days (PostgreSQL)?", [
  ("WITH recent AS (SELECT * FROM orders WHERE order_date >= CURRENT_DATE - 30) SELECT COUNT(*) FROM recent;", "Correct: WITH name AS (query), then the main query uses it."),
  ("SELECT COUNT(*) FROM recent WITH recent AS (SELECT * FROM orders WHERE order_date >= CURRENT_DATE - 30);", "The WITH clause has to come before the main query."),
  ("WITH recent = (SELECT * FROM orders WHERE order_date >= CURRENT_DATE - 30) SELECT COUNT(*) FROM recent;", "A CTE uses AS, not =."),
  ("CREATE CTE recent AS SELECT * FROM orders WHERE order_date >= CURRENT_DATE - 30; SELECT COUNT(*) FROM recent;", "CREATE CTE is not SQL; that would have to be a view or a temporary table.")],
  k="CTE syntax", d=0.3)
S(2, 5, 'apply', "Raise the price of every product in category 'Books' by 10%. Which statement is correct?", [
  ("UPDATE products SET price = price * 1.10 WHERE category = 'Books';", "Correct: multiply the current price and limit it to Books."),
  ("UPDATE products SET price = 10% WHERE category = 'Books';", "% is not a percentage literal, and this would overwrite the price anyway."),
  ("UPDATE products SET price = price * 1.10;", "With no WHERE, every product is changed."),
  ("UPDATE products SET price + 10% WHERE category = 'Books';", "SET needs column = expression; this is a syntax error.")],
  k="UPDATE percentage", d=0.25)
S(2, 5, 'apply', "You must delete test orders (is_test = true) from production. Which approach is safest?", [
  ("Run the DELETE inside a transaction, check the row count, then COMMIT or ROLLBACK", "Correct: BEGIN; DELETE FROM orders WHERE is_test = true; check the reported row count; then COMMIT, or ROLLBACK if it is unexpected. A transaction lets you check the impact before making it permanent."),
  ("TRUNCATE orders WHERE is_test = true;", "TRUNCATE takes no WHERE clause and removes every row."),
  ("DELETE FROM orders; then re-insert the real orders from last night's backup straight away", "This is risky, slow, and loses changes made since the backup."),
  ("DROP TABLE orders; then recreate it with only real orders", "This destroys the structure, constraints and grants.")],
  k="safe delete in transaction", d=0.3)

# ---------------- L3 Practitioner ----------------
L(3,
  know="Join cardinality and fan-out, three-valued logic with NULL, window functions (ROW_NUMBER, RANK, SUM OVER with frames), how indexes are used and when they are not, isolation basics and lost updates, implicit type rules such as integer division.",
  do="Diagnoses queries that run but return wrong numbers; rewrites them correctly; uses window functions for rankings and running totals; reads EXPLAIN output to see why an index is ignored.",
  indep="Owns query correctness and performance for their team's work without supervision; escalates design-level problems.",
  scope="Production reporting and application queries on tables with millions of rows; varied and partly ambiguous requirements.",
  oos="Designing indexing and partitioning strategies, choosing isolation levels for a system, schema-change strategy (L4).",
  mistakes=["Summing across a join that repeats parent rows", "Using NOT IN against a column that can be NULL", "Filtering a LEFT JOIN's right table in WHERE", "Relying on the default window frame for running totals", "Wrapping an indexed column in a function"],
  subs=[("Join cardinality and filter placement", "Fan-out duplicates and outer-join filters that silently become inner joins."),
        ("NULL and type pitfalls", "Three-valued logic, NOT IN with NULL, integer division and implicit casts."),
        ("Window functions", "ROW_NUMBER, RANK, running totals and frame clauses."),
        ("Indexes and query plans", "Why an index is or is not used; reading EXPLAIN."),
        ("Concurrency and correctness", "Lost updates and atomic update patterns.")])

S(3, 1, 'analyse_debug', "Each customer's total is roughly double what finance expects. What is the most likely cause?", [
  ("The payments join repeats each order once per payment", "Correct: Orders with more than one payment are repeated once per payment row, so o.amount is summed several times. The payments join fans out the order rows. Aggregate payments per order first, or remove the join."),
  ("SUM ignores NULL amounts, which inflates the total", "Ignoring NULLs can only lower a sum, not raise it."),
  ("GROUP BY c.id should be GROUP BY c.name", "Grouping by name could merge customers, but that would not double every total."),
  ("JOIN should be LEFT JOIN so that unpaid orders are counted", "That adds unpaid orders; it does not explain totals being inflated.")],
  k="join fan-out double counting", d=0.5,
  code="SELECT c.id, SUM(o.amount) AS total\nFROM customers c\nJOIN orders o   ON o.customer_id = c.id\nJOIN payments p ON p.order_id = o.id\nGROUP BY c.id;", lang="sql")
S(3, 1, 'analyse_debug', "This query is meant to list every customer, with their shipped orders where they have any. Customers with no shipped orders are missing. Why?", [
  ("The WHERE filter on o.status removes the unmatched rows; move it into ON", "Correct: The WHERE filter on o.status rejects the NULL rows the LEFT JOIN made, so it behaves like an INNER JOIN. Move the condition into the ON clause. Unmatched rows have o.status NULL, and the WHERE test drops them."),
  ("LEFT JOIN only works when the right table has an index on customer_id", "Indexes change speed, never results."),
  ("The status value has to be uppercase 'SHIPPED'", "Case could hide some rows, but it would not single out customers with no shipped orders."),
  ("A LEFT JOIN needs GROUP BY to keep unmatched rows", "GROUP BY has nothing to do with keeping outer rows.")],
  k="outer join WHERE filter", d=0.5,
  code="SELECT c.name, o.id\nFROM customers c\nLEFT JOIN orders o ON o.customer_id = c.id\nWHERE o.status = 'shipped';", lang="sql")
S(3, 2, 'analyse_debug', "This returns zero rows, even though many products are clearly not discontinued. What is the cause?", [
  ("discontinued.product_id contains at least one NULL, so 'id NOT IN (..., NULL)' is never TRUE", "Correct: x <> NULL is UNKNOWN. Use NOT EXISTS, or filter the NULLs out of the subquery."),
  ("NOT IN cannot be used with subqueries", "NOT IN with a subquery is valid SQL."),
  ("The subquery needs DISTINCT", "Duplicates do not change NOT IN results."),
  ("products.id and discontinued.product_id must have identical column names for NOT IN to compare them", "Column names do not need to match in a comparison.")],
  k="NOT IN with NULL", d=0.6,
  code="SELECT * FROM products\nWHERE id NOT IN (SELECT product_id FROM discontinued);", lang="sql")
S(3, 2, 'analyse_debug', "completed is an integer 0/1 column. The completion rate always shows 0 (PostgreSQL). Why?", [
  ("Integer division truncates the result to 0 before the * 100", "Correct: SUM and COUNT both return integers, so the division is integer division and truncates to 0 before * 100. Cast first, e.g. 100.0 * SUM(completed) / COUNT(*)."),
  ("COUNT(*) includes NULL rows, so the denominator is too large", "That would lower the rate, not make it exactly 0."),
  ("Aliases cannot be used for calculated columns", "Aliases on expressions are allowed."),
  ("SUM ignores rows where completed = 0", "SUM includes zeros; they just add nothing.")],
  k="integer division", d=0.45,
  code="SELECT SUM(completed) / COUNT(*) * 100 AS completion_pct\nFROM course_enrolments;", lang="sql")
S(3, 3, 'analyse_debug', "Two orders from the same customer on the same date show the same running_total, already including both amounts. Why?", [
  ("The default RANGE frame treats rows with the same date as peers", "Correct: With ORDER BY and no frame, the default frame is RANGE ... CURRENT ROW, so rows tied on order_date are peers and included together. Use ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW with a unique tie-breaker, such as order_id."),
  ("PARTITION BY resets the total for every row", "Partitions reset per customer, not per row."),
  ("SUM() OVER only works on numeric(10,2) columns, so the amounts are rounded together", "The data type is unrelated to tie behaviour."),
  ("The query needs GROUP BY customer_id", "GROUP BY would collapse the rows and remove the running total.")],
  k="window frame ties", d=0.7,
  code="SELECT customer_id, order_date, amount,\n       SUM(amount) OVER (PARTITION BY customer_id ORDER BY order_date) AS running_total\nFROM orders;", lang="sql")
S(3, 3, 'analyse_debug', "Meant to return each customer's latest order, this returns two rows for some customers. What is wrong?", [
  ("RANK gives ties the same rank; use ROW_NUMBER with a tie-breaker", "Correct: RANK gives tied rows the same rank, so two orders at the same latest timestamp both get rank 1. Use ROW_NUMBER with a tie-breaker. ROW_NUMBER() OVER (... ORDER BY created_at DESC, id DESC) always gives exactly one row with value 1."),
  ("PARTITION BY should be GROUP BY", "PARTITION BY is the right construct inside a window function."),
  ("DESC should be ASC", "ASC would return the earliest order, and ties would remain."),
  ("Window functions cannot be filtered from an outer query", "Filtering a window result from an outer query is the standard pattern.")],
  k="RANK vs ROW_NUMBER latest", d=0.55,
  code="SELECT * FROM (\n  SELECT o.*, RANK() OVER (PARTITION BY customer_id ORDER BY created_at DESC) AS rk\n  FROM orders o\n) t WHERE rk = 1;", lang="sql")
S(3, 4, 'analyse_debug', "There is a B-tree index on users(email), yet EXPLAIN shows a sequential scan for this query. Why?", [
  ("lower(email) cannot use a plain index on email", "Correct: The index stores raw email values, but the filter is on lower(email), so it cannot use that index. Add an expression index on lower(email), or store emails normalised. Functions on an indexed column hide it from a plain index."),
  ("B-tree indexes cannot be used for equality tests", "Equality is exactly what B-trees are best at."),
  ("The literal must be written in uppercase", "Case in the literal does not affect whether the index is used."),
  ("Indexes only work on numeric columns", "Text columns are indexed all the time.")],
  k="function on indexed column", d=0.5,
  code="SELECT * FROM users WHERE lower(email) = 'a.b@example.com';", lang="sql")
S(3, 4, 'analyse_debug', "Index ix(customer_id, order_date) exists on a 50-million-row table. This query does not use it efficiently. Why?", [
  ("The query does not filter the index's leading column, customer_id", "Correct: The query does not filter the leading column, customer_id, so the composite index cannot be used for a range seek on order_date alone. B-tree composite indexes are searched from the leftmost column. Add an index that leads with order_date."),
  ("Composite indexes only help ORDER BY, never WHERE, so the filter cannot use it", "They support WHERE on leading columns."),
  ("The date literal disables all indexes", "A typed date literal is fine."),
  ("COUNT(*) always reads the whole table", "COUNT(*) can use an index-only scan when a suitable index exists.")],
  k="leading column composite index", d=0.55,
  code="SELECT COUNT(*) FROM orders WHERE order_date >= DATE '2026-11-01';", lang="sql")
S(3, 5, 'analyse_debug', "Two checkout requests run this code at the same moment for the last item in stock. Both checkouts succeed, so the single item is sold twice. What is the flaw?", [
  ("A lost update: both read qty = 1 before either writes", "Correct: Read-then-write lost update: both read qty = 1 and both write 0. Use an atomic UPDATE ... SET qty = qty - 1 WHERE id = 42 AND qty > 0 and check the row count, or use SELECT ... FOR UPDATE. The decision has to be made atomically in the database."),
  ("The UPDATE needs a COMMIT inside the application loop", "Committing sooner does not stop both sessions from reading the same old value."),
  ("Primary key lookups are not allowed in UPDATE statements", "They are allowed and common."),
  ("qty should be stored as text", "The data type is not the problem; the race is.")],
  k="lost update stock", d=0.6,
  code="-- application pseudo-code, READ COMMITTED\nqty = SELECT qty FROM stock WHERE id = 42;\nIF qty > 0 THEN\n   UPDATE stock SET qty = :qty_minus_one WHERE id = 42;\nEND IF;", lang="sql")
S(3, 2, 'analyse_debug', "A report shows 0 customers in the 'unknown' segment, although many customers have segment NULL. Why?", [
  ("segment = NULL is never true; use segment IS NULL", "Correct: CASE WHEN segment = NULL is never true, so NULL rows fall through to ELSE 'known'. Use WHEN segment IS NULL. Comparing with NULL using = is UNKNOWN, not TRUE."),
  ("CASE expressions skip rows with NULLs", "CASE evaluates every row; the comparison inside it is the problem."),
  ("GROUP BY cannot group on a CASE expression", "Grouping by an expression or its position is allowed."),
  ("COUNT(*) does not count NULL rows", "COUNT(*) counts every row.")],
  k="CASE = NULL", d=0.45,
  code="SELECT CASE WHEN segment = NULL THEN 'unknown' ELSE 'known' END AS seg, COUNT(*)\nFROM customers GROUP BY 1;", lang="sql")

# ---------------- L4 Advanced ----------------
L(4,
  know="Indexing and partitioning strategy, summary tables and materialised views, normalisation versus deliberate denormalisation, isolation levels and constraint-based integrity, set-based design, expand-contract schema changes, and bulk data lifecycle operations.",
  do="Designs the data access approach for a product area; reviews other people's SQL and schemas; picks between options with clear trade-offs; plans zero-downtime schema changes and large deletes.",
  indep="Sets direction for a team and guides others through complex work; brings in architects only for cross-system decisions.",
  scope="Systems with hundreds of millions of rows, concurrent writers and strict correctness needs; several teams consuming the same data.",
  oos="Enterprise-wide SQL standards, platform and engine strategy, multi-tenant and compliance architecture (L5).",
  mistakes=["Adding indexes without considering write cost", "Relying on application checks instead of constraints for integrity", "Using float for money", "Row-by-row loops where one set-based statement would do", "Running one huge DELETE on a live table"],
  subs=[("Performance design", "Indexes, partial and composite indexes, summary tables, statistics."),
        ("Data modelling trade-offs", "Normalisation, snapshots and denormalisation, data types."),
        ("Concurrency and integrity", "Isolation levels, constraints and preventing races."),
        ("Set-based design and review", "Spotting procedural anti-patterns and a structured tuning method."),
        ("Schema change and data lifecycle", "Expand-contract migrations, batching and partition management.")])

S(4, 1, 'tradeoff_scenario', "A dashboard runs every 5 minutes, aggregating daily revenue from a 500-million-row fact table that is loaded once a night. It takes 90 seconds each time. What is the best option?", [
  ("A daily summary table refreshed after the nightly load", "Correct: Build a daily summary table or materialised view refreshed after the nightly load, and point the dashboard at it. The data changes once a day, so pre-aggregating removes repeated work at almost no cost."),
  ("Add an index on every column of the fact table", "This slows the nightly load and still aggregates 500 million rows."),
  ("Raise the dashboard's query timeout to 5 minutes", "This hides the cost and keeps the database busy all day."),
  ("Run the dashboard query with dirty reads (READ UNCOMMITTED/NOLOCK)", "That does not reduce the aggregation work, and it risks inconsistent numbers.")],
  k="summary table vs repeated aggregate", d=0.45)
M(4, 1, "A 300-million-row tickets table: about 2% of rows have status = 'open'. This query is slow. Which changes are likely to help? Select all that apply.", ok=[
  ("Create a composite index on (status, created_at)", "Correct: it seeks to the open rows and reads created_at in order for the LIMIT."),
  ("Create a partial index on created_at WHERE status = 'open'", "Correct: a small index covering only the 2% of open rows, already in order."),
  ("Run ANALYZE so the planner knows how selective status = 'open' is", "Correct: stale statistics often cause bad plan choices.")], bad=[
  ("Rewrite the filter as DATE(created_at) > CURRENT_DATE - 7 for readability", "Wrapping the column in a function blocks the index range scan."),
  ("Remove LIMIT 50 and filter the rows in the application", "This moves more rows over the network and gives up the early stop."),
  ("Add SELECT DISTINCT to reduce the rows returned", "DISTINCT adds a sort or hash step; the rows are already unique.")],
  k="index options for open tickets", d=0.55, s=120,
  code="SELECT * FROM tickets\nWHERE status = 'open' AND created_at > now() - interval '7 days'\nORDER BY created_at DESC LIMIT 50;", lang="sql")
S(4, 2, 'tradeoff_scenario', "In an order system, should orders store the shipping address or only point to customer.address_id?", [
  ("Snapshot the address on the order; keep the customer's address normalised", "Correct: Copy (snapshot) the shipping address onto the order, and keep the customer's current address normalised in its own table. The shipping address is a historical fact of the order; later edits to the customer must not change past orders."),
  ("Reference customer.address_id only, because any duplication breaks third normal form", "Then past orders would show addresses they were never shipped to."),
  ("Store the address only on orders and remove it from customers", "New orders could not prefill an address, and the customer data would be scattered."),
  ("Store the address as JSON in a log table and rebuild it when needed", "This adds complexity and loses constraints for no benefit.")],
  k="snapshot vs reference address", d=0.5)
S(4, 2, 'spot_the_flaw', "Review this table design for card payments. What is the most serious flaw?", [
  ("amount uses binary floating point, which cannot store money exactly", "Correct: amount is a binary floating-point type, so values like 0.10 cannot be stored exactly and totals drift. Use numeric(12,2) or integer minor units. Money needs exact decimal arithmetic."),
  ("currency should be text instead of char(3)", "ISO 4217 currency codes are exactly 3 letters, so char(3) with a CHECK is reasonable."),
  ("bigint identity is too large for an id", "bigint is a sensible default for high-volume tables."),
  ("paid_at should be timestamp without time zone so all regions store the same local value", "timestamptz is the better choice for events from many regions.")],
  k="float money flaw", d=0.4,
  code="CREATE TABLE payment (\n  id        bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,\n  order_id  bigint NOT NULL REFERENCES orders(id),\n  amount    double precision NOT NULL,\n  currency  char(3) NOT NULL,\n  paid_at   timestamptz NOT NULL\n);", lang="sql")
S(4, 3, 'tradeoff_scenario', "A room-booking service sometimes double-books a room when two requests arrive together. What is the most robust fix (PostgreSQL)?", [
  ("An exclusion constraint that makes the database reject overlapping bookings", "Correct: Add an exclusion constraint on (room_id, booking period) so the database itself rejects overlaps, and retry or report on conflict. The constraint holds no matter how many app servers or what isolation level is used."),
  ("Check for overlaps in the application, then insert, under READ COMMITTED", "Two requests can both pass the check before either inserts."),
  ("Switch to READ UNCOMMITTED so each request sees the other's booking", "PostgreSQL treats READ UNCOMMITTED as READ COMMITTED, and dirty reads would not prevent the race anyway."),
  ("Lock the whole bookings table for every read", "This kills concurrency for every room to fix a per-room conflict.")],
  k="double booking constraint", d=0.6)
M(4, 3, "Which statements about PostgreSQL's default READ COMMITTED isolation are true? Select all that apply.", ok=[
  ("Each statement sees a snapshot taken when that statement starts", "Correct: the snapshot is per statement, not per transaction."),
  ("Two transactions can read the same row and then both update it based on stale values unless locks or atomic updates are used", "Correct: this is the classic lost-update risk."),
  ("Dirty reads of uncommitted data cannot happen", "Correct: PostgreSQL never exposes uncommitted data.")], bad=[
  ("Repeating the same SELECT within one transaction always returns identical results", "Other transactions can commit in between; that guarantee needs REPEATABLE READ."),
  ("It prevents phantom rows from appearing in repeated range queries", "Phantoms are possible under READ COMMITTED."),
  ("It takes a table lock for every SELECT", "SELECTs use MVCC snapshots and do not block writers.")],
  k="read committed facts", d=0.6, s=120)
S(4, 4, 'spot_the_flaw', "Review this nightly job, which recalculates loyalty tiers for 2 million customers in 3 hours. What is the main design flaw?", [
  ("It works row by row instead of using one set-based UPDATE", "Correct: It processes row by row with a cursor; one set-based UPDATE joined to an aggregated spend subquery would do the same work in seconds or minutes. Row-by-row loops multiply round trips and per-statement overhead."),
  ("It should use a WHILE loop instead of FOR, which avoids opening a cursor", "Changing the loop type keeps the same row-by-row cost."),
  ("Tier names should be numeric codes", "Codes would not change the runtime meaningfully."),
  ("It should COMMIT after every row", "Committing every row makes it slower and leaves the job half-done if it fails.")],
  k="RBAR cursor flaw", d=0.45,
  code="FOR r IN SELECT id FROM customers LOOP\n  SELECT SUM(amount) INTO v_spend FROM orders\n   WHERE customer_id = r.id AND order_date > now() - interval '1 year';\n  UPDATE customers\n     SET tier = CASE WHEN v_spend > 5000 THEN 'gold' WHEN v_spend > 1000 THEN 'silver' ELSE 'bronze' END\n   WHERE id = r.id;\nEND LOOP;", lang="plpgsql")
R(4, 4, "Put these steps for tuning a slow production query in the best order.", [
  ("Reproduce it with representative parameters and capture the actual plan (EXPLAIN ANALYZE, BUFFERS)", "Start from evidence of what really happens."),
  ("Compare estimated and actual row counts to find the step where estimates go wrong", "Misestimates usually point at the root cause."),
  ("Check statistics, indexes and query shape for that costly step", "Look for causes only once you know where the cost is."),
  ("Make one change at a time and re-measure against the baseline", "Isolating changes proves what fixed it and avoids regressions.")],
  k="tuning method order", d=0.5)
R(4, 5, "Rename orders.cust_no to orders.customer_id with zero downtime while several services read and write it. Put the expand-contract steps in order.", [
  ("Add the new column customer_id (nullable), with no change to existing readers", "Expand: an additive change is safe for everyone."),
  ("Dual-write both columns and backfill the existing rows in batches", "Keeps old and new in sync while history is copied."),
  ("Switch all readers to customer_id and verify", "Consumers move over while the old column still works."),
  ("Stop writing cust_no, then drop it", "Contract: remove the old column only when nothing uses it.")],
  k="expand contract rename", d=0.5)
M(4, 5, "You must remove 50 million rows older than 3 years from a busy 400-million-row events table. Which practices are appropriate? Select all that apply.", ok=[
  ("Delete in batches of manageable size (for example 10-50k rows), committing each batch", "Correct: short transactions limit locks, bloat and replication bursts."),
  ("If the table is partitioned by month, detach or drop the old partitions instead of deleting rows", "Correct: dropping a partition is near-instant and avoids row-level work."),
  ("Monitor replication lag and vacuum/autovacuum progress while it runs", "Correct: big deletes create dead tuples and WAL that can hurt replicas.")], bad=[
  ("Run a single DELETE in one transaction during peak hours to finish faster", "One huge transaction holds locks, bloats the table and floods replicas."),
  ("Disable all foreign keys permanently to speed it up", "This gives up integrity long after the job is done."),
  ("Copy the whole table to a CSV first, then TRUNCATE and reload only the recent rows while users keep writing", "Writes made during the reload are lost, and the table is effectively offline.")],
  k="bulk delete practice", d=0.5, s=120)

# ---------------- L5 Authority ----------------
L(5,
  know="Enterprise data architecture patterns (OLTP/OLAP separation, CDC, multi-tenancy), engine and portability strategy, SQL governance and review automation, privacy-by-design for relational data, and performance SLOs at scale.",
  do="Sets SQL and database standards across many teams; decides platform and architecture direction; leads high-risk migrations; represents the organisation in external forums and audits.",
  indep="Fully autonomous; is the escalation point for other experts and shapes practice beyond their own organisation.",
  scope="Organisation-wide estate of many databases and teams; regulatory, commercial and multi-year consequences.",
  oos="Nothing above this level; vendor-specific internals are covered by engine skills such as PostgreSQL or SQL Server.",
  mistakes=["Imposing standards with no automation, so they are ignored", "Big-bang rewrites of database logic", "Treating compliance as a reporting-layer problem only", "Picking a tenancy model without regard to tenant count and isolation needs", "Setting performance goals without measurable SLOs"],
  subs=[("SQL standards and governance", "Coding standards, automated review, ownership and exceptions."),
        ("Platform and engine strategy", "Portability, engine-specific features, modernising database logic."),
        ("Data architecture at scale", "Separating workloads, CDC, multi-tenancy patterns."),
        ("Performance and reliability strategy", "SLOs, capacity and high-risk migrations."),
        ("Security and privacy by design", "Least privilege, masking, row-level security, erasure.")])

RUB_TRADE = "Names the key trade-off"
J(5, 3, 'case_study', "Analysts run heavy ad-hoc reports directly on the primary PostgreSQL database of a customer-facing app. Checkout p95 latency doubles at month end. As the database authority, which direction do you set? Choose one and justify it in 3-5 sentences.", [
  ("Move analytics to a replica or warehouse, with an agreed freshness SLA", "Correct: Move analytics off the primary to a replica or warehouse fed by CDC/replication, with an agreed data-freshness SLA. Separates the workloads so neither harms the other, and makes freshness an explicit agreement."),
  ("Give analysts a lower statement_timeout on the primary so that long reports are cancelled early", "This limits the damage but blocks legitimate analysis and keeps the contention."),
  ("Scale the primary up to a bigger server", "It costs more and only delays the problem; mixed workloads still compete."),
  ("Allow analyst queries only between 10 pm and 6 am", "The business loses daytime insight, and month-end peaks remain.")],
  rubric=[("Workload separation", 2, "Explains why OLTP and analytical workloads should be isolated (locks, I/O, cache, CPU)", "Mentions performance with no mechanism", "No reasoning about workloads"),
          ("Freshness and cost trade-off", 2, "Names replica lag or warehouse latency, and agreeing a freshness SLA with the business", "Mentions lag but no agreement or cost", "Ignores data freshness"),
          ("Rollout and governance", 1, "Mentions a migration path, ownership or access rules for the new store", "Vague 'set it up'", "Nothing on rollout")],
  strong="Analytical scans compete with checkout for CPU, I/O and buffer cache, so limits on the primary only treat the symptom. Streaming changes into a replica or warehouse isolates the workloads. The cost is data that is minutes old, so I'd agree a freshness SLA with finance and move dashboards over in stages.",
  weak="Use a warehouse because it is faster.", k="separate OLTP and analytics", d=0.55)
J(5, 1, 'tradeoff_scenario', "40 product teams write SQL with no common standard. Production incidents from unsafe migrations and injection bugs are rising. What do you put in place? Choose one and justify it briefly.", [
  ("A short standard enforced by linting and migration checks in CI", "Correct: A short shared standard enforced automatically: a linter plus migration checks in CI, parameterised-query rules and a documented exception process. Automation scales to 40 teams, and a small rule set gets adopted."),
  ("A detailed 60-page SQL manual that a central DBA team reviews by hand for every pull request", "The central team becomes a bottleneck, and teams route around it."),
  ("Let each team choose its own conventions", "This keeps the incident patterns that triggered the problem."),
  ("Ban hand-written SQL and require one ORM everywhere", "ORMs can still emit unsafe migrations and raw queries; a blanket ban ignores legitimate needs.")],
  rubric=[("Scalability of enforcement", 2, "Argues automation in CI scales where manual review does not", "Mentions tooling without the reason", "No enforcement reasoning"),
          ("Targets the actual incidents", 2, "Ties rules to the migration-safety and injection incidents", "Generic quality talk", "Unrelated rules"),
          ("Adoption and exceptions", 1, "Covers a small rule set, ownership and an exception path", "Mentions training only", "Ignores adoption")],
  strong="Manual review cannot keep up with 40 teams, so the standard must run in CI. I'd start with rules that map to our incidents: parameterised queries, and migration checks for locking and reversibility. A short exception process keeps teams moving without silently bypassing the rules.",
  weak="Write a standard and tell teams to follow it.", k="enterprise SQL standard enforcement", d=0.5)
J(5, 2, 'case_study', "A 15-year-old ERP keeps most business rules in 1,200 stored procedures. Leadership wants to move to cloud services. What strategy do you recommend? Choose and justify.", [
  ("Migrate in tested slices; keep integrity rules in the database", "Correct: Migrate incrementally: keep data-integrity rules (constraints, keys) in the database, move business workflow logic into tested services slice by slice, with characterisation tests before each move. Lowers risk, keeps integrity close to the data and gives the move evidence."),
  ("Rewrite all 1,200 procedures into services in one programme and switch over on a single weekend", "A big-bang cut-over has very high failure risk, and there is no safety net."),
  ("Keep all logic in procedures forever and lift-and-shift the database", "This avoids risk now but blocks the modernisation goals and locks in the engine."),
  ("Remove all database constraints first so the logic becomes portable", "This gives up data integrity, which is the hardest thing to rebuild.")],
  rubric=[("Risk management", 2, "Explains why incremental, test-backed migration lowers risk compared with big-bang", "Says 'incremental' without the reason", "No risk reasoning"),
          ("Where logic belongs", 2, "Separates integrity rules (keep in DB) from workflow logic (move to services)", "Treats all logic the same", "Wrong placement"),
          ("Evidence and sequencing", 1, "Mentions characterisation tests, slicing by business capability or measuring progress", "Mentions testing generally", "Nothing")],
  strong="I'd strangle the procedures by business capability, writing characterisation tests that pin down current behaviour before each slice moves. Keys and check constraints stay in the database because they protect every writer. Workflow logic moves to services, where it is easier to test and deploy.",
  weak="Rewrite everything in Java.", k="stored procedure modernisation", d=0.6)
J(5, 5, 'case_study', "Analysts need customer-level analysis on a database that holds personal data covered by India's DPDP Act and GDPR. Which access model do you mandate? Choose and justify.", [
  ("Governed views with masking and row-level security, with access logged", "Correct: Role-based access through governed views with column masking and row-level security, with access logged and reviewed. Least privilege, the access needed for analysis and auditability all in one model."),
  ("Copy production into an analyst sandbox each night with full data", "This multiplies copies of personal data with weaker controls."),
  ("Give all analysts one shared service account with read access", "There is no accountability, and access cannot be traced to a person."),
  ("Email filtered CSV extracts on request", "Uncontrolled copies spread, with no audit trail or expiry.")],
  rubric=[("Least privilege and minimisation", 2, "Explains masking or RLS limiting data to the purpose", "Mentions security in general", "None"),
          ("Accountability", 2, "Individual identities, logging and periodic access review", "Mentions logging only", "None"),
          ("Usability trade-off", 1, "Acknowledges analysts' needs, e.g. pseudonymous keys for joins", "Brief mention", "None")],
  strong="Analysts get personal roles that query governed views, where direct identifiers are masked and RLS limits rows to their remit. Pseudonymous keys still let them join and analyse. Every query is logged, and access is reviewed each quarter, which gives the auditors their evidence under DPDP and GDPR.",
  weak="Restrict access to senior analysts.", k="PII analytics access model", d=0.55)
J(5, 4, 'tradeoff_scenario', "A 2 TB core table must move to a new schema, and the business allows under 5 minutes of downtime. Which approach do you approve? Choose and justify.", [
  ("Online migration: backfill, sync via CDC, verify, then cut over with rollback", "Correct: Online migration: build the new structure, backfill in batches, keep it in sync with CDC or dual-write, verify with counts and checksums, cut over with a rehearsed rollback plan. The only option that meets the downtime limit, with verification and a way back."),
  ("pg_dump and restore into the new schema over a weekend maintenance window", "A 2 TB dump and restore takes far longer than 5 minutes."),
  ("Run ALTER TABLE statements in place during business hours", "Rewriting ALTERs lock and rewrite 2 TB, causing a long outage."),
  ("Create the new schema empty and let the application fill it gradually as users touch records", "Untouched history never moves, and reads become inconsistent.")],
  rubric=[("Meets the downtime constraint", 2, "Shows why only the online approach fits in 5 minutes", "Asserts it without the reason", "Ignores the constraint"),
          ("Verification", 2, "Counts, checksums or shadow reads before cut-over", "Mentions testing generally", "None"),
          ("Rollback", 1, "A rehearsed rollback or keeping the old path warm", "Mentions backup only", "None")],
  strong="Only an online migration fits a 5-minute window, because copying 2 TB offline takes hours. I'd backfill in batches while CDC keeps the new table current, then compare counts and checksums for each partition. The cut-over is a rehearsed switch with the old path kept in sync, so we can roll back.",
  weak="Use a weekend window and restore if it fails.", k="large table online migration", d=0.6)
S(5, 2, 'strategy_standards', "Your company runs PostgreSQL, SQL Server and Snowflake. What is the most sensible portability policy for SQL code?", [
  ("A portable core by default, with engine-specific features allowed where documented", "Correct: Write a portable ANSI core by default, and allow engine-specific features where they bring clear value, isolated behind documented boundaries. Keeps freedom to move where it matters without giving up each engine's strengths."),
  ("Forbid any engine-specific syntax everywhere", "This throws away important features (e.g. window frame options, MERGE variants, JSONB) for portability that may never be used."),
  ("Standardise on whatever each team prefers", "Portability then varies by accident, not by decision."),
  ("Rewrite all SQL into one engine's dialect to avoid confusion between teams and tools", "This forces a massive migration with no business case.")],
  k="SQL portability policy", d=0.45)
S(5, 3, 'strategy_standards', "A B2B SaaS has 5,000 small tenants, a few of them large, on PostgreSQL. Which default tenancy model do you set?", [
  ("Shared schema with tenant_id and row-level security, isolating outliers", "Correct: Shared schema with a tenant_id on every table, enforced by row-level security, with an option to move very large or regulated tenants to dedicated databases. Efficient for many small tenants, with an escape hatch for outliers."),
  ("One database per tenant for all 5,000", "Running migrations, connections and monitoring across 5,000 databases is costly."),
  ("One schema per tenant in a single database", "Thousands of schemas strain the catalogue and make migrations slow."),
  ("Shared tables without tenant_id, filtering by customer name in the app", "There is no enforceable isolation, so data leaks are likely.")],
  k="multi-tenant model", d=0.55)
S(5, 4, 'strategy_standards', "How should database performance expectations be set for a portfolio of critical applications?", [
  ("Measurable SLOs (e.g. p95 latency) per critical query class", "Correct: Define SLOs such as p95 and p99 latency for each critical query class, error budgets and capacity tests, tracked on shared dashboards. Measurable goals that link to user impact and drive investment decisions."),
  ("Require every query to finish in under 100 ms", "A blanket rule ignores what different workloads need and can't be met by batch work."),
  ("Tune only when users complain", "Reactive tuning lets problems reach customers."),
  ("Buy the largest server tier to avoid needing goals", "Cost is not a strategy, and nothing is measured.")],
  k="performance SLO strategy", d=0.4)
M(5, 1, "Which rules belong in an enterprise SQL code-review standard? Select all that apply.", ok=[
  ("Use explicit column lists instead of SELECT * in production code", "Correct: protects consumers from schema changes and cuts I/O."),
  ("Use parameterised queries; never build SQL by joining strings together with user input", "Correct: the main defence against SQL injection."),
  ("Every migration is reversible or has a documented rollback and lock-impact note", "Correct: makes schema changes safe to deploy.")], bad=[
  ("Always add NOLOCK or READ UNCOMMITTED hints for speed", "This trades correctness for speed and returns dirty or missing rows."),
  ("Never join more than two tables in a query", "This is arbitrary, and it pushes joins into slower application code."),
  ("Use cursors for any update that touches more than 100 rows", "Set-based updates are usually far more efficient.")],
  k="SQL review standard rules", d=0.45, s=120)
M(5, 5, "You are designing for 'right to erasure' requests across relational systems. Which design choices are sound? Select all that apply.", ok=[
  ("Keep a data map of every table, log and backup that holds personal data", "Correct: you cannot erase what you cannot find."),
  ("Use pseudonymous surrogate keys so analytics and facts can survive erasure of identifying attributes", "Correct: erases the person while keeping aggregate integrity."),
  ("Set retention periods with automated purge jobs, including a documented approach for backups", "Correct: limits how much data needs erasing and proves compliance.")], bad=[
  ("Set a soft-delete flag and keep the data indefinitely", "Hidden data is still personal data that has not been erased."),
  ("Keep all backups forever, in case of disputes", "Unlimited retention conflicts with storage-limitation principles."),
  ("Handle erasure only in the reporting layer by filtering out deleted users", "The source systems still hold the data.")],
  k="right to erasure design", d=0.55, s=120)
