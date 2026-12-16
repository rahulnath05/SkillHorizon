from dsl import L, S, M, R, J
SKILL = 'ANL-072'  # Data storytelling

L(1,
  know="Audience, message and evidence; the difference between exploring and explaining; headline titles; context (comparisons, targets); simple story structure.",
  do="Turns a single analysis into a clear message with a headline, one supporting chart and context.",
  indep="Presents simple findings with guidance.",
  scope="Short team updates.",
  oos="Multi-step narratives and stakeholder tailoring (L2+).",
  mistakes=["Showing every chart from the analysis", "Descriptive titles instead of takeaways", "Numbers without comparison", "No clear ask"],
  subs=[("Audience and purpose", "Who it's for and why."),
        ("Message", "The main point."),
        ("Context", "Comparisons and benchmarks."),
        ("Structure", "Basic story shape.")])

S(1, 1, 'recall', "What should you decide first when preparing a data story?", [
  ("Audience and the decision needed", "Correct."),
  ("The colour palette", "Comes later."),
  ("Which chart types look the most impressive on a big screen", "Form before purpose."),
  ("How many slides", "Comes later.")],
  k="audience first", d=0.2, s=35)
S(1, 1, 'recall', "What is the difference between exploratory and explanatory analysis?", [
  ("Exploring finds; explaining tells", "Correct: you explain one insight to others."),
  ("They are the same thing described by different teams", "They differ."),
  ("Exploratory is only for executives", "Not true."),
  ("Explanatory uses more charts", "Usually fewer.")],
  k="explore vs explain", d=0.3, s=35)
S(1, 2, 'recall', "Which chart title best supports a story?", [
  ("Returns fell 12% after the new sizing guide", "Correct: states the takeaway."),
  ("Returns by month", "Describes, doesn't conclude."),
  ("Chart 3", "No meaning."),
  ("Monthly returns data for all product categories across regions", "Long and descriptive.")],
  k="headline title", d=0.25, s=35)
S(1, 2, 'recall', "What is the 'big idea' of a data story?", [
  ("One sentence: the point and why it matters", "Correct."),
  ("A list of every metric that changed this quarter", "Not one idea."),
  ("The dataset's name", "Not a message."),
  ("The longest chart", "Not a message.")],
  k="big idea", d=0.3)
S(1, 3, 'recall', "You report 'We had 4,200 sign-ups'. What makes it meaningful?", [
  ("A comparison: target or last month", "Correct."),
  ("Bigger font", "Doesn't add meaning."),
  ("Adding three decimal places so the number looks more precise", "False precision."),
  ("A 3D chart", "Distorts.")],
  k="comparison context", d=0.25, s=35)
S(1, 3, 'recall', "Why add a target line to a chart?", [
  ("Shows performance against the goal", "Correct."),
  ("It makes the chart look more complete and professional to readers", "Not the reason."),
  ("Charts require one", "They don't."),
  ("To hide the actual data", "It doesn't.")],
  k="target line", d=0.2, s=35)
S(1, 4, 'recall', "A simple story structure for a data update is:", [
  ("Context, finding, implication, ask", "Correct."),
  ("Charts first, then decide what they mean during the meeting", "No message."),
  ("Methods, then data", "Buries the point."),
  ("Appendix only", "No story.")],
  k="simple structure", d=0.3)
S(1, 4, 'recall', "Where should the main message go in a short update to busy managers?", [
  ("At the start", "Correct: bottom line up front."),
  ("At the end after all the background so it lands with impact", "May be missed."),
  ("In the appendix", "Hidden."),
  ("In a footnote", "Hidden.")],
  k="bluf", d=0.25, s=35)
S(1, 2, 'recall', "You ran 25 charts during analysis. How many should go in the story?", [
  ("Only those supporting the message", "Correct."),
  ("All 25", "Overwhelms."),
  ("Exactly ten, because presentations should always have ten charts", "Arbitrary."),
  ("None", "Evidence matters.")],
  k="select charts", d=0.25)
