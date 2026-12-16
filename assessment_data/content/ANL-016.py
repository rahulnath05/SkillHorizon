from dsl import L, S, M, R, J
SKILL = 'ANL-016'  # Power BI semantic models

L(1,
  know="What a semantic model is; fact and dimension tables; star schema; relationships and cardinality; filter direction; measures vs columns; hiding technical columns.",
  do="Recognises good model structure and builds simple star schemas with correct relationships.",
  indep="Builds simple models with guidance.",
  scope="Small single-fact models.",
  oos="Multiple facts, role-playing dimensions, storage design (L2+).",
  mistakes=["One wide flat table", "Relationships on non-unique keys", "Bidirectional filters everywhere", "Leaving keys visible to report users"],
  subs=[("Model basics", "What a semantic model is."),
        ("Facts and dimensions", "Table roles."),
        ("Relationships", "Cardinality and direction."),
        ("Usability", "Naming and hiding.")])

S(1, 1, 'recall', "What is a Power BI semantic model (formerly dataset)?", [
  ("Tables, relationships and measures reports query", "Correct."),
  ("A single report page", "Reports sit on models."),
  ("A folder in the workspace that stores exported PDF snapshots", "Not a model."),
  ("A gateway", "Connectivity, not a model.")],
  k="model meaning", d=0.2, s=35, fact=True)
S(1, 2, 'recall', "In a sales model, which table is the fact table?", [
  ("Sales transactions", "Correct: events with measures."),
  ("Product", "A dimension."),
  ("The calendar table listing every date with month and year columns", "A dimension."),
  ("Store", "A dimension.")],
  k="fact table", d=0.2, s=35)
S(1, 2, 'recall', "What does a dimension table contain?", [
  ("Descriptive attributes to filter and group by", "Correct."),
  ("Large numbers of transaction rows with amounts and quantities", "That's a fact."),
  ("Only measures", "Measures aren't tables."),
  ("Report visuals", "Not data.")],
  k="dimension table", d=0.25, s=35)
S(1, 2, 'recall', "When modelling data for a BI report, what does a star schema look like?", [
  ("Facts at the centre, dimensions around", "Correct."),
  ("One wide table containing every column from every source system", "That's flat."),
  ("Dimensions linked only to each other", "Not a star."),
  ("A visual type", "It's a model design.")],
  k="star schema", d=0.25, s=35)
S(1, 3, 'recall', "Product to Sales is usually which cardinality?", [
  ("One-to-many", "Correct: one product, many sales."),
  ("Many-to-many", "Only when keys aren't unique."),
  ("One-to-one, because each product appears once in each sales row", "Products repeat in Sales."),
  ("None", "They relate.")],
  k="one to many", d=0.25, s=35)
S(1, 3, 'recall', "With single-direction filtering, which way do filters flow by default?", [
  ("From the one side to the many side", "Correct: dimension filters fact."),
  ("From fact to dimension", "Opposite."),
  ("Both ways on every relationship, regardless of settings", "Only if bidirectional."),
  ("Nowhere", "Filters flow.")],
  k="filter direction", d=0.35, s=35)
S(1, 3, 'recall', "What must be true of the key column on the 'one' side?", [
  ("Values must be unique", "Correct."),
  ("It must be text", "Any type."),
  ("It must contain blanks for unknown members so lookups still work", "Blanks cause problems."),
  ("It must be hidden", "Recommended but not required.")],
  k="unique key", d=0.3)
S(1, 4, 'recall', "Why hide ProductKey columns from report view?", [
  ("Users don't need them", "Correct: they clutter field lists."),
  ("Hidden columns are deleted from the model to save memory", "Hiding doesn't delete."),
  ("Power BI requires it", "Not required."),
  ("Speed", "No effect.")],
  k="hide keys", d=0.25, s=35)
S(1, 4, 'recall', "Which name is best for a column shown to business users?", [
  ("Customer Name", "Correct: friendly."),
  ("cust_nm", "Cryptic."),
  ("DIM_CUSTOMER_CUSTOMER_FULL_NAME_V2 from the source staging view", "Technical."),
  ("Column1", "Meaningless.")],
  k="friendly names", d=0.2, s=35)
