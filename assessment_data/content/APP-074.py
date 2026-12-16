from dsl import L, S, M, R, J
SKILL = 'APP-074'  # Power Automate cloud flows

L(1,
  know="Triggers (automated, instant, scheduled); actions; connectors and connections; dynamic content; conditions; run history; approvals basics.",
  do="Builds simple flows from templates or scratch with a trigger, a condition and a few actions.",
  indep="Builds simple flows with guidance.",
  scope="Personal and small-team automations.",
  oos="Loops, error handling, expressions in depth, ALM (L2+).",
  mistakes=["Wrong trigger type", "Flows tied to personal accounts", "Not checking run history after failures"],
  subs=[("Triggers", "What starts a flow."),
        ("Actions and connectors", "What a flow does."),
        ("Dynamic content", "Passing data between steps."),
        ("Conditions", "Branching."),
        ("Monitoring", "Run history.")])

S(1, 1, 'recall', "A flow should run every weekday at 9am. Which trigger type?", [
  ("Scheduled (Recurrence)", "Correct."),
  ("Automated, fired by a new email arriving", "Event-driven."),
  ("Instant", "Manual button."),
  ("Approval", "That's an action.")],
  k="scheduled", d=0.2, s=35)
S(1, 1, 'recall', "A flow should start when a new file lands in a SharePoint library. Which type?", [
  ("Automated", "Correct: event trigger."),
  ("Scheduled, polling every minute with a recurrence", "Works, but not the event type."),
  ("Instant", "Manual."),
  ("Desktop", "Different product.")],
  k="automated", d=0.25, s=35)
S(1, 2, 'recall', "What is a connector?", [
  ("A wrapper for a service's API", "Correct: e.g. Outlook, SharePoint."),
  ("A cable linking two servers in the data centre", "Not this."),
  ("A variable", "Variables hold values, not APIs."),
  ("A flow template", "Templates are starter flows.")],
  k="connector", d=0.2, s=35)
S(1, 2, 'recall', "What is a connection in Power Automate?", [
  ("Stored sign-in for a connector", "Correct."),
  ("A list of every flow that uses the same connector", "Not a connection."),
  ("A trigger", "Triggers start flows."),
  ("A licence", "Licences grant rights to use.")],
  k="connection", d=0.3, s=35)
S(1, 3, 'recall', "How do you insert the email subject from the trigger into a later action?", [
  ("Pick it from dynamic content", "Correct."),
  ("Type the subject text by hand into the action each time", "Static."),
  ("Copy from run history", "Static."),
  ("Use a variable named Subject automatically", "No such auto variable.")],
  k="dynamic content", d=0.2, s=35)
S(1, 4, 'recall', "Invoices over 50,000 need manager approval; others are auto-approved. Which control?", [
  ("Condition", "Correct."),
  ("Apply to each", "Loops."),
  ("Terminate, which decides the branch automatically", "Ends the run."),
  ("Delay", "Waits.")],
  k="condition", d=0.25, s=35)
S(1, 4, 'recall', "Which action waits for a person's approve or reject response?", [
  ("Start and wait for an approval", "Correct."),
  ("Send an email (V2) and read the reply automatically", "Doesn't capture decisions."),
  ("Delay until", "Waits for time."),
  ("Compose", "Builds values.")],
  k="approval", d=0.3, s=35)
S(1, 5, 'recall', "A flow failed last night. Where do you see which step failed?", [
  ("Run history", "Correct."),
  ("The connector's documentation page online", "General info only."),
  ("Your inbox only", "Partial."),
  ("The flow's description", "Not runtime info.")],
  k="run history", d=0.2, s=35)
S(1, 5, 'recall', "You turn a flow off. What happens to its trigger events meanwhile?", [
  ("Generally, they aren't processed", "Correct: plan downtime carefully."),
  ("They queue forever and all run when the flow is turned back on", "Not generally."),
  ("They're sent to your manager", "Events aren't forwarded."),
  ("The flow is deleted", "Off isn't deleted.")],
  k="flow off", d=0.45, fact=True)
