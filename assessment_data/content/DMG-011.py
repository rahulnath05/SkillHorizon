from dsl import L, S, M, R, J
SKILL = 'DMG-011'  # Data quality rules & monitoring

L(1,
  know="Data quality dimensions (completeness, validity, accuracy, consistency, timeliness, uniqueness); what a quality rule is; thresholds; how issues are logged.",
  do="Recognises quality problems, applies existing rules and logs issues with evidence.",
  indep="Follows defined checks; escalates failures.",
  scope="Datasets used by own team.",
  oos="Writing rules and monitoring (L2).",
  mistakes=["Confusing validity with accuracy", "Fixing data silently without logging", "Treating nulls as always wrong", "Ignoring freshness"],
  subs=[("Dimensions", "The standard quality dimensions."),
        ("Rules and thresholds", "What rules and tolerances are."),
        ("Issue handling", "Logging and escalating."),
        ("Fitness for use", "When gaps are and aren't problems.")])

S(1, 1, 'recall', "A postcode field contains 'ABCDE' where only digits are allowed. Which dimension fails?", [
  ("Validity", "Correct: it breaks the format rule."),
  ("Timeliness, because the record arrived after the daily load window", "About freshness."),
  ("Uniqueness, because two records share the same customer key", "About duplicates."),
  ("Consistency", "Cross-system agreement.")],
  k="validity", d=0.25, s=35)
S(1, 1, 'recall', "A customer's phone number is correctly formatted but belongs to someone else. Which dimension fails?", [
  ("Accuracy", "Correct: valid format, wrong value."),
  ("Validity, since the number breaks the expected phone format", "The format is fine."),
  ("Completeness, since the phone field was left empty on entry", "It's filled."),
  ("Uniqueness", "Not stated.")],
  k="accuracy", d=0.35, s=35)
S(1, 1, 'recall', "The same customer appears three times with slightly different spellings. Which dimension is affected?", [
  ("Uniqueness", "Correct: duplicates."),
  ("Timeliness of the nightly customer refresh from the source", "Freshness."),
  ("Validity", "That's about format."),
  ("Accuracy of the revenue figures in the finance dashboards", "Different data.")],
  k="uniqueness", d=0.3, s=35)
S(1, 1, 'recall', "Yesterday's sales still haven't loaded by the 9am report. Which dimension fails?", [
  ("Timeliness", "Correct."),
  ("Validity of the sales amount format in the fact table", "Format."),
  ("Uniqueness", "That's about duplicates."),
  ("Accuracy of product names in the product dimension", "Different data.")],
  k="timeliness", d=0.25, s=35)
S(1, 1, 'recall', "Order totals in the warehouse differ from totals in the source system. Which dimension is this?", [
  ("Consistency", "Correct: copies disagree."),
  ("Completeness", "No values are missing."),
  ("Validity of the currency code field on each order", "Format."),
  ("Timeliness of the hourly event stream from the website", "Freshness.")],
  k="consistency", d=0.35, s=35)
S(1, 2, 'recall', "What is a data quality rule?", [
  ("A testable condition data should meet", "Correct, e.g. 'email is not null'."),
  ("A company policy describing who owns each dataset in the catalogue", "That's ownership."),
  ("A dashboard that shows the number of rows loaded each day", "A report."),
  ("A backup schedule", "Unrelated to quality checks.")],
  k="rule meaning", d=0.25, s=35)
S(1, 2, 'recall', "A rule says 'at least 98% of orders have a delivery date'. What is the 98% called?", [
  ("A threshold", "Correct: the tolerance."),
  ("A primary key on the orders table in the warehouse", "Unrelated."),
  ("The data owner's personal performance target for the year", "Not a rule term."),
  ("A sample rate", "Different concept.")],
  k="threshold", d=0.3, s=35)
S(1, 4, 'recall', "Why might a null 'middle name' NOT be a quality issue?", [
  ("Many people have none", "Correct: nulls can be legitimate."),
  ("Because nulls never count against completeness in any quality tool", "Depends on the rule."),
  ("Because middle names are always stored in a separate table", "Not generally true."),
  ("Nulls are auto-filled", "Databases don't do that.")],
  k="legit null", d=0.35)
