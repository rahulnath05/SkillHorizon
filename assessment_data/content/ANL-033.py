from dsl import L, S, M, R, J
SKILL = 'ANL-033'  # Data visualisation

L(1,
  know="Common chart types and what each shows (comparison, trend, distribution, relationship, composition); axes, labels and legends; categorical vs sequential colour.",
  do="Chooses a suitable basic chart for a simple question and labels it clearly.",
  indep="Builds simple charts with guidance.",
  scope="Single charts for team use.",
  oos="Perception-based design, dashboards and accessibility review (L2+).",
  mistakes=["Choosing charts by looks", "Unlabelled axes or units", "Rainbow colours for ordered data", "Unsorted bars"],
  subs=[("Chart purpose", "Matching chart to question."),
        ("Chart anatomy", "Axes, labels, legends."),
        ("Colour basics", "Palettes for data types."),
        ("Ordering", "Sorting and arrangement.")])

S(1, 1, 'recall', "Which chart compares revenue across eight product lines best?", [
  ("A sorted bar chart", "Correct: length is easy to compare."),
  ("A line chart joining the eight products in alphabetical order", "Lines imply continuity."),
  ("A scatter plot", "Shows relationships."),
  ("A gauge", "One value.")],
  k="compare categories", d=0.2, s=35)
S(1, 1, 'recall', "Which chart shows the distribution of delivery times?", [
  ("Histogram", "Correct."),
  ("A pie chart with one slice per delivery", "Unreadable."),
  ("A stacked bar of total deliveries by region for each quarter", "Totals, not spread."),
  ("A KPI card", "One number.")],
  k="histogram", d=0.25, s=35)
S(1, 1, 'recall', "Which chart shows the relationship between ad spend and sales across stores?", [
  ("Scatter plot", "Correct."),
  ("Pie chart", "Composition."),
  ("A treemap sized by store revenue and coloured by region", "Composition."),
  ("A table", "Hard to see pattern.")],
  k="scatter", d=0.2, s=35)
S(1, 2, 'recall', "A chart shows '120' on the y-axis with no title. What is missing?", [
  ("Axis label with units", "Correct."),
  ("A 3D effect", "Distorts."),
  ("A background picture that matches the company's branding", "Noise."),
  ("More gridlines", "Noise.")],
  k="axis units", d=0.2, s=35)
S(1, 2, 'recall', "When can you drop a legend?", [
  ("When series are labelled directly", "Correct."),
  ("Never; every chart must always include a legend box", "Direct labels often work better."),
  ("When colours are bright", "Not a reason."),
  ("When the chart is big", "Not a reason.")],
  k="direct labels", d=0.3, s=35)
S(1, 3, 'recall', "Which palette suits showing low-to-high population density?", [
  ("Sequential, light to dark", "Correct."),
  ("A rainbow of unrelated hues, one per value band", "No natural order."),
  ("Random colours", "No order."),
  ("Red and green only", "Not ordered, poor accessibility.")],
  k="sequential palette", d=0.3, s=35)
S(1, 3, 'recall', "Which palette suits showing profit above and below zero?", [
  ("Diverging, neutral at zero", "Correct."),
  ("Sequential", "No midpoint."),
  ("A single colour used for every value regardless of sign", "Can't see sign."),
  ("Rainbow", "No midpoint.")],
  k="diverging palette", d=0.35, s=35)
S(1, 3, 'recall', "Which palette suits five unrelated sales regions?", [
  ("Categorical: distinct hues", "Correct."),
  ("Sequential light-to-dark shades of blue for each region", "Implies order."),
  ("Diverging", "Implies midpoint."),
  ("Greyscale only", "Hard to tell apart.")],
  k="categorical palette", d=0.3, s=35)
S(1, 4, 'recall', "Bars for 12 departments appear in random order. What helps readers most?", [
  ("Sort by value", "Correct, unless there's a natural order."),
  ("Colour every bar differently so each department stands out", "Noise."),
  ("Make bars thinner", "No help."),
  ("Add 3D", "Distorts.")],
  k="sort bars", d=0.2, s=35)
