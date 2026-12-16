from dsl import L, S, M, R, J
SKILL = 'DMG-001'  # Data governance framework design

L(1,
  know="What data governance is for; data owners, stewards and custodians; policies, standards and procedures; governance councils; critical data elements; common frameworks such as DAMA-DMBOK.",
  do="Explains the organisation's governance roles and follows existing policies and processes.",
  indep="Works within an existing framework with guidance.",
  scope="A team's data within an established programme.",
  oos="Designing roles, decision rights, policies and metrics (L2).",
  mistakes=["Treating governance as an IT-only project", "Confusing owners with custodians", "Writing policies nobody can follow", "Governing every data element equally"],
  subs=[("Purpose and concepts", "Why governance exists and core terms."),
        ("Roles", "Owners, stewards and custodians."),
        ("Policies and standards", "The document hierarchy."),
        ("Operating model basics", "Councils and frameworks.")])

S(1, 1, 'recall', "What is the main purpose of data governance?", [
  ("Decision rights and accountability for data", "Correct: who decides what about data, and how it's controlled."),
  ("Buying and installing the company's database software", "That's technology procurement."),
  ("Building dashboards for senior management every month", "That's reporting."),
  ("Backing up every server in the data centre each night", "That's IT operations.")],
  k="governance purpose", d=0.25, s=35)
S(1, 1, 'recall', "What is a critical data element (CDE)?", [
  ("Data with high business or regulatory impact", "Correct: it gets the strongest controls first."),
  ("Any column that contains a numeric value", "Type doesn't make data critical."),
  ("Data that has caused a system crash in the past", "Not the definition."),
  ("A field the database marks as NOT NULL", "A technical constraint, not criticality.")],
  k="cde meaning", d=0.35)
S(1, 1, 'recall', "Which body of knowledge is widely used as a reference for data management and governance?", [
  ("DAMA-DMBOK", "Correct: the DAMA Data Management Body of Knowledge."),
  ("ITIL service catalogue for help desks", "ITIL is IT service management."),
  ("PRINCE2 project methodology", "Project management."),
  ("OWASP Top 10 web risks", "Application security.")],
  k="dmbok", d=0.3, s=30)
S(1, 2, 'recall', "Who is accountable for a data domain's quality and access decisions?", [
  ("The data owner", "Correct: usually a senior business leader."),
  ("The database administrator who runs the servers", "A custodian role."),
  ("Whoever created the table first in the warehouse", "Creation isn't accountability."),
  ("The vendor that supplied the source system", "External, not accountable for your data.")],
  k="data owner", d=0.3, s=35)
S(1, 2, 'recall', "What does a data steward typically do?", [
  ("Manages definitions and quality day to day", "Correct: on behalf of the owner."),
  ("Approves the annual IT budget for storage", "Finance or IT leadership."),
  ("Writes all the ETL code for the domain", "Engineers do that."),
  ("Owns the data centre's physical security", "Facilities/security.")],
  k="data steward", d=0.3, s=35)
S(1, 2, 'recall', "What is a data custodian?", [
  ("Technical staff who store and protect data", "Correct: they run systems under owners' rules."),
  ("The executive who decides who may use data", "That's the owner."),
  ("An auditor who reviews the programme yearly", "Assurance role."),
  ("A customer whose data is held", "That's a data subject.")],
  k="custodian", d=0.35)
S(1, 3, 'recall', "How do policies, standards and procedures differ?", [
  ("Policy says what; standards specify; procedures say how", "Correct: increasing detail."),
  ("They're three names for the same document type", "They play different roles."),
  ("Procedures are approved by the board; policies by staff", "Usually the reverse."),
  ("Standards are optional suggestions for teams", "Standards are mandatory specifics.")],
  k="policy hierarchy", d=0.4)