S(1, 1, 'recall', "Why put business logic like Revenue in the semantic model rather than each report?", [
  ("Defined once, reused everywhere", "Correct."),
  ("Reports cannot contain any calculations of their own at all", "They can, but shouldn't duplicate."),
  ("It's required", "Not required."),
  ("It's faster to type", "Not the reason.")],
  k="logic in model", d=0.25)

L(2,
  know="Date tables; role-playing dimensions; multiple fact tables with shared dimensions; snowflake vs star; degenerate dimensions; display folders; storage modes; incremental refresh setup.",
  do="Builds multi-fact models with shared dimensions, date tables and incremental refresh.",
  indep="Builds departmental models independently.",
  scope="Departmental models.",
  oos="Diagnosing model problems (L3).",
  mistakes=["Separate date tables per fact", "Snowflaking everything", "No incremental refresh on large facts"],
  subs=[("Date tables", "Marking and using dates."),
        ("Multiple facts", "Shared dimensions."),
        ("Role-playing", "Same dimension, many roles."),
        ("Organisation", "Folders and descriptions."),
        ("Refresh design", "Incremental refresh.")])

S(2, 1, 'apply', "Why mark a table as the date table?", [
  ("Enables reliable time intelligence", "Correct."),
  ("It makes the table load first during every refresh", "Not the reason."),
  ("Hides the table", "Marking doesn't hide it."),
  ("Encrypts dates", "Marking doesn't encrypt.")],
  k="mark date table", d=0.3, s=35)
S(2, 2, 'apply', "Sales and Budget both relate to Product and Date. What design do you use?", [
  ("Shared conformed dimensions", "Correct."),
  ("Separate Product and Date tables for each fact, with copies kept in sync", "Can't compare easily."),
  ("Merge Sales and Budget into one table", "Different grains."),
  ("Relate Sales to Budget", "Wrong join.")],
  k="conformed dimensions", d=0.4, s=35)
S(2, 2, 'apply', "Budget is monthly by category; Sales is daily by product. How do you relate Budget?", [
  ("At its grain: month and category", "Correct."),
  ("Spread budget to daily product rows with made-up splits", "Invents data."),
  ("Don't relate it", "Can't filter."),
  ("Join on ProductKey", "Budget has none.")],
  k="different grain", d=0.5)
S(2, 3, 'apply', "Orders have OrderDate and ShipDate. How do you analyse both?", [
  ("Inactive relationship plus USERELATIONSHIP", "Correct, or two date copies."),
  ("Two active relationships from one Date table to Orders at once", "Not allowed."),
  ("Only OrderDate", "Loses analysis."),
  ("A theme", "Unrelated.")],
  k="role playing date", d=0.45)
S(2, 3, 'apply', "Users find 'Ship Date' confusing with one Date table and an inactive relationship. Alternative?", [
  ("Add a 'Ship Date' table copy", "Correct: clear field lists."),
  ("Delete ShipDate from the model entirely so nobody is confused", "Loses analysis."),
  ("Rename Date", "Still one role."),
  ("Use a slicer", "Doesn't change roles.")],
  k="date copy", d=0.4)
S(2, 2, 'apply', "Product links to Subcategory links to Category. For a Power BI model, what's usual?", [
  ("Flatten into one Product table", "Correct: star preferred."),
  ("Keep three tables in a chain because it saves a large amount of memory", "Savings usually small."),
  ("Relate Category to Sales", "Wrong grain."),
  ("Delete Category", "Loses attributes.")],
  k="flatten snowflake", d=0.4)
S(2, 4, 'apply', "A model has 80 measures in one list. What helps users?", [
  ("Display folders and descriptions", "Correct."),
  ("Deleting half of the measures at random to shorten the list", "Loses logic."),
  ("Hide all measures", "Unusable."),
  ("Rename to M1..M80", "Worse.")],
  k="display folders", d=0.25, s=35)
