from dsl import L, S, M, R, J
SKILL = 'ANL-015'  # Power BI Desktop

L(1,
  know="Power BI Desktop views (Report, Table/Data, Model); getting data; fields pane; basic visuals; filters pane levels; slicers; saving .pbix and publishing to the service.",
  do="Connects to a simple source, builds a basic report page with visuals, slicers and filters, and publishes it.",
  indep="Builds simple reports with guidance.",
  scope="Single-page reports on clean data.",
  oos="Interactions, drill-through, bookmarks and performance tuning (L2+).",
  mistakes=["Confusing the Report and Model views", "Using a slicer when a page filter is meant to be fixed", "Summing ID columns by default", "Saving locally and assuming colleagues can see it"],
  subs=[("Interface and views", "Where things live in Desktop."),
        ("Getting data", "Connectors and loading."),
        ("Visuals and fields", "Building visuals."),
        ("Filters and slicers", "Filtering the report."),
        ("Saving and publishing", "Sharing work.")])

S(1, 1, 'recall', "In Power BI Desktop, which view shows tables and the relationships between them as a diagram?", [
  ("Model view", "Correct."),
  ("Report view", "That's the canvas for visuals."),
  ("Table view, which shows the rows of one table in a grid", "Shows data, not relationships."),
  ("The DAX query view, used to write and run queries", "For queries, not diagrams.")],
  k="model view", d=0.2, s=35)
S(1, 1, 'recall', "What file extension does a Power BI Desktop report usually use?", [
  (".pbix", "Correct (.pbip is the project format)."),
  (".xlsx", "That's Excel."),
  (".pbids, which is the main report file containing visuals", ".pbids is a data source connection file."),
  (".csv files exported from each page", "Not a report format.")],
  k="pbix", d=0.25, s=35, fact=True)
S(1, 2, 'recall', "You click Get data > Excel workbook and choose sheets. What lets you clean the data before loading?", [
  ("Transform Data (Power Query)", "Correct."),
  ("Load", "Loads without shaping."),
  ("The Format pane on the report canvas, used for styling visuals", "Formats visuals, not data."),
  ("The Performance analyzer", "Measures visual timing.")],
  k="transform data", d=0.25, s=35)
S(1, 3, 'recall', "You drag 'CustomerID' into a card and it shows a large total. Why?", [
  ("Numeric columns default to Sum", "Correct: set it to Don't summarize or Count."),
  ("Power BI cannot count text or ID columns in a card visual", "It can."),
  ("The card visual always adds up every column it receives", "It uses the field's default summarisation."),
  ("The data is corrupt", "It's summarisation.")],
  k="default summarise", d=0.35)
S(1, 3, 'recall', "Which visual best shows sales trend by month?", [
  ("Line chart", "Correct."),
  ("Pie chart", "Shows parts of a whole."),
  ("A card, which displays one single number for the whole selection", "No trend."),
  ("A map visual plotting sales by store location", "Geography, not time.")],
  k="line for trend", d=0.2, s=35)
S(1, 4, 'recall', "Which filter level applies to every page in the report?", [
  ("Filters on all pages", "Correct."),
  ("Filters on this visual", "One visual only."),
  ("Filters on this page, set in the pane for the current page only", "One page only."),
  ("A slicer placed on the first page of the report", "Affects its page unless synced.")],
  k="report filter", d=0.3, s=35)
S(1, 4, 'recall', "What is a slicer?", [
  ("An on-canvas filter users click", "Correct."),
  ("A tool that splits a table into two", "Not in Power BI."),
  ("A hidden filter only report authors can change in the Filters pane", "That describes locked filters."),
  ("A chart type for slices of a pie", "That's a pie chart.")],
  k="slicer", d=0.2, s=35)
S(1, 4, 'recall', "Clicking a bar in one chart filters other visuals on the page. What is this called?", [
  ("Cross-filtering", "Correct: part of visual interactions."),
  ("Drill-through", "Navigates to another page."),
  ("Row-level security applied by the data model to each viewer", "Security, not interaction."),
  ("Scheduled refresh", "Data updates.")],
  k="cross filter", d=0.3, s=35)
S(1, 5, 'recall', "You saved a .pbix on your laptop. How do colleagues view it in a browser?", [
  ("Publish to a workspace", "Correct."),
  ("They open the same path on their own laptops", "The file isn't there."),
  ("Email them the link to your C: drive folder where the file lives", "Not accessible."),
  ("Print to PDF", "Static, not the report.")],
  k="publish", d=0.25, s=35)