S(1, 3, 'recall', "Which is an example of a data standard?", [
  ("Dates stored as ISO 8601", "Correct: a specific, checkable rule."),
  ("'We value high-quality data' in the annual report", "A statement, not a standard."),
  ("The governance council's meeting calendar", "Administration."),
  ("The name of the data catalogue product", "A tool choice.")],
  k="standard example", d=0.3, s=35)
S(1, 4, 'recall', "What does a data governance council usually do?", [
  ("Sets priorities and resolves cross-domain issues", "Correct."),
  ("Writes SQL fixes for data quality defects", "Engineering work."),
  ("Runs nightly batch jobs for the warehouse", "Operations."),
  ("Approves every individual access request", "Delegated to owners.")],
  k="council role", d=0.35)
S(1, 4, 'recall', "Why do governance programmes focus on critical data first?", [
  ("Effort goes where risk and value are highest", "Correct: governing everything at once stalls."),
  ("Governing non-critical data breaks regulations", "No rule forbids it."),
  ("Tools can only handle a few tables", "Not the reason."),
  ("Critical data never changes, so it's easy to start with", "It changes often.")],
  k="prioritise cde", d=0.35)

L(2,
  know="Decision rights matrices; RACI for data roles; policy writing; selecting CDEs; issue management; glossary and ownership assignment; governance metrics; stakeholder engagement.",
  do="Sets up governance for a domain: assigns roles, writes policies and standards, defines issue processes and measures adoption.",
  indep="Runs domain-level governance with guidance on enterprise questions.",
  scope="One or two data domains.",
  oos="Diagnosing failing programmes and conflicts (L3).",
  mistakes=["Owners who are too junior", "Policies with no enforcement", "No issue escalation path", "Measuring activity instead of outcomes"],
  subs=[("Roles and decision rights", "Assigning owners and RACI."),
        ("Policies and standards", "Writing enforceable rules."),
        ("Processes", "Issue management and access."),
        ("Measurement", "Governance metrics.")])

S(2, 1, 'apply', "Who should you name as owner of the Customer data domain?", [
  ("A senior business leader using customer data", "Correct: e.g. the Chief Customer Officer or delegate."),
  ("The most junior analyst, who has the most time", "Lacks authority to decide."),
  ("The CRM vendor's account manager", "External."),
  ("The DBA team, because they run the database", "Custodians, not owners.")],
  k="assign owner", d=0.35)
S(2, 1, 'apply', "In a RACI for approving a new customer data definition, who is Accountable?", [
  ("The data owner", "Correct: the steward is usually Responsible."),
  ("Every user of the data equally", "Only one party is Accountable."),
  ("The BI developer who builds the report", "Consulted or informed."),
  ("The data centre manager", "Not involved.")],
  k="raci accountable", d=0.4)
S(2, 2, 'apply', "Which policy statement is best written?", [
  ("Owners review access to restricted data quarterly", "Correct: who, what and when are clear."),
  ("Everyone should try to look after data properly", "Vague and unenforceable."),
  ("Data must be perfect at all times in all systems", "Impossible to meet."),
  ("IT will handle all data matters as needed", "No clear duty.")],
  k="policy wording", d=0.4)
S(2, 2, 'apply', "Where should the detailed rule 'customer emails must match a valid format' live?", [
  ("In a data quality standard", "Correct: policies stay high-level."),
  ("In the top-level data governance policy", "Too detailed for policy."),
  ("In an email to the analysts", "Not authoritative."),
  ("Nowhere; formats are obvious", "They're not.")],
  k="rule placement", d=0.35)
S(2, 3, 'apply', "An analyst finds conflicting revenue figures. What should the governance process provide?", [
  ("A logged issue routed to the owner, with escalation", "Correct: tracked to resolution."),
  ("Permission to fix the numbers in the report", "Hides the issue."),
  ("A rule that analysts must not raise issues", "Counter-productive."),
  ("An annual review of all issues", "Too slow.")],
  k="issue process", d=0.35)
