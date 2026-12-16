from dsl import L, S, M, R, J
SKILL = 'APP-079'  # Microsoft Dataverse

L(1,
  know="What Dataverse is; tables (standard and custom); columns and data types; choice and lookup columns; rows; environments; relationship basics.",
  do="Creates simple tables and columns and relates tables with lookups.",
  indep="Builds simple tables with guidance.",
  scope="A single app's data in a dev environment.",
  oos="Security roles, solutions, business logic (L2+).",
  mistakes=["Text columns where a choice or lookup is needed", "Duplicating standard tables like Account", "Building in the default environment"],
  subs=[("Concepts", "What Dataverse provides."),
        ("Tables", "Standard and custom tables."),
        ("Columns", "Types, choices and lookups."),
        ("Environments", "Where data lives.")])

S(1, 1, 'recall', "What is Microsoft Dataverse?", [
  ("Power Platform's managed data store", "Correct: tables, security and logic."),
  ("A reporting tool for building dashboards on Excel files", "That's closer to Power BI."),
  ("A spreadsheet", "It's a managed data platform."),
  ("An email service", "Unrelated.")],
  k="what dataverse", d=0.2, s=35)
S(1, 2, 'recall', "You need to store customers' companies. What should you check first?", [
  ("Whether the standard Account table fits", "Correct: reuse standard tables."),
  ("Create a new custom table called Company immediately", "May duplicate Account."),
  ("Use a text file", "Not Dataverse."),
  ("Use the Contact table", "Contacts are people.")],
  k="standard table first", d=0.3)
S(1, 3, 'recall', "A 'Status' field must be one of New, Active or Closed. Which column type?", [
  ("Choice", "Correct."),
  ("Single line of text where users type the status each time", "Inconsistent values."),
  ("Whole number", "Not meaningful."),
  ("File", "Wrong type.")],
  k="choice column", d=0.2, s=35)
S(1, 3, 'recall', "An Order must reference the Customer who placed it. Which column type?", [
  ("Lookup to Customer", "Correct: creates a relationship."),
  ("Text with the customer's name", "Breaks on renames, no integrity."),
  ("Choice with every customer listed", "Doesn't scale."),
  ("Image", "Wrong type.")],
  k="lookup", d=0.25, s=35)
S(1, 3, 'recall', "Which column type should hold an invoice amount in rupees?", [
  ("Currency", "Correct."),
  ("Single line of text", "Can't be calculated reliably."),
  ("Yes/No", "Wrong type."),
  ("Floating point number, rounded by hand in each report", "Imprecise for money.")],
  k="currency column", d=0.25, s=35)
S(1, 2, 'recall', "Adding a lookup from Order to Customer creates which relationship?", [
  ("Many-to-one (Order to Customer)", "Correct."),
  ("Many-to-many, which needs a hidden intersect table", "Not from a single lookup."),
  ("One-to-one", "Not supported directly that way."),
  ("No relationship", "A lookup creates one.")],
  k="lookup relationship", d=0.35, s=35)
S(1, 4, 'recall', "What is a Power Platform environment?", [
  ("A container for apps, flows and data", "Correct: often one Dataverse database each."),
  ("A colour theme for model-driven apps", "Unrelated."),
  ("A single table", "Too small."),
  ("A user licence", "Different concept.")],
  k="environment", d=0.25, s=35)
S(1, 4, 'recall', "Why avoid building business apps in the default environment?", [
  ("Everyone can make things there", "Correct: use dedicated environments."),
  ("The default environment cannot store any Dataverse data at all", "It can."),
  ("It's slower", "Not the main reason."),
  ("It's deleted monthly", "Default environments persist.")],
  k="default env", d=0.35)
S(1, 2, 'recall', "What does each row in a Dataverse table have automatically?", [
  ("A unique ID (GUID)", "Correct, plus audit fields like Created On."),
  ("A manually typed number that users must enter themselves", "IDs are automatic."),
  ("An image", "Optional."),
  ("Nothing", "System columns exist.")],
  k="row guid", d=0.3, s=35)