S(2, 5, 'apply', "A 5-year Sales table takes hours to refresh daily. What do you configure?", [
  ("Incremental refresh", "Correct: refresh recent partitions."),
  ("A full refresh more often during the day", "Worse."),
  ("Delete old years", "Loses history."),
  ("DirectQuery for all visuals regardless of performance", "Trade-offs.")],
  k="incremental refresh", d=0.35, s=35)
S(2, 5, 'apply', "Incremental refresh needs which Power Query parameters?", [
  ("RangeStart and RangeEnd", "Correct."),
  ("StartDate and FinishDate, named freely by the developer", "Specific names required."),
  ("Year and Month", "Wrong names."),
  ("None", "Required.")],
  k="rangestart", d=0.4, fact=True)
S(2, 2, 'apply', "An order number exists only in Sales, with no other attributes. Where should it live?", [
  ("In the fact (degenerate dimension)", "Correct."),
  ("In its own dimension table with one column and millions of rows", "Wasteful."),
  ("Delete it", "Needed for lookups."),
  ("In Product", "Wrong table.")],
  k="degenerate dimension", d=0.45)

L(3,
  know="Diagnosing ambiguous paths; bidirectional filter side effects; many-to-many; model size with VertiPaq Analyzer; blank rows from referential integrity; limited relationships across sources.",
  do="Diagnoses slow, large or wrong models and fixes design causes.",
  indep="Troubleshoots models independently.",
  scope="Complex departmental models.",
  oos="Enterprise model strategy (L4-L5).",
  mistakes=["Turning on bidirectional to fix symptoms", "Ignoring column cardinality", "Many-to-many without a bridge"],
  subs=[("Filter problems", "Paths and directions."),
        ("Many-to-many", "Bridges and limited relationships."),
        ("Size and memory", "Cardinality and compression."),
        ("Integrity", "Blank members and keys.")])

S(3, 1, 'analyse_debug', "Power BI won't activate a relationship, saying it would create ambiguous paths. Why?", [
  ("Two filter paths between the same tables", "Correct: remove one or make it inactive."),
  ("The tables have too many rows for an active relationship to work", "Not the cause."),
  ("Wrong theme", "Unrelated."),
  ("Keys are text", "Allowed.")],
  k="ambiguous path", d=0.45)
S(3, 1, 'analyse_debug', "Someone set every relationship to bidirectional; now numbers are odd and slow. What is wrong?", [
  ("Filters spread unpredictably", "Correct: use single direction by default."),
  ("Bidirectional is the recommended default for every relationship", "It isn't."),
  ("The data refreshed late", "Unrelated."),
  ("Slicers are too big", "Unrelated.")],
  k="bidi everywhere", d=0.45, s=35)
S(3, 2, 'analyse_debug', "Students and Courses are many-to-many. Totals look wrong when joined directly. What design fixes it?", [
  ("A bridge (Enrolment) table", "Correct."),
  ("Duplicate every student once per course in the Students table itself", "Breaks uniqueness."),
  ("Delete Courses", "Loses data."),
  ("A bigger capacity", "Unrelated.")],
  k="bridge table", d=0.45)
S(3, 3, 'analyse_debug', "VertiPaq Analyzer shows a GUID TransactionID column uses 60% of model size. What helps?", [
  ("Remove it if not needed", "Correct: high cardinality."),
  ("Convert it to a longer text type so it compresses better", "Worse."),
  ("Hide it", "Still stored."),
  ("Add a hierarchy", "No help.")],
  k="guid size", d=0.45)
S(3, 3, 'analyse_debug', "A Price column has values like 19.9900000001 from floating-point noise. Why does it matter?", [
  ("More unique values; worse compression", "Correct: use fixed decimal or round."),
  ("Power BI rejects any decimal numbers during refresh", "It doesn't."),
  ("It slows typing", "Irrelevant."),
  ("No effect", "Affects size.")],
  k="decimal noise", d=0.5)
S(3, 4, 'analyse_debug', "A blank row appears in Customer slicers. Sales rows have CustomerKey -1 that doesn't exist in Customer. Fix?", [
  ("Add an 'Unknown' customer row for -1", "Correct."),
  ("Filter the blank out of every visual individually across reports", "Treats the symptom."),
  ("Delete those sales", "Loses revenue."),
  ("Ignore it", "Confusing.")],
  k="unknown member", d=0.4)