S(2, 3, 'apply', "How should requests for access to restricted HR data be handled?", [
  ("Owner approval, then logging", "Correct."),
  ("IT grants whatever is asked for", "No business approval."),
  ("Managers share their own logins", "No accountability."),
  ("Access is never granted to anyone", "Blocks legitimate work.")],
  k="access process", d=0.3)
S(2, 3, 'apply', "Five critical terms have different meanings across teams. What is the first governance step?", [
  ("Agree owned definitions in a glossary", "Correct."),
  ("Buy a new BI tool", "Tools don't settle meaning."),
  ("Let each team keep its meaning", "Conflict stays."),
  ("Delete the terms from reports", "Avoids the problem.")],
  k="glossary first", d=0.35)
S(2, 4, 'apply', "Which metric best shows that governance is working?", [
  ("Fewer repeat issues on critical data", "Correct: an outcome."),
  ("Number of governance meetings held", "Activity, not outcome."),
  ("Pages of policy written", "Volume isn't value."),
  ("Number of people invited to the council", "Activity.")],
  k="outcome metric", d=0.4)
S(2, 4, 'apply', "How do you choose which data elements to treat as critical first?", [
  ("By regulatory, financial and customer impact", "Correct."),
  ("Alphabetically by table name", "Arbitrary."),
  ("By whichever columns are easiest to fix", "Ignores impact."),
  ("By the age of the table", "Unrelated.")],
  k="choose cdes", d=0.35)
S(2, 1, 'apply', "A steward for Product data leaves. What should the framework ensure?", [
  ("A named successor is assigned quickly", "Correct: roles, not people, carry duties."),
  ("The product data is frozen until a replacement is hired", "Blocks the business."),
  ("Stewardship is dropped for that domain", "Leaves a gap."),
  ("The leaver keeps the role remotely", "Not sustainable.")],
  k="role continuity", d=0.3)

L(3,
  know="Common failure modes of governance programmes; ownership gaps; policy-practice gaps; conflicting definitions; shadow data; adoption barriers; metric pitfalls.",
  do="Diagnoses why governance isn't working in an area and fixes the cause.",
  indep="Resolves most programme problems in a domain.",
  scope="Active governance programmes.",
  oos="Enterprise framework design and strategy (L4-L5).",
  mistakes=["Blaming tools for ownership problems", "Adding more policy when adoption is the issue", "Ignoring shadow spreadsheets", "Vanity metrics"],
  subs=[("Ownership problems", "Gaps and overlaps."),
        ("Policy and practice", "Rules not followed."),
        ("Definitions and data", "Conflicts and shadow data."),
        ("Measurement problems", "Misleading metrics.")])

S(3, 1, 'analyse_debug', "Data issues for Supplier data sit open for months; three departments each say another owns it. What is wrong?", [
  ("No single accountable owner", "Correct: assign one owner and decision rights."),
  ("The issue tracker is too slow", "Tooling isn't the blocker."),
  ("Supplier data is too large", "Size isn't the issue."),
  ("Stewards need more training on SQL", "Not the root cause.")],
  k="ownership gap", d=0.35)
S(3, 1, 'analyse_debug', "Named data owners never attend meetings or make decisions. What is the likely cause?", [
  ("No time, mandate or incentive", "Correct: build it into objectives."),
  ("The owners don't know enough SQL to take part", "Not needed for owners."),
  ("The governance council meets too rarely to engage them", "Symptom, not cause."),
  ("The glossary tool is old", "Unrelated.")],
  k="inactive owners", d=0.45)
S(3, 2, 'analyse_debug', "A retention policy exists, but nobody deletes old data. Why might that be?", [
  ("No process, owner or automation enforces it", "Correct: policy without mechanism."),
  ("Retention policies are optional by law", "Often required."),
  ("Deleting data is technically impossible", "It's possible."),
  ("The policy is too short", "Length isn't the issue.")],
  k="policy not enforced", d=0.4)