S(1, 2, 'recall', "Why avoid building team-critical flows under one person's account?", [
  ("Flows break if that person leaves", "Correct: use co-owners or service accounts."),
  ("Personal accounts can't use any connectors at all", "They can."),
  ("They run slower", "Speed isn't the risk."),
  ("They cost more", "Not the main issue.")],
  k="personal owner", d=0.35)

L(2,
  know="Apply to each and concurrency; variables; Compose; expressions (formatDateTime, convertTimeZone, coalesce); Do until; scopes and configure run after; child flows; trigger conditions; pagination.",
  do="Builds robust flows with loops, expressions, error handling and reusable child flows.",
  indep="Builds team flows independently.",
  scope="Departmental automations.",
  oos="Diagnosing throttling, performance and ALM issues (L3).",
  mistakes=["Variables inside loops with concurrency", "No error handling", "Triggers firing on every change"],
  subs=[("Loops", "Apply to each, Do until."),
        ("Expressions", "Functions."),
        ("Error handling", "Scopes and run after."),
        ("Reuse", "Child flows."),
        ("Trigger tuning", "Trigger conditions.")])

S(2, 1, 'apply', "You get 40 SharePoint items and must email each owner. Which control?", [
  ("Apply to each", "Correct."),
  ("Condition", "Branches once."),
  ("Do until, looping until the list becomes empty", "Possible but awkward."),
  ("Switch", "Branches.")],
  k="apply to each", d=0.2, s=35)
S(2, 1, 'apply', "Apply to each with concurrency 20 increments a variable; totals are wrong. Why?", [
  ("Parallel iterations race on the variable", "Correct: run sequentially or avoid shared variables."),
  ("Variables can't be used inside loops at all", "They can."),
  ("Concurrency is ignored", "It's honoured."),
  ("A bug", "Expected behaviour.")],
  k="concurrency variable", d=0.5)
S(2, 2, 'apply', "Which expression shows the current time in India?", [
  ("convertTimeZone(utcNow(), 'UTC', 'India Standard Time')", "Correct."),
  ("utcNow() alone, which already returns local time", "It returns UTC."),
  ("now('IST')", "Not a function."),
  ("formatDateTime('IST')", "Wrong usage.")],
  k="convert timezone", d=0.4, fact=True)
S(2, 2, 'apply', "A field may be null; you want 'N/A' instead. Which expression?", [
  ("coalesce(field, 'N/A')", "Correct."),
  ("if(field, 'N/A')", "Wrong arguments."),
  ("default(field)", "Not a function."),
  ("empty(field)", "Returns a boolean.")],
  k="coalesce", d=0.35, s=35)
S(2, 3, 'apply', "How do you implement try/catch in a flow?", [
  ("Scopes with configure run after", "Correct: catch runs on failure or timeout."),
  ("Wrap the flow in a Condition that checks for errors", "Can't catch failures."),
  ("Use Terminate first", "Ends the run."),
  ("Not possible", "It is.")],
  k="try catch scope", d=0.45)
S(2, 3, 'apply', "In the catch scope, how do you end the run as failed after logging?", [
  ("Terminate with status Failed", "Correct."),
  ("Delete the flow", "Absurd."),
  ("Do nothing; the run will be marked failed automatically after catch succeeds", "It may show succeeded."),
  ("Delay", "Delay just waits.")],
  k="terminate failed", d=0.45)
S(2, 4, 'apply', "Five flows repeat the same 'create ticket' steps. What do you build?", [
  ("A child flow", "Correct: called with Run a Child Flow, in a solution."),
  ("Copy the steps into each flow and update all five on changes", "Duplication."),
  ("A template", "Copies, not reuse."),
  ("A variable", "Not reuse.")],
  k="child flow", d=0.35, fact=True)