S(1, 5, 'recall', "After publishing, the report shows old data next week. What keeps it current?", [
  ("Scheduled refresh in the service", "Correct (a gateway for on-premises sources)."),
  ("Reopening Desktop every morning on your laptop and clicking Refresh", "Manual and needs republishing."),
  ("Renaming the report", "No effect."),
  ("Adding a slicer", "No effect on data.")],
  k="scheduled refresh", d=0.35)

L(2,
  know="Visual interactions; drill-down and drill-through; tooltips; bookmarks and buttons; conditional formatting; hierarchies; sync slicers; themes; basic relationships; field parameters.",
  do="Builds multi-page interactive reports with navigation, drill-through and formatting.",
  indep="Builds reports independently from a defined model.",
  scope="Departmental reports.",
  oos="Diagnosing performance and wrong numbers (L3).",
  mistakes=["Leaving default interactions that confuse users", "Drill-through without passing the field", "Too many visuals per page", "Hard-coded colours instead of a theme"],
  subs=[("Interactions and navigation", "Interactions, bookmarks, buttons."),
        ("Drill and hierarchies", "Drill-down and drill-through."),
        ("Formatting", "Conditional formatting and themes."),
        ("Slicers and parameters", "Sync slicers and field parameters."),
        ("Relationships", "Basic model relationships.")])

S(2, 1, 'apply', "A KPI card shouldn't change when users click the region bar chart. What do you do?", [
  ("Set its interaction to None", "Correct: Format > Edit interactions."),
  ("Delete the bar chart", "Loses the chart."),
  ("Move the card to another page so the chart cannot reach it", "Avoids the feature."),
  ("Put the card in a bookmark that locks every visual on the page", "Bookmarks don't stop interactions.")],
  k="edit interactions", d=0.35)
S(2, 2, 'apply', "Managers want to right-click a customer and open a detail page for that customer. What do you build?", [
  ("A drill-through page", "Correct: add Customer to its drill-through well."),
  ("A tooltip", "Shows on hover, not navigation."),
  ("A second report file with every customer on its own page", "Unmaintainable."),
  ("A bookmark for each customer, linked to a button", "Doesn't scale.")],
  k="drill through", d=0.35)
S(2, 2, 'apply', "A chart has Year > Quarter > Month. Users want to expand levels in place. What enables this?", [
  ("A hierarchy with drill-down", "Correct."),
  ("Three separate charts placed side by side", "Clutters."),
  ("A drill-through page for every year in the data", "Navigation, not expansion."),
  ("Sync slicers", "Unrelated.")],
  k="drill down", d=0.3, s=35)
S(2, 1, 'apply', "Users want buttons to switch between a chart view and a table view on one page. What do you use?", [
  ("Bookmarks with the Selection pane", "Correct."),
  ("Two separate reports", "Overkill."),
  ("A slicer with the values Chart and Table placed above them", "Slicers filter data, not visibility."),
  ("Drill-through", "Navigates pages.")],
  k="bookmark toggle", d=0.4)
S(2, 3, 'apply', "You want table cells red when margin is below 10%. What feature do you use?", [
  ("Conditional formatting rules", "Correct."),
  ("A theme", "Sets defaults, not rules."),
  ("Manually colouring each cell in the Format pane one by one", "Not possible per cell."),
  ("A tooltip", "Shows on hover.")],
  k="conditional formatting", d=0.25, s=35)
S(2, 3, 'apply', "The company wants brand colours on every report. What is the maintainable way?", [
  ("A JSON report theme", "Correct."),
  ("Recolour each visual by hand in every report you build", "Inconsistent."),
  ("Ask users to change their browser colours", "Not possible."),
  ("Use only black and white", "Ignores the brand.")],
  k="theme", d=0.25, s=35)
S(2, 4, 'apply', "A Region slicer should apply on all five pages. What do you set?", [
  ("Sync slicers", "Correct: View > Sync slicers."),
  ("A copy of the slicer on each page with no syncing", "Each filters separately."),
  ("Five reports", "Overkill."),
  ("A tooltip page", "Unrelated.")],
  k="sync slicers", d=0.3, s=35)
