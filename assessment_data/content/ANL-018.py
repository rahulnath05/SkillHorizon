from dsl import L, S, M, R, J
SKILL = 'ANL-018'  # Power Query (M)

L(1,
  know="Power Query Editor; applied steps; common transforms (remove columns, filter rows, change type, split, replace values); append vs merge; load vs disable load.",
  do="Cleans a simple source with the ribbon transforms and understands the applied steps list.",
  indep="Shapes simple data with guidance.",
  scope="Single clean-ish sources.",
  oos="M code, parameters, functions and folding (L2+).",
  mistakes=["Changing types too early on messy columns", "Confusing append and merge", "Deleting a step that later steps depend on", "Loading helper queries into the model"],
  subs=[("Editor and steps", "Applied steps."),
        ("Cleaning transforms", "Common ribbon transforms."),
        ("Combining queries", "Append and merge."),
        ("Loading", "What gets loaded.")])

S(1, 1, 'recall', "In Power Query, what does the Applied Steps pane show?", [
  ("Each recorded transformation, in order", "Correct."),
  ("The DAX measures defined in the model", "That's elsewhere."),
  ("A history of refresh times for the query over the last month", "Not this pane."),
  ("Errors only", "Shows all steps.")],
  k="applied steps", d=0.2, s=35)
S(1, 1, 'recall', "You delete a step in the middle of Applied Steps. What might happen?", [
  ("Later steps may error", "Correct: they may reference it."),
  ("Nothing; each step is fully independent of the others", "Steps chain."),
  ("The source file is deleted", "Power Query never edits the source."),
  ("The model is deleted", "Steps don't delete the model.")],
  k="delete middle step", d=0.35, s=35)
S(1, 2, 'recall', "A column has 'N/A' text among numbers. What do you do before changing type to number?", [
  ("Replace 'N/A' with null", "Correct."),
  ("Change type first and accept the errors that appear in the column", "Creates errors."),
  ("Delete the column", "Loses data."),
  ("Sort it", "Doesn't clean.")],
  k="replace before type", d=0.35)
S(1, 2, 'recall', "A 'Full Name' column should become First and Last. Which transform?", [
  ("Split Column by delimiter", "Correct."),
  ("Merge Columns", "Opposite."),
  ("Pivot Column, which turns row values into new column headers", "Different purpose."),
  ("Group By", "Aggregates.")],
  k="split column", d=0.2, s=35)
S(1, 2, 'recall', "Sheets have two title rows above the headers. What do you do?", [
  ("Remove top rows, then promote headers", "Correct."),
  ("Delete the file and ask for a new one in a different format", "Unnecessary."),
  ("Change type on all columns", "Wrong order."),
  ("Transpose", "Wrong transform.")],
  k="remove top rows", d=0.3)
S(1, 3, 'recall', "January and February sales files have the same columns. How do you stack them?", [
  ("Append", "Correct."),
  ("Merge, which joins the two tables side by side on a key column", "That joins."),
  ("Pivot", "Reshapes."),
  ("Split", "Splits columns.")],
  k="append", d=0.2, s=35)
S(1, 3, 'recall', "You need the product category from a Products query added to Sales. Which operation?", [
  ("Merge Queries on ProductID", "Correct, then expand."),
  ("Append Queries", "Stacks rows."),
  ("Duplicate the Sales query and type category values in by hand", "Manual."),
  ("Unpivot", "Reshapes.")],
  k="merge", d=0.25, s=35)
S(1, 3, 'recall', "Which merge join kind keeps all Sales rows even if a product is missing?", [
  ("Left Outer", "Correct (Sales as first table)."),
  ("Inner", "Drops unmatched."),
  ("Left Anti, which returns only the rows that have no match", "Only unmatched."),
  ("Right Anti", "Only unmatched on right.")],
  k="left outer", d=0.35, s=35)
S(1, 4, 'recall', "A staging query is only used by other queries. What should you set?", [
  ("Disable 'Enable load'", "Correct."),
  ("Delete it after the other queries have finished using it", "Breaks them."),
  ("Load it twice", "Duplicates data in the model."),
  ("Rename it", "Doesn't stop loading.")],
  k="disable load", d=0.3, s=35)
