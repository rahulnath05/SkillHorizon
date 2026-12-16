from dsl import L, S, M, R, J
SKILL = 'DMG-029'  # Metadata management

L(1,
  know="Technical, business and operational metadata; data catalogues; business glossaries; data dictionaries; lineage as metadata; tags and classifications; automated harvesting.",
  do="Searches a catalogue, reads dataset descriptions, owners and lineage, and adds simple descriptions with guidance.",
  indep="Uses and enriches an existing catalogue with help.",
  scope="A team's datasets in the catalogue.",
  oos="Harvesting, curation workflows and glossary linking (L2).",
  mistakes=["Treating metadata as only column names", "Confusing glossary and data dictionary", "Writing descriptions that repeat the column name", "Expecting the catalogue to fill itself"],
  subs=[("Types of metadata", "Technical, business, operational."),
        ("Catalogues and glossaries", "Tools and artefacts."),
        ("Classification and tags", "Labelling data."),
        ("Using metadata", "Finding and trusting data.")])

S(1, 1, 'recall', "Which is an example of technical metadata?", [
  ("A column's data type", "Correct: describes structure."),
  ("The business definition of 'active customer' agreed by sales", "Business metadata."),
  ("The name of the person who approves access to HR data", "Ownership/business metadata."),
  ("A complaint from a user that a report looked wrong", "Feedback, not technical metadata.")],
  k="technical metadata", d=0.25, s=35)
S(1, 1, 'recall', "Which is an example of operational metadata?", [
  ("When a table was last loaded", "Correct: describes processing and runs."),
  ("The meaning of 'gross margin' in the finance glossary", "Business metadata."),
  ("The list of columns in the orders table", "Technical metadata."),
  ("The colour scheme of the sales dashboard", "Not metadata about data.")],
  k="operational metadata", d=0.3, s=35)
S(1, 1, 'recall', "What is business metadata?", [
  ("Meaning, ownership and rules in business terms", "Correct."),
  ("Index definitions and partition keys of tables", "Technical."),
  ("CPU usage of the warehouse during loads", "Operational/infrastructure."),
  ("The file format used for exports", "Technical.")],
  k="business metadata", d=0.3, s=35)
S(1, 2, 'recall', "What does a data catalogue mainly do?", [
  ("Helps people find, understand and trust data", "Correct: an inventory with context."),
  ("Stores the actual rows of every dataset in one place", "It stores metadata, not the data."),
  ("Replaces the data warehouse for reporting", "Not a query engine for reports."),
  ("Backs up databases to a second region", "Not a backup tool.")],
  k="catalogue purpose", d=0.25, s=35)
S(1, 2, 'recall', "How does a business glossary differ from a data dictionary?", [
  ("Glossary: business terms; dictionary: fields", "Correct."),
  ("They're the same thing under two names in every tool", "Different scope."),
  ("A glossary lists tables; a dictionary lists people", "Not right."),
  ("A dictionary holds only translations into other languages", "Not in data management.")],
  k="glossary vs dictionary", d=0.35)
S(1, 2, 'recall', "How do modern catalogues usually get technical metadata?", [
  ("Automated scanning of sources", "Correct: connectors harvest schemas and more."),
  ("Staff typing every column name by hand", "Slow and error-prone."),
  ("Users emailing table lists to the vendor", "Not how it works."),
  ("Copying data into the catalogue first", "Metadata is harvested, not data.")],
  k="harvesting", d=0.3, s=35)
S(1, 3, 'recall', "Why tag a column as 'PII'?", [
  ("So policies and users treat it as personal data", "Correct: drives masking, access and handling."),
  ("To make the column load faster in reports", "No performance effect."),
  ("Because every column must have at least one tag", "Not a rule."),
  ("To delete the column automatically", "Tags don't delete.")],
  k="pii tag", d=0.3, s=35)
S(1, 3, 'recall', "What does a 'certified' or 'endorsed' label on a dataset tell users?", [
  ("It has been reviewed as trustworthy", "Correct: an owner vouches for it."),
  ("It's the newest dataset in the catalogue", "Not about age."),
  ("It can't be queried by analysts", "Certification encourages use."),
  ("It was created by the catalogue vendor", "Vendors don't certify your data.")],
  k="certified label", d=0.3, s=35)
S(1, 4, 'recall', "Where in a catalogue do you find who to ask about a dataset?", [
  ("The owner or steward field", "Correct."),
  ("The column data types panel", "Structure, not contacts."),
  ("The query history of the warehouse", "Shows usage, not responsibility."),
  ("The storage size statistic", "Unrelated.")],
  k="find owner", d=0.2, s=30)