S(2, 4, 'apply', "Users want to choose whether a chart's axis shows Product, Region or Channel. What fits?", [
  ("A field parameter", "Correct."),
  ("Three copies of the chart with bookmarks for every combination", "Heavier to maintain."),
  ("A calculated column combining all three", "Doesn't switch axes."),
  ("Drill-down", "Fixed hierarchy.")],
  k="field parameter", d=0.4)
S(2, 5, 'apply', "Sales has ProductKey and Product has ProductKey. Filtering Product doesn't filter Sales. What's missing?", [
  ("A relationship on ProductKey", "Correct: one Product to many Sales."),
  ("A second Sales table", "Unnecessary."),
  ("A slicer on ProductKey placed on every report page", "Still needs a relationship."),
  ("A theme", "Unrelated.")],
  k="relationship", d=0.3, s=35)
S(2, 2, 'apply', "Users want to hover over a bar and see a small chart of that product's monthly trend. What do you build?", [
  ("A report page tooltip", "Correct."),
  ("A drill-through page", "Needs a click."),
  ("A bookmark that appears when users hover over any bar in the chart", "Bookmarks don't trigger on hover."),
  ("A second chart under it", "Clutters.")],
  k="page tooltip", d=0.35)

L(3,
  know="Performance analyzer; wrong totals and blanks; relationship issues; data type and sort-by problems; refresh failures; query folding basics; cardinality.",
  do="Diagnoses slow, wrong or broken reports and fixes the causes.",
  indep="Troubleshoots reports independently.",
  scope="Reports with several sources and pages.",
  oos="Report estate strategy (L4-L5).",
  mistakes=["Blaming the service before checking the model", "Fixing sort with labels like '01-Jan'", "Ignoring gateway credentials"],
  subs=[("Performance", "Slow pages and visuals."),
        ("Wrong numbers", "Totals, blanks and relationships."),
        ("Sorting and types", "Data type issues."),
        ("Refresh failures", "Gateways and credentials.")])

S(3, 1, 'analyse_debug', "A page takes 20 seconds to load. Which Desktop tool shows which visual is slow?", [
  ("Performance analyzer", "Correct: shows DAX query and render time per visual."),
  ("The Selection pane", "Controls visibility."),
  ("The Model view diagram showing every relationship in the model", "Shows structure, not timing."),
  ("Bookmarks", "Unrelated.")],
  k="performance analyzer", d=0.35, s=35)
S(3, 1, 'analyse_debug', "A page has 35 visuals, each a separate card. Load is slow. What is a good fix?", [
  ("Fewer visuals; combine cards", "Correct: each visual sends queries."),
  ("A faster laptop", "Doesn't help viewers."),
  ("Add more slicers so users filter the data down before cards load", "Adds more queries."),
  ("Change the theme", "Cosmetic.")],
  k="too many visuals", d=0.35)
S(3, 3, 'analyse_debug', "Month names sort April, August, December... What fixes it?", [
  ("Sort by a month number column", "Correct: Sort by column."),
  ("Rename months as 01-Jan, 02-Feb and so on", "Hacky labels."),
  ("Use a pie chart", "Doesn't sort months."),
  ("Delete April and August from the data to fix the order", "Loses data.")],
  k="sort by column", d=0.3)
S(3, 3, 'analyse_debug', "A numeric column imported as text, so it can't be summed. Where is the right fix?", [
  ("Change type in Power Query", "Correct."),
  ("Wrap it in a theme", "Unrelated."),
  ("Type the totals manually into a text box on the page", "Static and wrong later."),
  ("Use a card visual instead of a table to force numbers", "Doesn't change type.")],
  k="data type fix", d=0.3, s=35)
S(3, 2, 'analyse_debug', "A table visual shows a '(Blank)' product with sales. What does it usually mean?", [
  ("Sales keys missing from Product", "Correct: orphan keys."),
  ("Power BI adds a blank row to every table for decoration", "Only for unmatched keys."),
  ("The slicer is broken", "Unrelated."),
  ("Sales are negative", "Unrelated.")],
  k="blank member", d=0.4)
S(3, 2, 'analyse_debug', "Filtering by Store changes nothing in a Sales chart, though both tables are related. Model view shows the relationship as a dotted line. Why?", [
  ("The relationship is inactive", "Correct: activate it or use USERELATIONSHIP."),
  ("Dotted lines mean bidirectional filtering is switched on everywhere", "Not what dotted means."),
  ("The Store table has too many columns", "Irrelevant."),
  ("Slicers can't filter charts", "They can.")],
  k="inactive relationship", d=0.4)