S(3, 2, 'analyse_debug', "Teams bypass the access request process because approvals take three weeks. What should you fix?", [
  ("Make approvals fast", "Correct: make the right way the easy way."),
  ("Discipline the teams that bypass the process", "Doesn't remove the cause."),
  ("Add more approval steps so nothing slips through", "Slower still."),
  ("Remove access controls on the data altogether", "Unsafe.")],
  k="process bypass", d=0.45)
S(3, 3, 'analyse_debug', "Finance and Sales report different customer counts. Both are 'right' by their own rules. What is the governance fix?", [
  ("Name both and say when each applies", "Correct, or agree one."),
  ("Publish the average of the two numbers as the official figure", "Meaningless."),
  ("Stop reporting customer counts", "Avoids the issue."),
  ("Use the larger department's figure without saying so", "Hides the conflict.")],
  k="definition conflict", d=0.45)
S(3, 3, 'analyse_debug', "Critical figures come from personal spreadsheets outside any control. What do you do?", [
  ("Bring key data into governed, owned sources", "Correct: replace the need, not just ban."),
  ("Ban spreadsheets across the whole company", "Unenforceable."),
  ("Ignore it; spreadsheets aren't data", "They are."),
  ("Send monthly email reminders about data policy", "Weak.")],
  k="shadow data", d=0.45)
S(3, 3, 'analyse_debug', "The glossary has 4,000 terms, but users can't find answers and trust it little. What is likely wrong?", [
  ("Breadth over curated, owned terms", "Correct: curate critical terms with owners."),
  ("The glossary still needs many more terms added", "More of the same."),
  ("Users need faster laptops to search the glossary", "Unrelated."),
  ("Business glossaries can't work at this scale", "They can, when curated.")],
  k="glossary sprawl", d=0.45)
S(3, 4, 'analyse_debug', "The dashboard shows 95% of tables 'governed' yet incidents keep rising. What is wrong with the metric?", [
  ("It counts labels, not outcomes", "Correct: measure issue rates and quality on CDEs."),
  ("95% is too low", "The measure itself misleads."),
  ("Incidents aren't related to governance", "They often are."),
  ("The dashboard refresh is late", "Not the problem.")],
  k="vanity metric", d=0.45)
S(3, 4, 'analyse_debug', "Quality scores look great, but they're computed only on tables owners chose to measure. What is the risk?", [
  ("Selection bias hides problems", "Correct: measure the agreed critical data."),
  ("There is too much measurement going on", "Not the issue."),
  ("Scores can't be computed on tables", "They can."),
  ("Owners will be overworked", "Not the main risk.")],
  k="selection bias", d=0.5)
S(3, 1, 'analyse_debug', "A new data product launched with no owner listed. Six months later nobody fixes its defects. What process gap allowed this?", [
  ("No ownership check before launch", "Correct: require an owner to publish."),
  ("The product used the wrong colours", "Irrelevant."),
  ("Defects are normal and need no owner", "They need one."),
  ("The warehouse was too small", "Unrelated.")],
  k="launch gate", d=0.4)

L(4,
  know="Central, federated and hybrid operating models; decision-rights design; policy frameworks; integrating governance with delivery; tooling choices; maturity models; regulatory drivers.",
  do="Designs a governance framework for a business unit or large programme and reviews others' designs.",
  indep="Leads governance design for a major area.",
  scope="Business units or large programmes.",
  oos="Enterprise strategy and board-level positioning (L5).",
  mistakes=["Copying a framework without fitting it", "Tool-first programmes", "Governance as a separate gate at the end", "One-size controls"],
  subs=[("Operating models", "Central, federated, hybrid."),
        ("Framework review", "Spotting flaws."),
        ("Integration with delivery", "Governance in the lifecycle."),
        ("Maturity and tooling", "Assessing and enabling.")])

