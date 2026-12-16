from dsl import L, S, M, R, J
SKILL = 'DBS-043'  # Dimensional modelling

L(1,
  know="Facts and dimensions; grain; measures and additivity; star and snowflake schemas; date dimensions; dimension surrogate keys; SCD Type 1 and Type 2.",
  do="Reads a star schema, writes queries joining facts to dimensions and explains what a fact row represents.",
  indep="Works with guidance on an existing model.",
  scope="One data mart.",
  oos="Choosing grain and fact types, special dimensions and bus matrices (L2).",
  mistakes=["Calling every table a fact", "Not knowing the grain", "Summing non-additive measures", "Joining on source keys"],
  subs=[("Facts and measures", "Fact tables and additivity."),
        ("Dimensions", "Descriptive context and keys."),
        ("Schema shapes", "Star versus snowflake."),
        ("Grain", "What a fact row means."),
        ("Slowly changing dimensions", "Type 1 and Type 2.")])

S(1, 1, 'recall', "What does a fact table hold?", [
  ("Measurements from a business process", "Correct: e.g. quantities and amounts per sale."),
  ("Descriptions of customers and products", "That's dimensions."),
  ("Only true/false business rules", "Not what 'fact' means here."),
  ("Lookup lists of codes and labels", "Reference or dimension data.")],
  k="fact table meaning", d=0.2, s=35)
S(1, 1, 'recall', "Which measure is fully additive across all dimensions?", [
  ("Quantity sold", "Correct: can be summed by product, store and time."),
  ("Account balance at month end", "Semi-additive: not summable over time."),
  ("Unit price", "Non-additive: summing prices is meaningless."),
  ("Profit margin percentage", "Non-additive ratio.")],
  k="additive measure", d=0.35)
S(1, 2, 'recall', "What does a dimension table hold?", [
  ("Descriptive context for facts", "Correct: used to filter and group facts."),
  ("Numeric measurements of events", "That's facts."),
  ("Database indexes and statistics", "Physical metadata."),
  ("Error logs from the ETL process", "Operational data.")],
  k="dimension meaning", d=0.2, s=35)
S(1, 2, 'recall', "Why do warehouses use a date dimension rather than just a date column?", [
  ("It adds calendar attributes", "Correct: consistent calendars for every report."),
  ("Dates can't be stored in fact tables", "They can, as keys."),
  ("It makes the fact table bigger", "Not a goal."),
  ("It stops time zones affecting dates", "A date dimension doesn't change time zone handling.")],
  k="date dimension purpose", d=0.3, s=35)
S(1, 2, 'recall', "What is a dimension's surrogate key?", [
  ("A warehouse-assigned integer key", "Correct: independent of source keys; enables history."),
  ("The customer number from the CRM", "That's the natural/business key."),
  ("A key used only in staging tables", "Used in the dimension and facts."),
  ("A key that encrypts the dimension's rows", "Keys in modelling identify rows; they don't encrypt.")],
  k="dimension surrogate key", d=0.3, s=35)
S(1, 3, 'recall', "What is a star schema?", [
  ("A fact table joined to flat dimensions", "Correct: dimensions are denormalised."),
  ("Dimensions split into many normalised tables", "That's a snowflake schema."),
  ("A single table holding all data", "That's a flat or one-big-table design."),
  ("Tables joined in a circle", "Not a schema type.")],
  k="star schema", d=0.2, s=30)
S(1, 3, 'recall', "What distinguishes a snowflake schema from a star?", [
  ("Dimensions are normalised into sub-tables", "Correct: e.g. Product to Category to Department."),
  ("It has several fact tables", "Stars can too."),
  ("It has no dimensions", "It has dimensions."),
  ("It is only used in Snowflake the product", "Unrelated to the vendor.")],
  k="snowflake schema", d=0.3, s=35)
S(1, 4, 'recall', "What is the 'grain' of a fact table?", [
  ("What one row represents", "Correct: e.g. one product line on one receipt."),
  ("How often the table is loaded", "That's load frequency."),
  ("The number of columns", "Not grain."),
  ("The data type of the measures", "Not grain.")],
  k="grain meaning", d=0.25, s=30)