S(3, 4, 'analyse_debug', "Refresh in the service fails for an on-premises SQL source but works in Desktop. What is likely?", [
  ("Gateway missing or misconfigured", "Correct."),
  ("The report theme is incompatible with the online service", "Unrelated."),
  ("Desktop is out of date", "Desktop isn't used for service refresh."),
  ("Too many pages", "Unrelated.")],
  k="gateway", d=0.4, s=35)
S(3, 4, 'analyse_debug', "A scheduled refresh started failing after the source owner's password changed. What fixes it?", [
  ("Update data source credentials", "Correct, ideally to a service account."),
  ("Republish the report under a new name and delete the old one", "Credentials still stale."),
  ("Change visuals", "Unrelated."),
  ("Disable refresh", "Stale data.")],
  k="stale credentials", d=0.3)
S(3, 2, 'analyse_debug', "Total sales in a matrix are double the source total. Product and Sales are joined many-to-many on ProductName. What's the likely cause?", [
  ("Duplicate product names multiply rows", "Correct: join on a unique key."),
  ("Matrix visuals always double totals by design", "They don't."),
  ("The theme", "Cosmetic."),
  ("The data refreshed twice in one day", "Doesn't double values.")],
  k="many to many duplicate", d=0.5)
S(3, 1, 'analyse_debug', "A model is 2 GB. A DateTime column with seconds has millions of unique values. What helps size most?", [
  ("Split into Date and Time, or round", "Correct: lowers cardinality."),
  ("Add a hierarchy on the column so it compresses better automatically", "Doesn't reduce cardinality."),
  ("Hide the column", "Still stored."),
  ("Rename it", "No effect.")],
  k="cardinality", d=0.5)

L(4,
  know="Report design standards; Import vs DirectQuery vs composite; shared semantic models and thin reports; deployment and workspaces; .pbip with source control; accessibility.",
  do="Designs report solutions for a business area and reviews others' reports.",
  indep="Leads BI delivery for a business area.",
  scope="Multiple reports sharing data.",
  oos="Enterprise BI strategy (L5).",
  mistakes=["Every report with its own copy of the model", "DirectQuery by default", "No source control", "Ignoring accessibility"],
  subs=[("Storage modes", "Import, DirectQuery and composite."),
        ("Report architecture", "Shared models and thin reports."),
        ("Lifecycle", "Workspaces, deployment and source control."),
        ("Design review", "Usability and accessibility.")])

S(4, 1, 'tradeoff_scenario', "A 50-million-row sales table changes hourly; users want fast visuals and near-real-time totals. Which storage approach?", [
  ("Composite: Import plus DirectQuery", "Correct: or incremental refresh with aggregations."),
  ("DirectQuery for everything, so every visual always hits the source live", "Often slow."),
  ("Import everything once a day", "Not near real time."),
  ("Export to Excel hourly", "Not a BI design.")],
  k="storage mode", d=0.55)
S(4, 2, 'tradeoff_scenario', "Ten reports each import the same sales data separately. Keep or change?", [
  ("Use one shared model with thin reports", "Correct."),
  ("Keep the ten copies so each team stays fully independent of others", "Duplicates refresh and logic."),
  ("Merge all ten reports into one huge report", "Unusable."),
  ("Delete nine", "Loses reports.")],
  k="thin reports", d=0.45)
S(4, 3, 'tradeoff_scenario', "Developers edit the production report directly in the service. Change how?", [
  ("Dev/test/prod workspaces with a pipeline", "Correct: plus .pbip in Git."),
  ("Keep editing production but tell users to expect changes during the day", "Risky."),
  ("Lock everyone out", "Stops delivery."),
  ("Email .pbix files around", "No versioning.")],
  k="deployment", d=0.45)
S(4, 4, 'spot_the_flaw', "Review this report page design. What is the main flaw?", [
  ("Too cluttered; meaning relies on colour alone", "Correct."),
  ("Line charts should never be used for monthly trends on any report", "They're right for trends."),
  ("Slicers belong on a separate page only", "Not a rule."),
  ("The title is too short", "Minor.")],
  k="page design flaw", d=0.45,
  code="Page: Sales Overview\n- 6 slicers, 14 cards, 5 charts\n- Red/green only to show good vs bad, no labels\n- Default visual titles ('Sum of Amount by Month')", lang="text")