S(1, 4, 'recall', "What does lineage in a catalogue show?", [
  ("Where data comes from and goes", "Correct: upstream and downstream flows."),
  ("The career history of the dataset's owner", "Lineage is about data flows."),
  ("The order columns appear in a table", "That's schema."),
  ("The version history of the catalogue software", "Not data lineage.")],
  k="lineage view", d=0.25, s=30)

L(2,
  know="Connector-based harvesting and schedules; curation workflows; writing good descriptions; linking glossary terms to physical assets; classification rules; ownership assignment; usage-based prioritisation.",
  do="Sets up harvesting for sources, curates priority assets, links terms to columns and runs classification.",
  indep="Runs catalogue work for a domain alone.",
  scope="One or two domains in a catalogue.",
  oos="Diagnosing stale, wrong or unused metadata (L3).",
  mistakes=["Curating everything equally", "Descriptions that restate names", "Unlinked glossary terms", "One-off harvests"],
  subs=[("Harvesting", "Scanning sources on schedule."),
        ("Curation", "Descriptions and ownership."),
        ("Glossary linking", "Terms to assets."),
        ("Classification", "Rules and review.")])

S(2, 1, 'apply', "Schemas change weekly in the warehouse. How should harvesting run?", [
  ("On a schedule that matches the change rate", "Correct: e.g. daily scans."),
  ("Once at go-live, then never again unless asked", "Metadata goes stale."),
  ("Only when a user complains", "Reactive."),
  ("Every second, for all sources", "Excessive load.")],
  k="harvest schedule", d=0.3)
S(2, 1, 'apply', "The catalogue scanner needs access to a production database. What access should it have?", [
  ("Read-only metadata access", "Correct: least privilege."),
  ("Database owner rights to see everything", "Far too much."),
  ("A shared admin password from the DBA team", "No accountability."),
  ("Write access in case it needs to fix tags", "Unneeded.")],
  k="scanner access", d=0.35)
S(2, 2, 'apply', "There are 20,000 tables. Which do you curate first?", [
  ("The most used and most critical", "Correct: usage and impact first."),
  ("Alphabetically, starting from tables beginning with A", "Arbitrary."),
  ("The oldest tables first, since they're best known", "Age isn't value."),
  ("All of them at once", "Never finishes.")],
  k="curation priority", d=0.35)
S(2, 2, 'apply', "Which column description is most useful?", [
  ("Order value in INR incl. tax, set at checkout", "Correct: meaning, unit and source."),
  ("order_value: the order value", "Repeats the name."),
  ("Value of the thing, as entered by the system", "Too vague."),
  ("See the spreadsheet on the shared drive", "Unmaintained elsewhere.")],
  k="good description", d=0.35)
S(2, 3, 'apply', "The glossary defines 'Net Revenue'. How do you make it useful to analysts?", [
  ("Link it to the columns that implement it", "Correct: users see the term on assets."),
  ("Print it and pin it in the office", "Not discoverable in tools."),
  ("Keep it only in the glossary module", "Disconnected from data."),
  ("Rename every column to 'Net Revenue'", "Breaks systems.")],
  k="link term asset", d=0.35)
S(2, 3, 'apply', "Two teams submit different definitions for 'Churned customer'. What do you do in the catalogue?", [
  ("Route both to the owner to approve one", "Correct, or approve named variants."),
  ("Publish whichever arrived first", "Arbitrary."),
  ("Publish both under the same name", "Confusing."),
  ("Reject both and keep the term undefined for now", "Leaves no definition.")],
  k="term approval", d=0.4)
S(2, 4, 'apply', "How should you find personal data across 300 databases?", [
  ("Automated classifiers, then steward review", "Correct: scale plus accuracy."),
  ("Ask each team to list PII from memory", "Incomplete."),
  ("Assume only 'customer' tables hold PII", "PII hides elsewhere."),
  ("Search for the word 'personal' in table names", "Misses most cases.")],
  k="classify pii", d=0.4)
S(2, 4, 'apply', "A classifier tags 'zip' columns as PII. Some are product codes. What do you do?", [
  ("Review and correct, then tune the rule", "Correct: false positives erode trust."),
  ("Accept all tags as correct", "Wrong labels persist."),
  ("Turn automatic classification off for good", "Loses coverage."),
  ("Delete the product code columns to remove the noise", "Destroys valid data.")],
  k="tune classifier", d=0.4)