S(1, 4, 'recall', "What does Close & Apply do?", [
  ("Applies queries and loads the model", "Correct."),
  ("Publishes the report to the service for everyone in the organisation", "That's Publish."),
  ("Closes Power BI", "Only the editor closes."),
  ("Undoes changes", "It applies them.")],
  k="close apply", d=0.2, s=35)

L(2,
  know="M basics (let/in, steps as variables); Advanced Editor; parameters; custom columns; unpivot; group by; folder source; custom functions; error handling with try/otherwise.",
  do="Writes and edits M, builds parameterised and reusable queries, and handles errors.",
  indep="Builds data preparation independently.",
  scope="Departmental sources.",
  oos="Diagnosing folding and refresh problems (L3).",
  mistakes=["Hard-coded file paths", "Pivoted source data left wide", "Errors silently removed"],
  subs=[("M syntax", "let/in and steps."),
        ("Parameters", "Avoiding hard-coding."),
        ("Reshaping", "Unpivot and group."),
        ("Functions and folders", "Reusable logic."),
        ("Error handling", "try/otherwise.")])

S(2, 1, 'apply', "In M, what does the 'in' clause of a let expression return?", [
  ("The named step's value", "Correct: usually the last step."),
  ("All steps combined as a list of tables", "Returns one value."),
  ("The source file path", "Only if that step is named in 'in'."),
  ("Nothing", "It returns a value.")],
  k="let in", d=0.35, s=35)
S(2, 1, 'apply', "Which M adds a column Total = Qty * Price?", [
  ("Table.AddColumn(Prev, \"Total\", each [Qty] * [Price])", "Correct."),
  ("Table.SelectRows(Prev, each [Qty] * [Price])", "Filters rows."),
  ("Table.Group(Prev, {\"Total\"}, {[Qty] * [Price]})", "Groups, wrong syntax."),
  ("Total = SUMX(Prev, Qty * Price)", "That's DAX-like.")],
  k="addcolumn", d=0.35)
S(2, 2, 'apply', "Queries point to C:\\Users\\ravi\\sales.xlsx and fail for others. What do you do?", [
  ("Use a path parameter on shared storage", "Correct."),
  ("Ask everyone to create the same folder on their own laptops", "Fragile."),
  ("Copy the file into the model", "Not possible."),
  ("Hard-code another path", "Same problem.")],
  k="path parameter", d=0.35)
S(2, 3, 'apply', "A budget sheet has months as columns (Jan, Feb...). How do you make it model-friendly?", [
  ("Unpivot the month columns", "Correct: one row per month."),
  ("Pivot the columns further so each product becomes a column too", "Wider."),
  ("Transpose", "Swaps everything."),
  ("Leave it", "Hard to model.")],
  k="unpivot", d=0.35, s=35)
S(2, 3, 'apply', "You need total sales per customer before loading. Which transform?", [
  ("Group By CustomerID, sum Amount", "Correct."),
  ("Remove Duplicates on CustomerID, which keeps one random row each", "Loses amounts."),
  ("Append", "Stacks."),
  ("Split", "Wrong.")],
  k="group by", d=0.3, s=35)
S(2, 4, 'apply', "Monthly CSVs land in one folder. How do you load new files automatically?", [
  ("Folder source with Combine Files", "Correct."),
  ("A separate query for each file, added by hand every month", "Manual."),
  ("Merge each file", "Wrong operation."),
  ("Copy into one file", "Manual.")],
  k="folder source", d=0.3, s=35)
S(2, 4, 'apply', "The same cleaning applies to 10 sheets. What avoids repeating steps?", [
  ("A custom function invoked per sheet", "Correct."),
  ("Copy and paste the steps into all ten queries by hand", "Hard to maintain."),
  ("Use DAX", "Wrong layer."),
  ("Skip cleaning", "Bad data.")],
  k="custom function", d=0.35)