S(1, 5, 'recall', "What does a Type 1 slowly changing dimension do when an attribute changes?", [
  ("Overwrites the old value", "Correct: no history kept."),
  ("Adds a new row with new dates", "That's Type 2."),
  ("Adds a 'previous value' column", "That's Type 3."),
  ("Deletes the row and inserts it again", "Neither Type 1 nor any SCD type deletes members.")],
  k="scd type 1", d=0.25, s=30)
S(1, 5, 'recall', "What does a Type 2 slowly changing dimension do when an attribute changes?", [
  ("Adds a new row and closes the old one", "Correct: each version gets its own surrogate key and dates."),
  ("Overwrites the value in place", "That's Type 1."),
  ("Stores the change in the fact table", "Facts don't hold dimension history."),
  ("Emails the data steward", "Not a modelling technique.")],
  k="scd type 2", d=0.3, s=35)

L(2,
  know="Declaring grain; transaction, periodic snapshot, accumulating snapshot and factless facts; SCD choice; degenerate, junk and role-playing dimensions; the bus matrix and conformed dimensions.",
  do="Designs a star schema for a business process, picking the grain, fact type and dimension techniques.",
  indep="Designs marts alone with review.",
  scope="One or two business processes.",
  oos="Diagnosing double counting, key and SCD problems (L3).",
  mistakes=["Choosing a coarse grain first", "Type 1 where history matters", "A dimension for every flag", "Separate date tables for each role"],
  subs=[("Grain and fact types", "Choosing grain and fact table type."),
        ("SCD choices", "Which change technique to use."),
        ("Special dimensions", "Degenerate, junk and role-playing."),
        ("Bus architecture", "Conformed dimensions across processes.")])

S(2, 1, 'apply', "For point-of-sale analysis, which grain should the sales fact use?", [
  ("One row per product line on each receipt", "Correct: the atomic grain answers the most questions."),
  ("One row per store per month", "Too coarse; loses basket and product detail."),
  ("One row per receipt, with products in a list", "Breaks additivity and product analysis."),
  ("One row per product per year", "Far too coarse.")],
  k="pos grain", d=0.35)
S(2, 1, 'apply', "Finance needs end-of-day stock on hand per product and warehouse. Which fact table type?", [
  ("A periodic snapshot", "Correct: one row per product, warehouse and day."),
  ("A transaction fact of stock movements only", "Needs summing all history for each balance."),
  ("A factless fact table", "Stock levels are measures."),
  ("An accumulating snapshot", "That tracks pipelines with milestones.")],
  k="periodic snapshot", d=0.4)
S(2, 1, 'apply', "Orders move through ordered, packed, shipped and delivered, and managers want time between steps. Which fact type?", [
  ("An accumulating snapshot", "Correct: one row per order with milestone dates, updated as it moves."),
  ("A periodic snapshot of all orders each day", "Heavy and indirect for durations."),
  ("A factless fact table", "Doesn't track milestones well."),
  ("A Type 2 order dimension", "Orders are events, not descriptions.")],
  k="accumulating snapshot", d=0.45)
S(2, 1, 'apply', "You must record which students attended which class sessions. There's nothing to measure. What do you build?", [
  ("A factless fact table", "Correct: rows record that the event happened; count them."),
  ("An attendance column on the student dimension", "Can't hold many sessions."),
  ("No table, since there are no measures", "The event itself is valuable."),
  ("A junk dimension of attendance flags", "Wrong technique.")],
  k="factless fact", d=0.4)
S(2, 2, 'apply', "Sales must be reported by the customer's region at the time of each sale. Customers sometimes move. Which SCD type?", [
  ("Type 2 for region", "Correct: past sales keep the region version they had."),
  ("Type 1 for region", "Overwrites; past sales move to the new region."),
  ("No dimension; store region text in a log", "Loses the link to facts."),
  ("Type 0 so region never changes", "Moves wouldn't be recorded.")],
  k="type 2 choice", d=0.4)