S(1, 1, 'recall', "Which apps commonly use Dataverse as their data source?", [
  ("Model-driven apps", "Correct: they require it."),
  ("Only Excel workbooks stored on SharePoint", "Not required."),
  ("Paint", "Unrelated."),
  ("Notepad", "Unrelated.")],
  k="model driven", d=0.25, s=35)

L(2,
  know="Security roles and privileges; business units; teams; column security; business rules; calculated, rollup and formula columns; alternate keys; solutions and publishers; Dataverse views and forms.",
  do="Builds secure, solution-aware Dataverse data models with simple logic.",
  indep="Builds departmental Dataverse solutions independently.",
  scope="Department apps.",
  oos="Diagnosing performance and security issues (L3).",
  mistakes=["Customising outside a solution", "System Administrator for everyone", "Duplicate data without alternate keys"],
  subs=[("Security", "Roles, business units, teams."),
        ("Logic", "Business rules and calculated columns."),
        ("Keys and integrity", "Alternate keys."),
        ("Solutions", "Packaging changes."),
        ("UI metadata", "Forms and views.")])

S(2, 1, 'apply', "Sales reps should see only their own opportunities; managers their team's. What sets this?", [
  ("Security roles with access levels", "Correct: User vs Business Unit levels."),
  ("Hiding the Opportunities view from reps in the app's navigation", "UI hiding isn't security."),
  ("One role for all", "No differentiation."),
  ("Sharing each row manually", "Doesn't scale.")],
  k="security role levels", d=0.4)
S(2, 1, 'apply', "Salary must be hidden from most users who can see an Employee row. What do you use?", [
  ("Column security profiles", "Correct."),
  ("Remove the column from the form, so nobody can find it", "Still accessible via views and API."),
  ("A separate environment", "Overkill."),
  ("A business rule", "Not security.")],
  k="column security", d=0.4)
S(2, 1, 'apply', "A support team must share access to cases they work on together. What helps?", [
  ("Assign cases to a team", "Correct: team ownership."),
  ("Give each member System Administrator so they see everything", "Excessive."),
  ("Copy cases per person", "Duplication."),
  ("Email cases around", "Not access control.")],
  k="team ownership", d=0.35)
S(2, 2, 'apply', "'Discount' must be required when 'Type' is Wholesale, without code. What do you use?", [
  ("A business rule", "Correct."),
  ("A plug-in written in C#", "Overkill for this."),
  ("A view filter", "Doesn't enforce."),
  ("A chart", "Unrelated.")],
  k="business rule", d=0.3, s=35)
S(2, 2, 'apply', "An Account should show the total value of its open Opportunities. Which column type?", [
  ("Rollup column", "Correct: aggregates related rows."),
  ("Calculated column", "Works on the same row or parent, not aggregates."),
  ("Choice column", "Wrong type."),
  ("Text typed by users each week", "Manual, stale.")],
  k="rollup", d=0.45, fact=True)
S(2, 3, 'apply', "An integration upserts customers by their ERP number. What do you define?", [
  ("An alternate key on ERP number", "Correct: enables upsert and stops duplicates."),
  ("A second primary key column that replaces the GUID", "The GUID stays."),
  ("A choice column", "Wrong type."),
  ("Nothing", "Duplicates likely.")],
  k="alternate key", d=0.45)
S(2, 4, 'apply', "Where should you create tables and columns you plan to deploy to test and prod?", [
  ("Inside an unmanaged solution in dev", "Correct."),
  ("Directly in production so users see changes right away", "Uncontrolled."),
  ("In the default solution only", "Hard to move."),
  ("In Excel", "Not deployable.")],
  k="solution dev", d=0.35)
