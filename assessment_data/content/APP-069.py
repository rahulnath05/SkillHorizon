from dsl import L, S, M, R, J
SKILL = 'APP-069'  # Power Apps canvas apps

L(1,
  know="Screens and controls; data sources and connectors; galleries and forms; Power Fx basics; Navigate; properties like Items, OnSelect and Text; saving and sharing.",
  do="Builds a simple canvas app with a gallery, a form and navigation on a single data source.",
  indep="Builds simple apps with guidance.",
  scope="Personal or small-team apps.",
  oos="Variables, delegation, Patch and performance (L2+).",
  mistakes=["Hard-coding values instead of using data", "Sharing the app without sharing the data source", "Putting logic in every control instead of reusable formulas"],
  subs=[("Controls and screens", "Building blocks."),
        ("Data", "Connections, galleries and forms."),
        ("Power Fx basics", "Formulas and properties."),
        ("Navigation", "Moving between screens."),
        ("Sharing", "Publishing to users.")])

S(1, 1, 'recall', "Which control shows a scrollable list of records?", [
  ("Gallery", "Correct."),
  ("Label", "Shows text."),
  ("Edit form, which lists every record in the table at once", "Edits one record."),
  ("Timer", "Counts time.")],
  k="gallery", d=0.2, s=35)
S(1, 2, 'recall', "Which gallery property sets the records it displays?", [
  ("Items", "Correct."),
  ("Text", "For labels and inputs."),
  ("OnSelect, which loads records when the gallery is clicked", "Runs actions."),
  ("Default", "For inputs.")],
  k="items", d=0.25, s=35)
S(1, 2, 'recall', "Which function saves an edit form's changes to its data source?", [
  ("SubmitForm(EditForm1)", "Correct."),
  ("Save(EditForm1)", "Not a Power Fx function for forms."),
  ("Navigate(EditForm1)", "Moves screens."),
  ("Refresh(EditForm1), which writes the form's values back", "Reloads data.")],
  k="submitform", d=0.25, s=35)
S(1, 3, 'recall', "Power Fx formulas in canvas apps are most like:", [
  ("Excel formulas", "Correct: declarative, recalculated."),
  ("Compiled C# classes deployed to a server", "Not how Power Fx works."),
  ("SQL stored procedures", "Different model."),
  ("HTML", "Markup.")],
  k="power fx like excel", d=0.2, s=35)
S(1, 3, 'recall', "A label should show the selected gallery item's Name. Which formula?", [
  ("Gallery1.Selected.Name", "Correct."),
  ("Gallery1.Name", "Not a gallery property."),
  ("Selected(Gallery1, Name)", "Not a function."),
  ("Name", "No context outside the gallery.")],
  k="selected", d=0.3, s=35)
S(1, 3, 'recall', "Which function filters a table to rows where Status is 'Open'?", [
  ("Filter(Tickets, Status = \"Open\")", "Correct."),
  ("Search(Tickets, Status, \"Open\") with columns first", "Wrong argument order."),
  ("Where(Tickets, \"Open\")", "Not Power Fx."),
  ("Sort(Tickets, Open)", "Sorts.")],
  k="filter", d=0.25, s=35)
S(1, 4, 'recall', "Which goes to DetailScreen when a button is pressed?", [
  ("OnSelect: Navigate(DetailScreen)", "Correct."),
  ("Text: Navigate(DetailScreen)", "Text shows a value."),
  ("Items: DetailScreen", "Not navigation."),
  ("OnSelect: Go(DetailScreen)", "No Go function.")],
  k="navigate", d=0.2, s=35)
S(1, 4, 'recall', "Which returns to the previous screen?", [
  ("Back()", "Correct."),
  ("Navigate(Previous)", "Not a valid target."),
  ("Return()", "Not a Power Fx function."),
  ("Exit(), which closes only the current screen", "Exits the app.")],
  k="back", d=0.25, s=35)