S(2, 5, 'apply', "A flow triggers on every SharePoint item edit but should only run when Status becomes Approved. What helps most?", [
  ("A trigger condition", "Correct: avoids runs, saving quota."),
  ("A Condition as the first action that ends other runs", "Still consumes runs."),
  ("A Delay", "Delay doesn't filter runs."),
  ("Turn it off", "Loses automation.")],
  k="trigger condition", d=0.45)
S(2, 1, 'apply', "Get items returns only 100 rows from a 4,000-item list. What do you change?", [
  ("Turn on pagination with a threshold", "Correct (or set Top Count)."),
  ("Run Get items 40 times with the same settings", "Same 100 rows."),
  ("Increase delay", "Delay doesn't page results."),
  ("Use Compose", "Compose doesn't fetch rows.")],
  k="pagination", d=0.4, fact=True)
S(2, 2, 'apply', "Which action holds an intermediate value without declaring a variable?", [
  ("Compose", "Correct."),
  ("Initialize variable inside an Apply to each loop", "Not allowed inside loops."),
  ("Terminate", "Ends run."),
  ("Scope", "Groups actions.")],
  k="compose", d=0.35, s=35)

L(3,
  know="Throttling and request limits; long runs and timeouts; trigger duplicates; connection and ownership failures; performance (loops, concurrency); run history analysis.",
  do="Diagnoses failing, slow or duplicate flow runs and fixes causes.",
  indep="Troubleshoots flows independently.",
  scope="Production flows.",
  oos="Platform strategy (L4-L5).",
  mistakes=["Loops calling APIs one by one", "Ignoring 429s", "Flows owned by leavers"],
  subs=[("Throttling and limits", "Request limits."),
        ("Duplicates and triggers", "Repeated runs."),
        ("Ownership", "Connections and owners."),
        ("Performance", "Slow runs.")])

S(3, 1, 'analyse_debug', "Runs fail with 429 errors during a big import. Why?", [
  ("Connector or platform limits hit", "Correct: batch and space calls."),
  ("The flow has too many comments in its actions", "Unrelated."),
  ("Wrong time zone", "Unrelated."),
  ("Expired flow name", "No such thing.")],
  k="429 throttling", d=0.4)
S(3, 4, 'analyse_debug', "A flow loops 10,000 rows, one API call each, and takes hours. What helps?", [
  ("Batch operations or concurrency", "Correct."),
  ("Add Delay actions inside the loop to smooth it out", "Slower."),
  ("Split into ten identical flows triggered at once", "Throttling."),
  ("Use more variables", "Variables don't reduce calls.")],
  k="slow loop", d=0.45)
S(3, 3, 'analyse_debug', "Flows stopped working when an employee left. Why?", [
  ("Connections used their account", "Correct: use service accounts or principals."),
  ("Flows automatically delete when any employee leaves", "Flows remain; connections fail."),
  ("The licence expired globally", "Not indicated."),
  ("Wrong trigger", "The trigger didn't change.")],
  k="leaver", d=0.35)
S(3, 2, 'analyse_debug', "A flow runs twice for one new SharePoint item. What's likely?", [
  ("The flow edits the item, re-triggering itself", "Correct: add a trigger condition."),
  ("SharePoint always sends every event twice", "Not normal."),
  ("Two users created it", "Same item."),
  ("Expressions loop", "Expressions don't trigger runs.")],
  k="self trigger", d=0.45)
S(3, 2, 'analyse_debug', "An approval flow fails after 30 days with a timeout. Why?", [
  ("Runs time out after 30 days", "Correct: design for reminders or restart."),
  ("Approvals expire after 24 hours by default", "Not the default."),
  ("The approver's mailbox is full", "Not this error."),
  ("Wrong licence", "Licences don't cause timeouts.")],
  k="30 day limit", d=0.5, fact=True)
S(3, 1, 'analyse_debug', "Run history shows 'ActionFailed' in Apply to each, but the loop's inner error is hidden. How do you find it?", [
  ("Open the failed iteration", "Correct: drill into the failing iteration."),
  ("Delete the loop and rebuild it from scratch", "Doesn't diagnose."),
  ("Check the description", "Descriptions hold no run data."),
  ("Re-run blindly", "No insight.")],
  k="loop iteration", d=0.35)