S(2, 4, 'apply', "What does a solution publisher's prefix do?", [
  ("Prefixes new components' schema names", "Correct: e.g. contoso_."),
  ("Sets the price of the solution in AppSource", "Unrelated."),
  ("Encrypts the solution", "Prefixes don't encrypt."),
  ("Names the environment", "Environments are named separately.")],
  k="publisher prefix", d=0.35, s=35)
S(2, 4, 'apply', "What kind of solution should you import into production?", [
  ("Managed", "Correct: locked, cleanly removable."),
  ("Unmanaged, so production users can edit components freely", "Uncontrolled."),
  ("Default", "Not exportable that way."),
  ("None", "Needs deployment.")],
  k="managed prod", d=0.35, s=35)
S(2, 5, 'apply', "Users want a list of only their open cases, sorted by priority. What do you create?", [
  ("A view with filter and sort", "Correct."),
  ("A new table holding copies of open cases", "Duplication."),
  ("A plug-in", "Overkill."),
  ("A business rule", "Not for lists.")],
  k="view", d=0.25, s=35)

L(3,
  know="Diagnosing access errors; privilege inheritance; ownership and sharing; solution layering; plug-in and flow performance; API limits; storage capacity; auditing.",
  do="Diagnoses Dataverse security, deployment and performance issues and fixes causes.",
  indep="Troubleshoots Dataverse independently.",
  scope="Production environments.",
  oos="Platform strategy (L4-L5).",
  mistakes=["Fixing access by adding admin roles", "Unmanaged changes in prod creating layers", "Synchronous plug-ins doing slow work"],
  subs=[("Access problems", "Privileges and sharing."),
        ("Deployment", "Solution layers."),
        ("Performance", "Plug-ins, flows, limits."),
        ("Capacity and audit", "Storage and logs.")])

S(3, 1, 'analyse_debug', "A user gets 'principal user is missing prvReadAccount'. What's the cause?", [
  ("Role lacks Read on Account", "Correct: grant at the right level."),
  ("The Account table has been deleted from the environment", "Different error."),
  ("The user's licence expired", "Different error."),
  ("Wrong browser", "Unrelated.")],
  k="missing privilege", d=0.4)
S(3, 1, 'analyse_debug', "A manager can't see rows owned by staff in a child business unit. Role is Business Unit level. Why?", [
  ("BU level excludes child units", "Correct: use Parent: Child Business Units."),
  ("Managers can never see rows owned by other people", "Wrong."),
  ("The rows are inactive", "Not stated."),
  ("Dataverse is down", "Unrelated.")],
  k="bu depth", d=0.5)
S(3, 2, 'analyse_debug', "A form change imported in a managed solution doesn't appear in prod. What's likely?", [
  ("An unmanaged layer on top overrides it", "Correct: check solution layers."),
  ("Managed solutions can't contain any forms", "They can."),
  ("Prod needs a restart", "Dataverse has no restart step."),
  ("Wrong publisher logo", "Unrelated.")],
  k="unmanaged layer", d=0.55)
S(3, 3, 'analyse_debug', "Saving an Order takes 15 seconds; a synchronous plug-in calls an external API. Fix?", [
  ("Run that work asynchronously", "Correct."),
  ("Add more columns to the Order table so it saves faster", "Unrelated."),
  ("Tell users to wait", "Poor experience."),
  ("Disable auditing", "Not the cause.")],
  k="sync plugin", d=0.45)
S(3, 3, 'analyse_debug', "An integration gets 429 errors from the Dataverse Web API at night. Why?", [
  ("Service protection limits hit", "Correct: honour Retry-After, batch."),
  ("Dataverse shuts down at night for maintenance every day", "It runs continuously."),
  ("Wrong JSON format", "Gives 400."),
  ("Missing table", "Gives 404.")],
  k="api limits", d=0.45, fact=True)
S(3, 4, 'analyse_debug', "Database capacity is near the limit. What usually uses space unexpectedly?", [
  ("Audit logs, attachments and old records", "Correct: review retention."),
  ("Choice columns, which use far more space than any other type", "Not significant."),
  ("Views", "Metadata only."),
  ("Forms", "Metadata only.")],
  k="capacity", d=0.45)