S(1, 5, 'recall', "You share an app using a SharePoint list. What else must users have?", [
  ("Access to the SharePoint list", "Correct."),
  ("Nothing, sharing the app grants access to all its data", "Data permissions are separate."),
  ("Admin rights", "Excessive."),
  ("A Power BI licence", "Unrelated.")],
  k="share data", d=0.35)
S(1, 5, 'recall', "After editing an app, what makes changes visible to users?", [
  ("Publish the app", "Correct."),
  ("Saving a draft only, without publishing", "Users see the published version."),
  ("Closing the browser", "Closing doesn't publish."),
  ("Renaming the app", "Names don't affect versions.")],
  k="publish", d=0.25, s=35)

L(2,
  know="Variables (Set, UpdateContext); collections; Patch; LookUp; delegation and its limits; named formulas and App.OnStart; components; responsive layout containers; error handling with IfError and Errors.",
  do="Builds multi-screen apps with variables, Patch, delegable queries and reusable components.",
  indep="Builds team apps independently.",
  scope="Departmental apps.",
  oos="Diagnosing performance and delegation issues (L3).",
  mistakes=["Ignoring delegation warnings", "Heavy App.OnStart", "Global variables for everything"],
  subs=[("Variables and collections", "State in apps."),
        ("Writing data", "Patch and LookUp."),
        ("Delegation", "Large data."),
        ("Reuse", "Components and named formulas."),
        ("Errors and layout", "IfError and containers.")])

S(2, 1, 'apply', "Which sets a variable available on every screen?", [
  ("Set(varUser, User())", "Correct: global variable."),
  ("UpdateContext({varUser: User()})", "Screen-scoped."),
  ("Collect(varUser, User())", "Creates a collection."),
  ("Let varUser = User()", "Not Power Fx.")],
  k="set global", d=0.3, s=35)
S(2, 1, 'apply', "Which loads a table into a local collection, replacing its contents?", [
  ("ClearCollect(colItems, Items)", "Correct."),
  ("Collect(colItems, Items)", "Appends without clearing."),
  ("Set(colItems, Items) as a collection", "Sets a variable."),
  ("Patch(colItems, Items)", "Updates records.")],
  k="clearcollect", d=0.3, s=35)
S(2, 2, 'apply', "Which creates a new record in a data source without a form?", [
  ("Patch(Tickets, Defaults(Tickets), {Title: \"New\"})", "Correct."),
  ("SubmitForm(Tickets)", "Needs a form."),
  ("Insert(Tickets, {Title: \"New\"}) with a defaults record", "Insert isn't a Power Fx function."),
  ("Collect(\"New\", Tickets, Defaults)", "Wrong arguments; Collect writes to a collection or source.")],
  k="patch create", d=0.35)
S(2, 2, 'apply', "Which returns the first customer with email equal to the input?", [
  ("LookUp(Customers, Email = txtEmail.Text)", "Correct."),
  ("Filter(Customers, Email = txtEmail.Text).All", "Not valid."),
  ("Find(Customers, txtEmail.Text)", "Find searches text."),
  ("First(Customers)", "Ignores the email.")],
  k="lookup", d=0.3, s=35)
S(2, 3, 'apply', "A Filter on a 50,000-row SharePoint list shows a delegation warning. What does it mean?", [
  ("Only the first rows are checked locally", "Correct: results may be incomplete."),
  ("The formula is a syntax error and the app won't run", "It runs, with risk."),
  ("The data is encrypted", "Unrelated."),
  ("The list must be deleted", "The list is fine; the query isn't delegable.")],
  k="delegation warning", d=0.4)
S(2, 3, 'apply', "What is the default data row limit for non-delegable queries, and its maximum?", [
  ("500, raisable to 2,000", "Correct."),
  ("100, with no way to raise it", "Not the default."),
  ("Unlimited", "Limited."),
  ("10,000", "Higher than allowed.")],
  k="row limit", d=0.45, fact=True)
S(2, 4, 'apply', "The same header with logo and user name appears on 8 screens. What do you build?", [
  ("A component", "Correct."),
  ("Copy the controls onto every screen and edit each one separately", "Hard to maintain."),
  ("A collection", "Holds data."),
  ("A flow", "Not UI.")],
  k="component", d=0.25, s=35)