S(4, 4, 'spot_the_flaw', "Review this plan for a report used by 2,000 staff. What is missing?", [
  ("Testing, ownership and a refresh SLA", "Correct."),
  ("A pie chart on every page", "Not needed."),
  ("More colours in the theme so each page stands out from the others", "Cosmetic."),
  ("Nothing; the plan is complete", "Key items missing.")],
  k="rollout plan flaw", d=0.4,
  code="Plan: build in Desktop on my laptop, publish to My workspace, share link with all staff", lang="text")
R(4, 3, "Order the lifecycle for a governed report change.", [
  ("Develop in the dev workspace", "Build."),
  ("Validate in test with users", "Check."),
  ("Deploy to production", "Release."),
  ("Monitor usage and feedback", "Improve.")],
  k="release order", d=0.35)
R(4, 1, "Order these by typical query speed for interactive visuals, fastest first.", [
  ("Import", "In-memory."),
  ("Composite with aggregations hit", "Mostly in-memory."),
  ("DirectQuery to a tuned warehouse", "Remote."),
  ("DirectQuery to a busy operational database", "Slowest.")],
  k="speed order", d=0.5)
M(4, 4, "Which improve report accessibility? Select all that apply.", ok=[
  ("Alt text on visuals", "Correct."),
  ("Sufficient colour contrast", "Correct."),
  ("A logical tab order", "Correct.")], bad=[
  ("Colour as the only signal", "Excludes colour-blind users."),
  ("Tiny fonts to fit more visuals", "Harder to read.")],
  k="accessibility", d=0.4, s=100)
M(4, 2, "Which are benefits of a shared semantic model with thin reports? Select all that apply.", ok=[
  ("One place for measures", "Correct."),
  ("Single refresh", "Correct.")], bad=[
  ("Each report can redefine Revenue freely", "That's the problem avoided."),
  ("No need for any model design", "Still needs design."),
  ("Removes the need for security", "Still needed.")],
  k="shared model benefits", d=0.4, s=100)
M(4, 3, "Which practices support source control for Power BI? Select all that apply.", ok=[
  ("Save as a Power BI Project (.pbip)", "Correct."),
  ("Commit to Git with reviews", "Correct."),
  ("Deployment pipelines", "Correct.")], bad=[
  ("Emailing .pbix versions", "No history."),
  ("Editing only in production", "No control.")],
  k="source control", d=0.45, s=100, fact=True)

L(5,
  know="BI strategy; self-service vs managed BI; governance and certification; adoption; licensing and capacity; BI centre of excellence.",
  do="Sets the organisation's Power BI strategy and operating model.",
  indep="Sets direction for BI across the enterprise.",
  scope="Enterprise BI estate.",
  oos="Report building (L1-L3).",
  mistakes=["Uncontrolled report sprawl", "Locking down so users go back to Excel", "Ignoring capacity cost"],
  subs=[("Self-service model", "Balancing freedom and control."),
        ("Governance", "Certification and endorsement."),
        ("Adoption", "Training and community."),
        ("Capacity and cost", "Licensing and capacity."),
        ("Standards", "Enterprise rules.")])

J(5, 1, 'case_study', "There are 4,000 reports, many duplicated. How do you restore order? Choose and justify.", [
  ("Certify core models; retire unused reports", "Correct."),
  ("Delete all reports and start again from scratch", "Destroys value."),
  ("Leave it alone", "Sprawl grows."),
  ("Ban self-service", "Drives shadow BI.")],
  rubric=[("Usage analysis", 2, "Find duplicates and unused reports", "Partial", "None"),
          ("Certification", 2, "Endorse trusted models", "Partial", "None"),
          ("Ongoing", 1, "Rules to prevent regrowth", "Brief", "None")],
  strong="Use activity data to retire unused reports, certify shared models, and steer new reports to them.",
  weak="Delete them.", k="report sprawl", d=0.55)
J(5, 1, 'tradeoff_scenario', "Business users want full self-service; IT wants control. What model? Choose and justify.", [
  ("Managed self-service on certified models", "Correct."),
  ("Full freedom for everyone with any data", "Inconsistent numbers."),
  ("IT builds every report", "Bottleneck."),
  ("Excel only", "Step backwards.")],
  rubric=[("Balance", 2, "Freedom on governed data", "Partial", "None"),
          ("Guardrails", 2, "Certification, workspaces, DLP", "Partial", "None"),
          ("Enablement", 1, "Training and support", "Brief", "None")],
  strong="Certified models give one version of the truth, and users build their own reports on them within workspace rules.",
  weak="IT does it.", k="managed self service", d=0.5)