S(4, 1, 'tradeoff_scenario', "A company has strong business units and a small central data office. Which operating model fits?", [
  ("Federated with central standards", "Correct: units govern their data under shared rules."),
  ("Fully central: the office governs all data itself", "Too small to cope; far from the business."),
  ("No model; each unit does as it likes", "Inconsistent."),
  ("Outsource governance to a vendor", "Accountability can't be outsourced.")],
  k="federated model", d=0.45)
S(4, 1, 'tradeoff_scenario', "A heavily regulated bank has inconsistent risk data across units. Central or federated control for risk data?", [
  ("Central control for risk CDEs; federated elsewhere", "Correct: strict where regulators demand it."),
  ("Federated for everything to keep units happy", "Too weak for risk data."),
  ("Central for every data element in the bank", "Heavy and slow."),
  ("No change until an audit fails", "Reactive.")],
  k="hybrid by risk", d=0.5)
S(4, 3, 'tradeoff_scenario', "Delivery teams see governance as a final approval gate that delays releases. How do you change it?", [
  ("Build checks into delivery workflows", "Correct: e.g. ownership and classification in CI and templates."),
  ("Add a second approval gate", "More delay."),
  ("Remove governance from projects", "Loses control."),
  ("Release first and govern later", "Risk accumulates.")],
  k="shift left governance", d=0.5)
S(4, 2, 'spot_the_flaw', "Review this framework summary. What is the main flaw?", [
  ("IT owns all data, so the business has no accountability", "Correct: owners must be business leaders."),
  ("Quarterly council meetings are too frequent", "Reasonable cadence."),
  ("A glossary is unnecessary", "It's useful."),
  ("Stewards shouldn't exist", "They're standard.")],
  k="it owns data flaw", d=0.35,
  code="Data governance framework v1\n- Owner of all data domains: CIO\n- Stewards: DBAs in each system\n- Council: IT leadership, quarterly\n- Tools: catalogue and glossary", lang="text")
S(4, 2, 'spot_the_flaw', "Review this programme plan. What is the flaw?", [
  ("Tool first, roles and priorities later", "Correct: tools without owners and scope go unused."),
  ("Catalogue tools aren't allowed in regulated finance", "They're widely used."),
  ("Twelve months is too short for any value", "Value can come earlier."),
  ("Training should never be included", "It should.")],
  k="tool first flaw", d=0.4,
  code="Month 1-6: select and deploy catalogue tool across all systems\nMonth 7-9: scan all databases\nMonth 10-12: decide owners and critical data\nMonth 12: train users", lang="text")
R(4, 3, "Order the steps to launch governance in a new domain.", [
  ("Agree scope and critical data with the business", "Focus."),
  ("Name owner and stewards", "Accountability."),
  ("Define key terms and quality rules", "Shared meaning."),
  ("Track issues and metrics, then expand", "Run and improve.")],
  k="launch steps", d=0.4)
R(4, 4, "Order these maturity stages from least to most mature.", [
  ("Ad hoc: issues fixed reactively", "Initial."),
  ("Defined: roles and policies documented", "Repeatable."),
  ("Managed: metrics and controls in place", "Measured."),
  ("Optimised: continuous improvement built in", "Highest.")],
  k="maturity order", d=0.35)
M(4, 3, "Which embed governance into delivery? Select all that apply.", ok=[
  ("Ownership required before publishing data products", "Correct."),
  ("Classification captured in pipeline templates", "Correct."),
  ("Quality tests in CI for critical data", "Correct.")], bad=[
  ("A yearly governance audit only", "Too late."),
  ("Separate governance team rewrites projects' code", "Bottleneck.")],
  k="embed governance", d=0.4, s=100)
M(4, 4, "Which should drive the choice of governance tooling? Select all that apply.", ok=[
  ("Agreed processes it must support", "Correct."),
  ("Integration with your data platforms", "Correct."),
  ("Who will use it and their skills", "Correct.")], bad=[
  ("The longest feature list", "Unused features cost money."),
  ("Whatever a competitor bought", "Different needs.")],
  k="tool criteria", d=0.4, s=100)