S(2, 4, 'apply', "App.OnStart has grown slow. What modern alternative defines values declaratively?", [
  ("Named formulas in App.Formulas", "Correct: evaluated when needed."),
  ("Move all of OnStart into a Timer control that runs at launch", "Still sequential load."),
  ("Delete OnStart", "Loses setup."),
  ("Use a flow", "Not needed.")],
  k="named formulas", d=0.45, fact=True)
S(2, 5, 'apply', "A Patch may fail due to permissions. How do you show a friendly message?", [
  ("IfError(Patch(...), Notify(...))", "Correct."),
  ("Wrap it in If(true, ...) to catch any error", "Doesn't catch errors."),
  ("Ignore failures", "Users get no feedback."),
  ("Use Back()", "Unrelated.")],
  k="iferror", d=0.4)
S(2, 5, 'apply', "The app must work on phones and tablets. What helps layout adapt?", [
  ("Horizontal/vertical containers", "Correct: responsive layout."),
  ("Fixed X and Y positions for every control on each screen", "Doesn't adapt."),
  ("Separate app per device", "Duplication."),
  ("Smaller fonts", "Doesn't adapt.")],
  k="containers", d=0.35)

L(3,
  know="Delegation diagnosis by data source; performance (OnStart, Concurrent, LookUps in galleries); Monitor tool; formula dependencies; data source limits; licensing triggers (premium connectors).",
  do="Diagnoses slow, incomplete or failing canvas apps and fixes causes.",
  indep="Troubleshoots apps independently.",
  scope="Production apps with many users.",
  oos="Platform strategy (L4-L5).",
  mistakes=["Loading everything at start", "LookUp per gallery row", "Assuming all functions delegate"],
  subs=[("Delegation", "Incomplete results."),
        ("Performance", "Slow load and screens."),
        ("Diagnostics", "Monitor and app checker."),
        ("Licensing and limits", "Premium and quotas.")])

S(3, 1, 'analyse_debug', "Users can't find tickets older than a few months in a search gallery over 20,000 rows. Why?", [
  ("A non-delegable filter only scans the first rows", "Correct: use delegable functions or Dataverse."),
  ("Old tickets are archived automatically by Power Apps", "No such behaviour."),
  ("The gallery has a 20-item limit", "Galleries scroll."),
  ("A network issue", "Results are consistent, not intermittent.")],
  k="delegation missing rows", d=0.45)
S(3, 1, 'analyse_debug', "Search() over a SharePoint list triggers delegation warnings. Why?", [
  ("Search isn't delegable to SharePoint", "Correct: use StartsWith or another source."),
  ("Search can't be used with text columns", "It can."),
  ("SharePoint has no text", "SharePoint stores text columns."),
  ("A licensing bug", "Delegation is by design.")],
  k="search sharepoint", d=0.55, fact=True)
S(3, 2, 'analyse_debug', "The app takes 25 seconds to open; OnStart loads ten collections one after another. Fix?", [
  ("Load lazily or with Concurrent()", "Correct: or use named formulas."),
  ("Add more collections so screens open faster later", "Slower start."),
  ("Use bigger images", "Slower."),
  ("Restart the app", "No fix.")],
  k="slow onstart", d=0.4)
S(3, 2, 'analyse_debug', "A gallery shows each order's customer name via LookUp per row; scrolling is slow. Why?", [
  ("One lookup call per row", "Correct: use relationships or join first."),
  ("Galleries can only render ten rows per second", "No such limit."),
  ("Fonts are too large", "Not the cause."),
  ("A delegation bug", "It's call volume.")],
  k="lookup per row", d=0.45)
S(3, 3, 'analyse_debug', "Which tool shows each network call and formula event an app makes at runtime?", [
  ("Monitor", "Correct."),
  ("App checker, which lists accessibility issues only", "Static checks."),
  ("Power BI", "Unrelated."),
  ("Solution checker", "Static analysis.")],
  k="monitor", d=0.35, s=35)