S(2, 2, 'apply', "A customer's name was misspelled in the source and has been corrected. What should the dimension do?", [
  ("Overwrite it (Type 1)", "Correct: errors aren't history worth keeping."),
  ("Add a new Type 2 version", "Creates fake history."),
  ("Keep the misspelling forever", "Reports stay wrong."),
  ("Create a separate corrections fact", "Overkill.")],
  k="type 1 correction", d=0.3)
S(2, 3, 'apply', "The order number is needed for drill-through but has no other attributes. Where does it go?", [
  ("In the fact table as a degenerate dimension", "Correct: no separate table needed."),
  ("In its own dimension with one column", "Pointless join."),
  ("In the date dimension", "Unrelated."),
  ("Nowhere; order numbers aren't analytical", "Users need them.")],
  k="degenerate dimension", d=0.4)
S(2, 3, 'apply', "Each sale has several small flags (gift wrap, payment type, channel). What do you do with them?", [
  ("Combine them into a junk dimension", "Correct: one small dimension of flag combinations."),
  ("Make a separate dimension for each flag", "Many tiny joins."),
  ("Leave them as text columns in the fact", "Bloats the fact."),
  ("Drop them", "Loses analysis.")],
  k="junk dimension", d=0.45)
S(2, 3, 'apply', "Orders have an order date and a ship date. How do you model the dates?", [
  ("One date dimension in two roles", "Correct: role-playing via two keys and views or aliases."),
  ("Two separate date tables with different calendars", "Duplicates and can drift."),
  ("Only the order date; derive ship date later", "Can't be derived."),
  ("Store both dates as text in the fact", "Loses calendar attributes.")],
  k="role playing date", d=0.4)
S(2, 4, 'apply', "Sales, returns and inventory marts all need Product and Store. What planning tool helps reuse them?", [
  ("An enterprise bus matrix", "Correct: processes against conformed dimensions."),
  ("A separate product table for each mart", "Breaks consistency."),
  ("A single fact table for all processes", "Mixes grains."),
  ("An ER diagram of the source systems", "Shows sources, not the warehouse bus.")],
  k="bus matrix", d=0.4)

L(3,
  know="Mixed-grain facts; semi-additive and non-additive measures; joining on surrogate keys; late-arriving and unknown members; bridge tables; mini-dimensions; conformance problems.",
  do="Diagnoses wrong numbers and model failures in stars and fixes the design.",
  indep="Owns correctness of marts for a domain.",
  scope="Production marts and semantic models.",
  oos="Choosing modelling approaches and standards across the enterprise (L4-L5).",
  mistakes=["Mixed grain in one fact", "Summing balances over time", "Dropping facts with missing keys", "Averaging percentages"],
  subs=[("Grain and additivity", "Double counting and summing errors."),
        ("Keys and joins", "Surrogate keys, late and missing members."),
        ("Change handling", "SCD side effects."),
        ("Complex relationships", "Bridges and conformance.")])

S(3, 1, 'analyse_debug', "Shipping cost is stored once per order on a line-level fact (repeated on each line). Shipping totals look far too high. Why?", [
  ("Mixed grain: header values repeat on each line", "Correct: allocate to lines or use an order-level fact."),
  ("Shipping cost should be text", "Type isn't the problem."),
  ("The date dimension is missing holidays", "Unrelated."),
  ("Lines must be stored in a separate database", "Storage location doesn't change how values repeat.")],
  k="mixed grain", d=0.45)
S(3, 1, 'analyse_debug', "Total balance for Q1 shows the sum of January, February and March month-end balances. What is wrong?", [
  ("Balances can't be summed over time", "Correct: use the period-end or average balance."),
  ("Balances should be stored per day only", "Still not summable over time."),
  ("The account dimension needs Type 2", "Not the issue."),
  ("Q1 should exclude March from the total", "March belongs to Q1; the issue is summing balances.")],
  k="semi additive", d=0.4)
S(3, 1, 'analyse_debug', "A report shows margin % by region as the SUM of each order's margin %. What should the model provide?", [
  ("Revenue and cost; compute margin after summing", "Correct: ratios aren't additive."),
  ("A larger margin column type", "Type doesn't help."),
  ("An average of the order-level percentages", "Still wrong when orders differ in size."),
  ("Margin % stored in the date dimension", "Measures don't belong in dimensions.")],
  k="ratio additivity", d=0.45)