S(3, 2, 'analyse_debug', "A relationship between an Import table and a DirectQuery table shows as 'limited'. What does this imply?", [
  ("Different behaviour; no blank row", "Correct: inner-join-like semantics."),
  ("The relationship is broken and must be deleted before publishing", "It works, with limits."),
  ("It's faster", "Usually slower."),
  ("Nothing", "Semantics differ.")],
  k="limited relationship", d=0.6, fact=True)
S(3, 1, 'analyse_debug', "Filtering Product doesn't affect a Returns fact, which links to Sales, not Product. What's wrong?", [
  ("Returns should link to Product directly", "Correct: facts relate to dimensions."),
  ("Fact tables can never relate to dimensions in Power BI models", "They should."),
  ("Returns is too small", "Irrelevant."),
  ("Theme", "Unrelated.")],
  k="fact to fact", d=0.45)
S(3, 3, 'analyse_debug', "A model refreshes fine but uses 8 GB; most columns are never used in reports. First step?", [
  ("Remove unused columns", "Correct."),
  ("Buy a larger capacity tier before any analysis of usage", "Treats symptom."),
  ("Split reports", "Same model."),
  ("Add measures", "No effect.")],
  k="unused columns", d=0.35, s=35)
S(3, 4, 'analyse_debug', "Two Customer rows share key 1001 after a source change; the relationship fails. Why?", [
  ("Duplicate keys on the one side", "Correct: deduplicate at source."),
  ("Power BI limits customers to 1,000 rows on the one side", "No such limit."),
  ("Text keys", "Not the cause."),
  ("Theme", "Unrelated.")],
  k="duplicate key", d=0.35)

L(4,
  know="Enterprise model architecture; Direct Lake and composite models; aggregations; XMLA and external tools; object-level security; model ownership and ALM.",
  do="Designs semantic model architecture for a business area and reviews others.",
  indep="Leads semantic modelling for a business area.",
  scope="Shared, certified models.",
  oos="Enterprise BI strategy (L5).",
  mistakes=["One giant model for everything", "Many tiny overlapping models", "No ALM for models"],
  subs=[("Architecture", "Model scope and granularity."),
        ("Performance design", "Aggregations and storage."),
        ("Security", "RLS and OLS design."),
        ("Lifecycle", "ALM and tools.")])

S(4, 1, 'tradeoff_scenario', "One enterprise model for all domains, or domain models?", [
  ("Domain models with shared dimensions", "Correct."),
  ("One huge model for every domain, owned by one central team", "Hard to own and change."),
  ("A model per report", "Duplication."),
  ("No shared dimensions", "Inconsistent.")],
  k="model scope", d=0.5)
S(4, 2, 'tradeoff_scenario', "A billion-row fact; most visuals show monthly totals. How do you design?", [
  ("Aggregation table with detail on demand", "Correct."),
  ("Import the full detail and accept slow refresh and large memory use", "Heavy."),
  ("Monthly only", "Loses detail."),
  ("Excel", "Not a model design.")],
  k="aggregations", d=0.55)
S(4, 3, 'tradeoff_scenario', "HR salary columns must be hidden from most users, though rows are visible. What do you use?", [
  ("Object-level security", "Correct."),
  ("Row-level security filters on the salary table for every user", "Filters rows, not columns."),
  ("Separate model per user", "Unmanageable."),
  ("Hide the column", "Hiding isn't security.")],
  k="ols", d=0.5)
S(4, 4, 'spot_the_flaw', "Review this model design. What is the main flaw?", [
  ("Flat table, bidirectional relationships", "Correct."),
  ("Measures should never be stored in display folders", "Folders are good."),
  ("Fifty columns is always too few", "Not the issue."),
  ("Nothing", "Major issues.")],
  k="model design flaw", d=0.45,
  code="Model: SalesAll (one table, 180 columns incl. product, customer, store attributes)\n+ Budget joined to SalesAll on ProductName (many-to-many, both directions)", lang="text")