S(3, 3, 'analyse_debug', "App checker shows many formula warnings, but the app 'works'. Why care?", [
  ("Warnings flag delegation and a11y risks", "Correct."),
  ("Warnings slow down the editor only, not the app", "They signal real issues."),
  ("Never care", "Risky."),
  ("They expire", "Warnings persist until fixed.")],
  k="app checker", d=0.35)
S(3, 4, 'analyse_debug', "Adding a SQL Server connector made users need a different licence. Why?", [
  ("SQL Server is a premium connector", "Correct."),
  ("Any second data source triggers extra licensing automatically", "Only premium ones."),
  ("SQL is banned", "SQL is allowed with premium licences."),
  ("A bug", "Expected.")],
  k="premium connector", d=0.4, fact=True)
S(3, 2, 'analyse_debug', "Patch inside ForAll over 1,000 rows is very slow. What helps?", [
  ("Patch a table in one call", "Correct: batch rather than per row."),
  ("Wrap ForAll in another ForAll to parallelise it", "Nesting multiplies calls."),
  ("Use Timer", "Timers don't batch writes."),
  ("Delete rows first", "Loses data.")],
  k="forall patch", d=0.55)
S(3, 4, 'analyse_debug', "A flow called from the app intermittently fails with throttling errors. Why?", [
  ("Connector request limits exceeded", "Correct: reduce calls or batch."),
  ("Flows cannot be called from canvas apps", "They can."),
  ("The app is offline", "Different error."),
  ("Wrong theme", "Irrelevant.")],
  k="throttling", d=0.45)
S(3, 1, 'analyse_debug', "A filter with a date comparison on SharePoint works in testing but misses rows in prod. What should you check?", [
  ("Delegation support for that comparison", "Correct: prod has more rows."),
  ("Whether prod uses a different alphabet for dates", "Dates don't use alphabets."),
  ("Font size", "Irrelevant."),
  ("Screen count", "Irrelevant.")],
  k="test vs prod rows", d=0.5)