S(1, 3, 'recall', "You find bad records in a report's source. What should you do?", [
  ("Log an issue with examples and owner", "Correct."),
  ("Fix the rows directly in production without telling anyone", "Hides the cause."),
  ("Delete the bad rows", "Loses data and hides the cause."),
  ("Ignore them because someone else probably noticed already", "Nobody may know.")],
  k="log issue", d=0.25, s=35)
S(1, 4, 'recall', "Who usually decides the acceptable threshold for a quality rule?", [
  ("The data owner with its users", "Correct: fitness for use."),
  ("The database server's default configuration settings", "Not a business decision."),
  ("Whichever engineer happens to write the check first", "Lacks business input."),
  ("The auditor", "Not their role.")],
  k="threshold owner", d=0.35)

L(2,
  know="Writing rules in SQL or tools (dbt tests, Great Expectations); profiling; thresholds and severity; scheduling checks in pipelines; alerting; scorecards.",
  do="Profiles data, writes and schedules rules, sets thresholds and builds scorecards.",
  indep="Implements quality checks for owned datasets.",
  scope="A domain's pipelines.",
  oos="Diagnosing systemic quality issues (L3).",
  mistakes=["Rules without owners", "Alerting on everything", "No profiling before rules", "Checks after publishing"],
  subs=[("Profiling", "Learning the data first."),
        ("Writing rules", "Expressing checks."),
        ("Pipeline checks", "Where checks run."),
        ("Alerting and scorecards", "Reporting quality.")])

S(2, 1, 'apply', "You're asked to add quality rules to an unfamiliar table. What do you do first?", [
  ("Profile it", "Correct: learn nulls, ranges and patterns first."),
  ("Write strict rules for every column straight away and tune later", "Creates noise."),
  ("Copy rules", "Rules from other tables may not fit."),
  ("Wait until users report problems before checking anything", "Reactive.")],
  k="profile first", d=0.3, s=35)
S(2, 2, 'apply', "Which SQL finds rows breaking the rule 'order_total must not be negative'?", [
  ("WHERE order_total < 0", "Correct."),
  ("WHERE order_total IS NOT NULL AND order_total >= 0", "Returns valid rows."),
  ("WHERE order_total = 0", "Finds zero, not negatives."),
  ("GROUP BY order_total HAVING COUNT(*) > 1", "Finds repeated values.")],
  k="negative check", d=0.3)
S(2, 2, 'apply', "In dbt, which built-in test checks that order_id has no duplicates?", [
  ("unique", "Correct."),
  ("not_null", "Checks for missing values, not duplicates."),
  ("accepted_values, which checks values are in an allowed list", "Different test."),
  ("relationships, which checks keys exist in a parent table", "Different test.")],
  k="dbt unique", d=0.3, s=35)
S(2, 2, 'apply', "You need to check every order's customer_id exists in customers. Which rule type is this?", [
  ("Referential integrity", "Correct."),
  ("A format check using a regular expression on the identifier", "Format, not existence."),
  ("A freshness check on the customers table's load time", "Timeliness."),
  ("A range check", "Doesn't check existence.")],
  k="referential", d=0.3, s=35)
S(2, 3, 'apply', "Where should a blocking quality check run in a pipeline?", [
  ("Before publishing to consumers", "Correct: stop bad data reaching users."),
  ("Only after dashboards refresh, so users see results first", "Too late."),
  ("Quarterly", "Too infrequent."),
  ("Only on the developer's laptop before commits", "Not on real data.")],
  k="check placement", d=0.35)
S(2, 3, 'apply', "A failed check should block loading for critical finance tables but only warn for marketing tags. How do you set this?", [
  ("Severity per rule: error vs warn", "Correct."),
  ("Make every rule blocking so nothing bad ever gets through", "Over-blocks."),
  ("Make every rule a warning so pipelines never stop", "Under-protects finance."),
  ("Drop marketing rules", "Loses visibility.")],
  k="severity", d=0.35)
S(2, 3, 'apply', "How do you check that a daily table is fresh?", [
  ("Compare max load time to an SLA", "Correct."),
  ("Count the number of columns in the table every morning", "Not freshness."),
  ("Check the name", "Not freshness."),
  ("Ask users each morning whether the data looks recent", "Manual and late.")],
  k="freshness check", d=0.3)