S(1, 4, 'recall', "Which categories should NOT be sorted by value?", [
  ("Ordered ones like months or age bands", "Correct: keep natural order."),
  ("Product names, which should always be shown in alphabetical order", "Value sort often better."),
  ("Regions", "Value sort fine."),
  ("Teams", "Value sort fine.")],
  k="natural order", d=0.3)

L(2,
  know="Pre-attentive attributes; data-ink ratio; small multiples; stacked vs grouped bars; slope and dumbbell charts; maps vs bar charts; dashboard layout.",
  do="Designs clear charts and simple dashboards using perception principles.",
  indep="Designs visuals independently.",
  scope="Department dashboards and reports.",
  oos="Diagnosing misleading or ineffective visuals (L3).",
  mistakes=["Stacked bars for comparing inner segments", "Maps for non-spatial questions", "Overloaded dashboards"],
  subs=[("Perception", "Pre-attentive attributes."),
        ("Chart selection", "Choosing between alternatives."),
        ("Small multiples", "Comparing many series."),
        ("Dashboard layout", "Arrangement and hierarchy."),
        ("Simplification", "Data-ink.")])

S(2, 1, 'apply', "Which visual property is judged most accurately for comparing values?", [
  ("Position on a common scale", "Correct."),
  ("Area of circles drawn at different sizes across the page", "Area is judged poorly."),
  ("Colour hue", "Poor for quantity."),
  ("Angle", "Less accurate.")],
  k="position accuracy", d=0.4, s=35)
S(2, 2, 'apply', "You need to compare the 'Online' segment across years inside a stacked bar. What is better?", [
  ("Grouped bars or a separate chart", "Correct: common baseline."),
  ("Add more segments to the stack so the comparison is richer", "Harder."),
  ("Use a pie per year", "Harder."),
  ("3D stacked bars", "Distorts.")],
  k="stacked vs grouped", d=0.45)
S(2, 2, 'apply', "You want to show how 10 products' rank changed between 2025 and 2026. Which chart?", [
  ("Slope chart", "Correct."),
  ("A pie chart for each year placed next to each other", "Hard to compare."),
  ("Histogram", "Distribution."),
  ("Gauge", "One value.")],
  k="slope chart", d=0.4, s=35)
S(2, 2, 'apply', "Sales by state: the question is which states rank highest. Map or bar?", [
  ("Sorted bar chart", "Correct: ranking is easier."),
  ("A filled map, because geographic data must always be shown on a map", "Large areas dominate."),
  ("Pie", "Too many slices."),
  ("Table only", "Harder.")],
  k="map vs bar", d=0.4)
S(2, 3, 'apply', "A line chart has 15 overlapping lines. What helps?", [
  ("Small multiples", "Correct."),
  ("Thicker lines with brighter colours to separate them better", "Still tangled."),
  ("A 3D surface", "Worse."),
  ("A pie", "Wrong type.")],
  k="small multiples", d=0.35, s=35)
S(2, 3, 'apply', "In small multiples, why share the same y-axis scale?", [
  ("Panels compare fairly", "Correct."),
  ("It makes each panel look completely different from the others", "Opposite."),
  ("Tools require it", "They don't."),
  ("Saves colour", "Unrelated.")],
  k="shared scale", d=0.35, s=35)
S(2, 4, 'apply', "Where should the most important KPI go on a dashboard?", [
  ("Top left", "Correct: where reading starts."),
  ("Bottom right, so readers finish on the most important number", "Seen last."),
  ("In a tooltip", "Hidden."),
  ("Second page", "Hidden.")],
  k="kpi placement", d=0.25, s=35)
S(2, 4, 'apply', "A dashboard mixes daily, monthly and yearly numbers without labels. What do you do?", [
  ("Label periods; group by grain", "Correct."),
  ("Convert every number into a percentage so the periods no longer matter", "Loses meaning."),
  ("Remove dates", "Worse."),
  ("Add colours", "Doesn't fix.")],
  k="label periods", d=0.35)