S(1, 1, 'recall', "Your audience is the finance director. What should the story emphasise?", [
  ("Financial impact and decision", "Correct."),
  ("The SQL you wrote", "Technical detail."),
  ("Every data cleaning step taken, in the order you did them", "Process, not message."),
  ("Your tool choice", "Irrelevant.")],
  k="audience tailoring", d=0.25, s=35)

L(2,
  know="Narrative arcs; tailoring depth to audience; annotation and focus; decluttering; pre-attentive attributes; framing uncertainty; recommendations.",
  do="Builds a multi-part story with annotated charts and a clear recommendation, tailored to the audience.",
  indep="Prepares stakeholder presentations independently.",
  scope="Departmental decisions.",
  oos="Diagnosing failed stories and misleading framing (L3).",
  mistakes=["Cluttered charts", "Hiding uncertainty", "Recommendations not tied to evidence", "Same deck for every audience"],
  subs=[("Narrative", "Arcs and flow."),
        ("Focus and annotation", "Directing attention."),
        ("Decluttering", "Removing noise."),
        ("Uncertainty", "Communicating confidence."),
        ("Recommendations", "Turning insight into action.")])

S(2, 2, 'apply', "A line chart shows 8 regions; your point is about the North. How do you focus attention?", [
  ("Highlight North; grey the rest", "Correct."),
  ("Give every region a bright, distinct colour so all are visible", "Splits attention."),
  ("Remove the chart", "Loses evidence."),
  ("Add a legend", "Doesn't focus.")],
  k="highlight one", d=0.3, s=35)
S(2, 2, 'apply', "A spike in March is the key point. What helps the audience get it fast?", [
  ("An annotation explaining the spike", "Correct."),
  ("A separate slide later explaining March in a table with all months", "Splits evidence."),
  ("Thicker gridlines", "Noise."),
  ("Nothing", "Leaves it to chance.")],
  k="annotate", d=0.25, s=35)
S(2, 3, 'apply', "Which change declutters a bar chart?", [
  ("Remove gridlines; label bars", "Correct."),
  ("Add a 3D effect and a gradient fill to each bar for interest", "Adds noise."),
  ("Add a border", "Noise."),
  ("Add more colours", "Noise.")],
  k="declutter", d=0.3, s=35)
S(2, 1, 'apply', "Which arc suits a story recommending a change?", [
  ("Situation, complication, resolution", "Correct."),
  ("Chronological list of every analysis step you performed", "Process order."),
  ("Random order", "No flow."),
  ("Appendix first", "Buries the point.")],
  k="scr arc", d=0.3)
S(2, 1, 'apply', "You present to executives (10 minutes) and analysts (1 hour). What do you do?", [
  ("Tailor depth; keep the core message", "Correct."),
  ("Use the same 40-slide deck for both groups to save effort", "Mismatched."),
  ("Skip the executives", "Misses decision makers."),
  ("Present only methods to both", "Misses message.")],
  k="tailor depth", d=0.3, s=35)
S(2, 4, 'apply', "A forecast has a wide range. How should you show it?", [
  ("Show the range and say what drives it", "Correct."),
  ("Show only the midpoint as if it were certain", "Hides uncertainty."),
  ("Hide the forecast", "Loses value."),
  ("Show ten decimal places for credibility", "False precision.")],
  k="show uncertainty", d=0.35)
S(2, 4, 'apply', "A test lift is 3% with a confidence interval from -1% to 7%. How do you state it?", [
  ("Promising but not yet conclusive", "Correct: the interval includes zero."),
  ("A proven 3% improvement", "Overclaims."),
  ("A failure that should be stopped immediately with no further work", "Overclaims the other way."),
  ("Exactly 3%", "Ignores uncertainty.")],
  k="state interval", d=0.45)
S(2, 5, 'apply', "Which recommendation is strongest?", [
  ("Extend free delivery to Tier-2 cities; +8% orders in pilot", "Correct: action plus evidence."),
  ("We should think about delivery", "Vague."),
  ("Delivery is important to many customers in many places", "No action."),
  ("Do more", "Vague.")],
  k="strong recommendation", d=0.3)