S(2, 4, 'apply', "The team gets 200 quality alerts a day and ignores them. What do you change?", [
  ("Tune thresholds; alert owners on critical rules", "Correct."),
  ("Add more alerts so nothing is ever missed again", "Worse fatigue."),
  ("Turn off all alerts and check the scorecard monthly", "Too slow."),
  ("Alert the CEO", "Not actionable.")],
  k="alert fatigue", d=0.35)
S(2, 4, 'apply', "What should a data quality scorecard show?", [
  ("Pass rates by dataset and dimension over time", "Correct."),
  ("Only the total number of rules written by the team this year", "Activity, not quality."),
  ("The list of every row that ever failed a rule", "Too granular."),
  ("Server CPU", "Infrastructure, not data quality.")],
  k="scorecard", d=0.3)
S(2, 1, 'apply', "Profiling shows 'country' has 'IN', 'India', 'IND' and 'ind'. What rule follows?", [
  ("An accepted-values rule on ISO codes", "Correct, plus standardisation upstream."),
  ("A not-null rule on country, since nulls are the main risk here", "Misses the variation."),
  ("A unique rule", "Countries repeat legitimately."),
  ("No rule, because the variations all mean the same thing", "Breaks grouping.")],
  k="accepted values", d=0.35)

L(3,
  know="Root cause analysis of quality issues; upstream vs downstream fixes; anomaly detection vs fixed rules; schema drift; volume anomalies; false positives.",
  do="Diagnoses why quality fails and fixes the cause rather than the symptom.",
  indep="Leads quality investigations across pipelines.",
  scope="Multiple pipelines and sources.",
  oos="Programme strategy (L4-L5).",
  mistakes=["Patching downstream repeatedly", "Rules that can't detect silent changes", "Treating every anomaly as an error"],
  subs=[("Root cause", "Finding where issues start."),
        ("Anomalies and drift", "Volume, schema and distribution changes."),
        ("Rule effectiveness", "False positives and blind spots."),
        ("Pipeline defects", "Duplicates and gaps from pipeline logic.")])

S(3, 1, 'analyse_debug', "A transform fixes blank country codes every day, yet they keep arriving. What is the better fix?", [
  ("Fix capture at the source", "Correct: stop it at entry."),
  ("Add a second transform downstream to double-check the first", "More patches."),
  ("Hide blanks", "Hides the issue."),
  ("Increase the warehouse size to process the fixes faster", "Unrelated.")],
  k="fix upstream", d=0.35)
S(3, 2, 'analyse_debug', "All rules pass, but today's row count is 40% of normal. What gap does this show?", [
  ("No volume anomaly check", "Correct: row rules miss missing rows."),
  ("The not-null rules are configured with the wrong threshold", "Nulls aren't the issue."),
  ("Rules can't help", "They can with volume checks."),
  ("The data is fine because every rule passed", "Missing data isn't fine.")],
  k="volume anomaly", d=0.4)
S(3, 2, 'analyse_debug', "A source renamed a column; the pipeline loads nulls into the old one without error. What would catch this?", [
  ("A schema contract or drift check", "Correct."),
  ("More compute", "Unrelated to detection."),
  ("A weekly manual review of the dashboard colours", "Too indirect."),
  ("Removing the column from the target table entirely", "Loses data.")],
  k="schema drift", d=0.4)
S(3, 3, 'analyse_debug', "A rule 'amount < 10000' fails every December because of real holiday orders. What is wrong?", [
  ("A static threshold ignores seasonality", "Correct: use seasonal or adaptive bounds."),
  ("December data is always corrupted by the source system", "Real orders."),
  ("Wrong data type", "No evidence."),
  ("Quality checks shouldn't run in holiday periods at all", "Creates blind spots.")],
  k="seasonal threshold", d=0.45)
S(3, 4, 'analyse_debug', "Duplicates appear only for orders retried after a payment timeout. What is the likely cause?", [
  ("Retries aren't idempotent", "Correct: use an idempotency key."),
  ("Sort order", "Irrelevant to duplicates."),
  ("Customers deliberately pay twice for the same order", "Not the pattern."),
  ("The uniqueness rule has a bug and duplicates aren't real", "They are real.")],
  k="retry duplicates", d=0.45)
S(3, 3, 'analyse_debug', "A completeness check counts empty strings '' as filled. What does this cause?", [
  ("Blanks pass undetected", "Correct: treat '' and whitespace as missing."),
  ("The check fails every row, including genuinely complete ones", "Opposite effect."),
  ("Slower queries", "Not the issue."),
  ("Nothing, because '' and NULL behave the same in SQL", "They don't.")],
  k="empty string", d=0.4)