S(3, 4, 'analyse_debug', "A flow handling 5 MB attachments fails intermittently on size limits. What do you check?", [
  ("Connector message size limits", "Correct: chunking or storage links."),
  ("Whether attachments are in the correct font", "Irrelevant."),
  ("Variable names", "Irrelevant."),
  ("Trigger type", "Not size.")],
  k="size limit", d=0.5)
S(3, 3, 'analyse_debug', "After import to prod, a flow is off with broken connections. Why?", [
  ("Connection references not set in prod", "Correct."),
  ("Flows can never be moved between environments", "They can, via solutions."),
  ("Prod is read-only", "Prod accepts solution imports."),
  ("Wrong theme", "Themes don't affect connections.")],
  k="connection refs", d=0.4)
S(3, 1, 'analyse_debug', "A scheduled flow with a per-minute recurrence consumes the daily request quota. Fix?", [
  ("Use an event trigger or less frequent schedule", "Correct."),
  ("Run it every second to finish sooner", "Worse."),
  ("Add more actions", "Worse."),
  ("Ignore", "Throttling.")],
  k="polling quota", d=0.4)
S(3, 2, 'analyse_debug', "A flow posting to Teams sends duplicate messages after retries. Why?", [
  ("Retries re-run a non-idempotent action", "Correct: check before posting."),
  ("Teams always duplicates messages from flows", "Teams posts once per call."),
  ("The trigger is scheduled", "Not the cause."),
  ("Compose duplicates", "Compose sends nothing.")],
  k="retry duplicate", d=0.5)

L(4,
  know="ALM with solutions; environment variables and connection references; flow ownership models; choosing cloud flows vs Logic Apps vs desktop flows; monitoring; DLP impact.",
  do="Designs automation solutions and reviews others' flows.",
  indep="Leads automation for a department.",
  scope="Multiple flows and environments.",
  oos="Enterprise automation strategy (L5).",
  mistakes=["Flows outside solutions", "Personal ownership of critical flows", "Wrong tool choice"],
  subs=[("ALM", "Solutions and config."),
        ("Tool choice", "Cloud flows vs others."),
        ("Ownership", "Accounts and support."),
        ("Review", "Spotting flaws.")])

S(4, 2, 'tradeoff_scenario', "A high-volume integration needs source control, VNet access and pro-dev ownership. Power Automate or Azure Logic Apps?", [
  ("Logic Apps", "Correct: Azure-native, pro-dev features."),
  ("Power Automate, since it's always the right tool for any automation", "Not always."),
  ("Excel macros", "Not suitable."),
  ("Email rules", "Not suitable.")],
  k="logic apps", d=0.45)
S(4, 2, 'tradeoff_scenario', "A legacy desktop app has no API, but data must be entered daily. What fits?", [
  ("A desktop flow (RPA)", "Correct, called from a cloud flow."),
  ("A cloud flow alone using the HTTP action", "No API to call."),
  ("Manual entry forever", "No automation."),
  ("Rewrite the app now", "Costly.")],
  k="rpa", d=0.4)
S(4, 3, 'tradeoff_scenario', "Who should own business-critical flows?", [
  ("Service account or principal, with co-owners", "Correct."),
  ("The maker's personal account, as they know the flow best", "Breaks when they leave."),
  ("No owner", "Unsupported."),
  ("Microsoft", "Platform only.")],
  k="owner model", d=0.4)
S(4, 4, 'spot_the_flaw', "Review this flow design. What is the main flaw?", [
  ("No error handling", "Correct."),
  ("SharePoint can't trigger flows", "It can."),
  ("Email actions are banned", "Email actions are allowed."),
  ("Nothing", "Silent failures.")],
  k="no error handling", d=0.4,
  code="Trigger: new item -> Create invoice in ERP (HTTP) -> Email customer\nNo scopes, no run-after, no failure notification", lang="text")