S(2, 5, 'apply', "Leaders ask 'so what?' after your chart. What was missing?", [
  ("The implication and action", "Correct."),
  ("More rows of underlying data printed in a table under the chart", "More data, no meaning."),
  ("A logo", "Irrelevant."),
  ("A darker theme", "Irrelevant.")],
  k="so what", d=0.3, s=35)
S(2, 3, 'apply', "A slide has four charts, two tables and a paragraph. What do you do?", [
  ("One message per slide", "Correct: move detail to an appendix."),
  ("Shrink fonts so everything fits comfortably on the single slide", "Unreadable."),
  ("Add animation", "Doesn't fix overload."),
  ("Keep it", "Overload.")],
  k="one message per slide", d=0.3)

L(3,
  know="Why stories fail; misleading charts (truncated axes, dual axes, cherry-picking); correlation vs causation; Simpson's paradox; anticipating objections.",
  do="Diagnoses stories that confuse or mislead and fixes them.",
  indep="Reviews and improves others' stories.",
  scope="High-stakes presentations.",
  oos="Building a storytelling culture (L4-L5).",
  mistakes=["Implying causation from correlation", "Truncated axes exaggerating change", "Ignoring segment effects"],
  subs=[("Misleading visuals", "Axes and scales."),
        ("Reasoning errors", "Causation and paradoxes."),
        ("Story failures", "Why audiences don't act."),
        ("Objections", "Anticipating challenge.")])

S(3, 1, 'analyse_debug', "A bar chart's y-axis starts at 95, making a rise from 96 to 98 look huge. What is wrong?", [
  ("Truncated axis exaggerates change", "Correct: bars should start at zero."),
  ("The colours are too bright for a business audience to read", "Not the issue."),
  ("Bars should be horizontal", "Orientation isn't the issue."),
  ("Nothing", "It misleads.")],
  k="truncated axis", d=0.3, s=35)
S(3, 2, 'analyse_debug', "A story says 'stores with more staff sell more, so hire more staff'. What is the flaw?", [
  ("Correlation isn't causation", "Correct: big stores have both."),
  ("The chart should have used a pie instead of a scatter plot", "Not the issue."),
  ("Staff numbers can't be measured", "They can."),
  ("Too few words", "Not the issue.")],
  k="correlation causation", d=0.4, s=35)
S(3, 2, 'analyse_debug', "Overall conversion fell, yet it rose in every channel. How?", [
  ("Mix shifted to lower-converting channels", "Correct: Simpson's paradox."),
  ("The total was calculated wrongly because totals can't fall", "They can."),
  ("Channels were measured on different days of the week", "Not the explanation."),
  ("Impossible", "It happens.")],
  k="simpsons", d=0.55)
S(3, 1, 'analyse_debug', "A dual-axis chart makes ad spend and sales look perfectly linked. What is the risk?", [
  ("Scales can be set to fake a link", "Correct."),
  ("Dual-axis charts use too much ink for printing", "Minor."),
  ("Lines can't share a chart", "They can."),
  ("None", "Misleads.")],
  k="dual axis", d=0.45, s=35)
S(3, 2, 'analyse_debug', "The story compares this December to last June to show growth. What is wrong?", [
  ("Seasonality makes it unfair", "Correct: compare like for like."),
  ("June data is always unreliable in every business", "Not true."),
  ("Months can't be compared under any circumstance at all", "Like months can."),
  ("Nothing", "It misleads.")],
  k="cherry pick period", d=0.35)
S(3, 3, 'analyse_debug', "Executives nodded but took no action after a clear presentation. What's likely missing?", [
  ("A specific ask with an owner", "Correct."),
  ("More charts in the appendix showing additional breakdowns", "More detail rarely triggers action."),
  ("Brighter colours", "Cosmetic."),
  ("A longer deck", "Rarely helps.")],
  k="no ask", d=0.35, s=35)