S(2, 2, 'apply', "A curated dataset has no owner. What must happen before you certify it?", [
  ("Assign an accountable owner", "Correct: certification needs someone to vouch."),
  ("Certify it now and find an owner later", "Nobody stands behind it."),
  ("Let the catalogue vendor own it", "External."),
  ("Mark the owner as 'everyone'", "No accountability.")],
  k="owner before certify", d=0.35)
S(2, 1, 'apply', "BI reports and pipelines also need to appear in the catalogue. What do you add?", [
  ("Connectors for BI and pipeline tools", "Correct: enables end-to-end lineage."),
  ("Screenshots of the reports", "Not metadata."),
  ("Manual lists updated yearly", "Stale."),
  ("Nothing; catalogues only cover databases", "They cover more.")],
  k="bi connectors", d=0.35)

L(3,
  know="Stale and broken harvests; incorrect lineage; duplicate assets; orphaned terms; low adoption causes; classification errors; trust signals.",
  do="Diagnoses why catalogue metadata is wrong, stale or unused, and fixes the cause.",
  indep="Owns catalogue health for a domain.",
  scope="A live catalogue.",
  oos="Enterprise metadata strategy (L4-L5).",
  mistakes=["Fixing symptoms by hand repeatedly", "Ignoring failed scans", "Measuring entries not usage", "Duplicate assets across environments"],
  subs=[("Freshness and accuracy", "Stale and wrong metadata."),
        ("Lineage problems", "Gaps and errors."),
        ("Adoption", "Why people don't use it."),
        ("Classification issues", "Wrong labels.")])

S(3, 1, 'analyse_debug', "Users say the catalogue lists tables dropped months ago. What do you check first?", [
  ("Whether scans run and remove deleted assets", "Correct: failed scans or no deletion sync."),
  ("Whether users cleared their browser cache", "Not the cause."),
  ("Whether the tables were really dropped", "Worth a glance, but scan health is the usual cause."),
  ("Whether the glossary has enough terms", "Unrelated.")],
  k="stale assets", d=0.35)
S(3, 1, 'analyse_debug', "Each table appears three times: dev, test and prod copies with the same names. Users pick the wrong one. What fixes it?", [
  ("Scope or label by environment", "Correct."),
  ("Delete the dev and test databases to remove duplicates", "Teams need them."),
  ("Rename every production table with a prod_ prefix", "Breaks systems."),
  ("Tell users to check row counts and guess which is prod", "Error-prone guesswork.")],
  k="env duplicates", d=0.4)
S(3, 2, 'analyse_debug', "Lineage stops at the warehouse; dashboards show no upstream. Why?", [
  ("The BI tool isn't scanned or linked", "Correct: add the connector."),
  ("Dashboards have no data sources", "They do."),
  ("Lineage only works for CSV files, not dashboards", "Lineage spans many asset types."),
  ("The warehouse hides downstream lineage on purpose", "It doesn't; the BI side isn't scanned.")],
  k="lineage gap bi", d=0.4)
S(3, 2, 'analyse_debug', "Lineage shows no link for tables built by a Python script that uses dynamic SQL strings. Why?", [
  ("Parsers can't infer lineage from dynamic code", "Correct: emit lineage events, e.g. OpenLineage."),
  ("Python can't write to databases", "It can."),
  ("Lineage needs the tables exported to CSV first", "Exports don't create lineage."),
  ("The tables are too new", "Age isn't the issue.")],
  k="dynamic sql lineage", d=0.55)
S(3, 3, 'analyse_debug', "Two years in, few people use the catalogue. Searches return thousands of undocumented assets. What is the main problem?", [
  ("Low curation of high-value assets", "Correct: users find noise, not answers."),
  ("The catalogue needs a new logo", "Cosmetic."),
  ("Users dislike search boxes", "Not the cause."),
  ("Too few assets were harvested", "Too many uncurated, not too few.")],
  k="low adoption noise", d=0.45)
S(3, 3, 'analyse_debug', "Analysts ask colleagues on chat instead of using the catalogue. What would most likely change that?", [
  ("Put catalogue context inside their tools", "Correct: e.g. in the SQL editor and BI tool."),
  ("Block the chat channel", "Hostile and ineffective."),
  ("Make catalogue use mandatory by policy only", "Weak alone."),
  ("Add more fields to every asset", "More work, not more use.")],
  k="meet users in tools", d=0.45)
