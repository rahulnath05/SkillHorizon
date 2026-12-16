from dsl import L, S, M, R, J
SKILL = 'DMG-045'  # Data privacy compliance

L(1,
  know="Personal data and special categories; controller and processor roles; lawful bases and consent; data subject rights; purpose limitation and minimisation; breach notification basics; key laws such as GDPR and India's DPDP Act.",
  do="Recognises personal data in daily work, follows privacy procedures and routes requests and incidents correctly.",
  indep="Follows procedures; escalates anything unusual.",
  scope="Own team's handling of personal data.",
  oos="Records of processing, DPIAs, retention design and transfers (L2).",
  mistakes=["Thinking only names and emails are personal data", "Treating consent as the only lawful basis", "Ignoring requests that arrive informally", "Delaying breach reporting"],
  subs=[("Personal data", "What counts and special categories."),
        ("Roles and lawful basis", "Controllers, processors and bases."),
        ("Individual rights", "Access, erasure and others."),
        ("Principles and breaches", "Minimisation and incident basics.")])

S(1, 1, 'recall', "Which of these is personal data under GDPR-style laws?", [
  ("A device ID linked to a user account", "Correct: it identifies a person indirectly."),
  ("Total monthly sales for a region with thousands of customers", "Aggregated, not about an identifiable person."),
  ("The average temperature in a warehouse last Tuesday", "Not about a person."),
  ("A product's SKU code in the catalogue", "Not about a person.")],
  k="personal data example", d=0.35)
S(1, 1, 'recall', "Which is a special category (sensitive) of personal data under GDPR?", [
  ("Health information", "Correct: needs extra protection."),
  ("A customer's preferred delivery time slot", "Ordinary personal data."),
  ("A business email address of an employee", "Ordinary personal data."),
  ("The city where an order was shipped", "Ordinary personal data.")],
  k="special category", d=0.3, s=35, fact=True)
S(1, 1, 'recall', "Is pseudonymised data (names replaced with tokens, key kept separately) still personal data?", [
  ("Yes, it can be re-identified", "Correct: only truly anonymised data falls outside."),
  ("No, once names are removed it is anonymous by definition", "Re-identification is possible with the key."),
  ("Only if it is stored outside the country", "Location doesn't change the nature."),
  ("Only if it contains more than ten columns", "Not a criterion.")],
  k="pseudonymised", d=0.45)
S(1, 2, 'recall', "What is a data controller?", [
  ("Decides why and how personal data is processed", "Correct."),
  ("Processes data only on someone else's instructions", "That's a processor."),
  ("The database administrator who manages backups", "A technical role."),
  ("The person the data is about", "That's the data subject (data principal in DPDP).")],
  k="controller meaning", d=0.3, s=35)
S(1, 2, 'recall', "Under GDPR, is consent the only lawful basis for processing?", [
  ("No; contract and legal duty are others", "Correct: six bases including legitimate interests."),
  ("Yes; every use of personal data needs consent", "A common misunderstanding."),
  ("Yes, unless the company has under 250 staff", "Not a rule."),
  ("No, but all other bases need court approval", "Not true.")],
  k="lawful bases", d=0.4, fact=True)
S(1, 3, 'recall', "A customer asks for a copy of the personal data you hold about them. Which right is this?", [
  ("The right of access", "Correct."),
  ("The right to be forgotten in search engines", "That's erasure, a different right."),
  ("The right to object to direct marketing", "Different right."),
  ("The right to data portability only", "Related but different.")],
  k="right of access", d=0.25, s=35)
S(1, 3, 'recall', "A customer emails a support agent asking to delete their account data. What should the agent do?", [
  ("Log it as a rights request and route it", "Correct: requests count however they arrive."),
  ("Ignore it because it didn't use the official form", "Informal requests are still valid."),
  ("Delete the rows directly from the database", "Bypasses checks and legal holds."),
  ("Tell the customer deletion is impossible", "Usually untrue and non-compliant.")],
  k="route request", d=0.35)