S(3, 3, 'analyse_debug', "Audiences keep asking 'is this good or bad?' about your KPIs. What fixes it?", [
  ("Add targets and benchmarks", "Correct."),
  ("Remove the KPIs entirely and show only narrative text", "Loses evidence."),
  ("Use bigger numbers", "No context."),
  ("Add more KPIs", "More confusion.")],
  k="missing benchmark", d=0.3, s=35)
S(3, 4, 'analyse_debug', "The CFO challenged your savings estimate and the meeting stalled. What would have prevented it?", [
  ("Pre-wiring key assumptions with the CFO", "Correct: share them before."),
  ("Hiding the assumptions in an appendix nobody would read in time", "Worse when found."),
  ("Speaking faster", "Pace doesn't fix trust."),
  ("More decimals", "False precision.")],
  k="pre wire", d=0.45)
S(3, 4, 'analyse_debug', "Your story ignores an obvious alternative explanation. What happens and what fixes it?", [
  ("Credibility drops; address it openly", "Correct."),
  ("Nothing; audiences rarely think of other explanations themselves", "They often do."),
  ("Add more charts", "Doesn't address it."),
  ("Shorten the deck", "Doesn't address it.")],
  k="alternative explanation", d=0.4)
S(3, 1, 'analyse_debug', "A pie chart with 14 slices is meant to show which product leads. Why does it fail?", [
  ("Too many slices to compare", "Correct: use a sorted bar chart."),
  ("Pie charts can't show more than three categories in any tool", "They can, poorly."),
  ("Slices must be sorted alphabetically", "Not the issue."),
  ("It lacks 3D", "3D distorts.")],
  k="pie too many", d=0.3, s=35)