S(3, 2, 'analyse_debug', "This join returns some sales two or three times. Why?", [
  ("It joins on the business key", "Correct: Type 2 has several rows per customer_code."),
  ("SUM can't be used with joins", "It can."),
  ("The fact table has no primary key", "Not the cause."),
  ("Customer names contain duplicates", "Names aren't joined.")],
  k="type2 natural key join", d=0.5,
  code="SELECT c.region, SUM(f.amount)\nFROM fct_sales f\nJOIN dim_customer c ON c.customer_code = f.customer_code\nGROUP BY c.region;", lang="sql")
S(3, 2, 'analyse_debug', "Sales for a new customer arrive a day before the customer record. Today's load drops those sales. What is the fix?", [
  ("Insert an inferred member", "Correct: the late-arriving dimension pattern."),
  ("Delete the sales permanently", "Loses revenue."),
  ("Load sales only weekly", "Delays everything."),
  ("Put customer details in the fact table", "Breaks the model.")],
  k="late arriving dimension", d=0.5)
S(3, 2, 'analyse_debug', "Some facts have no promotion, so promotion_key is NULL, and inner joins drop them from totals. What is the standard fix?", [
  ("Point them at a 'No promotion' member", "Correct: e.g. key -1; joins keep the rows."),
  ("Use LEFT JOIN only in some reports", "Inconsistent across tools."),
  ("Delete facts without promotions", "Loses sales."),
  ("Leave NULL and add a footnote", "Totals stay wrong.")],
  k="unknown member", d=0.4)
S(3, 3, 'analyse_debug', "Each month, last year's 'sales by customer segment' figures change. Segment is overwritten in the customer dimension. Why do they change?", [
  ("Type 1 restates history under new segments", "Correct: use Type 2 or a mini-dimension if history matters."),
  ("The fact table is being deleted monthly", "No evidence."),
  ("The date dimension changed", "Not the cause."),
  ("Reports are cached", "Cache would show stale, not changing, numbers.")],
  k="type1 restates", d=0.45)
S(3, 3, 'analyse_debug', "A Type 2 customer dimension has grown to 400 million rows because credit score bands change monthly. What do you do?", [
  ("Move the score bands to a mini-dimension", "Correct: keeps the main dimension small."),
  ("Make every attribute Type 2 for consistency", "Makes it worse."),
  ("Delete old versions each month", "Loses history."),
  ("Store the score as text", "Type doesn't help.")],
  k="mini dimension", d=0.55)
S(3, 4, 'analyse_debug', "A visit can have several diagnoses. Charges summed by diagnosis exceed total charges. What is wrong?", [
  ("The bridge repeats charges per diagnosis", "Correct: add allocation weights or report counts only."),
  ("Charges should be in the diagnosis table", "Wrong place."),
  ("There are too few diagnoses per visit", "More diagnoses would make the overcount worse, not fix it."),
  ("The date dimension is wrong", "Unrelated.")],
  k="bridge weighting", d=0.6)
S(3, 4, 'analyse_debug', "Sales and inventory marts give different totals for 'Beverages'. Each built its own product category. What is the root cause?", [
  ("Non-conformed product dimensions", "Correct: drill-across needs one shared Product."),
  ("Inventory is measured in units", "Units don't explain category totals."),
  ("The marts use different databases", "Location isn't the cause."),
  ("The fact tables are too large to total", "Size doesn't change category totals.")],
  k="non conformed dims", d=0.45)

L(4,
  know="Star versus snowflake for BI tools; one-big-table designs; Data Vault and dimensional layers; Kimball's four-step design; granularity choices; date dimension content; conformed dimensions; late data handling.",
  do="Leads dimensional design for a programme, chooses approaches, and reviews others' models.",
  indep="Leads dimensional design for a domain and coaches modellers.",
  scope="Several processes and marts.",
  oos="Enterprise BI and semantic-layer strategy (L5).",
  mistakes=["Snowflaking for tidiness", "OBT everywhere", "Measures in dimensions", "Dropping late facts"],
  subs=[("Modelling trade-offs", "Choosing between approaches."),
        ("Design review", "Finding flaws."),
        ("Design process", "Steps and granularity."),
        ("Dimension design", "Content and conformance."),
        ("Data quality in loads", "Late and missing data.")])