S(3, 2, 'analyse_debug', "Average basket size suddenly doubles, though volumes and rules are normal. What should you check?", [
  ("A unit or currency change upstream", "Correct: distribution shift."),
  ("Font size", "Cosmetic."),
  ("Whether customers suddenly all became wealthier overnight", "Unlikely."),
  ("Nothing, because rules passing means the data is correct", "Rules can miss it.")],
  k="distribution shift", d=0.45)
S(3, 1, 'analyse_debug', "Two teams report different 'active customer' counts, and both pipelines pass every check. What is the root cause?", [
  ("Different definitions", "Correct: agree one definition."),
  ("Old SQL version", "Not the cause."),
  ("Quality rules are broken in both pipelines at once", "They pass correctly."),
  ("Customers change status too often to count reliably", "Not the issue.")],
  k="definition mismatch", d=0.45)
S(3, 3, 'analyse_debug', "A rule checks emails with a regex that rejects valid addresses with '+'. What is the effect?", [
  ("False failures", "Correct: fix the rule."),
  ("Real problems are hidden because valid emails pass the rule", "Opposite."),
  ("No effect, because plus signs aren't allowed in emails", "They are."),
  ("Broken indexes", "Unrelated.")],
  k="false positive regex", d=0.4)
S(3, 2, 'analyse_debug', "A source silently began sending times in UTC instead of IST. Which check would flag it?", [
  ("Hour-of-day distribution checks", "Correct: peaks shift by 5.5 hours."),
  ("A not-null check on the timestamp column", "Values aren't null."),
  ("A uniqueness check on the event identifiers", "Unrelated."),
  ("Name spelling", "Unrelated.")],
  k="timezone shift", d=0.5)

L(4,
  know="Quality frameworks across domains; data contracts; ownership; prioritising rules by impact; observability tools versus rule engines; cost of quality.",
  do="Designs quality approaches across domains and reviews others' rule sets.",
  indep="Leads quality practice for a business area.",
  scope="Multiple domains and platforms.",
  oos="Enterprise strategy and investment (L5).",
  mistakes=["Rules everywhere with no priority", "No contracts with producers", "Tools without owners"],
  subs=[("Approach", "Rules vs observability."),
        ("Contracts and ownership", "Producer agreements."),
        ("Prioritisation", "Which data and rules matter."),
        ("Review", "Spotting weak designs.")])

S(4, 1, 'tradeoff_scenario', "Hand-written rules or ML-based anomaly detection for 2,000 tables?", [
  ("Both: anomalies broadly, rules on critical data", "Correct."),
  ("Hand-written rules for all 2,000 tables before anything else", "Doesn't scale."),
  ("Anomaly detection only, with no explicit business rules", "Misses known rules."),
  ("Neither; rely on users reporting problems", "Reactive.")],
  k="rules vs anomaly", d=0.5)
S(4, 2, 'tradeoff_scenario', "Source teams keep breaking downstream pipelines. Data contracts, or more downstream checks?", [
  ("Contracts with producer checks", "Correct: prevent at source."),
  ("Only more downstream checks so breaks are caught faster", "Still reactive."),
  ("Ban all source changes without a six-month notice period", "Too rigid."),
  ("Copy source data less often to reduce exposure", "Doesn't fix breaks.")],
  k="contracts", d=0.5)
S(4, 3, 'tradeoff_scenario', "Budget allows deep checks on 50 datasets. How do you choose?", [
  ("By business impact and usage", "Correct."),
  ("The 50 largest tables by storage size", "Size isn't impact."),
  ("The 50 newest tables created this year", "Age isn't impact."),
  ("Random selection to be fair to all teams", "Ignores value.")],
  k="prioritise datasets", d=0.4)
S(4, 4, 'spot_the_flaw', "Review this rule set for a payments table. What is the main flaw?", [
  ("No uniqueness or freshness checks", "Correct."),
  ("Not-null checks should never be used on payments data", "They're useful."),
  ("Amount should be allowed to be negative everywhere", "Refunds may differ, but not the main gap."),
  ("The rules are too strict to ever pass", "They're light.")],
  k="payment rules flaw", d=0.45,
  code="payments:\n  payment_id: not_null\n  amount: not_null, > 0\n  status: accepted_values [paid, failed]", lang="yaml")