S(2, 5, 'apply', "A conversion may fail on bad values. Which M returns null instead of an error?", [
  ("try Number.From([x]) otherwise null", "Correct."),
  ("Number.From([x]) ?? null", "?? doesn't catch errors."),
  ("if error then null", "Not valid M."),
  ("catch Number.From([x])", "Not M syntax.")],
  k="try otherwise", d=0.45, fact=True)
S(2, 5, 'apply', "Some rows error after a type change. What is better than 'Remove Errors' alone?", [
  ("Inspect errors and fix their cause", "Correct: keep an error table if needed."),
  ("Remove them silently so the refresh always succeeds without warnings", "Hides lost data."),
  ("Ignore", "Fails refresh."),
  ("Change to text", "Hides issue.")],
  k="handle errors", d=0.4)
S(2, 2, 'apply', "A query should load only one region chosen at refresh. What fits?", [
  ("A parameter used in a filter step", "Correct."),
  ("Separate copies of the whole query for every region in the business", "Duplication."),
  ("A DAX slicer", "Doesn't limit load."),
  ("Edit code each time", "Manual.")],
  k="filter parameter", d=0.35)

L(3,
  know="Query folding and how to check it; steps that break folding; native queries; privacy levels and firewall errors; refresh performance; buffering; data source credentials.",
  do="Diagnoses slow or failing Power Query refreshes and fixes causes.",
  indep="Troubleshoots data preparation independently.",
  scope="Large and multi-source queries.",
  oos="Data preparation strategy (L4-L5).",
  mistakes=["Breaking folding early", "Ignoring privacy level errors", "Pulling full tables then filtering"],
  subs=[("Query folding", "Pushing work to the source."),
        ("Privacy and firewall", "Formula.Firewall errors."),
        ("Performance", "Refresh speed."),
        ("Reliability", "Schema and source changes.")])

S(3, 1, 'analyse_debug', "What is query folding?", [
  ("Steps translated into source queries", "Correct: e.g. SQL."),
  ("Combining several queries into one table by appending them", "That's append."),
  ("Hiding steps", "Folding doesn't hide anything."),
  ("Compressing data", "That's the engine's storage.")],
  k="folding meaning", d=0.3, s=35)
S(3, 1, 'analyse_debug', "A SQL query refresh is slow; the filter step comes after an Index column step. Why?", [
  ("Index column broke folding", "Correct: move filters earlier."),
  ("Filters are always slow in Power Query regardless of position", "Folded filters are fast."),
  ("The server is too fast", "Speed isn't a failure cause."),
  ("Wrong theme", "Unrelated.")],
  k="folding broken", d=0.5)
S(3, 1, 'analyse_debug', "How do you check if a step folds?", [
  ("Right-click: View Native Query", "Correct, or folding indicators."),
  ("Count the number of steps in the Applied Steps pane", "Not an indicator."),
  ("Check the file size", "Size says nothing about folding."),
  ("Run DAX", "Different layer.")],
  k="check folding", d=0.4, s=35)
S(3, 2, 'analyse_debug', "A query combining SQL and a web API fails with 'Formula.Firewall'. What is involved?", [
  ("Privacy levels between sources", "Correct: restructure or set levels."),
  ("The firewall on the database server is blocking every request", "Not network firewall."),
  ("The model is too big", "Not a firewall cause."),
  ("Expired licence", "Gives a different error.")],
  k="formula firewall", d=0.55)
S(3, 3, 'analyse_debug', "A merge between two large non-folding queries is very slow. What may help?", [
  ("Fold earlier or merge at source", "Correct."),
  ("Add more columns before the merge so it has more data to match", "Slower."),
  ("Add steps", "Slower."),
  ("Change theme", "Unrelated.")],
  k="slow merge", d=0.5)
S(3, 3, 'analyse_debug', "A query reads a 2 GB CSV and keeps 5 of 80 columns, removing them at the end. Fix?", [
  ("Remove columns early", "Correct."),
  ("Add Table.Buffer at the start to hold the whole file in memory", "Uses more memory."),
  ("Split the file by hand", "Manual."),
  ("Keep all columns", "Wasteful.")],
  k="remove early", d=0.35)