S(4, 1, 'tradeoff_scenario', "A Power BI semantic model will sit on your marts. Star or snowflake dimensions?", [
  ("Star: simpler and faster for the tool", "Correct: fewer relationships; storage savings from snowflaking are small."),
  ("Snowflake, to save as much storage as possible", "Minor savings, more complexity."),
  ("One flat table for every report", "Loses reuse across reports."),
  ("Whatever the source system uses", "Source shape isn't analysis shape.")],
  k="star vs snowflake bi", d=0.4)
S(4, 1, 'tradeoff_scenario', "A team wants one wide table per dashboard instead of stars. When is that reasonable?", [
  ("For a single use, built from conformed stars", "Correct: easy to consume; stars keep shared meaning."),
  ("Always; dimensional modelling is obsolete", "Loses consistency across uses."),
  ("Never, wide tables are always slow", "Columnar engines handle them well."),
  ("Only when there are no dimensions", "There always are.")],
  k="obt vs star", d=0.5)
S(4, 1, 'tradeoff_scenario', "Many sources must be integrated with full audit history, and business users need simple reporting. Which layering fits?", [
  ("Data Vault beneath, stars on top", "Correct: auditability underneath, usability on top."),
  ("Stars only, loaded straight from sources", "Weak audit and integration."),
  ("Data Vault only, queried by users directly", "Hard for business users."),
  ("Copies of source tables only", "No integration.")],
  k="vault plus stars", d=0.55)
S(4, 2, 'spot_the_flaw', "Review this fact table design. What is the flaw?", [
  ("Order discount repeats on each line", "Correct: allocate it or create an order-grain fact."),
  ("line_amount should be an integer", "Type is fine."),
  ("Facts can't have a product key", "They can."),
  ("Order number should be a dimension", "Degenerate is fine.")],
  k="mixed grain review", d=0.45,
  code="fct_order_line(\n  date_key, product_key, customer_key,\n  order_number,\n  line_amount,\n  order_discount_total   -- one value per order\n)", lang="text")
S(4, 2, 'spot_the_flaw', "Review this dimension intended to keep Type 2 history. What is the flaw?", [
  ("customer_code as key allows one version only", "Correct: add a surrogate key; keep the code as an attribute."),
  ("Type 2 needs no dates", "It does."),
  ("Region can't be in a customer dimension", "It can."),
  ("Dimensions can't have flags", "They can.")],
  k="natural key pk type2", d=0.45,
  code="dim_customer(\n  customer_code PRIMARY KEY,\n  name, region,\n  valid_from, valid_to, is_current\n)", lang="text")
R(4, 3, "Order Kimball's four design steps.", [
  ("Select the business process", "Start with a measurable process."),
  ("Declare the grain", "Before anything else."),
  ("Identify the dimensions", "Context true at that grain."),
  ("Identify the facts", "Measures true at that grain.")],
  k="four step", d=0.35)
R(4, 3, "Order these grains from finest to coarsest.", [
  ("Each receipt line", "Atomic."),
  ("Per product, store and day", "Daily summary."),
  ("Per store and month", "Monthly summary."),
  ("Per region and year", "Coarsest.")],
  k="grain order", d=0.3)
M(4, 4, "Which attributes belong in a date dimension? Select all that apply.", ok=[
  ("Fiscal period", "Correct."),
  ("Public holiday flag", "Correct."),
  ("Week start date", "Correct.")], bad=[
  ("Total sales for the day", "Measures belong in facts."),
  ("Number of orders shipped", "Measure.")],
  k="date dim attributes", d=0.3, s=90)
M(4, 4, "What do conformed dimensions give you? Select all that apply.", ok=[
  ("Drill-across between processes", "Correct."),
  ("Consistent labels in every report", "Correct."),
  ("Reuse instead of rebuilding dimensions", "Correct.")], bad=[
  ("Faster loads in every case", "Not guaranteed."),
  ("No need for surrogate keys", "Still needed.")],
  k="conformed benefits", d=0.35, s=90)