M(4, 1, "Which belong in a decision-rights design? Select all that apply.", ok=[
  ("Who approves definitions", "Correct."),
  ("Who grants access to restricted data", "Correct."),
  ("How cross-domain disputes escalate", "Correct.")], bad=[
  ("Which BI theme colours to use", "Not data governance."),
  ("Lunch arrangements for council meetings", "Irrelevant.")],
  k="decision rights", d=0.35, s=100)

L(5,
  know="Linking governance to strategy and value; board reporting; regulation as driver versus constraint; AI governance links; funding models; culture change; enterprise frameworks.",
  do="Sets enterprise governance strategy, secures sponsorship and justifies trade-offs to leadership.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise-wide data governance.",
  oos="Running domain programmes (L2-L4).",
  mistakes=["Compliance-only framing", "No executive sponsor", "Governance as a cost centre with no value case", "Ignoring AI data needs"],
  subs=[("Strategy and value", "Linking to business goals."),
        ("Sponsorship and funding", "Leadership and money."),
        ("Regulation and AI", "External drivers."),
        ("Culture and adoption", "Changing behaviour."),
        ("Standards", "Enterprise policies.")])

J(5, 1, 'case_study', "The board sees governance as bureaucracy. You need support for a three-year programme. What case do you make? Choose and justify.", [
  ("Tie governance to named business outcomes", "Correct: e.g. faster reporting, fewer fines, AI readiness."),
  ("Explain the DAMA framework in detail", "Doesn't speak to board priorities."),
  ("Warn that all data will be lost without it", "Unconvincing exaggeration."),
  ("Ask for funding without a plan", "No basis.")],
  rubric=[("Value framing", 2, "Links to revenue, cost, risk, AI", "Partial", "None"),
          ("Evidence", 2, "Current pain quantified", "Partial", "None"),
          ("Plan", 1, "Phased outcomes and measures", "Brief", "None")],
  strong="I'd quantify current pain: weeks to reconcile month-end figures, a regulatory finding, AI projects stalled on poor data. The programme is phased to fix those first, each with a measurable outcome the board can track.",
  weak="Governance is best practice.", k="board case", d=0.55)
J(5, 2, 'tradeoff_scenario', "Should governance be funded centrally or by business units? Choose and justify.", [
  ("Central core, domain roles funded by units", "Correct: shared platform plus local accountability."),
  ("Fully central, with units contributing nothing", "Units disengage."),
  ("Units fund everything, no central budget", "Shared standards wither."),
  ("Fund it only after an incident", "Reactive.")],
  rubric=[("Incentives", 2, "How funding shapes ownership", "Partial", "None"),
          ("Sustainability", 2, "Ongoing roles and tools", "Partial", "None"),
          ("Fairness", 1, "Allocation logic", "Brief", "None")],
  strong="Central funding covers the platform, standards and a small office; owners and stewards sit in units, funded there, so units feel accountable.",
  weak="Central budget.", k="funding model", d=0.5)
J(5, 3, 'case_study', "The company is launching many AI projects on poorly governed data. What do you prioritise? Choose and justify.", [
  ("Govern data feeding high-risk AI first", "Correct: lineage, quality, consent and classification."),
  ("Pause all AI until every dataset is governed", "Blocks value for years."),
  ("Leave AI teams to manage data alone", "Risk and duplication."),
  ("Focus only on model accuracy", "Ignores data risk.")],
  rubric=[("Risk prioritisation", 2, "Focus on high-impact AI uses", "Partial", "None"),
          ("Controls", 2, "Lineage, consent, quality, classification", "Partial", "None"),
          ("Alignment", 1, "Link to AI governance", "Brief", "None")],
  strong="AI amplifies data problems, so I'd govern the datasets behind high-risk AI first: provenance, consent, quality checks and classification, in step with AI governance.",
  weak="Govern everything first.", k="ai data governance", d=0.55)