S(4, 4, 'spot_the_flaw', "Review this quality alerting design. What is the flaw?", [
  ("Alerts go to a shared inbox with no owner", "Correct."),
  ("Email is never an acceptable channel for any alert", "Channel isn't the core issue."),
  ("Hourly checks are always too frequent", "Depends."),
  ("Critical rules shouldn't alert at all", "They should.")],
  k="alerting flaw", d=0.4,
  code="All 600 rules -> hourly\nAny failure -> email to dq-alerts@ (shared, unmonitored)\nNo severity, no owner field", lang="text")
R(4, 1, "Order the steps for rolling out quality monitoring to a domain.", [
  ("Identify critical data and uses", "Start with impact."),
  ("Profile and define rules with owners", "Ground rules in data."),
  ("Automate checks and alerting", "Operate."),
  ("Review results and tune", "Improve.")],
  k="rollout order", d=0.4)
R(4, 3, "Order these fixes from most to least preferred.", [
  ("Prevent at data entry", "Best."),
  ("Reject at ingestion with feedback", "Next."),
  ("Correct in the pipeline with logging", "Acceptable."),
  ("Patch in the dashboard", "Worst.")],
  k="fix preference", d=0.45)
M(4, 2, "What belongs in a data contract? Select all that apply.", ok=[
  ("Schema and types", "Correct."),
  ("Quality expectations", "Correct."),
  ("Change and notice process", "Correct.")], bad=[
  ("The consumer team's sprint plan", "Unrelated."),
  ("The producer's office address", "Irrelevant.")],
  k="contract contents", d=0.4, s=100)
M(4, 1, "Which make quality monitoring sustainable? Select all that apply.", ok=[
  ("Owners for each rule", "Correct."),
  ("Severity levels", "Correct."),
  ("Regular threshold reviews", "Correct.")], bad=[
  ("Alerting every failure to everyone", "Fatigue."),
  ("Writing rules nobody owns", "Decay.")],
  k="sustainable monitoring", d=0.4, s=100)
M(4, 3, "Which signal high business impact for a dataset? Select all that apply.", ok=[
  ("Feeds regulatory reporting", "Correct."),
  ("Drives customer billing", "Correct.")], bad=[
  ("Has the most columns", "Not impact."),
  ("Was created most recently", "Not impact."),
  ("Uses the largest storage", "Not impact.")],
  k="impact signals", d=0.4, s=100)

L(5,
  know="Quality strategy tied to business outcomes; cost of poor quality; operating models; enterprise standards; investment cases.",
  do="Sets enterprise quality strategy and secures investment.",
  indep="Sets direction across the organisation.",
  scope="Enterprise data quality.",
  oos="Rule writing and tuning (L2-L4).",
  mistakes=["Quality as an IT problem", "No business case", "Scorecards nobody acts on"],
  subs=[("Strategy", "Linking to outcomes."),
        ("Investment", "Business cases."),
        ("Operating model", "Who does what."),
        ("Standards", "Enterprise rules.")])

J(5, 1, 'case_study', "Leadership says data quality is 'IT's problem'. How do you change that? Choose and justify.", [
  ("Tie quality to business outcomes and owners", "Correct."),
  ("Agree and hand everything to IT to fix in the pipelines", "Fixes no causes."),
  ("Buy a tool and declare it solved", "Tools alone fail."),
  ("Publish a policy nobody reads", "No change.")],
  rubric=[("Outcomes", 2, "Revenue, cost, risk examples", "Partial", "None"),
          ("Ownership", 2, "Business owners accountable", "Partial", "None"),
          ("Mechanism", 1, "Scorecards in business reviews", "Brief", "None")],
  strong="Show how bad data hits revenue and compliance, make business owners accountable, and review scorecards in business meetings.",
  weak="Buy a tool.", k="quality ownership case", d=0.5)
J(5, 2, 'tradeoff_scenario', "You need funding for quality. How do you build the case? Choose and justify.", [
  ("Quantify the cost of poor quality", "Correct."),
  ("Count the rules you plan to write", "Activity."),
  ("Say every competitor is doing it", "Weak."),
  ("Ask for the budget with no case", "Unlikely approval.")],
  rubric=[("Cost", 2, "Rework, losses, fines measured", "Partial", "None"),
          ("Benefit", 2, "Expected reductions", "Partial", "None"),
          ("Plan", 1, "Phased with measures", "Brief", "None")],
  strong="Measure rework hours, failed deliveries and billing errors from bad data, estimate reductions, and phase spending with checkpoints.",
  weak="We need it.", k="quality business case", d=0.55)