M(4, 5, "Which practices handle late and incomplete data well? Select all that apply.", ok=[
  ("Inferred members for late dimensions", "Correct."),
  ("A reprocessing window for late facts", "Correct."),
  ("Unknown-member keys instead of NULL", "Correct.")], bad=[
  ("Dropping facts that can't be matched", "Loses data silently."),
  ("Blocking the whole load until data is perfect", "Delays everyone.")],
  k="late data practices", d=0.45, s=100)

L(5,
  know="Bus architecture at enterprise scale; semantic layers and metrics stores; dimensional design on lakehouses; streaming with dimensions; privacy erasure with history; modelling standards.",
  do="Sets enterprise dimensional strategy and standards and resolves design conflicts across domains.",
  indep="Sets direction across the analytics organisation.",
  scope="Enterprise analytics platforms and marts.",
  oos="Designing individual marts (L2-L4).",
  mistakes=["Independent marts with no conformance", "Metrics defined in every tool", "Ignoring erasure in Type 2 history", "Abandoning modelling for raw tables"],
  subs=[("Enterprise architecture", "Bus and conformance at scale."),
        ("Modern platforms", "Lakehouse and wide tables."),
        ("Semantic and metrics layer", "Defining metrics once."),
        ("Privacy and compliance", "Erasure and history."),
        ("Standards", "Design standards.")])

J(5, 1, 'case_study', "There are 15 independent data marts and leaders get different revenue numbers. What do you set up? Choose and justify.", [
  ("A bus matrix and owned conformed dimensions", "Correct: shared dimensions and measures make numbers agree."),
  ("One giant fact table for the whole company", "Mixes grains."),
  ("A meeting each month to reconcile numbers", "Treats symptoms."),
  ("Let each mart keep its own definitions", "Keeps the conflict.")],
  rubric=[("Root cause", 2, "Non-conformed dimensions and measures", "Partial", "None"),
          ("Mechanism", 2, "Bus matrix, conformed dims, shared measures", "Partial", "None"),
          ("Ownership", 1, "Stewards and change process", "Brief", "None")],
  strong="Numbers differ because each mart built its own Customer, Product and Revenue. I'd draw the bus matrix, conform the core dimensions with named owners, define revenue once, and migrate marts in priority order.",
  weak="Reconcile monthly.", k="independent marts", d=0.5)
J(5, 2, 'tradeoff_scenario', "A lakehouse team says dimensional modelling is obsolete and wants raw tables plus wide tables. What do you decide? Choose and justify.", [
  ("Keep dimensional semantics; allow wide tables built on them", "Correct: shared meaning stays; consumers still get convenient tables."),
  ("Adopt raw tables only; let analysts model themselves", "Every analyst re-invents definitions."),
  ("Ban wide tables completely", "Ignores a convenient pattern."),
  ("Move everything back to an on-premises warehouse", "Platform isn't the issue.")],
  rubric=[("What modelling gives", 2, "Consistency, history, conformance", "Partial", "None"),
          ("Pragmatism", 2, "Accepts wide tables where they fit", "Partial", "None"),
          ("Platform fit", 1, "Columnar engines change costs, not semantics", "Brief", "None")],
  strong="Columnar engines make joins and wide tables cheap, but they don't define what a customer or revenue is. I'd keep conformed facts and dimensions as the core and let teams build wide tables from them.",
  weak="Modelling is old.", k="modelling on lakehouse", d=0.55)
J(5, 3, 'case_study', "Revenue is defined differently in Power BI, Tableau and a Python notebook. What do you introduce? Choose and justify.", [
  ("A semantic layer defining metrics once", "Correct: tools query the same definitions."),
  ("A PDF with the official formula", "Not enforced."),
  ("Pick one BI tool and ban the others", "Doesn't fix notebooks and is disruptive."),
  ("Let each tool keep its own formula", "Keeps the conflict.")],
  rubric=[("Single definition", 2, "Metrics defined once and reused", "Partial", "None"),
          ("Adoption", 2, "Tool integration and migration", "Partial", "None"),
          ("Governance", 1, "Owners and change control", "Brief", "None")],
  strong="I'd define revenue and other core metrics once in a semantic layer that BI tools and notebooks query, owned by finance, with changes reviewed.",
  weak="Write it down.", k="metrics layer", d=0.5)