S(4, 4, 'spot_the_flaw', "Review this model change process. What is the flaw?", [
  ("No versioning or test stage", "Correct."),
  ("XMLA endpoints should never be used for any change", "They're useful with ALM."),
  ("Fridays are too late", "Not the issue."),
  ("Nothing", "Risky.")],
  k="model alm flaw", d=0.4,
  code="Change process: edit the production model via XMLA in Tabular Editor, save, notify users on Friday", lang="text")
R(4, 1, "Order the steps for designing a new shared model.", [
  ("Agree business questions and grain", "Start with needs."),
  ("Design facts and conformed dimensions", "Structure."),
  ("Define measures with owners", "Logic."),
  ("Test performance and security", "Verify.")],
  k="model design order", d=0.4)
R(4, 2, "Order these by memory use for the same data, lowest first.", [
  ("Low-cardinality integer column", "Compresses best."),
  ("Low-cardinality text column", "Dictionary."),
  ("High-cardinality integer column", "Many values."),
  ("High-cardinality text column", "Largest.")],
  k="memory order", d=0.55)
M(4, 3, "Which are sound RLS design practices? Select all that apply.", ok=[
  ("Filter dimensions, not facts", "Correct."),
  ("Dynamic rules with USERPRINCIPALNAME()", "Correct."),
  ("Test with View as role", "Correct.")], bad=[
  ("One role per user", "Unmanageable."),
  ("Relying on hidden columns", "Not security.")],
  k="rls practices", d=0.45, s=100)
M(4, 4, "Which support model ALM? Select all that apply.", ok=[
  ("TMDL or .pbip in Git", "Correct."),
  ("Deployment pipelines", "Correct.")], bad=[
  ("Editing production directly", "No control."),
  ("Single shared login", "No accountability."),
  ("No test stage", "Risky.")],
  k="model alm", d=0.45, s=100, fact=True)
M(4, 2, "Which reduce model memory? Select all that apply.", ok=[
  ("Remove unused columns", "Correct."),
  ("Lower cardinality", "Correct."),
  ("Prefer integer keys", "Correct.")], bad=[
  ("Add calculated columns for everything", "Adds size."),
  ("Keep raw GUIDs", "Large.")],
  k="reduce memory", d=0.4, s=100)

L(5,
  know="Semantic layer strategy; certified model catalogue; Fabric and Direct Lake implications; ownership; reuse metrics; standards.",
  do="Sets enterprise semantic layer strategy.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise semantic layer.",
  oos="Building models (L1-L3).",
  mistakes=["No owner for shared models", "Duplicate metrics", "Ignoring platform shifts"],
  subs=[("Semantic layer strategy", "One version of truth."),
        ("Ownership", "Who owns models."),
        ("Platform", "Fabric and storage choices."),
        ("Standards", "Modelling rules.")])

J(5, 1, 'case_study', "Revenue differs across 12 models. How do you fix it? Choose and justify.", [
  ("One certified model for core metrics", "Correct."),
  ("Pick the most popular model and delete the other eleven at once", "Disruptive."),
  ("Document differences", "Doesn't fix."),
  ("Leave it", "Confusion.")],
  rubric=[("Definition", 2, "Agree metric definitions", "Partial", "None"),
          ("Certification", 2, "One trusted model", "Partial", "None"),
          ("Migration", 1, "Move reports over", "Brief", "None")],
  strong="Agree the definition with Finance, build one certified model, and migrate reports in phases.",
  weak="Delete them.", k="revenue mismatch", d=0.55)
J(5, 2, 'tradeoff_scenario', "Who should own shared semantic models? Choose and justify.", [
  ("Domain owners, platform standards", "Correct."),
  ("Whoever built the model first, even after they change teams", "Ownership lapses."),
  ("Central IT alone", "Lacks domain knowledge."),
  ("No one", "Decay.")],
  rubric=[("Ownership", 2, "Clear domain owners", "Partial", "None"),
          ("Standards", 2, "Central guardrails", "Partial", "None"),
          ("Continuity", 1, "Handover rules", "Brief", "None")],
  strong="Domain owners keep models accurate; the platform team sets standards and tooling.",
  weak="IT owns.", k="model ownership", d=0.5)