S(2, 5, 'apply', "Which change raises a chart's data-ink ratio?", [
  ("Remove heavy borders and backgrounds", "Correct."),
  ("Add a drop shadow to every bar to make them stand out", "Adds non-data ink."),
  ("Add a background image", "Adds noise."),
  ("Add 3D", "Adds noise.")],
  k="data ink", d=0.3, s=35)
S(2, 1, 'apply', "One bar in twelve should stand out. What do you use?", [
  ("A contrasting colour", "Correct: a pre-attentive cue."),
  ("A pattern fill on all twelve bars, each pattern slightly different", "Adds noise."),
  ("A larger font for all labels", "Doesn't single it out."),
  ("Animation", "Distracting.")],
  k="contrast highlight", d=0.25, s=35)

L(3,
  know="Misleading visual techniques (area scaling, inconsistent intervals, aspect ratio); perceptual errors; accessibility failures; overplotting; aggregation masking variation.",
  do="Diagnoses why visuals mislead or fail and fixes them.",
  indep="Reviews and fixes others' visuals.",
  scope="High-visibility reports.",
  oos="Visualisation standards and strategy (L4-L5).",
  mistakes=["Scaling icons by height", "Irregular time intervals plotted evenly", "Averages hiding spread"],
  subs=[("Distortion", "Area, scale and intervals."),
        ("Overplotting", "Too many points."),
        ("Accessibility", "Colour and contrast."),
        ("Aggregation", "What summaries hide.")])

S(3, 1, 'analyse_debug', "An infographic doubles a coin icon's height to show twice the savings. Why does it mislead?", [
  ("Area quadruples, exaggerating the change", "Correct."),
  ("Icons can't show money values in any business chart", "They can, carefully."),
  ("The coins are the wrong colour", "Irrelevant."),
  ("It's accurate", "Area misleads.")],
  k="area scaling", d=0.4)
S(3, 1, 'analyse_debug', "A line chart plots 2010, 2015, 2020, 2024, 2025, 2026 evenly spaced. What's wrong?", [
  ("Uneven intervals look even", "Correct: use a true time scale."),
  ("Line charts can't show more than five points in total", "They can."),
  ("Years should be shown in reverse order", "Order isn't the problem."),
  ("Nothing", "Distorts trend.")],
  k="uneven intervals", d=0.4)
S(3, 1, 'analyse_debug', "A trend line looks flat in a very wide, short chart but steep when narrow. What is at play?", [
  ("Aspect ratio changes slope", "Correct."),
  ("The data changes when the chart is resized in the tool", "Data doesn't change."),
  ("Colour", "Irrelevant."),
  ("Font size", "Irrelevant.")],
  k="aspect ratio", d=0.45)
S(3, 2, 'analyse_debug', "A scatter plot of 500,000 transactions is a solid blob. What helps?", [
  ("Transparency, binning or a hexbin", "Correct."),
  ("Make every point bigger so individual transactions are easier to spot", "Worse."),
  ("Pie chart", "Wrong type."),
  ("Fewer axis labels", "Doesn't fix.")],
  k="overplotting", d=0.45)
S(3, 3, 'analyse_debug', "A heatmap uses red for bad and green for good. Some users can't read it. Why?", [
  ("Red-green colour blindness", "Correct: use blue-orange or add labels."),
  ("The heatmap has too few cells to show any pattern at all", "Not the issue."),
  ("Fonts too big", "Size doesn't affect colour vision."),
  ("Wrong sort", "Not the issue.")],
  k="colour blind", d=0.3, s=35)
S(3, 3, 'analyse_debug', "Light grey labels on a white background are hard to read. What fails?", [
  ("Contrast", "Correct: check contrast ratios."),
  ("Chart type, which should be changed to a table for readability", "Not the core issue."),
  ("Sorting", "Order doesn't affect legibility."),
  ("Data accuracy", "The data is fine; it's legibility.")],
  k="contrast", d=0.25, s=35)