J(5, 4, 'tradeoff_scenario', "A customer requests erasure, but Type 2 history holds their personal data in many versions. What design do you set? Choose and justify.", [
  ("Separate PII from history so it can be erased", "Correct: keep analytical history; delete or anonymise personal data."),
  ("Delete every fact the customer ever had", "Breaks financial totals."),
  ("Ignore erasure for analytics", "Breaks the law."),
  ("Stop keeping history for all customers", "Loses analysis.")],
  rubric=[("Legal understanding", 2, "Erasure duty and what may be retained", "Partial", "None"),
          ("Design", 2, "PII separation, tokenisation, anonymised members", "Partial", "None"),
          ("Process", 1, "Propagation to marts and backups", "Brief", "None")],
  strong="Personal attributes sit in a separate protected dimension keyed by a token, so erasure removes or anonymises them while facts and non-personal history stay.",
  weak="Delete the customer.", k="erasure with history", d=0.6)
J(5, 2, 'case_study', "Operations wants dashboards updated within a minute, using Type 2 customer history. What approach do you set? Choose and justify.", [
  ("Stream facts; resolve Type 2 keys by event time", "Correct: correct history with near-real-time facts."),
  ("Drop history for real-time data", "Real-time numbers then disagree with batch."),
  ("Rebuild the whole dimension every minute", "Expensive and fragile."),
  ("Keep minute-level data out of the warehouse", "Ignores the need.")],
  rubric=[("Correctness", 2, "Point-in-time key lookup", "Partial", "None"),
          ("Feasibility", 2, "Streaming design and late handling", "Partial", "None"),
          ("Consistency", 1, "Same definitions as batch", "Brief", "None")],
  strong="Facts stream in and look up the customer version valid at event time, with inferred members for unknown customers. Batch and streaming then share one model.",
  weak="Real-time is different.", k="streaming type2", d=0.65)
S(5, 5, 'strategy_standards', "What should the standard say about unknown and missing dimension members?", [
  ("Reserved keys for unknown members", "Correct: consistent joins and clear reporting."),
  ("Leave foreign keys NULL", "Inner joins drop rows."),
  ("Each team picks its own default value", "Inconsistent."),
  ("Delete facts with missing keys", "Loses data.")],
  k="unknown member standard", d=0.35)
S(5, 5, 'strategy_standards', "What must every fact table carry in its documentation?", [
  ("A one-sentence grain statement", "Correct: what one row means."),
  ("The developer's name only", "Not useful alone."),
  ("The table's row count at creation", "Changes."),
  ("A diagram of source tables", "Useful but not the essential item.")],
  k="grain statement standard", d=0.3)
S(5, 1, 'strategy_standards', "Who should own a conformed dimension such as Product?", [
  ("A named business steward", "Correct: business owns meaning; data team builds it."),
  ("Whoever loaded it first", "Accidental ownership."),
  ("Every team that uses it equally", "No one decides."),
  ("The BI tool vendor that displays it", "Vendors don't own your business meaning.")],
  k="conformed ownership", d=0.35)
M(5, 1, "Which practices keep conformed dimensions healthy across many teams? Select all that apply.", ok=[
  ("A published bus matrix", "Correct."),
  ("A change process for shared attributes", "Correct."),
  ("Automated tests of key uniqueness and members", "Correct.")], bad=[
  ("Each team copying and editing its own version", "Breaks conformance."),
  ("No versioning of dimension changes", "Breaks consumers.")],
  k="conformance practices", d=0.4, s=110)
M(5, 3, "Which belong in an enterprise KPI definition programme? Select all that apply.", ok=[
  ("An owner for each KPI", "Correct."),
  ("A formula with grain and filters", "Correct."),
  ("Certification of the dataset behind it", "Correct.")], bad=[
  ("Different formulas per region by default", "Conflicting numbers."),
  ("KPIs defined only in dashboards", "Scattered definitions.")],
  k="kpi programme", d=0.4, s=110)