S(3, 1, 'analyse_debug', "A row was shared with a user, but they still can't edit it. Why?", [
  ("Shared with Read only", "Correct: sharing grants specific rights."),
  ("Sharing never works in Dataverse", "It does."),
  ("The row is too big", "Unrelated."),
  ("Licence colour", "Unrelated.")],
  k="share rights", d=0.35)
S(3, 2, 'analyse_debug', "Importing a solution fails: missing dependency on a column. Why?", [
  ("A required component isn't in the target", "Correct: include or import it first."),
  ("Solutions can never depend on other components", "They can."),
  ("Target is too new", "Not the usual cause."),
  ("File too small", "File size isn't a dependency issue.")],
  k="missing dependency", d=0.4)
S(3, 4, 'analyse_debug', "Who changed a customer's credit limit last week? Auditing was off. What should you do going forward?", [
  ("Enable auditing for key tables", "Correct."),
  ("Ask every user whether they remember making the change", "Unreliable."),
  ("Restore a backup daily", "Not audit."),
  ("Nothing", "Leaves a gap.")],
  k="auditing", d=0.3, s=35)
S(3, 3, 'analyse_debug', "A rollup column shows stale totals. Why?", [
  ("Rollups recalculate on a schedule", "Correct: recalc on demand if needed."),
  ("Rollup columns are broken and always show zero", "They work."),
  ("Too many rows", "Not the cause."),
  ("Wrong theme", "Unrelated.")],
  k="rollup stale", d=0.45, fact=True)