L(4,
  know="Choosing data sources (SharePoint vs Dataverse vs SQL); canvas vs model-driven; ALM with solutions; environment variables and connection references; app design standards; testing (Test Studio).",
  do="Designs canvas app solutions and reviews others' apps.",
  indep="Leads Power Apps delivery for a department.",
  scope="Multiple apps and environments.",
  oos="Enterprise platform strategy (L5).",
  mistakes=["SharePoint for large relational data", "Hard-coded URLs and IDs", "No ALM"],
  subs=[("Data source choice", "SharePoint, Dataverse, SQL."),
        ("App type choice", "Canvas vs model-driven."),
        ("ALM", "Solutions and config."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "An app will hold 500,000 related records with row security. SharePoint or Dataverse?", [
  ("Dataverse", "Correct: relational, delegable, secure."),
  ("SharePoint lists, since they're included with Microsoft 365 licences", "Limits at this scale."),
  ("Excel on OneDrive", "Not for this scale."),
  ("Local collections", "Not persistent.")],
  k="sharepoint vs dataverse", d=0.45)
S(4, 2, 'tradeoff_scenario', "A data-heavy case management app with standard forms and views. Canvas or model-driven?", [
  ("Model-driven", "Correct: generated UI on Dataverse."),
  ("Canvas, hand-building every form and view pixel by pixel", "More effort."),
  ("Power BI", "Not for editing."),
  ("Excel", "Excel isn't an app type.")],
  k="canvas vs model", d=0.45)
S(4, 3, 'tradeoff_scenario', "An app has the SharePoint site URL hard-coded and breaks when moved to prod. What do you use?", [
  ("Environment variables in a solution", "Correct."),
  ("Edit the URL by hand in each environment after every import", "Error-prone."),
  ("Separate apps per environment", "Duplication."),
  ("Leave it", "Breaks.")],
  k="env variables", d=0.4)
S(4, 4, 'spot_the_flaw', "Review this app design. What is the main flaw?", [
  ("Non-delegable search on a large list", "Correct."),
  ("Galleries can't use Filter", "They can."),
  ("SharePoint can't hold text", "It can."),
  ("Nothing", "Results will be incomplete.")],
  k="design flaw", d=0.45,
  code="Data: SharePoint list, 80,000 items\nGallery.Items: Filter(Assets, txtSearch.Text in Description)\nData row limit: 2000", lang="text")
S(4, 4, 'spot_the_flaw', "Review this deployment approach. What is the flaw?", [
  ("Apps outside solutions, manual export", "Correct."),
  ("Apps can't be exported", "They can."),
  ("Prod environments are unnecessary", "They're needed."),
  ("Nothing", "Uncontrolled.")],
  k="alm flaw", d=0.4,
  code="Apps built in default environment, outside solutions\nDeploy: export .msapp, email to admin, import manually in prod", lang="text")
R(4, 3, "Order the ALM flow for a canvas app.", [
  ("Build inside a solution in dev", "Create."),
  ("Set environment variables and connection references", "Configure."),
  ("Deploy managed to test", "Verify."),
  ("Deploy to prod", "Release.")],
  k="alm order", d=0.4)
R(4, 1, "Order data sources by suitability for large relational app data, best first.", [
  ("Dataverse", "Best fit."),
  ("Azure SQL", "Strong, premium."),
  ("SharePoint lists", "Limited."),
  ("Excel files", "Weakest.")],
  k="source order", d=0.45)
M(4, 3, "Which belong in canvas app ALM? Select all that apply.", ok=[
  ("Solutions", "Correct."),
  ("Environment variables", "Correct."),
  ("Connection references", "Correct.")], bad=[
  ("Hard-coded URLs", "Breaks."),
  ("Editing in prod", "Uncontrolled.")],
  k="alm parts", d=0.4, s=100)
M(4, 1, "Which suggest moving from SharePoint to Dataverse? Select all that apply.", ok=[
  ("Large volumes with complex filters", "Correct."),
  ("Row-level security needs", "Correct.")], bad=[
  ("A 50-item lookup list", "SharePoint fine."),
  ("Simple personal app", "SharePoint fine."),
  ("Document storage", "SharePoint fits.")],
  k="move to dataverse", d=0.45, s=100)
M(4, 2, "Which are canvas app design good practices? Select all that apply.", ok=[
  ("Consistent components", "Correct."),
  ("Accessible labels", "Correct."),
  ("Delegable queries", "Correct.")], bad=[
  ("Hard-coded colours per control", "Inconsistent."),
  ("Giant OnStart", "Slow.")],
  k="design practices", d=0.35, s=100)

L(5,
  know="Citizen development strategy; fusion teams; governance and DLP; licensing; app lifecycle and support; CoE.",
  do="Sets organisation strategy for canvas apps and citizen development.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise low-code.",
  oos="Building apps (L1-L3).",
  mistakes=["No support model for maker apps", "Banning makers", "Ignoring licensing cost"],
  subs=[("Citizen development", "Enabling makers."),
        ("Support model", "Critical apps."),
        ("Licensing", "Cost."),
        ("Standards", "Rules.")])

J(5, 1, 'case_study', "Business makers built 300 apps; some are now business-critical with no support. What do you do? Choose and justify.", [
  ("Tier apps; move critical ones to supported ALM", "Correct."),
  ("Delete all maker apps and rebuild them in IT", "Destroys value."),
  ("Ignore", "Risk."),
  ("Freeze all apps", "Blocks business.")],
  rubric=[("Inventory", 2, "Find critical apps", "Partial", "None"),
          ("Tiers", 2, "Support by criticality", "Partial", "None"),
          ("Partnership", 1, "Fusion teams", "Brief", "None")],
  strong="Inventory apps, tier by criticality, and move critical ones into supported ALM with fusion teams.",
  weak="Delete them.", k="maker app support", d=0.55)
J(5, 2, 'tradeoff_scenario', "Should premium connectors be open to all makers? Choose and justify.", [
  ("Through DLP and licensing review", "Correct."),
  ("Yes, with no controls, to maximise innovation", "Data and cost risk."),
  ("Never", "Blocks value."),
  ("Only IT", "Bottleneck.")],
  rubric=[("Risk", 2, "Data exposure", "Partial", "None"),
          ("Cost", 2, "Licensing", "Partial", "None"),
          ("Process", 1, "Request path", "Brief", "None")],
  strong="Allow premium connectors through DLP-governed environments and a licence request process.",
  weak="Open to all.", k="premium access", d=0.5)
J(5, 3, 'case_study', "How do you grow citizen developers safely? Choose and justify.", [
  ("Training, champions and guardrails", "Correct."),
  ("Let anyone build anything with no guidance", "Risk."),
  ("Ban citizen development", "Loses value."),
  ("Hire only pro developers", "Slow.")],
  rubric=[("Enablement", 2, "Training, champions", "Partial", "None"),
          ("Guardrails", 2, "DLP, environments", "Partial", "None"),
          ("Recognition", 1, "Community", "Brief", "None")],
  strong="Train makers, build a champion network, and provide safe environments with DLP.",
  weak="Ban it.", k="citizen growth", d=0.45)
J(5, 4, 'tradeoff_scenario', "What canvas app standards do you set? Choose and justify.", [
  ("Template app, naming and delegation rules", "Correct."),
  ("A long manual nobody has to follow", "Ignored."),
  ("None", "Inconsistent."),
  ("Approve every app", "Bottleneck.")],
  rubric=[("Template", 2, "Starter app", "Partial", "None"),
          ("Rules", 2, "Naming, delegation, a11y", "Partial", "None"),
          ("Checks", 1, "App checker", "Brief", "None")],
  strong="A template app with components, naming and delegation rules, checked with app and solution checkers.",
  weak="Manual.", k="canvas standards", d=0.45)
J(5, 1, 'case_study', "When should a maker app be rebuilt by professional developers? Choose and justify.", [
  ("When criticality or complexity outgrows low-code", "Correct."),
  ("As soon as any maker app has more than one user", "Too early."),
  ("Never", "Risk."),
  ("Always", "Wasteful.")],
  rubric=[("Criteria", 2, "Criticality, scale, complexity", "Partial", "None"),
          ("Process", 2, "Graduation path", "Partial", "None"),
          ("Partnership", 1, "Keep makers involved", "Brief", "None")],
  strong="Graduate apps when criticality, scale or complexity exceed low-code limits, keeping the maker as product owner.",
  weak="Never.", k="graduation", d=0.5)
S(5, 2, 'strategy_standards', "Who should support a business-critical canvas app?", [
  ("A named team with defined SLAs", "Correct."),
  ("The original maker in their spare time, indefinitely", "Fragile."),
  ("No one", "Risk."),
  ("Microsoft", "Platform only.")],
  k="critical support", d=0.3)
S(5, 4, 'strategy_standards', "Which checks should run before a canvas app goes to production?", [
  ("App and solution checker, plus testing", "Correct."),
  ("A quick look by the maker's manager", "Insufficient."),
  ("None", "Risk."),
  ("Spell check", "Insufficient.")],
  k="prod checks", d=0.35)
S(5, 3, 'strategy_standards', "How should licence costs for apps be managed?", [
  ("Track usage; assign licences by need", "Correct."),
  ("Buy premium for every employee just in case", "Wasteful."),
  ("Ignore", "Overruns."),
  ("Ban premium", "Blocks value.")],
  k="licence mgmt", d=0.35)
M(5, 1, "Which belong in a citizen development programme? Select all that apply.", ok=[
  ("Maker training", "Correct."),
  ("Champion network", "Correct."),
  ("Safe environments", "Correct.")], bad=[
  ("No governance", "Risk."),
  ("Banning sharing", "Limits value.")],
  k="programme parts", d=0.35, s=110)
M(5, 2, "Which signal an app needs a support tier upgrade? Select all that apply.", ok=[
  ("Used in a core process", "Correct."),
  ("Hundreds of users", "Correct.")], bad=[
  ("Bright colours", "Irrelevant."),
  ("Built last week", "Age isn't criticality."),
  ("Has three screens", "Irrelevant.")],
  k="tier upgrade", d=0.4, s=110)