S(1, 4, 'recall', "What does data minimisation mean?", [
  ("Collect only what the purpose needs", "Correct."),
  ("Compress data so it takes less storage space", "That's compression."),
  ("Keep data for the minimum of one year", "Not the principle."),
  ("Reduce the number of databases in the company", "Not the principle.")],
  k="minimisation", d=0.3, s=35)
S(1, 4, 'recall', "You notice a spreadsheet of customer data was emailed to the wrong external address. What do you do first?", [
  ("Report it at once via the incident process", "Correct: deadlines may apply."),
  ("Wait to see if anyone complains", "Delays a reportable breach."),
  ("Delete your sent email and say nothing", "Concealment."),
  ("Ask the recipient to forward it back", "Doesn't replace reporting.")],
  k="report breach", d=0.3)
S(1, 4, 'recall', "Under GDPR, how quickly must a controller usually notify the regulator of a reportable breach?", [
  ("Within 72 hours of becoming aware", "Correct, where feasible."),
  ("Within 30 days of the incident", "Too long under GDPR."),
  ("Only at the next annual audit", "Far too late."),
  ("Never, if the data was encrypted at rest", "Encryption can matter, but not a blanket rule.")],
  k="72 hours", d=0.4, fact=True)

L(2,
  know="Records of processing; DPIAs; privacy by design; retention schedules; processor contracts; cross-border transfer mechanisms; consent management; notices; DPDP Act duties such as notice and consent managers.",
  do="Applies privacy requirements to projects: records processing, runs DPIA screening, sets retention and handles requests end to end.",
  indep="Handles routine privacy compliance for a team.",
  scope="A product or department.",
  oos="Diagnosing compliance failures in systems (L3).",
  mistakes=["Skipping DPIAs for high-risk processing", "No retention periods", "Processors without contracts", "Bundled consent"],
  subs=[("Records and assessments", "RoPA and DPIAs."),
        ("Privacy by design", "Building it into projects."),
        ("Retention and deletion", "How long and how."),
        ("Third parties and transfers", "Processors and transfers."),
        ("Consent and notices", "Getting them right.")])

S(2, 1, 'apply', "A new project will profile customers' behaviour at scale to set credit limits. What do you do before launch?", [
  ("Run a DPIA", "Correct: high-risk profiling needs one."),
  ("Nothing, as long as customers have accounts", "High-risk processing needs assessment."),
  ("Add a line to the privacy notice and launch", "Not sufficient for high risk."),
  ("Wait for a regulator to ask", "Too late.")],
  k="dpia trigger", d=0.4)
S(2, 1, 'apply', "What must a record of processing activities (RoPA) entry describe?", [
  ("Purpose, data, recipients, retention, safeguards", "Correct."),
  ("Only the software vendor's name and licence cost", "Not enough."),
  ("Only the number of rows in each table", "Not what RoPA covers."),
  ("The names of every customer in the dataset", "That's the data itself.")],
  k="ropa content", d=0.4)
S(2, 2, 'apply', "Analysts want full birth dates, but the model only needs age bands. What does privacy by design suggest?", [
  ("Store age bands, not birth dates", "Correct: minimise at source."),
  ("Store birth dates and trust analysts", "Collects more than needed."),
  ("Store birth dates encrypted with no other change", "Still more than needed."),
  ("Ask legal to approve the extra data later", "Backwards.")],
  k="minimise at design", d=0.35)
S(2, 2, 'apply', "Developers need realistic test data. What is the privacy-preserving approach?", [
  ("Masked or synthetic data", "Correct."),
  ("A full copy of production with real customer details", "Exposes personal data unnecessarily."),
  ("Production data with only names removed", "Often re-identifiable."),
  ("Production access for all developers", "Excessive.")],
  k="test data", d=0.35)