L(4,
  know="Environment strategy; ALM with pipelines; data modelling at scale; security model design; integration (virtual tables, Synapse Link); when not to use Dataverse.",
  do="Designs Dataverse architecture and reviews others.",
  indep="Leads Dataverse design for a business area.",
  scope="Multiple apps and environments.",
  oos="Enterprise platform strategy (L5).",
  mistakes=["One environment for everything", "Copying data when virtual tables fit", "Security model per app ad hoc"],
  subs=[("Environments and ALM", "Dev/test/prod and pipelines."),
        ("Data design", "Models at scale."),
        ("Integration", "Virtual tables and export."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "Three teams build apps in one shared dev environment and break each other. What do you do?", [
  ("Separate dev environments per team", "Correct: with shared test/prod via pipelines."),
  ("Keep one environment but ask teams to coordinate by email daily", "Fragile."),
  ("Build in prod", "Unsafe."),
  ("Stop building", "Blocks delivery.")],
  k="env per team", d=0.45)
S(4, 3, 'tradeoff_scenario', "Apps need read access to ERP data that changes constantly. Copy into Dataverse or virtual tables?", [
  ("Virtual tables if performance allows", "Correct: no copy; copy only if needed."),
  ("Copy everything nightly into Dataverse custom tables regardless", "Stale and doubles storage."),
  ("Manual exports", "Stale."),
  ("No access", "Blocks apps.")],
  k="virtual tables", d=0.5)
S(4, 2, 'tradeoff_scenario', "Analytics on Dataverse data is slow when run through the API. What fits?", [
  ("Export to a lake via Synapse Link", "Correct: analyse outside the transactional store."),
  ("Run large analytical queries directly against Dataverse every hour", "Hits limits."),
  ("Excel exports", "Manual."),
  ("Delete data", "Loses value.")],
  k="synapse link", d=0.5, fact=True)
S(4, 4, 'spot_the_flaw', "Review this security design. What is the main flaw?", [
  ("Everyone is System Administrator", "Correct: least privilege violated."),
  ("Business units should never be used", "They're useful."),
  ("Only three roles is too few", "Not the issue."),
  ("Nothing", "Excessive access.")],
  k="security flaw", d=0.35,
  code="Roles: all 120 users = System Administrator (to stop access errors)\nBusiness units: one", lang="text")
S(4, 4, 'spot_the_flaw', "Review this ALM process. What is the flaw?", [
  ("Unmanaged edits made directly in prod", "Correct."),
  ("Solutions shouldn't be exported", "They should."),
  ("Test environments are unnecessary", "They're needed."),
  ("Nothing", "Uncontrolled.")],
  k="alm flaw", d=0.4,
  code="Dev -> export unmanaged -> import to prod\nHotfixes: edit forms directly in prod", lang="text")
R(4, 1, "Order the ALM flow.", [
  ("Build in dev in a solution", "Create."),
  ("Export managed via pipeline", "Package."),
  ("Import and test in test", "Verify."),
  ("Deploy to prod", "Release.")],
  k="alm order", d=0.35)
R(4, 2, "Order data modelling steps for a new app.", [
  ("Identify entities and standard table fit", "Reuse."),
  ("Define relationships and keys", "Structure."),
  ("Set security model", "Protect."),
  ("Add logic and UI", "Behaviour.")],
  k="model order", d=0.4)
M(4, 3, "When is Dataverse a poor fit? Select all that apply.", ok=[
  ("Very high-volume telemetry", "Correct."),
  ("Heavy analytical queries", "Correct.")], bad=[
  ("Business apps with security", "Good fit."),
  ("Relational business data", "Good fit."),
  ("Power Apps solutions", "Good fit.")],
  k="poor fit", d=0.45, s=100)
M(4, 1, "Which support healthy Dataverse ALM? Select all that apply.", ok=[
  ("Managed solutions in prod", "Correct."),
  ("Pipelines or DevOps", "Correct."),
  ("Source control for solutions", "Correct.")], bad=[
  ("Edits in prod", "Uncontrolled."),
  ("One environment", "No isolation.")],
  k="healthy alm", d=0.4, s=100)
M(4, 2, "Which reduce duplicate records? Select all that apply.", ok=[
  ("Alternate keys", "Correct."),
  ("Duplicate detection rules", "Correct.")], bad=[
  ("Text lookups", "Worse."),
  ("More custom tables", "Worse."),
  ("Removing keys", "Worse.")],
  k="duplicates", d=0.4, s=100)

L(5,
  know="Power Platform environment strategy; governance (CoE, DLP); licensing and capacity; Dataverse vs other stores; operating model.",
  do="Sets enterprise Dataverse and Power Platform data strategy.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise Power Platform.",
  oos="Building tables (L1-L3).",
  mistakes=["No environment strategy", "Ignoring capacity cost", "Dataverse for every workload"],
  subs=[("Environment strategy", "Tenant design."),
        ("Governance", "CoE and policies."),
        ("Capacity and licensing", "Cost."),
        ("Standards", "Rules.")])

J(5, 1, 'case_study', "The tenant has 400 environments, many abandoned. What do you do? Choose and justify.", [
  ("Policy, ownership and cleanup", "Correct."),
  ("Delete every environment not used in the last week", "Destroys data."),
  ("Ignore", "Cost and risk grow."),
  ("Freeze creation forever", "Blocks makers.")],
  rubric=[("Policy", 2, "Who creates what type", "Partial", "None"),
          ("Ownership", 2, "Owners and reviews", "Partial", "None"),
          ("Cleanup", 1, "Safe retirement", "Brief", "None")],
  strong="Set environment types and creation rules, assign owners, and retire abandoned ones after notice and backup.",
  weak="Delete all.", k="environment sprawl", d=0.5)
J(5, 2, 'tradeoff_scenario', "How do you govern makers without blocking them? Choose and justify.", [
  ("CoE toolkit, DLP and maker training", "Correct."),
  ("Block all citizen development across the company", "Loses value."),
  ("No governance", "Risk."),
  ("Approve every app centrally", "Bottleneck.")],
  rubric=[("Guardrails", 2, "DLP, environments", "Partial", "None"),
          ("Visibility", 2, "Inventory", "Partial", "None"),
          ("Enablement", 1, "Training", "Brief", "None")],
  strong="Use DLP policies and environment tiers, monitor with the CoE toolkit, and train makers.",
  weak="Block makers.", k="maker governance", d=0.5)
J(5, 3, 'case_study', "Capacity overage costs are rising. What do you do? Choose and justify.", [
  ("Analyse usage, set retention, right-size", "Correct."),
  ("Buy more capacity every quarter without analysis", "Wasteful."),
  ("Delete audit logs", "Compliance risk."),
  ("Ignore", "Costs grow.")],
  rubric=[("Analysis", 2, "What consumes space", "Partial", "None"),
          ("Retention", 2, "Policies", "Partial", "None"),
          ("Decision", 1, "Buy only after", "Brief", "None")],
  strong="Find what consumes capacity, set retention for audit and attachments, then buy only what's needed.",
  weak="Buy more.", k="capacity cost", d=0.5)
J(5, 1, 'tradeoff_scenario', "Should Dataverse be the default store for all new business apps? Choose and justify.", [
  ("Default for Power Platform apps; others by fit", "Correct."),
  ("Mandatory for every application, including high-volume systems", "Poor fit."),
  ("Never", "Loses benefits."),
  ("Let anyone choose", "Fragmentation.")],
  rubric=[("Fit", 2, "Strengths", "Partial", "None"),
          ("Limits", 2, "Cost, volume", "Partial", "None"),
          ("Decision rule", 1, "Clear criteria", "Brief", "None")],
  strong="Default for Power Platform business apps; high-volume or analytical workloads use other stores.",
  weak="Always.", k="default store", d=0.5)
J(5, 4, 'case_study', "What naming and design standards do you set for Dataverse? Choose and justify.", [
  ("Publisher prefix, naming and reuse rules", "Correct."),
  ("Let makers name tables however they like", "Inconsistent."),
  ("Long manual", "Unread."),
  ("No custom tables", "Too rigid.")],
  rubric=[("Naming", 2, "Prefixes, conventions", "Partial", "None"),
          ("Reuse", 2, "Standard tables first", "Partial", "None"),
          ("Adoption", 1, "Templates", "Brief", "None")],
  strong="One publisher prefix, naming conventions, and a rule to check standard tables before custom ones.",
  weak="Anything goes.", k="design standard", d=0.45)
S(5, 2, 'strategy_standards', "What should DLP policies control?", [
  ("Which connectors can mix data", "Correct."),
  ("The colours makers are allowed to use in their apps", "Unrelated."),
  ("Licence prices", "Unrelated."),
  ("Table names", "Unrelated.")],
  k="dlp", d=0.35)
S(5, 1, 'strategy_standards', "Which environment types should a tenant strategy define?", [
  ("Personal, team dev/test/prod", "Correct."),
  ("A single shared environment for all users and all apps", "No isolation."),
  ("One per user", "Sprawl."),
  ("None", "No strategy.")],
  k="env types", d=0.35)
S(5, 3, 'strategy_standards', "Who should approve production Dataverse environments?", [
  ("Platform team with business owner", "Correct."),
  ("Any maker who wants one for any purpose at any time", "Sprawl."),
  ("No one", "Uncontrolled."),
  ("External vendor", "Not their role.")],
  k="prod approval", d=0.35)
M(5, 2, "Which belong in Power Platform governance? Select all that apply.", ok=[
  ("DLP policies", "Correct."),
  ("Environment strategy", "Correct."),
  ("App inventory", "Correct.")], bad=[
  ("Banning all makers", "Loses value."),
  ("Unlimited environments", "Sprawl.")],
  k="pp governance", d=0.35, s=110)
M(5, 3, "Which drive Dataverse capacity use? Select all that apply.", ok=[
  ("Audit logs", "Correct."),
  ("File attachments", "Correct.")], bad=[
  ("Form layouts", "Metadata."),
  ("View definitions", "Metadata."),
  ("Theme settings", "Negligible.")],
  k="capacity drivers", d=0.4, s=110)