J(5, 3, 'case_study', "Adoption is low; users export to Excel. What do you do? Choose and justify.", [
  ("Find why, then train and redesign", "Correct."),
  ("Block exports immediately across the company", "Breeds resentment."),
  ("Build more reports", "May not address the cause."),
  ("Mandate usage by memo", "Doesn't build value.")],
  rubric=[("Diagnosis", 2, "Understand needs", "Partial", "None"),
          ("Enablement", 2, "Training, champions", "Partial", "None"),
          ("Design", 1, "Reports fit workflows", "Brief", "None")],
  strong="Ask why users export, fix gaps like missing fields, and build champions and training.",
  weak="Block Excel.", k="adoption", d=0.5)
J(5, 4, 'tradeoff_scenario', "Capacity costs are rising. How do you decide on spend? Choose and justify.", [
  ("Measure usage, optimise models, then right-size", "Correct."),
  ("Buy the largest capacity now to stop complaints", "Wasteful."),
  ("Cut capacity in half", "Breaks reports."),
  ("Ignore cost", "Unsustainable.")],
  rubric=[("Data", 2, "Capacity metrics used", "Partial", "None"),
          ("Optimisation", 2, "Fix heavy models first", "Partial", "None"),
          ("Decision", 1, "Right-size with review", "Brief", "None")],
  strong="Use capacity metrics to find heavy models, fix them, then size capacity to real demand.",
  weak="Buy more.", k="capacity cost", d=0.55)
J(5, 5, 'case_study', "Reports look and behave differently across teams. What standard do you set? Choose and justify.", [
  ("Templates, theme and a short design guide", "Correct."),
  ("Let each team choose its own style freely", "Inconsistent."),
  ("A 100-page manual", "Unread."),
  ("Review every report centrally", "Bottleneck.")],
  rubric=[("Consistency", 2, "Templates and themes", "Partial", "None"),
          ("Usability", 2, "Layout and accessibility rules", "Partial", "None"),
          ("Adoption", 1, "Easy to apply", "Brief", "None")],
  strong="Provide a template, theme and short guide, so consistent design is the default.",
  weak="Manual.", k="design standard", d=0.45)
S(5, 2, 'strategy_standards', "What should certification of a semantic model mean?", [
  ("Reviewed, owned and trusted", "Correct."),
  ("The model was published by any member of the IT department", "Publisher isn't quality."),
  ("It has the most reports connected", "Popularity."),
  ("It's the newest", "Age isn't trust.")],
  k="certification meaning", d=0.35)
S(5, 4, 'strategy_standards', "What should drive the choice between per-user licences and capacity?", [
  ("Viewer numbers and workload", "Correct."),
  ("Whichever option the most senior executive happens to prefer", "Not evidence."),
  ("Always per-user", "May cost more."),
  ("Always capacity", "May cost more.")],
  k="licensing choice", d=0.45, fact=True)
S(5, 3, 'strategy_standards', "What does a BI centre of excellence usually provide?", [
  ("Standards, training and support", "Correct."),
  ("Every report the business needs, built centrally by the CoE team", "Bottleneck."),
  ("Only licence purchasing", "Too narrow."),
  ("Hardware", "Not its role.")],
  k="bi coe", d=0.35)
M(5, 2, "Which governance controls suit an enterprise Power BI tenant? Select all that apply.", ok=[
  ("Endorsement of trusted content", "Correct."),
  ("Workspace roles and naming rules", "Correct."),
  ("Sensitivity labels", "Correct.")], bad=[
  ("Everyone as tenant admin", "Unsafe."),
  ("Public publish-to-web for all", "Data leaks.")],
  k="tenant governance", d=0.45, s=110)
M(5, 3, "Which measures show BI adoption? Select all that apply.", ok=[
  ("Active viewers over time", "Correct."),
  ("Use of certified content", "Correct."),
  ("Decline in Excel exports", "Correct.")], bad=[
  ("Number of reports created", "Can mean sprawl."),
  ("Licences bought", "Input.")],
  k="adoption measures", d=0.4, s=110)