L(4,
  know="Storytelling for different decision types; dashboards vs narratives; executive briefings; ethics of persuasion; reviewing others' work; reusable templates.",
  do="Designs storytelling approaches for a function and coaches others.",
  indep="Leads analytics communication for a function.",
  scope="Multiple teams and stakeholders.",
  oos="Organisation-wide culture (L5).",
  mistakes=["Dashboards expected to tell stories alone", "Persuasion that hides weak evidence", "No feedback loop"],
  subs=[("Formats", "Dashboards, memos and decks."),
        ("Ethics", "Honest persuasion."),
        ("Coaching", "Improving others' stories."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "Leaders get a 30-tile dashboard monthly but miss key changes. Dashboard or narrative?", [
  ("Add a short narrative of key changes", "Correct: keep the dashboard for detail."),
  ("Add 20 more tiles so nothing important can ever be left out", "Worse overload."),
  ("Replace with long reports", "Loses self-service."),
  ("Stop reporting", "Loses visibility.")],
  k="dashboard plus narrative", d=0.45)
S(4, 1, 'tradeoff_scenario', "A complex decision for the board: slide deck or written memo?", [
  ("A memo, with a short deck if needed", "Correct: memos force clear reasoning."),
  ("Slides only, with as much text as can fit on each one", "Dense slides read poorly."),
  ("Verbal only", "No record."),
  ("Spreadsheet", "No narrative.")],
  k="memo vs deck", d=0.5)
S(4, 2, 'tradeoff_scenario', "A sponsor asks you to drop a chart that weakens their case. What do you do?", [
  ("Keep the evidence; frame it honestly", "Correct."),
  ("Drop it, since the sponsor owns the decision and the deck", "Misleads."),
  ("Change the numbers", "Unethical."),
  ("Refuse to present", "Avoids the issue.")],
  k="ethics evidence", d=0.45)
S(4, 4, 'spot_the_flaw', "Review this deck outline. What is the main flaw?", [
  ("Recommendation buried at the end", "Correct."),
  ("Methods slides should never appear in any presentation", "They can, briefly."),
  ("Twelve slides is always too few", "Not a rule."),
  ("Titles are too short", "Minor.")],
  k="deck outline flaw", d=0.4,
  code="1. Data sources\n2-8. Methods and cleaning\n9-11. Charts titled 'Revenue by X'\n12. Recommendation", lang="text")
S(4, 4, 'spot_the_flaw', "Review this claim. What is the flaw?", [
  ("No comparison group", "Correct."),
  ("Percentages should never be used in business communication", "They can be."),
  ("Two months is too long a period", "Not the issue."),
  ("Nothing", "Unsupported claim.")],
  k="claim flaw", d=0.4,
  code="'After launching the loyalty app, sales rose 10% in two months. The app drove growth.'\n(no control group; festive season in the same months)", lang="text")
R(4, 3, "Order the steps for coaching an analyst's story.", [
  ("Ask for the one-sentence message", "Start with the point."),
  ("Check evidence supports it", "Validate."),
  ("Simplify visuals", "Refine."),
  ("Rehearse with likely questions", "Prepare.")],
  k="coaching order", d=0.4)
R(4, 1, "Order the parts of an executive briefing.", [
  ("Bottom line and ask", "First."),
  ("Key evidence", "Support."),
  ("Risks and options", "Balance."),
  ("Appendix detail", "Last.")],
  k="briefing order", d=0.35)
M(4, 2, "Which are dishonest storytelling practices? Select all that apply.", ok=[
  ("Cherry-picking periods", "Correct."),
  ("Truncated axes to exaggerate", "Correct."),
  ("Hiding contrary evidence", "Correct.")], bad=[
  ("Highlighting the key series", "Legitimate focus."),
  ("Annotating a spike", "Legitimate.")],
  k="dishonest practices", d=0.4, s=100)
M(4, 3, "Which help analysts improve their storytelling over time? Select all that apply.", ok=[
  ("Peer reviews", "Correct."),
  ("Templates with examples", "Correct."),
  ("Audience feedback", "Correct.")], bad=[
  ("Longer decks", "Not better."),
  ("More chart types", "Not the skill.")],
  k="improve storytelling", d=0.35, s=100)
M(4, 1, "When is a narrative memo better than a dashboard? Select all that apply.", ok=[
  ("One-off decisions", "Correct."),
  ("Explaining causes and options", "Correct.")], bad=[
  ("Daily operational monitoring", "Dashboards fit."),
  ("Self-service lookups", "Dashboards fit."),
  ("Real-time alerts", "Systems fit.")],
  k="memo use cases", d=0.45, s=100)

L(5,
  know="Building a data-driven decision culture; analytics translation; executive influence; standards for analytical communication; measuring impact.",
  do="Shapes how the organisation uses data in decisions.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise decision-making.",
  oos="Individual chart design (L1-L3).",
  mistakes=["Measuring output not decisions", "Analysts far from decisions", "No shared standards"],
  subs=[("Culture", "Data in decisions."),
        ("Translation", "Bridging business and analytics."),
        ("Influence", "Executive engagement."),
        ("Standards", "Communication rules."),
        ("Impact", "Measuring value.")])

J(5, 1, 'case_study', "Leaders decide on gut feel despite good analytics. What do you change? Choose and justify.", [
  ("Embed analysts in decision forums", "Correct."),
  ("Send more reports to leaders every week until they read them", "Volume isn't influence."),
  ("Complain to the CEO", "Unproductive."),
  ("Stop analytics", "Gives up.")],
  rubric=[("Proximity", 2, "Analysts in decisions early", "Partial", "None"),
          ("Relevance", 2, "Framed around decisions", "Partial", "None"),
          ("Proof", 1, "Show wins", "Brief", "None")],
  strong="Put analysts in planning forums, frame work around upcoming decisions, and publicise decisions that data improved.",
  weak="More reports.", k="decision culture", d=0.55)
J(5, 2, 'tradeoff_scenario', "Hire analytics translators or train analysts in business skills? Choose and justify.", [
  ("Train analysts; add translators for key domains", "Correct."),
  ("Hire translators only and keep analysts away from business teams", "Distance grows."),
  ("Neither", "Gap remains."),
  ("Only train executives in statistics", "Wrong side.")],
  rubric=[("Capability", 2, "Grow skills broadly", "Partial", "None"),
          ("Targeting", 2, "Translators where complex", "Partial", "None"),
          ("Cost", 1, "Trade-off noted", "Brief", "None")],
  strong="Build business skills in all analysts and place translators where domains are complex.",
  weak="Hire translators.", k="translators", d=0.5)
J(5, 3, 'case_study', "A major analysis contradicts the CEO's favoured strategy. How do you present it? Choose and justify.", [
  ("Privately first, with evidence and options", "Correct."),
  ("Announce it at the all-hands to force a debate", "Damages trust."),
  ("Soften findings to please", "Dishonest."),
  ("Don't present", "Withholds value.")],
  rubric=[("Approach", 2, "Private pre-brief", "Partial", "None"),
          ("Evidence", 2, "Clear, honest", "Partial", "None"),
          ("Options", 1, "Constructive paths", "Brief", "None")],
  strong="Pre-brief the CEO privately with the evidence and options, so the decision isn't a public confrontation.",
  weak="Hide it.", k="contradict leader", d=0.6)
J(5, 5, 'tradeoff_scenario', "How do you measure the value of analytics communication? Choose and justify.", [
  ("Decisions influenced and outcomes", "Correct."),
  ("Number of decks produced by the analytics team each quarter", "Output."),
  ("Page views", "Weak proxy."),
  ("Hours worked", "Input.")],
  rubric=[("Outcome focus", 2, "Decisions and results", "Partial", "None"),
          ("Method", 2, "Decision log", "Partial", "None"),
          ("Honesty", 1, "Attribution limits", "Brief", "None")],
  strong="Keep a decision log linking analyses to decisions and outcomes.",
  weak="Count decks.", k="measure value", d=0.5)
J(5, 4, 'case_study', "Every team presents data differently, confusing leaders. What standard do you set? Choose and justify.", [
  ("A short standard and templates", "Correct."),
  ("A rigid 50-page style guide enforced by a central review board", "Heavy."),
  ("No standard", "Confusing."),
  ("Ban charts", "Loses evidence.")],
  rubric=[("Content", 2, "Message-first, context, honesty", "Partial", "None"),
          ("Tools", 2, "Templates", "Partial", "None"),
          ("Adoption", 1, "Light and useful", "Brief", "None")],
  strong="A short standard (lead with the message, give context, show uncertainty) plus templates makes it consistent.",
  weak="Long guide.", k="communication standard", d=0.45)
S(5, 4, 'strategy_standards', "What should an analytics communication standard require on uncertainty?", [
  ("State ranges and confidence", "Correct."),
  ("Present only single numbers so decisions stay simple for leaders", "Hides risk."),
  ("Avoid mentioning it", "Hides risk."),
  ("Only in appendices", "Too hidden.")],
  k="uncertainty standard", d=0.35)
S(5, 1, 'strategy_standards', "When should analysts be involved in a major decision?", [
  ("At framing, before options are set", "Correct."),
  ("Only after the decision, to report on how it turned out in the end", "Too late."),
  ("Never", "Wastes them."),
  ("Only if asked", "Reactive.")],
  k="early involvement", d=0.35)
S(5, 3, 'strategy_standards', "What best builds executive trust in analytics?", [
  ("Consistent, honest work", "Correct."),
  ("Always agreeing with the executive's views in every presentation", "Erodes value."),
  ("More visuals", "Not trust."),
  ("Longer reports", "Not trust.")],
  k="exec trust", d=0.3)
M(5, 5, "Which indicate analytics is shaping decisions? Select all that apply.", ok=[
  ("Decisions cite analyses", "Correct."),
  ("Analysts invited to planning", "Correct."),
  ("Tests requested before launches", "Correct.")], bad=[
  ("More dashboards built", "Output."),
  ("Bigger analytics budget alone", "Input.")],
  k="decision indicators", d=0.4, s=110)
M(5, 2, "Which skills define an effective analytics translator? Select all that apply.", ok=[
  ("Business domain knowledge", "Correct."),
  ("Framing problems analytically", "Correct.")], bad=[
  ("Writing the most complex models", "Not the core."),
  ("Avoiding stakeholders", "Opposite."),
  ("Building every dashboard", "Not the role.")],
  k="translator skills", d=0.4, s=110)