S(4, 4, 'spot_the_flaw', "Review this deployment. What is the flaw?", [
  ("No solution; hard-coded IDs", "Correct."),
  ("Flows can't use HTTP", "They can."),
  ("Prod should have no flows", "Prod runs flows normally."),
  ("Nothing", "Fragile.")],
  k="deploy flaw", d=0.4,
  code="Flow built in default env, outside solution\nSite URL and list ID typed into actions\nCopied to prod with 'Save as'", lang="text")
R(4, 1, "Order the steps to deploy a flow properly.", [
  ("Build in a solution in dev", "Create."),
  ("Use env variables and connection references", "Parameterise."),
  ("Deploy managed to test and verify", "Test."),
  ("Deploy to prod and turn on", "Release.")],
  k="deploy order", d=0.4)
R(4, 3, "Order the error handling scopes in a flow.", [
  ("Try scope with main actions", "Do the work."),
  ("Catch scope run after failure", "Handle."),
  ("Log and notify", "Record."),
  ("Terminate as failed", "Signal.")],
  k="scope order", d=0.45)
M(4, 1, "Which belong in flow ALM? Select all that apply.", ok=[
  ("Solutions", "Correct."),
  ("Connection references", "Correct."),
  ("Environment variables", "Correct.")], bad=[
  ("Personal connections in prod", "Fragile."),
  ("Hard-coded IDs", "Breaks.")],
  k="flow alm", d=0.4, s=100)
M(4, 2, "When is Logic Apps a better fit than Power Automate? Select all that apply.", ok=[
  ("Pro-dev ALM in Azure", "Correct."),
  ("Network isolation needs", "Correct.")], bad=[
  ("Personal email rules", "Power Automate fits."),
  ("Simple team approvals", "Power Automate fits."),
  ("Maker-built automation", "Power Automate fits.")],
  k="logic apps fit", d=0.45, s=100)
M(4, 4, "Which improve flow observability? Select all that apply.", ok=[
  ("Failure alerts", "Correct."),
  ("Central run logging", "Correct.")], bad=[
  ("No notifications", "Silent failures."),
  ("Deleting run history", "Loses evidence."),
  ("Personal inbox only", "Single point of failure.")],
  k="observability", d=0.4, s=100)

L(5,
  know="Automation strategy; process selection; governance and DLP; licensing and capacity; CoE; value measurement.",
  do="Sets organisation automation strategy.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise automation.",
  oos="Building flows (L1-L3).",
  mistakes=["Automating broken processes", "No value tracking", "Unmanaged sprawl"],
  subs=[("Process selection", "What to automate."),
        ("Governance", "DLP and environments."),
        ("Value", "Measuring benefit."),
        ("Standards", "Rules.")])

J(5, 1, 'case_study', "Leaders want to 'automate everything'. How do you choose? Choose and justify.", [
  ("Prioritise by value and stability", "Correct."),
  ("Automate every process requested, in the order received", "Ignores value."),
  ("Automate nothing", "Loses value."),
  ("Only IT processes", "Too narrow.")],
  rubric=[("Criteria", 2, "Volume, value, stability", "Partial", "None"),
          ("Process fix", 2, "Improve before automating", "Partial", "None"),
          ("Pipeline", 1, "Backlog", "Brief", "None")],
  strong="Prioritise stable, high-volume processes with clear value, and fix broken processes before automating them.",
  weak="Automate all.", k="process selection", d=0.5)
J(5, 2, 'tradeoff_scenario', "How do you govern 2,000 maker flows? Choose and justify.", [
  ("DLP, environments, inventory, support tiers", "Correct."),
  ("Turn off every flow not built by IT", "Destroys value."),
  ("No governance", "Risk."),
  ("Approve every flow centrally", "Bottleneck.")],
  rubric=[("Guardrails", 2, "DLP, environments", "Partial", "None"),
          ("Visibility", 2, "Inventory", "Partial", "None"),
          ("Support", 1, "Tiers", "Brief", "None")],
  strong="DLP and environment tiers, an inventory via CoE tools, and support tiers for critical flows.",
  weak="Turn them off.", k="flow governance", d=0.5)