S(2, 3, 'apply', "Marketing keeps leads forever 'in case'. What do you set?", [
  ("A retention period with automatic deletion", "Correct: tied to purpose."),
  ("Keep the leads forever but encrypt them at rest", "Still kept without purpose."),
  ("Delete everything every week to stay safe", "Breaks legitimate uses."),
  ("Let each marketer decide", "Inconsistent.")],
  k="retention period", d=0.35)
S(2, 3, 'apply', "An erasure request arrives, but some invoices must be kept for tax law. What do you do?", [
  ("Erase all but legally required data", "Correct, and tell the person."),
  ("Refuse the whole request because some data must stay", "Over-retains."),
  ("Delete the invoices too, since erasure overrides tax law", "Breaks legal duties."),
  ("Ignore the request until the tax period ends", "Non-compliant.")],
  k="erasure with legal hold", d=0.45)
S(2, 4, 'apply', "A SaaS vendor will process customer data for you. What must be in place?", [
  ("A data processing agreement and due diligence", "Correct."),
  ("Only the vendor's marketing brochure and website terms", "No obligations set."),
  ("A verbal promise from the sales rep", "Not enforceable."),
  ("Nothing, because the vendor is well known", "Still required.")],
  k="processor contract", d=0.35)
S(2, 4, 'apply', "EU personal data will be processed by a team in a country without an adequacy decision. What do you need under GDPR?", [
  ("A transfer mechanism such as SCCs plus assessment", "Correct."),
  ("Nothing, provided the data is encrypted in transit to them", "Not sufficient alone."),
  ("Consent from the IT department", "Not a mechanism."),
  ("A note in the privacy policy only", "Not a mechanism.")],
  k="transfer mechanism", d=0.5, fact=True)
S(2, 5, 'apply', "Which consent design meets GDPR-style standards?", [
  ("Separate, unticked opt-ins per purpose", "Correct: specific and freely given."),
  ("One pre-ticked box covering all purposes", "Not valid consent."),
  ("Consent implied by continuing to browse", "Not unambiguous."),
  ("Consent hidden in the terms and conditions", "Not informed or specific.")],
  k="valid consent", d=0.4)
S(2, 5, 'apply', "Under India's DPDP Act, what must accompany a request for consent?", [
  ("A notice of the data and purpose", "Correct: in clear language."),
  ("A fee paid by the individual", "No fee."),
  ("Approval from the individual's employer", "Not required."),
  ("A signed paper form only", "Electronic is fine.")],
  k="dpdp notice", d=0.45, fact=True)

L(3,
  know="Finding personal data in logs, backups and analytics; gaps between policy and systems; consent propagation; deletion across replicas; vendor sub-processors; incident analysis.",
  do="Diagnoses why systems breach privacy requirements and fixes the causes.",
  indep="Leads remediation of privacy gaps in a domain.",
  scope="Systems handling personal data.",
  oos="Programme strategy (L4-L5).",
  mistakes=["Deleting only from the main database", "Logging full personal data", "Consent not reaching downstream systems", "Ignoring sub-processors"],
  subs=[("Hidden personal data", "Logs, analytics and copies."),
        ("Rights execution", "Deletion and access in practice."),
        ("Consent and purpose", "Consent flows and purpose creep."),
        ("Incidents and vendors", "Breaches and third parties.")])

S(3, 1, 'analyse_debug', "An audit finds full card holder names and emails in application debug logs kept for two years. What is the root problem?", [
  ("Logging captures personal data unnecessarily", "Correct: redact at source and shorten retention."),
  ("The logs are stored in the wrong time zone", "Unrelated."),
  ("The audit used the wrong sampling method", "The finding stands."),
  ("Debug logs are exempt from privacy law", "They aren't.")],
  k="pii in logs", d=0.35)
S(3, 1, 'analyse_debug', "Erased customers reappear in analytics a month later. What is likely?", [
  ("Copies or backups re-feed the data", "Correct: deletion must reach every copy."),
  ("Customers re-registered with the same email by chance", "Possible but not the pattern."),
  ("Analytics tools ignore deletes by law", "No such law."),
  ("The erasure process is fine; it's a display bug", "Unlikely given reappearance.")],
  k="deletion propagation", d=0.45)