J(5, 4, 'tradeoff_scenario', "Staff see governance as policing. How do you shift the culture? Choose and justify.", [
  ("Make governed data easier to find and use", "Correct: value and convenience drive adoption."),
  ("More audits and penalties", "Fear reduces engagement."),
  ("Mandatory annual e-learning only", "Low impact alone."),
  ("Rebrand governance with a new name", "Cosmetic.")],
  rubric=[("Behaviour drivers", 2, "Value and ease over enforcement", "Partial", "None"),
          ("Mechanisms", 2, "Certified data, catalogue, champions", "Partial", "None"),
          ("Measurement", 1, "Adoption measures", "Brief", "None")],
  strong="People adopt what helps them. Certified datasets that are easy to find, champions in teams and quick access approvals make governance useful, with enforcement kept for high-risk data.",
  weak="Enforce harder.", k="culture change", d=0.5)
J(5, 3, 'tradeoff_scenario', "New privacy and AI regulations keep arriving. Build controls per regulation, or one control framework mapped to many? Choose and justify.", [
  ("One common control set mapped to each regulation", "Correct: less duplication, easier evidence."),
  ("A separate programme for each regulation", "Duplicates effort."),
  ("Wait for enforcement before acting", "Risky."),
  ("Leave it to legal alone", "Needs operational controls.")],
  rubric=[("Efficiency", 2, "Shared controls reduce duplication", "Partial", "None"),
          ("Traceability", 2, "Mapping to requirements and evidence", "Partial", "None"),
          ("Ownership", 1, "Who maintains mappings", "Brief", "None")],
  strong="Most regulations ask for the same things: know your data, control access, keep quality, prove it. One control framework mapped to each regulation avoids parallel programmes.",
  weak="One per law.", k="control framework", d=0.55)
S(5, 5, 'strategy_standards', "What should an enterprise data policy contain?", [
  ("Principles, roles and duties", "Correct: details go in standards."),
  ("Every technical rule for every system", "Too detailed."),
  ("Only a list of tools", "Not a policy."),
  ("Nothing binding, just guidance", "Not enforceable.")],
  k="enterprise policy content", d=0.35)
S(5, 2, 'strategy_standards', "Who should sponsor the enterprise data governance programme?", [
  ("A C-level executive with authority", "Correct: e.g. CDO or COO."),
  ("A junior project manager", "Lacks authority."),
  ("An external consultant", "Not accountable."),
  ("Nobody; it should be bottom-up only", "Stalls on cross-unit issues.")],
  k="sponsor", d=0.3)
S(5, 1, 'strategy_standards', "How often should the governance strategy be reviewed?", [
  ("Yearly and on major change", "Correct."),
  ("Never once approved", "Goes stale."),
  ("Every week, at the council meeting", "Churn."),
  ("Only after a regulator's finding", "Reactive.")],
  k="strategy review", d=0.3)
M(5, 1, "Which belong in board-level governance reporting? Select all that apply.", ok=[
  ("Trend of issues on critical data", "Correct."),
  ("Regulatory findings and status", "Correct."),
  ("Business outcomes enabled", "Correct.")], bad=[
  ("Number of catalogue logins", "Activity."),
  ("Pages of documentation", "Volume.")],
  k="board reporting", d=0.4, s=110)
M(5, 4, "Which drive adoption of governance? Select all that apply.", ok=[
  ("Certified, easy-to-find datasets", "Correct."),
  ("Champions inside business teams", "Correct."),
  ("Fast, simple access processes", "Correct.")], bad=[
  ("Penalties as the main lever", "Fear-based."),
  ("Long policy documents", "Unread.")],
  k="adoption drivers", d=0.4, s=110)