J(5, 3, 'case_study', "How do you show automation value to the board? Choose and justify.", [
  ("Hours saved, errors avoided, cycle time", "Correct."),
  ("Number of flows built across the company", "Output."),
  ("Licence count", "Input."),
  ("Anecdotes only", "Weak.")],
  rubric=[("Measures", 2, "Outcome metrics", "Partial", "None"),
          ("Baseline", 2, "Before/after", "Partial", "None"),
          ("Reporting", 1, "Regular", "Brief", "None")],
  strong="Report hours saved, error reductions and cycle times against baselines, net of build and licence cost.",
  weak="Flow count.", k="automation value", d=0.5)
J(5, 2, 'tradeoff_scenario', "Should makers use the HTTP connector freely? Choose and justify.", [
  ("Restrict via DLP; allow on request", "Correct."),
  ("Allow everywhere without review to speed innovation", "Data exfiltration risk."),
  ("Ban forever", "Blocks integration."),
  ("Only on weekends", "Arbitrary.")],
  rubric=[("Risk", 2, "Exfiltration", "Partial", "None"),
          ("Process", 2, "Request and review", "Partial", "None"),
          ("Monitoring", 1, "Usage tracking", "Brief", "None")],
  strong="Block HTTP in general environments via DLP and allow it in reviewed environments on request.",
  weak="Allow all.", k="http connector", d=0.5)
J(5, 4, 'case_study', "What flow standards do you set? Choose and justify.", [
  ("Naming, error handling, ownership rules", "Correct."),
  ("Let makers build however they like", "Inconsistent."),
  ("A 100-page guide", "Unread."),
  ("Ban flows", "Loses value.")],
  rubric=[("Rules", 2, "Naming, error handling", "Partial", "None"),
          ("Ownership", 2, "Service accounts", "Partial", "None"),
          ("Adoption", 1, "Templates", "Brief", "None")],
  strong="Standards for naming, try/catch scopes and service-account ownership, delivered as templates.",
  weak="Anything goes.", k="flow standards", d=0.45)
S(5, 1, 'strategy_standards', "What should happen before automating a process?", [
  ("Review and simplify the process", "Correct."),
  ("Nothing; automate exactly as it runs today", "Automates waste."),
  ("Buy RPA licences", "Premature."),
  ("Hire consultants", "Not necessary.")],
  k="simplify first", d=0.35)
S(5, 4, 'strategy_standards', "Which accounts should run critical flows?", [
  ("Service accounts or principals", "Correct."),
  ("The personal account of whoever built the flow first", "Fragile."),
  ("Shared admin password", "Unsafe."),
  ("Any", "Unmanaged.")],
  k="run accounts", d=0.3)
S(5, 3, 'strategy_standards', "Which metric best shows automation value?", [
  ("Hours saved net of costs", "Correct."),
  ("Number of actions per flow across the tenant", "Size."),
  ("Number of makers", "Input."),
  ("Licences bought", "Input.")],
  k="value metric", d=0.35)
M(5, 2, "Which belong in automation governance? Select all that apply.", ok=[
  ("DLP policies", "Correct."),
  ("Flow inventory", "Correct."),
  ("Support tiers", "Correct.")], bad=[
  ("No monitoring", "Risk."),
  ("Personal ownership of critical flows", "Fragile.")],
  k="governance parts", d=0.35, s=110)
M(5, 1, "Which processes are good automation candidates? Select all that apply.", ok=[
  ("High volume, rule-based", "Correct."),
  ("Stable inputs", "Correct.")], bad=[
  ("Rare, judgement-heavy", "Poor fit."),
  ("Changing weekly", "Unstable."),
  ("Undefined process", "Define first.")],
  k="candidates", d=0.4, s=110)