S(3, 2, 'analyse_debug', "Access requests take 60 days because staff search 40 systems by hand. What fixes it?", [
  ("A personal data inventory and automated search", "Correct."),
  ("Hire more staff to search the 40 systems faster by hand", "Doesn't scale."),
  ("Ask customers to wait longer", "Breaches deadlines."),
  ("Answer only with CRM data", "Incomplete response.")],
  k="dsar automation", d=0.45)
S(3, 2, 'analyse_debug', "A deleted user's data remains in database backups. Is this a problem, and what is the usual approach?", [
  ("Expire backups on schedule; reapply deletes on restore", "Correct: document this approach."),
  ("Edit every backup file to remove the user", "Usually impractical."),
  ("Stop keeping backups of any database holding personal data", "Unsafe."),
  ("Keep backups forever and ignore it", "Over-retention.")],
  k="backups and erasure", d=0.5)
S(3, 3, 'analyse_debug', "Users who withdrew marketing consent still get emails. The consent change is stored only in the website database. Why?", [
  ("Consent changes don't reach the email platform", "Correct: sync consent to all systems."),
  ("Email platforms can't technically read consent preferences", "They can, if fed."),
  ("Withdrawal takes a year to apply", "Must be prompt."),
  ("Users clicked unsubscribe incorrectly", "Blames users.")],
  k="consent sync", d=0.4)
S(3, 3, 'analyse_debug', "Support data collected to resolve tickets is now used to train a sales model. What is the compliance problem?", [
  ("A new purpose outside the original basis", "Correct: purpose limitation."),
  ("Support data is too small for models", "Not a privacy issue."),
  ("Sales teams can't use data", "They can, lawfully."),
  ("Models can't use text", "They can.")],
  k="purpose creep", d=0.45)
S(3, 4, 'analyse_debug', "A processor used a sub-processor in another country without telling you. What failed?", [
  ("Sub-processor approval terms weren't enforced", "Correct."),
  ("The data was too large to monitor", "Not the issue."),
  ("Sub-processors are always allowed without telling the controller", "Need authorisation."),
  ("Your firewall was misconfigured", "Unrelated.")],
  k="sub processor", d=0.45)
S(3, 4, 'analyse_debug', "A breach was found on day 1 but reported to the regulator on day 9. Teams debated whether it 'counted'. What process gap exists?", [
  ("No fast triage with clear criteria", "Correct."),
  ("The regulator's reporting website was down for a week", "No evidence."),
  ("Breaches don't need reporting", "Often they do."),
  ("Day 9 is within all deadlines", "Not under GDPR.")],
  k="breach triage", d=0.45, fact=True)
S(3, 1, 'analyse_debug', "Analytics events include URL query strings with users' emails. Where should the fix be applied?", [
  ("At collection: strip or hash before sending", "Correct: never collect it."),
  ("In a monthly clean-up job in the warehouse", "Data already leaked into tools."),
  ("In the dashboard filters", "Data is still stored."),
  ("By telling users not to type emails", "Not a control.")],
  k="analytics pii", d=0.45)
S(3, 3, 'analyse_debug', "Cookie banners record 'reject', but tracking scripts still load before the choice. What is wrong?", [
  ("Scripts aren't blocked before consent", "Correct: gate tags on consent."),
  ("The banner colours make the reject button hard to see", "Not the issue."),
  ("Cookies can't be blocked", "They can."),
  ("Rejection only applies next year", "Applies immediately.")],
  k="cookie gating", d=0.4)