S(3, 4, 'analyse_debug', "Average wait time is 5 minutes, yet many complain of 30-minute waits. What does the chart hide?", [
  ("The spread and long tail", "Correct: show distribution or percentiles."),
  ("The average is calculated wrongly whenever complaints exist", "Not necessarily."),
  ("Complaints are always exaggerated by customers", "Dismissive."),
  ("Colour choice", "Colour doesn't hide the tail.")],
  k="average hides spread", d=0.4)
S(3, 4, 'analyse_debug', "A monthly chart looks smooth, but daily data shows outages. What is the issue?", [
  ("Aggregation hides short events", "Correct."),
  ("Daily data is always unreliable compared with monthly totals", "Not true."),
  ("Months have equal days", "Irrelevant."),
  ("Nothing", "Events hidden.")],
  k="aggregation hides events", d=0.4)
S(3, 2, 'analyse_debug', "A bubble chart's bubbles are sized by radius, not area. What happens?", [
  ("Large values look too big", "Correct: size by area."),
  ("Small values look larger than they really are on the chart", "Opposite."),
  ("Nothing", "Distorts."),
  ("Colours shift", "Sizing doesn't change colour.")],
  k="bubble radius", d=0.5)
S(3, 3, 'analyse_debug', "A chart relies only on colour to show which line is forecast vs actual. What fails?", [
  ("Colour-only encoding", "Correct: add dashes or labels."),
  ("Forecasts should never be drawn on the same chart as actuals", "They can."),
  ("Too many lines", "Only two."),
  ("Nothing", "Inaccessible.")],
  k="colour only encoding", d=0.35)

L(4,
  know="Visualisation design systems; chart libraries and templates; interactive vs static; audience-specific design; reviewing others' visuals; accessibility standards (WCAG basics).",
  do="Designs visual standards for a function and reviews others' work.",
  indep="Leads visual design for an analytics team.",
  scope="Multiple reports and teams.",
  oos="Enterprise visual strategy (L5).",
  mistakes=["Everything interactive", "No design system", "Accessibility as an afterthought"],
  subs=[("Design systems", "Templates and rules."),
        ("Interactivity", "When to use it."),
        ("Accessibility", "Inclusive design."),
        ("Review", "Spotting flaws.")])

S(4, 2, 'tradeoff_scenario', "Executives read a monthly pack on phones. Interactive dashboard or static visuals?", [
  ("Static, annotated visuals", "Correct: plus a link to detail."),
  ("A fully interactive dashboard with twelve filters on each page", "Hard on phones."),
  ("Raw tables", "Hard to read."),
  ("Nothing", "Executives need something readable.")],
  k="static vs interactive", d=0.45)
S(4, 1, 'tradeoff_scenario', "Every analyst picks their own colours and fonts. Allow freedom or set a system?", [
  ("A light design system", "Correct."),
  ("Total freedom, because creativity matters more than consistency", "Inconsistent."),
  ("Lock every setting", "Too rigid."),
  ("Black and white only", "Loses meaning.")],
  k="design system", d=0.4)
S(4, 3, 'tradeoff_scenario', "Brand colours have poor contrast for data. Follow brand or accessibility?", [
  ("Accessible data palette within brand", "Correct."),
  ("Brand colours always, even if some readers cannot see the data", "Excludes users."),
  ("Ignore brand", "Unnecessary conflict."),
  ("Greyscale only", "Loses meaning.")],
  k="brand vs access", d=0.45)
S(4, 4, 'spot_the_flaw', "Review this chart spec. What is the main flaw?", [
  ("3D pie with 11 slices", "Correct: use a sorted bar."),
  ("Titles should never state a conclusion", "They should."),
  ("Percentages are never allowed", "They are."),
  ("Nothing", "Hard to read.")],
  k="chart spec flaw", d=0.35,
  code="Chart: 3D exploded pie, 11 categories, legend at bottom, no data labels\nTitle: 'Share of support tickets by category'", lang="text")