S(3, 4, 'analyse_debug', "Refresh fails: 'The column Region of the table wasn't found'. What happened?", [
  ("The source renamed or removed Region", "Correct."),
  ("Power Query has a limit on the number of columns a table can have", "Not this error."),
  ("Gateway is down", "Different error."),
  ("Too many rows", "Different error.")],
  k="missing column", d=0.3)
S(3, 4, 'analyse_debug', "Auto-generated 'Changed Type' steps list every column by name, so new source columns break refresh. Fix?", [
  ("Type only needed columns, after selecting them", "Correct."),
  ("Turn off all data types so every column is loaded as text", "Breaks the model."),
  ("Add more steps", "Doesn't fix brittle typing."),
  ("Refresh more often", "Fails every time.")],
  k="changed type fragile", d=0.5)
S(3, 3, 'analyse_debug', "A function calls a web API once per row for 100,000 rows. Refresh times out. Why?", [
  ("Too many API calls", "Correct: batch or pre-aggregate."),
  ("Web APIs can't be called from Power Query at all", "They can."),
  ("Rows are too wide", "Not main issue."),
  ("Wrong time zone", "Irrelevant to timeouts.")],
  k="per row api", d=0.45)
S(3, 2, 'analyse_debug', "Refresh works in Desktop but fails in the service with a credentials error for one source. What's likely?", [
  ("Credentials not set in the service", "Correct."),
  ("The source works only in Desktop and can never be refreshed online", "Usually can."),
  ("Wrong theme", "Themes don't affect refresh."),
  ("Model too small", "Size isn't a credentials issue.")],
  k="service credentials", d=0.35, s=35)