L(4,
  know="Privacy programmes across multiple laws; risk-based DPIA processes; privacy-enhancing technologies; global transfer strategy; vendor risk; metrics; DPDP and GDPR differences.",
  do="Designs privacy compliance approaches for a business unit and reviews others' designs.",
  indep="Leads privacy compliance for a major area.",
  scope="Business units operating in several jurisdictions.",
  oos="Enterprise strategy and board engagement (L5).",
  mistakes=["Separate programmes per law", "Paper-only DPIAs", "Ignoring PETs", "No measures"],
  subs=[("Programme design", "Multi-law approaches."),
        ("Design review", "Spotting flaws."),
        ("Privacy engineering", "PETs and controls."),
        ("Vendors and measurement", "Third parties and metrics.")])

S(4, 1, 'tradeoff_scenario', "The company operates under GDPR and India's DPDP Act. One programme or two?", [
  ("One programme with jurisdiction differences mapped", "Correct: shared controls, local variations."),
  ("Two fully separate programmes and teams", "Duplicates effort."),
  ("Follow only the stricter law everywhere without analysis", "May miss specific duties."),
  ("Follow only the home country's law", "Non-compliant abroad.")],
  k="multi law programme", d=0.5, fact=True)
S(4, 3, 'tradeoff_scenario', "Researchers need detailed customer behaviour data. Raw data under strict access, or privacy-enhancing techniques?", [
  ("Use PETs where they keep enough utility", "Correct: e.g. aggregation, differential privacy."),
  ("Give raw data to all researchers under a confidentiality pledge", "Excessive exposure."),
  ("Deny all research access", "Blocks value."),
  ("Remove names and call it anonymous", "Often re-identifiable.")],
  k="pets tradeoff", d=0.55)
S(4, 1, 'tradeoff_scenario', "DPIAs take months and teams avoid them. Keep the heavy process, or change it?", [
  ("Tiered: quick screening, full DPIA for high risk", "Correct."),
  ("Keep one heavy process for everything", "Encourages avoidance."),
  ("Drop DPIAs entirely", "Non-compliant."),
  ("Let teams self-certify their projects with no review at all", "Weak.")],
  k="tiered dpia", d=0.45)
S(4, 2, 'spot_the_flaw', "Review this deletion design. What is the flaw?", [
  ("Only the CRM is covered; copies keep the data", "Correct."),
  ("Soft delete is never allowed", "Can be part of a design."),
  ("30 days is too fast", "Often fine."),
  ("Deletion should require a court order first", "Courts aren't needed for erasure.")],
  k="deletion design flaw", d=0.4,
  code="Erasure request flow\n1. Verify identity\n2. Set crm.customers.deleted = true\n3. Confirm to customer within 30 days\n(warehouse, email platform and data lake copies unchanged)", lang="text")
S(4, 2, 'spot_the_flaw', "Review this vendor onboarding checklist. What is missing?", [
  ("Processing terms, sub-processors and transfers", "Correct."),
  ("The vendor's office address", "Minor."),
  ("The vendor's logo in the right format for the intranet", "Irrelevant."),
  ("Nothing; price, security and integration cover everything needed", "Key items missing.")],
  k="vendor checklist flaw", d=0.4,
  code="Vendor onboarding\n- Price agreed\n- Security questionnaire\n- Technical integration tested", lang="text")
R(4, 4, "Order the steps for onboarding a processor handling personal data.", [
  ("Due diligence on security and privacy", "Assess first."),
  ("Sign processing terms", "Bind obligations."),
  ("Record the processing and transfers", "Document."),
  ("Review periodically", "Ongoing oversight.")],
  k="processor onboarding order", d=0.4)
R(4, 3, "Order these from most to least identifying.", [
  ("Raw records with names", "Directly identifying."),
  ("Pseudonymised records", "Re-identifiable with key."),
  ("Aggregated counts by small group", "Some risk."),
  ("Aggregates with differential privacy", "Lowest risk.")],
  k="identifiability order", d=0.5)