S(4, 4, 'spot_the_flaw', "Review this dashboard. What is the main flaw?", [
  ("No hierarchy or comparisons", "Correct."),
  ("Dashboards must never contain more than one chart", "Not a rule."),
  ("Gauges are always banned", "Use sparingly."),
  ("Nothing", "Poor design.")],
  k="dashboard flaw", d=0.4,
  code="Dashboard: 12 gauges in a 4x3 grid, same size, no targets, no time comparison", lang="text")
R(4, 1, "Order the steps for designing a dashboard.", [
  ("Define users and questions", "Start with needs."),
  ("Pick metrics and comparisons", "Content."),
  ("Sketch layout", "Structure."),
  ("Build and test with users", "Validate.")],
  k="dashboard design order", d=0.35)
R(4, 3, "Order these accessibility checks for a chart.", [
  ("Contrast meets guidance", "Base."),
  ("Not colour-only", "Encoding."),
  ("Alt text written", "Screen readers."),
  ("Tested with users", "Validate.")],
  k="access check order", d=0.45)
M(4, 1, "What belongs in a visual design system? Select all that apply.", ok=[
  ("Colour palettes by data type", "Correct."),
  ("Chart templates", "Correct."),
  ("Typography rules", "Correct.")], bad=[
  ("Mandatory 3D effects", "Distorts."),
  ("Random palettes per report", "Inconsistent.")],
  k="design system parts", d=0.35, s=100)
M(4, 2, "When does interactivity add value? Select all that apply.", ok=[
  ("Exploring detail by segment", "Correct."),
  ("Users with varied questions", "Correct.")], bad=[
  ("A single fixed message", "Static is clearer."),
  ("Printed packs", "Can't interact."),
  ("Phone-first executives", "Often static.")],
  k="interactivity value", d=0.45, s=100)
M(4, 3, "Which practices make charts accessible? Select all that apply.", ok=[
  ("Direct labels", "Correct."),
  ("Patterns or shapes besides colour", "Correct."),
  ("Readable font sizes", "Correct.")], bad=[
  ("Red-green only", "Excludes users."),
  ("Low-contrast greys", "Hard to read.")],
  k="accessible charts", d=0.35, s=100)

L(5,
  know="Visual communication strategy; design governance; tooling; capability building; measuring effectiveness.",
  do="Sets enterprise direction for data visualisation.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise visual communication.",
  oos="Individual chart building (L1-L3).",
  mistakes=["Standards without tooling", "Measuring output", "No accessibility policy"],
  subs=[("Strategy", "Visual communication goals."),
        ("Governance", "Standards and review."),
        ("Capability", "Skills."),
        ("Effectiveness", "Measuring impact."),
        ("Standards", "Enterprise rules.")])

J(5, 1, 'case_study', "Reports across the company look inconsistent and confuse leaders. What do you do? Choose and justify.", [
  ("Design system with templates and training", "Correct."),
  ("Mandate one chart type, the bar chart, for every report in the company", "Too rigid."),
  ("Leave it", "Confusion."),
  ("Hire a designer per team", "Costly.")],
  rubric=[("System", 2, "Palettes, templates", "Partial", "None"),
          ("Enablement", 2, "Training, examples", "Partial", "None"),
          ("Governance", 1, "Light review", "Brief", "None")],
  strong="A design system built into templates, with training and light review of key reports.",
  weak="Bar charts only.", k="visual consistency", d=0.5)
J(5, 5, 'tradeoff_scenario', "Should the company adopt an accessibility standard for charts? Choose and justify.", [
  ("Yes, with tools and checks", "Correct."),
  ("No; accessibility only matters for public websites, not internal reports", "Excludes staff."),
  ("Only for executives", "Arbitrary."),
  ("Later", "Debt grows.")],
  rubric=[("Inclusion", 2, "All users served", "Partial", "None"),
          ("Practicality", 2, "Templates make it easy", "Partial", "None"),
          ("Compliance", 1, "Legal context", "Brief", "None")],
  strong="Adopt a standard (contrast, no colour-only, alt text) baked into templates so it's easy to meet.",
  weak="Not needed.", k="accessibility standard", d=0.45)