S(3, 4, 'analyse_debug', "Many numeric 'id' columns are tagged as phone numbers. What happened?", [
  ("A pattern-only rule matched digit strings", "Correct: add context and review."),
  ("The IDs really are phone numbers", "Unlikely."),
  ("Tags are assigned at random by the scanner", "They follow rules."),
  ("Phone numbers must be stored as text", "Not the cause.")],
  k="false positive pattern", d=0.45)
S(3, 4, 'analyse_debug', "A new column with customer emails went untagged for months. Classification only runs on newly scanned tables. Why missed?", [
  ("Old tables weren't reclassified", "Correct: classify on schema change."),
  ("Emails can't be classified", "They can."),
  ("The column was too small for the classifier to sample", "Size doesn't matter."),
  ("The catalogue was offline for several months", "No evidence.")],
  k="incremental classification", d=0.5)
S(3, 1, 'analyse_debug', "Descriptions written last year are now wrong because pipelines changed. How do you stop this repeating?", [
  ("Keep descriptions in code, synced to the catalogue", "Correct: e.g. dbt docs, reviewed in PRs."),
  ("Rewrite all descriptions yearly by hand", "Drifts again."),
  ("Remove descriptions so they can never be wrong", "Loses context."),
  ("Lock the catalogue so nothing changes", "Data still changes.")],
  k="docs as code", d=0.5)
S(3, 3, 'analyse_debug', "Users don't trust certified badges because some certified datasets were wrong. What is the likely gap?", [
  ("Certification has no criteria or re-review", "Correct."),
  ("The badges use a colour users don't notice", "Cosmetic."),
  ("Too few datasets are certified", "Not the trust issue."),
  ("Users can't see badges in search results", "They can.")],
  k="certification criteria", d=0.45)

L(4,
  know="Catalogue architecture choices; active metadata; open standards (e.g. OpenLineage); metadata-driven automation; operating models for curation; measuring value.",
  do="Designs metadata management for a large area, chooses approaches and reviews others' plans.",
  indep="Leads metadata management for a business unit.",
  scope="Large estates with many platforms.",
  oos="Enterprise strategy (L5).",
  mistakes=["Passive catalogues nobody updates", "Closed lineage formats", "No curation ownership", "Value measured by asset counts"],
  subs=[("Architecture", "Tools and integration."),
        ("Plan review", "Spotting flaws."),
        ("Automation", "Active metadata."),
        ("Operating model and value", "Ownership and measures.")])

S(4, 1, 'tradeoff_scenario', "Your platforms each have a built-in catalogue. Use them separately, or add an enterprise catalogue?", [
  ("An enterprise layer over them", "Correct: one search, native controls kept."),
  ("Separate catalogues with no link", "Users search many places."),
  ("Replace every platform catalogue", "Loses native features."),
  ("No catalogue at all", "Nothing to find data with.")],
  k="federated catalogue", d=0.5)
S(4, 1, 'tradeoff_scenario', "Lineage must cover in-house pipelines in Spark, Airflow and dbt. Proprietary parsers, or an open lineage standard?", [
  ("Open standard events where supported", "Correct: e.g. OpenLineage; portable across tools."),
  ("Hand-drawn lineage diagrams", "Stale."),
  ("One vendor's closed agent only", "Lock-in and gaps."),
  ("Skip lineage for in-house code and cover vendors only", "Biggest gaps remain.")],
  k="open lineage", d=0.55, fact=True)
S(4, 3, 'tradeoff_scenario', "Should classification tags automatically apply masking policies?", [
  ("Yes for high-confidence tags, with review", "Correct: active metadata with safeguards."),
  ("No, tags should never drive controls", "Loses scale."),
  ("Yes, for every tag including low-confidence ones", "False positives break users."),
  ("Only after a breach", "Reactive.")],
  k="tag driven policy", d=0.5)
S(4, 2, 'spot_the_flaw', "Review this catalogue rollout plan. What is the main flaw?", [
  ("No owners or priority assets for curation", "Correct: harvest-only catalogues fill with noise."),
  ("Scanning databases is not allowed", "It is."),
  ("Six months is too short to scan", "Scanning is quick."),
  ("Search shouldn't be enabled", "Search is core.")],
  k="no curation flaw", d=0.4,
  code="Phase 1: connect all 300 sources and scan\nPhase 2: enable search for all staff\nPhase 3: measure number of assets catalogued\n(no named curators, no priority list)", lang="text")