M(4, 3, "Which are privacy-enhancing techniques? Select all that apply.", ok=[
  ("Pseudonymisation", "Correct."),
  ("Differential privacy", "Correct."),
  ("Data masking in non-production", "Correct.")], bad=[
  ("Copying data to more systems for safety", "Increases exposure."),
  ("Longer retention", "Increases risk.")],
  k="pets list", d=0.4, s=100)
M(4, 4, "Which metrics show privacy compliance health? Select all that apply.", ok=[
  ("Rights requests answered on time", "Correct."),
  ("Systems with retention enforced", "Correct."),
  ("Time to triage incidents", "Correct.")], bad=[
  ("Number of privacy slides presented", "Activity."),
  ("Pages in the privacy notice", "Length isn't quality.")],
  k="privacy metrics", d=0.4, s=100)
M(4, 2, "Which design choices reduce privacy risk in analytics? Select all that apply.", ok=[
  ("Collect only needed fields", "Correct."),
  ("Pseudonymise identifiers early", "Correct."),
  ("Role-based access with logging", "Correct.")], bad=[
  ("Keep raw events forever", "Over-retention."),
  ("Share raw data with every team", "Excess exposure.")],
  k="analytics privacy design", d=0.4, s=100)

L(5,
  know="Privacy strategy as trust and value; board accountability; AI and privacy; data localisation; regulatory engagement; operating models.",
  do="Sets enterprise privacy strategy and positions trade-offs with leadership.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise-wide privacy.",
  oos="Operational compliance tasks (L2-L4).",
  mistakes=["Compliance-only framing", "Ignoring AI training data", "Unfunded programmes", "Siloed privacy and security"],
  subs=[("Strategy", "Trust and value."),
        ("AI and privacy", "Training data and models."),
        ("Global operations", "Localisation and transfers."),
        ("Operating model", "Teams and accountability."),
        ("Standards", "Enterprise rules.")])

J(5, 1, 'case_study', "The CEO sees privacy only as a cost. How do you position the programme? Choose and justify.", [
  ("As customer trust and risk reduction with measures", "Correct."),
  ("As a legal checkbox to finish quickly", "Under-invests."),
  ("As an IT security add-on funded from the infrastructure budget", "Misses scope."),
  ("By listing maximum fines only", "Fear alone fades.")],
  rubric=[("Value framing", 2, "Trust, conversion, partnerships", "Partial", "None"),
          ("Risk", 2, "Fines, incidents, reputation", "Partial", "None"),
          ("Measures", 1, "How progress shows", "Brief", "None")],
  strong="Privacy protects trust, which drives sign-ups and partner deals, and it lowers incident and fine risk. I'd report measures like on-time requests and incidents alongside customer trust indicators.",
  weak="We must comply.", k="privacy positioning", d=0.5)
J(5, 2, 'tradeoff_scenario', "Product wants to train AI models on customer support chats. What do you decide? Choose and justify.", [
  ("Allow with a lawful basis, minimisation and safeguards", "Correct."),
  ("Allow it freely, because the chats already belong to the company", "Ignores purpose and rights."),
  ("Ban all AI use of customer data", "Blocks value."),
  ("Allow only if customers never find out", "Unlawful and unethical.")],
  rubric=[("Lawfulness", 2, "Basis, notice, purpose compatibility", "Partial", "None"),
          ("Safeguards", 2, "Redaction, minimisation, access", "Partial", "None"),
          ("Rights", 1, "Objection and deletion handling", "Brief", "None")],
  strong="I'd check purpose compatibility and the lawful basis, update notices, redact personal details before training and offer an opt-out.",
  weak="Yes, use it.", k="ai training data", d=0.6)
J(5, 3, 'case_study', "Some countries require certain data to stay local. How do you design global systems? Choose and justify.", [
  ("Regional data planes with controlled flows", "Correct."),
  ("One global database in the cheapest region", "Breaks localisation."),
  ("Separate companies per country", "Extreme."),
  ("Ignore localisation until fined", "Reckless.")],
  rubric=[("Legal mapping", 2, "Which data must stay where", "Partial", "None"),
          ("Architecture", 2, "Regional storage, aggregated flows", "Partial", "None"),
          ("Cost", 1, "Trade-offs acknowledged", "Brief", "None")],
  strong="Map which data each law localises, keep it in regional stores, and move only permitted data like aggregates across borders.",
  weak="One database.", k="localisation design", d=0.55, fact=True)