J(5, 3, 'case_study', "Visual skills vary widely among 200 analysts. How do you raise them? Choose and justify.", [
  ("Tiered training, critique and examples", "Correct."),
  ("A single slide deck emailed to everyone once a year", "Weak."),
  ("Nothing", "Gap stays."),
  ("Hire only designers", "Unscalable.")],
  rubric=[("Training", 2, "By level", "Partial", "None"),
          ("Practice", 2, "Critique sessions", "Partial", "None"),
          ("Resources", 1, "Example gallery", "Brief", "None")],
  strong="Tiered training, regular critique sessions and a gallery of good examples.",
  weak="Email a deck.", k="visual skills", d=0.45)
J(5, 4, 'tradeoff_scenario', "How do you measure whether visuals are effective? Choose and justify.", [
  ("Comprehension tests and usage", "Correct."),
  ("Count the number of charts produced each month by every team", "Output."),
  ("Ask designers", "Biased."),
  ("Don't measure", "No learning.")],
  rubric=[("Comprehension", 2, "Users get the message", "Partial", "None"),
          ("Usage", 2, "Views, actions", "Partial", "None"),
          ("Iteration", 1, "Improve from results", "Brief", "None")],
  strong="Quick comprehension checks with users plus usage data, then iterate.",
  weak="Count charts.", k="visual effectiveness", d=0.5)
J(5, 2, 'case_study', "Which BI tool's defaults should drive the visual standard? Choose and justify.", [
  ("Neither; set a tool-neutral standard", "Correct."),
  ("Whatever the most widely used BI tool ships with as its defaults", "Arbitrary."),
  ("Each tool's own", "Inconsistent."),
  ("The cheapest tool's", "Irrelevant.")],
  rubric=[("Neutrality", 2, "Principles above tools", "Partial", "None"),
          ("Implementation", 2, "Themes per tool", "Partial", "None"),
          ("Maintenance", 1, "Owner", "Brief", "None")],
  strong="A tool-neutral standard implemented as themes and templates in each tool.",
  weak="Use defaults.", k="tool neutral", d=0.5)
S(5, 5, 'strategy_standards', "What should the standard say about chart titles?", [
  ("State the takeaway where possible", "Correct."),
  ("Always use the default title the tool generates automatically", "Descriptive only."),
  ("No titles", "Confusing."),
  ("All caps", "Harder to read.")],
  k="title standard", d=0.3)
S(5, 2, 'strategy_standards', "Which reports should get design review?", [
  ("High-visibility ones", "Correct."),
  ("Every single chart anyone creates, including personal analysis", "Bottleneck."),
  ("None", "Quality varies."),
  ("Random sample", "Misses key ones.")],
  k="review scope", d=0.35)
S(5, 1, 'strategy_standards', "What is the main goal of a visual communication strategy?", [
  ("Faster, accurate understanding", "Correct."),
  ("Making every report look as impressive as possible to visitors", "Style over clarity."),
  ("More dashboards", "Output."),
  ("Fewer tools", "Secondary.")],
  k="visual goal", d=0.3)
M(5, 2, "Which belong in visual governance? Select all that apply.", ok=[
  ("Owned design system", "Correct."),
  ("Review of key reports", "Correct."),
  ("Accessibility checks", "Correct.")], bad=[
  ("Approval for every chart", "Bottleneck."),
  ("Ban on colour", "Absurd.")],
  k="visual governance", d=0.4, s=110)
M(5, 4, "Which show visual communication is working? Select all that apply.", ok=[
  ("Fewer clarification questions", "Correct."),
  ("Faster decisions", "Correct.")], bad=[
  ("More charts per page", "Not better."),
  ("More colours used", "Not better."),
  ("Longer reports", "Not better.")],
  k="visual success", d=0.4, s=110)