S(4, 2, 'spot_the_flaw', "Review this KPI set for the metadata programme. What is the flaw?", [
  ("All activity counts, no user outcomes", "Correct: add search success, time-to-data, trust."),
  ("Asset counts can't be reported to leadership", "They can, but they don't show value."),
  ("There are too few KPIs", "Quantity isn't the issue."),
  ("KPIs should be kept within the catalogue team", "Transparency helps adoption.")],
  k="activity kpis flaw", d=0.4,
  code="KPIs: assets catalogued, terms created, scans run per week, tags applied", lang="text")
R(4, 4, "Order the steps to stand up curation for a new domain.", [
  ("Name curators and owners", "People first."),
  ("Pick the top used and critical assets", "Focus."),
  ("Document, link terms and certify them", "Curate."),
  ("Track usage and expand", "Improve.")],
  k="curation steps", d=0.35)
R(4, 3, "Order this active-metadata flow from detection to action.", [
  ("Schema change detected by a scan", "Event."),
  ("Classifier re-evaluates new columns", "Analysis."),
  ("Policy applied to tagged columns", "Action."),
  ("Steward notified to confirm", "Human check.")],
  k="active metadata flow", d=0.45)
M(4, 3, "Which are uses of active metadata? Select all that apply.", ok=[
  ("Alerting owners when upstream schemas change", "Correct."),
  ("Applying masking from classification tags", "Correct."),
  ("Flagging unused assets for archiving", "Correct.")], bad=[
  ("Printing the catalogue as a PDF yearly", "Passive."),
  ("Storing metadata only in spreadsheets", "Passive and manual.")],
  k="active metadata uses", d=0.45, s=100)
M(4, 4, "Which show a catalogue delivers value? Select all that apply.", ok=[
  ("Shorter time to find trusted data", "Correct."),
  ("Fewer duplicate datasets created", "Correct."),
  ("Rising use of certified assets", "Correct.")], bad=[
  ("More assets scanned", "Activity."),
  ("More tags in total", "Activity.")],
  k="catalogue value", d=0.4, s=100)
M(4, 1, "Which should a catalogue integrate with? Select all that apply.", ok=[
  ("Data platforms and warehouses", "Correct."),
  ("BI and pipeline tools", "Correct."),
  ("Access and policy systems", "Correct.")], bad=[
  ("Office printers", "Irrelevant."),
  ("Personal email accounts", "Inappropriate.")],
  k="catalogue integration", d=0.35, s=100)

L(5,
  know="Metadata as a strategic asset; metadata for AI; vendor strategy; enterprise operating models; standards; funding.",
  do="Sets enterprise metadata strategy and standards and justifies them to leadership.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise metadata.",
  oos="Domain curation (L2-L4).",
  mistakes=["Catalogue as a one-off project", "Ignoring AI's metadata needs", "Tool sprawl", "No standards"],
  subs=[("Strategy", "Why and what."),
        ("AI and metadata", "Metadata for AI."),
        ("Vendor strategy", "Tool choices."),
        ("Operating model", "Who does what."),
        ("Standards", "Enterprise rules.")])

J(5, 1, 'case_study', "Leadership asks why they should keep funding the catalogue after year one. What do you argue? Choose and justify.", [
  ("Tie it to measured outcomes and AI readiness", "Correct: value, not activity."),
  ("Explain how many assets were scanned", "Activity doesn't convince."),
  ("Say catalogues are industry standard", "Weak argument."),
  ("Threaten that data will become unusable", "Exaggeration.")],
  rubric=[("Outcomes", 2, "Time saved, duplicates avoided, compliance", "Partial", "None"),
          ("Future value", 2, "AI and automation depend on metadata", "Partial", "None"),
          ("Evidence", 1, "Data behind the claims", "Brief", "None")],
  strong="I'd show time-to-data falling, duplicate datasets avoided and audit requests answered from the catalogue. Next year's case is AI: models and agents need trustworthy, described data.",
  weak="It's best practice.", k="catalogue funding", d=0.5)
J(5, 2, 'tradeoff_scenario', "AI teams want agents to use enterprise data. What metadata do you require first? Choose and justify.", [
  ("Ownership, classification, lineage, meaning", "Correct: agents need meaning and permission signals."),
  ("Only table and column names", "Too little context."),
  ("Nothing; models figure it out", "Risky."),
  ("Full copies of data in prompts", "Unsafe.")],
  rubric=[("Safety", 2, "Classification and access drive what AI may use", "Partial", "None"),
          ("Quality", 2, "Definitions and lineage reduce wrong answers", "Partial", "None"),
          ("Prioritisation", 1, "Start with high-value domains", "Brief", "None")],
  strong="Agents need to know what data means, who owns it and whether they may use it. Classification and access metadata gate use; definitions and lineage cut wrong answers.",
  weak="Names are enough.", k="metadata for ai", d=0.55)