L(4,
  know="Where to transform (source, warehouse, dataflows, Power Query); dataflows and reuse; Fabric Dataflow Gen2; incremental loads; maintainability standards.",
  do="Designs data preparation approaches for a business area and reviews others.",
  indep="Leads data preparation design for an area.",
  scope="Multiple models and sources.",
  oos="Enterprise data strategy (L5).",
  mistakes=["Heavy logic duplicated per model", "Everything in Power Query when a warehouse exists", "No documentation"],
  subs=[("Transformation placement", "Where logic lives."),
        ("Reuse", "Dataflows."),
        ("Maintainability", "Readable M."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "A warehouse exists; analysts do heavy joins in Power Query per report. Where should logic go?", [
  ("Upstream in the warehouse", "Correct: as far upstream as possible."),
  ("Keep it in each report's Power Query so analysts stay in control", "Duplication."),
  ("In DAX", "Wrong layer."),
  ("In Excel", "Fragile.")],
  k="upstream logic", d=0.45)
S(4, 2, 'tradeoff_scenario', "Five models clean the same customer data the same way. What do you do?", [
  ("A shared dataflow", "Correct."),
  ("Keep five copies and send an email when the logic changes", "Drift."),
  ("Merge the models", "Overreach."),
  ("Drop cleaning", "Bad data.")],
  k="dataflow reuse", d=0.4)
S(4, 3, 'tradeoff_scenario', "A query has 70 steps named 'Custom1', 'Merged Queries2'. Accept or refactor?", [
  ("Refactor: rename steps, add comments", "Correct."),
  ("Accept it, since the query refreshes successfully every day", "Hard to maintain."),
  ("Delete it", "Loses logic."),
  ("Convert to DAX", "Wrong layer.")],
  k="refactor m", d=0.35)
S(4, 4, 'spot_the_flaw', "Review this query. What is the main flaw?", [
  ("Filter after Table.Buffer breaks folding", "Correct."),
  ("Sql.Database can't be used in Power Query", "It can."),
  ("Steps should never have names", "They should."),
  ("Nothing", "It's slow.")],
  k="buffer flaw", d=0.5,
  code="let\n  Src = Sql.Database(\"srv\", \"dw\"),\n  Sales = Src{[Schema=\"dbo\",Item=\"Sales\"]}[Data],\n  Buf = Table.Buffer(Sales),\n  Recent = Table.SelectRows(Buf, each [OrderDate] >= #date(2026,1,1))\nin\n  Recent", lang="m")
S(4, 4, 'spot_the_flaw', "Review this design. What is the flaw?", [
  ("Personal paths and accounts", "Correct."),
  ("CSV files can never be used as a data source", "They can."),
  ("Daily refresh is too often", "Fine."),
  ("Nothing", "Fragile.")],
  k="personal source flaw", d=0.4,
  code="Source: C:\\Users\\asha\\Downloads\\export.csv\nCredentials: asha's own login\nRefresh: daily via asha's personal gateway", lang="text")
R(4, 1, "Order where transformation should preferably happen, most preferred first.", [
  ("Source system or warehouse", "Upstream."),
  ("Shared dataflow", "Reusable."),
  ("Model's Power Query", "Local."),
  ("DAX calculated columns", "Last resort.")],
  k="placement order", d=0.45)
R(4, 3, "Order the steps for a reliable query.", [
  ("Connect and filter rows early", "Folding."),
  ("Select needed columns", "Reduce."),
  ("Transform and set types", "Shape."),
  ("Validate and load", "Check.")],
  k="query order", d=0.4)
M(4, 3, "Which make M easier to maintain? Select all that apply.", ok=[
  ("Meaningful step names", "Correct."),
  ("Comments in Advanced Editor", "Correct."),
  ("Parameters for paths", "Correct.")], bad=[
  ("Hard-coded values everywhere", "Fragile."),
  ("One 200-step query", "Hard to follow.")],
  k="maintainable m", d=0.35, s=100)
M(4, 1, "Which steps commonly break folding on SQL sources? Select all that apply.", ok=[
  ("Adding an index column", "Correct."),
  ("Table.Buffer", "Correct.")], bad=[
  ("Filtering rows", "Usually folds."),
  ("Removing columns", "Usually folds."),
  ("Renaming columns", "Usually folds.")],
  k="folding breakers", d=0.5, s=100, fact=True)
M(4, 2, "When are dataflows a good fit? Select all that apply.", ok=[
  ("Logic reused by several models", "Correct."),
  ("Staging slow sources once", "Correct.")], bad=[
  ("A one-off personal analysis", "Overkill."),
  ("Replacing a governed warehouse", "Not a warehouse."),
  ("Writing DAX measures", "Different layer.")],
  k="dataflow fit", d=0.45, s=100)

L(5,
  know="Self-service data preparation strategy; governance of dataflows; Fabric choices; skills; standards.",
  do="Sets direction for self-service data preparation.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise data preparation.",
  oos="Writing queries (L1-L3).",
  mistakes=["Ungoverned dataflow sprawl", "Banning self-service prep", "No path from self-service to managed"],
  subs=[("Strategy", "Self-service vs managed prep."),
        ("Governance", "Ownership and certification."),
        ("Platform", "Tool choices."),
        ("Standards", "Enterprise rules.")])

J(5, 1, 'case_study', "Analysts build critical logic in personal Power Query files. What do you do? Choose and justify.", [
  ("Promote critical logic to managed pipelines", "Correct."),
  ("Ban Power Query use for every analyst immediately", "Kills agility."),
  ("Ignore it", "Risk."),
  ("Audit monthly only", "No fix.")],
  rubric=[("Identification", 2, "Find critical logic", "Partial", "None"),
          ("Promotion path", 2, "Move to managed", "Partial", "None"),
          ("Enablement", 1, "Keep self-service", "Brief", "None")],
  strong="Find critical personal logic, promote it to managed dataflows or the warehouse, and keep self-service for exploration.",
  weak="Ban it.", k="promote logic", d=0.55)
J(5, 2, 'tradeoff_scenario', "Dataflows have multiplied with no owners. How do you govern them? Choose and justify.", [
  ("Owners, endorsement and retirement rules", "Correct."),
  ("Delete every dataflow that doesn't have a description today", "Breaks things."),
  ("Allow anything", "Sprawl."),
  ("Central build only", "Bottleneck.")],
  rubric=[("Ownership", 2, "Named owners", "Partial", "None"),
          ("Endorsement", 2, "Trusted ones flagged", "Partial", "None"),
          ("Lifecycle", 1, "Retire unused", "Brief", "None")],
  strong="Assign owners, endorse trusted dataflows, and retire unused ones based on usage data.",
  weak="Delete them.", k="dataflow governance", d=0.5)
J(5, 3, 'case_study', "Choose between Power Query dataflows and engineering pipelines for a new domain. Choose and justify.", [
  ("By complexity, scale and ownership", "Correct."),
  ("Always Power Query, since analysts already know it well", "May not scale."),
  ("Always engineering", "Overkill for simple."),
  ("Whatever is cheapest", "Ignores fit.")],
  rubric=[("Criteria", 2, "Volume, complexity, SLA", "Partial", "None"),
          ("Ownership", 2, "Who maintains", "Partial", "None"),
          ("Path", 1, "Graduation route", "Brief", "None")],
  strong="Simple, analyst-owned prep fits dataflows; high-volume or critical pipelines go to engineering, with a graduation route.",
  weak="Always Power Query.", k="tool choice", d=0.55)
J(5, 4, 'tradeoff_scenario', "What data preparation standard do you set? Choose and justify.", [
  ("Short standard: parameters, naming, upstream", "Correct."),
  ("A full manual covering every M function in the language", "Unread."),
  ("None", "Inconsistent."),
  ("Ban custom M", "Too rigid.")],
  rubric=[("Rules", 2, "Parameters, naming, folding", "Partial", "None"),
          ("Placement", 2, "Upstream preference", "Partial", "None"),
          ("Adoption", 1, "Templates", "Brief", "None")],
  strong="A short standard (parameters, step names, filter early, prefer upstream) with templates.",
  weak="Manual.", k="prep standard", d=0.45)
J(5, 1, 'case_study', "How do you build data preparation skills across analysts? Choose and justify.", [
  ("Tiered training with community support", "Correct."),
  ("One long course for all analysts regardless of current skill", "Mismatch."),
  ("No training", "Skills gap."),
  ("Hire only experts", "Unscalable.")],
  rubric=[("Tiers", 2, "By level", "Partial", "None"),
          ("Community", 2, "Champions, forums", "Partial", "None"),
          ("Measure", 1, "Track outcomes", "Brief", "None")],
  strong="Tiered training by level, champions and a forum, with measures like fewer refresh failures.",
  weak="One course.", k="prep skills", d=0.45)
S(5, 2, 'strategy_standards', "Who should own a shared dataflow?", [
  ("A named domain owner", "Correct."),
  ("Whoever last edited it, changing each time someone saves", "Unstable."),
  ("IT help desk", "Lacks context."),
  ("No one", "Decays.")],
  k="dataflow owner", d=0.3)
S(5, 4, 'strategy_standards', "What should standards say about credentials for scheduled refresh?", [
  ("Service accounts or managed identities", "Correct."),
  ("Personal logins of whoever built the query originally", "Breaks when they leave."),
  ("Shared passwords", "Unsafe."),
  ("None", "Unsafe.")],
  k="refresh credentials", d=0.35)
S(5, 1, 'strategy_standards', "When should self-service logic graduate to managed pipelines?", [
  ("When it becomes critical or widely reused", "Correct."),
  ("Never, since self-service logic is always good enough for anything", "Risky."),
  ("Immediately always", "Kills agility."),
  ("Randomly", "No rule.")],
  k="graduation rule", d=0.35)
M(5, 2, "Which signal a dataflow should be retired? Select all that apply.", ok=[
  ("No consumers for months", "Correct."),
  ("Duplicated by a certified one", "Correct.")], bad=[
  ("It refreshes successfully", "Not a reason."),
  ("It has many steps", "Not a reason."),
  ("Its owner is senior", "Irrelevant.")],
  k="retire dataflow", d=0.4, s=110)
M(5, 3, "Which factors matter in choosing a data prep tool? Select all that apply.", ok=[
  ("Data volume", "Correct."),
  ("Who maintains it", "Correct."),
  ("Refresh SLA", "Correct.")], bad=[
  ("Logo design", "Irrelevant."),
  ("Most popular on social media", "Irrelevant.")],
  k="tool factors", d=0.4, s=110)