J(5, 4, 'tradeoff_scenario', "Privacy and security teams work separately and give conflicting guidance. What model do you set? Choose and justify.", [
  ("Joint governance with shared controls", "Correct."),
  ("Merge them into one team overnight under a single new manager", "Disruptive."),
  ("Let security decide everything", "Misses privacy rights."),
  ("Keep them apart", "Conflicts continue.")],
  rubric=[("Overlap", 2, "Shared controls identified", "Partial", "None"),
          ("Distinct duties", 2, "Rights and purpose are privacy-specific", "Partial", "None"),
          ("Mechanism", 1, "Joint forum, shared register", "Brief", "None")],
  strong="A joint risk register and forum align shared controls while keeping privacy-specific duties with privacy.",
  weak="Merge them.", k="privacy security model", d=0.5)
J(5, 5, 'case_study', "Each team interprets privacy rules differently. What enterprise standard do you set? Choose and justify.", [
  ("Short standards with patterns and tooling", "Correct."),
  ("A 200-page manual", "Unread."),
  ("Case-by-case legal reviews of every project, with no written standards", "Bottleneck."),
  ("No standard", "Inconsistent.")],
  rubric=[("Clarity", 2, "Concise, actionable rules", "Partial", "None"),
          ("Enablement", 2, "Reusable patterns and tools", "Partial", "None"),
          ("Assurance", 1, "Checks and audits", "Brief", "None")],
  strong="Short standards for retention, minimisation and access, backed by patterns and tooling, make the right way the easy way.",
  weak="Write a manual.", k="privacy standards", d=0.5)
S(5, 4, 'strategy_standards', "Where should accountability for privacy sit?", [
  ("Business owners, backed by privacy", "Correct."),
  ("The privacy office alone, as the experts", "Can't own all processing."),
  ("Individual developers who write the code", "Too narrow."),
  ("External lawyers on an annual retainer", "Can't be outsourced.")],
  k="privacy accountability", d=0.35)
S(5, 5, 'strategy_standards', "What should the retention standard require?", [
  ("Periods per data class with automated deletion", "Correct."),
  ("Keep everything as long as storage is cheap", "Over-retention."),
  ("Delete everything after 30 days regardless of business need", "Breaks needs."),
  ("Teams choose freely", "Inconsistent.")],
  k="retention standard", d=0.35)
S(5, 2, 'strategy_standards', "What should the AI data standard require before training on personal data?", [
  ("Privacy review and documented lawful basis", "Correct."),
  ("Nothing beyond the usual engineering approval for the model", "Misses privacy."),
  ("A blanket ban on ever using personal data in any model", "Too rigid."),
  ("Approval only after deployment", "Too late.")],
  k="ai data standard", d=0.4)
M(5, 1, "Which belong in board privacy reporting? Select all that apply.", ok=[
  ("Incidents and regulator contact", "Correct."),
  ("High-risk processing and DPIA status", "Correct."),
  ("Rights request performance", "Correct.")], bad=[
  ("Count of policies written", "Activity."),
  ("Training slide counts", "Activity.")],
  k="board privacy", d=0.4, s=110)
M(5, 3, "Which reduce cross-border privacy risk? Select all that apply.", ok=[
  ("Mapping data flows by country", "Correct."),
  ("Transfer mechanisms and assessments", "Correct."),
  ("Regional processing where required", "Correct.")], bad=[
  ("Assuming the cloud provider handles all compliance", "Shared responsibility."),
  ("Ignoring transfers to support vendors", "Common gap.")],
  k="transfer risk", d=0.45, s=110, fact=True)