J(5, 3, 'case_study', "The company is moving to Fabric. Should you rebuild models on Direct Lake? Choose and justify.", [
  ("Evaluate per model; migrate where it helps", "Correct."),
  ("Rebuild every model immediately on Direct Lake without analysis", "Risky."),
  ("Never change", "Misses benefits."),
  ("Wait five years", "Falls behind.")],
  rubric=[("Evaluation", 2, "Per model criteria", "Partial", "None"),
          ("Benefits", 2, "Freshness, no copies", "Partial", "None"),
          ("Risks", 1, "Fallback, limits", "Brief", "None")],
  strong="Pilot Direct Lake on large Fabric-based models, check fallback behaviour, and migrate where it removes refresh pain.",
  weak="Rebuild all.", k="direct lake", d=0.6, fact=True)
J(5, 4, 'tradeoff_scenario', "Modellers follow different conventions. What standard do you set? Choose and justify.", [
  ("Short modelling standard with checks", "Correct: e.g. Best Practice Analyzer."),
  ("Let each modeller choose freely to keep morale high", "Inconsistent."),
  ("Long manual", "Unread."),
  ("Central build only", "Bottleneck.")],
  rubric=[("Rules", 2, "Star, naming, directions", "Partial", "None"),
          ("Automation", 2, "Rule checks", "Partial", "None"),
          ("Adoption", 1, "Templates", "Brief", "None")],
  strong="A short standard (star schema, naming, single-direction filters) checked automatically with Best Practice Analyzer rules.",
  weak="Manual.", k="modelling standard", d=0.5)
J(5, 1, 'case_study', "Should non-Power BI tools (Excel, other BI) use the semantic layer? Choose and justify.", [
  ("Yes, via supported connections", "Correct: same truth."),
  ("No; every tool should build its own copies of the metrics separately", "Divergence."),
  ("Only Power BI", "Fragmentation."),
  ("Ban Excel", "Unrealistic.")],
  rubric=[("Consistency", 2, "One definition everywhere", "Partial", "None"),
          ("Access", 2, "Analyze in Excel, XMLA", "Partial", "None"),
          ("Security", 1, "RLS applies", "Brief", "None")],
  strong="Expose certified models to Excel and other tools through supported connections so metrics stay consistent and secure.",
  weak="Separate copies.", k="semantic layer reach", d=0.55)
S(5, 4, 'strategy_standards', "What should the standard say about filter direction?", [
  ("Single by default; justify bidirectional", "Correct."),
  ("Bidirectional on every relationship, to make filtering easy for all", "Ambiguity."),
  ("No guidance", "Inconsistent."),
  ("Ban relationships", "Absurd.")],
  k="direction standard", d=0.35)
S(5, 2, 'strategy_standards', "What should happen when a certified model's owner leaves?", [
  ("A named successor takes over", "Correct."),
  ("The model is frozen exactly as it is until someone happens to need it", "Decays."),
  ("Delete it", "Breaks reports."),
  ("Anyone edits it", "No accountability.")],
  k="owner leaves", d=0.3)
S(5, 3, 'strategy_standards', "What should guide storage mode choice in the standard?", [
  ("Size, freshness and performance needs", "Correct."),
  ("Always use DirectQuery for every model so data is never copied anywhere", "Often slow."),
  ("Always Import", "May not fit."),
  ("Personal preference", "Inconsistent.")],
  k="storage standard", d=0.4)
M(5, 1, "Which show a healthy semantic layer? Select all that apply.", ok=[
  ("Most reports use certified models", "Correct."),
  ("Few duplicate metrics", "Correct."),
  ("Owners for every shared model", "Correct.")], bad=[
  ("More models every month", "May be sprawl."),
  ("Each report with its own model", "Duplication.")],
  k="healthy semantic layer", d=0.4, s=110)
M(5, 2, "Which responsibilities belong to a model owner? Select all that apply.", ok=[
  ("Accuracy of measures", "Correct."),
  ("Approving changes", "Correct.")], bad=[
  ("Choosing every report's colours", "Report authors."),
  ("Buying capacity", "Platform."),
  ("Writing all reports", "Not required.")],
  k="owner duties", d=0.4, s=110)