J(5, 3, 'case_study', "Three business units bought three different catalogues. What do you decide? Choose and justify.", [
  ("Converge on one with a migration plan", "Correct: one search and governance, phased."),
  ("Keep all three indefinitely and link them by hand", "Fragmented."),
  ("Buy a fourth to sit on top", "More sprawl."),
  ("Drop catalogues entirely", "Loses value.")],
  rubric=[("Rationale", 2, "Cost and fragmentation", "Partial", "None"),
          ("Selection", 2, "Criteria-based choice", "Partial", "None"),
          ("Migration", 1, "Phasing and curation carry-over", "Brief", "None")],
  strong="Three catalogues means three searches and three sets of curation. I'd pick one on agreed criteria, migrate curated content, and retire the others in a set window.",
  weak="Keep them.", k="catalogue consolidation", d=0.5)
J(5, 4, 'tradeoff_scenario', "Who should create and maintain metadata at enterprise scale? Choose and justify.", [
  ("Domains curate; central team runs platform", "Correct: knowledge where it sits."),
  ("A central team writes all metadata", "Bottleneck."),
  ("Nobody; automation does everything", "Business meaning needs people."),
  ("Vendors write it", "They don't know your business.")],
  rubric=[("Division of work", 2, "Automation plus domain curation", "Partial", "None"),
          ("Accountability", 2, "Named curators and owners", "Partial", "None"),
          ("Sustainability", 1, "Docs-as-code, incentives", "Brief", "None")],
  strong="Automation harvests technical metadata; domains own meaning, with curators named in each team.",
  weak="Central team.", k="metadata ownership", d=0.5)
J(5, 5, 'case_study', "Metadata formats and naming differ across tools. What standards do you set? Choose and justify.", [
  ("Required fields, naming, open formats", "Correct."),
  ("Whatever defaults each tool ships with", "Inconsistent."),
  ("Free-text fields everywhere for flexibility", "Unsearchable."),
  ("One vendor's proprietary format", "Lock-in.")],
  rubric=[("Consistency", 2, "Required fields and naming", "Partial", "None"),
          ("Interoperability", 2, "Open standards", "Partial", "None"),
          ("Enforcement", 1, "Checks in pipelines", "Brief", "None")],
  strong="A minimum metadata standard (owner, description, classification, refresh) applies to every published asset, exchanged through open formats.",
  weak="Use defaults.", k="metadata standards", d=0.5)
S(5, 5, 'strategy_standards', "What minimum metadata should every published dataset have?", [
  ("Owner, description, classification, refresh", "Correct."),
  ("Only a name and the date it was created", "Not enough."),
  ("The author's favourite colour", "Irrelevant."),
  ("Nothing; metadata is optional", "Unusable data.")],
  k="minimum metadata", d=0.3)
S(5, 3, 'strategy_standards', "What should the metadata tool strategy prioritise?", [
  ("Interoperability and adoption", "Correct."),
  ("Most features at any cost", "Unused features."),
  ("A separate tool per team", "Sprawl."),
  ("The lowest licence price, whatever the fit", "May not fit.")],
  k="tool strategy", d=0.35)
S(5, 4, 'strategy_standards', "How should curation effort be rewarded?", [
  ("In role objectives and recognition", "Correct: makes it part of the job."),
  ("Not at all; it should stay volunteer work", "Fades."),
  ("Only by penalties for gaps", "Fear-based."),
  ("By number of tags applied", "Encourages noise.")],
  k="curation incentives", d=0.4)
M(5, 1, "Which belong in an enterprise metadata strategy? Select all that apply.", ok=[
  ("Target outcomes and measures", "Correct."),
  ("Operating model and roles", "Correct."),
  ("Integration and standards", "Correct.")], bad=[
  ("A single big-bang scan as the end goal", "Not a strategy."),
  ("Vendor logos", "Irrelevant.")],
  k="metadata strategy", d=0.4, s=110)
M(5, 2, "Which metadata helps AI use data safely? Select all that apply.", ok=[
  ("Classification and sensitivity", "Correct."),
  ("Definitions of business terms", "Correct."),
  ("Lineage to source systems", "Correct.")], bad=[
  ("File sizes only", "Too little."),
  ("Colour of dashboards", "Irrelevant.")],
  k="ai metadata", d=0.4, s=110)