J(5, 3, 'case_study', "Central team or domain teams for data quality? Choose and justify.", [
  ("Central standards, domain ownership", "Correct."),
  ("A central team fixes all data for every domain", "Bottleneck."),
  ("Domains decide alone, with no shared standards", "Inconsistent."),
  ("Outsource quality entirely", "Loses knowledge.")],
  rubric=[("Model", 2, "Roles clear", "Partial", "None"),
          ("Standards", 2, "Shared dimensions and tooling", "Partial", "None"),
          ("Accountability", 1, "Owners per domain", "Brief", "None")],
  strong="A central team sets standards and tooling; domains own rules and fixes for their data.",
  weak="Central team.", k="quality operating model", d=0.5)
J(5, 1, 'tradeoff_scenario', "Executives want a single quality score for the whole company. Agree? Choose and justify.", [
  ("Use scores per critical domain", "Correct: one number hides risk."),
  ("One company score", "Hides problems."),
  ("No scores at all, only narrative updates", "No visibility."),
  ("Score by number of rules", "Activity.")],
  rubric=[("Granularity", 2, "Per domain and critical data", "Partial", "None"),
          ("Actionability", 2, "Owners can act", "Partial", "None"),
          ("Summary", 1, "Roll-up with caveats", "Brief", "None")],
  strong="A single score hides a failing finance domain behind good marketing data; per-domain scores tied to owners are actionable.",
  weak="One score.", k="single score", d=0.5)
J(5, 4, 'case_study', "Teams define quality differently. What enterprise standard do you set? Choose and justify.", [
  ("Common dimensions, severity and SLAs", "Correct."),
  ("Each team keeps its own terms and severity scale", "Inconsistent."),
  ("A long manual", "Unread."),
  ("Tool defaults", "Arbitrary.")],
  rubric=[("Common language", 2, "Shared dimensions", "Partial", "None"),
          ("Severity and SLAs", 2, "Consistent response", "Partial", "None"),
          ("Adoption", 1, "Templates and tooling", "Brief", "None")],
  strong="Shared dimensions, severities and response times, with templates in the tooling, make quality comparable.",
  weak="Let teams decide.", k="quality standard", d=0.5)
S(5, 3, 'strategy_standards', "Who should own data quality for a dataset?", [
  ("Its business data owner", "Correct."),
  ("The central IT help desk for every dataset in the company", "Can't know business rules."),
  ("Whichever analyst found the most recent issue", "Arbitrary."),
  ("The software vendor of the warehouse", "Not their data.")],
  k="quality ownership", d=0.3)
S(5, 4, 'strategy_standards', "What should the standard say about critical data elements?", [
  ("Identify them and require monitoring", "Correct."),
  ("Treat every column in the company exactly the same way", "Ignores priority."),
  ("Monitor only the columns that are easiest to check", "Ignores impact."),
  ("Leave them undefined so teams stay flexible", "No focus.")],
  k="cde standard", d=0.35)
S(5, 2, 'strategy_standards', "How should quality investment be reviewed?", [
  ("Against measured reductions in impact", "Correct."),
  ("By the number of tools purchased during the year", "Inputs."),
  ("By the size of the quality team over time", "Inputs."),
  ("It shouldn't be reviewed once approved", "No accountability.")],
  k="investment review", d=0.4)
M(5, 1, "Which are costs of poor data quality? Select all that apply.", ok=[
  ("Rework and manual fixes", "Correct."),
  ("Wrong decisions", "Correct."),
  ("Regulatory penalties", "Correct.")], bad=[
  ("Faster dashboards", "A benefit."),
  ("Lower storage use", "Unrelated.")],
  k="cost of poor quality", d=0.35, s=110)
M(5, 3, "Which roles belong in a quality operating model? Select all that apply.", ok=[
  ("Data owners", "Correct."),
  ("Data stewards", "Correct."),
  ("Platform team for tooling", "Correct.")], bad=[
  ("A single person fixing all data", "Bottleneck."),
  ("External auditors running daily checks", "Not their role.")],
  k="quality roles", d=0.4, s=110)
