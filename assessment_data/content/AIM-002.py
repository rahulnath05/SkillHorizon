from dsl import L, S, M, R, J
SKILL = 'AIM-002'  # A/B testing

L(1,
  know="Control and treatment; randomisation; hypothesis; primary metric; statistical significance; p-value and confidence interval basics; sample size intuition.",
  do="Explains how an A/B test works and reads a basic result.",
  indep="Reads tests with guidance.",
  scope="Single simple experiments.",
  oos="Power analysis, SRM and variance reduction (L2+).",
  mistakes=["Reading p-value as probability the variant is better", "Stopping when significant", "No pre-set primary metric"],
  subs=[("Design basics", "Control, treatment, randomisation."),
        ("Metrics", "Primary and secondary."),
        ("Statistics", "p-values and intervals."),
        ("Sample size", "Why size matters.")])

S(1, 1, 'recall', "Why are users randomly assigned to control and treatment?", [
  ("So groups differ only by the change", "Correct: randomisation removes confounding."),
  ("So the test finishes faster than a non-random one would", "Speed isn't the reason."),
  ("To hide the test from managers", "Not the purpose."),
  ("So results are always significant", "Randomisation doesn't guarantee that.")],
  k="randomisation", d=0.2, s=35)
S(1, 1, 'recall', "In an A/B test, the control group:", [
  ("Sees the existing experience", "Correct."),
  ("Sees the new feature first, before everyone else", "That's treatment."),
  ("Is excluded from metrics", "Control is measured."),
  ("Is the internal QA team", "Control is real users.")],
  k="control", d=0.15, s=35)
S(1, 2, 'recall', "Why choose a primary metric before the test starts?", [
  ("To avoid cherry-picking a winner", "Correct."),
  ("Because tools can't compute more than one metric at a time", "They can."),
  ("It makes the test cheaper", "Cost is unaffected."),
  ("It's a legal requirement", "Not generally.")],
  k="primary metric", d=0.25, s=35)
S(1, 3, 'recall', "p = 0.03 means:", [
  ("Data this extreme is unlikely if there's no effect", "Correct (3% under the null)."),
  ("There's a 97% chance the treatment beats control", "Common misreading."),
  ("The effect is 3%", "p isn't effect size."),
  ("3% of users saw the treatment", "Unrelated to allocation.")],
  k="p value", d=0.35, s=35)
S(1, 3, 'recall', "A 95% confidence interval for lift of [+0.5%, +2.1%] suggests:", [
  ("A positive effect, plausibly 0.5–2.1%", "Correct."),
  ("The lift is exactly 1.3% with certainty", "Intervals express uncertainty."),
  ("The test failed", "It excludes zero."),
  ("Negative lift", "Both bounds are positive.")],
  k="confidence interval", d=0.3, s=35)
S(1, 4, 'recall', "Why can't you conclude much from a test with 40 users per arm?", [
  ("Too little data to detect realistic effects", "Correct: low power."),
  ("Statistics only works with even numbers of users", "Nonsense."),
  ("Small tests are illegal", "They aren't."),
  ("Small tests are always significant", "Usually the opposite.")],
  k="small sample", d=0.2, s=35)
S(1, 2, 'recall', "Checkout conversion goes up but refunds also rise. Refund rate here is a:", [
  ("Guardrail metric", "Correct."),
  ("Primary metric that replaces conversion after the fact", "Switching post hoc is cherry-picking."),
  ("Vanity metric", "It's meaningful."),
  ("Randomisation unit", "That's who is assigned.")],
  k="guardrail", d=0.3, s=35)
S(1, 1, 'recall', "What is the randomisation unit in most web A/B tests?", [
  ("The user", "Correct (sometimes session or account)."),
  ("The server that handles each request", "Not typical."),
  ("The day of the week", "That's not random assignment."),
  ("The developer", "Not a unit.")],
  k="unit", d=0.25, s=35)
S(1, 3, 'recall', "Statistical significance at 0.05 means the threshold for false positives is:", [
  ("5% when there's no true effect", "Correct."),
  ("5% of users are wrongly assigned to groups", "Unrelated."),
  ("A 5% minimum lift", "That's an MDE idea."),
  ("95% power", "Power is separate.")],
  k="alpha", d=0.3, s=35)
S(1, 4, 'recall', "Detecting a smaller effect generally needs:", [
  ("A larger sample", "Correct."),
  ("A smaller sample so noise has less time to build up", "Wrong direction."),
  ("A shorter test", "Less data."),
  ("Fewer metrics", "Doesn't change power much.")],
  k="smaller effect", d=0.25, s=35)

L(2,
  know="Power analysis (alpha, power, MDE, baseline variance); test duration and weekly cycles; sample ratio mismatch checks; A/A tests; ratio metrics; multiple metrics and corrections; CUPED.",
  do="Designs and analyses standard A/B tests correctly.",
  indep="Runs tests independently.",
  scope="Product experiments.",
  oos="Diagnosing invalid tests (L3).",
  mistakes=["Running less than a full week", "Ignoring SRM", "Testing ten metrics without correction"],
  subs=[("Power and duration", "Sizing tests."),
        ("Validity checks", "SRM, A/A."),
        ("Analysis", "Ratio metrics, intervals."),
        ("Multiple comparisons", "Corrections."),
        ("Variance reduction", "CUPED.")])

S(2, 1, 'apply', "Baseline conversion is 4%; you want to detect a 5% relative lift with 80% power. What do you do first?", [
  ("Run a power calculation for sample size", "Correct."),
  ("Start the test and stop once the result is significant", "Peeking inflates errors."),
  ("Run for exactly one day", "Too short."),
  ("Use 100 users", "Far too few.")],
  k="power calc", d=0.3)
S(2, 1, 'apply', "Power analysis says 9 days. You plan:", [
  ("14 days to cover two full weekly cycles", "Correct: day-of-week effects."),
  ("9 days exactly, even if it ends on a Wednesday", "Misses weekly balance."),
  ("3 days", "Underpowered."),
  ("Until it looks good", "Peeking.")],
  k="weekly cycle", d=0.35)
S(2, 2, 'apply', "A 50/50 test has 101,000 vs 98,000 users. What check do you run?", [
  ("Chi-square test for sample ratio mismatch", "Correct: likely SRM."),
  ("None; the split is close enough to equal", "This gap is very significant at this scale."),
  ("Re-randomise mid-test", "Breaks the test."),
  ("Drop the larger group", "Invalid.")],
  k="srm check", d=0.4)
S(2, 2, 'apply', "Why run an A/A test on a new experimentation platform?", [
  ("To verify false-positive rate and assignment", "Correct."),
  ("To show stakeholders what a winning variant looks like", "A/A has no real variant."),
  ("To increase traffic", "No effect."),
  ("To skip power analysis", "Unrelated.")],
  k="aa test", d=0.3)
S(2, 3, 'apply', "Randomise by user but measure clicks per page view. What does the variance need?", [
  ("Delta method or user-level aggregation", "Correct: views aren't independent."),
  ("A standard t-test on page views as if independent", "Underestimates variance."),
  ("No adjustment ever", "Wrong."),
  ("Doubling alpha", "Not a fix.")],
  k="delta method", d=0.55)
S(2, 4, 'apply', "You test 20 metrics at alpha 0.05. One is significant. Concern?", [
  ("Expect ~1 false positive; correct for it", "Correct: e.g. Benjamini-Hochberg."),
  ("None; any significant metric is real", "Ignores multiplicity."),
  ("Increase alpha", "Worse."),
  ("Drop the primary metric", "Wrong.")],
  k="multiple testing", d=0.4)
S(2, 5, 'apply', "What does CUPED use to reduce variance?", [
  ("Pre-experiment data on the same metric", "Correct."),
  ("A larger treatment group taken from the control", "That's allocation."),
  ("Removing outliers only", "Different technique."),
  ("Post-test data", "Would bias it.")],
  k="cuped", d=0.5)
S(2, 3, 'apply', "Revenue per user has extreme outliers. A common approach?", [
  ("Cap (winsorise) values at a set percentile", "Correct, pre-registered."),
  ("Delete any user who spends more than average", "Biases results."),
  ("Ignore revenue", "Loses the metric."),
  ("Use the median of medians", "Not standard here.")],
  k="winsorise", d=0.4)
S(2, 1, 'apply', "What's the minimum detectable effect (MDE)?", [
  ("Smallest effect the test can reliably detect", "Correct, given power and alpha."),
  ("The smallest change a developer is allowed to ship", "Not MDE."),
  ("Maximum lift observed", "MDE is set before the test."),
  ("The p-value threshold", "That's alpha.")],
  k="mde", d=0.3)
S(2, 4, 'apply', "With three variants plus control, comparing each to control means:", [
  ("Three comparisons; adjust for multiplicity", "Correct."),
  ("One comparison, because they share the same control group", "Still three tests."),
  ("No analysis needed", "Wrong."),
  ("Merge all variants", "Loses information.")],
  k="multi arm", d=0.4)

L(3,
  know="Diagnosing SRM causes, novelty effects, peeking, interference and network effects, Simpson's paradox, bot traffic, triggered analysis, logging bugs.",
  do="Finds why experiment results are invalid or misleading and corrects the analysis.",
  indep="Diagnoses tests independently.",
  scope="Experimentation programmes.",
  oos="Experimentation strategy (L4-L5).",
  mistakes=["Trusting results with SRM", "Treating day-one lift as lasting", "Ignoring marketplace interference"],
  subs=[("SRM and logging", "Broken assignment."),
        ("Time effects", "Novelty and peeking."),
        ("Interference", "Spillover between units."),
        ("Segment paradoxes", "Simpson's paradox.")])

S(3, 1, 'analyse_debug', "SRM appears: treatment has 3% fewer users. Treatment page loads slower. Likely cause?", [
  ("Users drop before logging fires", "Correct: loss tied to treatment."),
  ("The random number generator prefers control", "Unlikely with standard hashing."),
  ("Too many metrics", "Doesn't cause SRM."),
  ("Alpha too low", "Unrelated.")],
  k="srm cause", d=0.5)
S(3, 2, 'analyse_debug', "A new UI shows +8% clicks in week one and +0.5% by week four. What's happening?", [
  ("Novelty effect fading", "Correct."),
  ("The statistics engine accumulated rounding errors", "Not plausible."),
  ("SRM", "Different symptom."),
  ("Seasonality only", "Possible, but novelty fits.")],
  k="novelty", d=0.4)
S(3, 2, 'analyse_debug', "A PM checks results daily and stops the first day p < 0.05. Problem?", [
  ("Peeking inflates false positives", "Correct: use sequential methods."),
  ("Checking daily slows down the analytics database", "Not the issue."),
  ("Nothing", "Error rate rises well above 5%."),
  ("p must be < 0.01", "Doesn't fix peeking.")],
  k="peeking", d=0.4)
S(3, 3, 'analyse_debug', "A ride-hailing test gives treatment riders a discount. Control riders' wait times rise. Problem?", [
  ("Interference via shared drivers", "Correct: consider switchback or cluster tests."),
  ("Control riders were assigned incorrectly by the hash", "Assignment isn't the cause."),
  ("Novelty", "Different issue."),
  ("Sample too large", "Not a problem.")],
  k="interference", d=0.55)
S(3, 4, 'analyse_debug', "Treatment wins on mobile and desktop separately but loses overall. Why?", [
  ("Simpson's paradox from mix differences", "Correct: check segment mix and SRM."),
  ("Mobile and desktop numbers are added up wrongly by default", "Arithmetic isn't the cause."),
  ("Alpha too high", "Unrelated."),
  ("Novelty", "Unrelated.")],
  k="simpson", d=0.55)
S(3, 1, 'analyse_debug', "A test shows a huge lift driven by a few accounts with thousands of sessions. Check?", [
  ("Bots or internal traffic", "Correct."),
  ("Whether those users simply love the new feature", "Possible, but verify first."),
  ("Increase sample", "Doesn't remove bots."),
  ("Nothing", "Risky.")],
  k="bots", d=0.4)
S(3, 3, 'analyse_debug', "Only 5% of users reach the changed checkout step, and the overall result is flat. What helps?", [
  ("Triggered analysis on exposed users", "Correct: dilution hides effects."),
  ("Reporting the flat overall result as final", "Diluted."),
  ("Doubling alpha", "Not valid."),
  ("Stopping the test", "Premature.")],
  k="triggered", d=0.5)
S(3, 1, 'analyse_debug', "Users switching devices see both variants. Effect on results?", [
  ("Contamination biases effects toward zero", "Correct."),
  ("It makes results stronger than reality", "Usually dilutes."),
  ("No effect", "It matters."),
  ("Causes p-values to be exactly 0.05", "Nonsense.")],
  k="contamination", d=0.45)
S(3, 4, 'analyse_debug', "After the test, the analyst finds one segment with p=0.01 among 30 segments. Ship for that segment?", [
  ("Treat it as a hypothesis to retest", "Correct: likely a false positive."),
  ("Ship immediately to that segment only", "Fishing."),
  ("Ship to all", "Not supported."),
  ("Ignore all segments forever", "Too strict.")],
  k="segment fishing", d=0.45)
S(3, 2, 'analyse_debug', "A pricing test ends during Black Friday week. Concern?", [
  ("Results may not generalise to normal weeks", "Correct."),
  ("Holiday traffic breaks the random assignment", "Assignment still works."),
  ("No concern", "External validity matters."),
  ("Too much power", "Not the concern.")],
  k="seasonality", d=0.35)

L(4,
  know="Experiment design choices (cluster, switchback, holdouts); sequential testing vs fixed horizon; Bayesian vs frequentist reporting; OEC; long-term effects; experimentation platforms.",
  do="Chooses designs and analysis approaches and reviews experiment plans.",
  indep="Leads experimentation for a product area.",
  scope="Multiple teams.",
  oos="Org-wide experimentation culture (L5).",
  mistakes=["User-level randomisation with network effects", "No long-term holdout", "Changing metrics after launch"],
  subs=[("Designs", "Cluster, switchback, holdout."),
        ("Analysis approaches", "Sequential, Bayesian."),
        ("Metrics strategy", "OEC and guardrails."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "A social feature affects friends of users. Which design?", [
  ("Cluster randomisation by network", "Correct."),
  ("Standard user-level randomisation with more traffic", "Interference remains."),
  ("Before/after", "Confounded."),
  ("No test", "Loses evidence.")],
  k="cluster design", d=0.5)
S(4, 2, 'tradeoff_scenario', "Stakeholders insist on checking results daily. Which approach?", [
  ("Sequential testing with valid stopping", "Correct."),
  ("Fixed-horizon test with daily stop checks", "Inflates errors."),
  ("No monitoring at all, including guardrails", "Unsafe."),
  ("Halve alpha", "Ad hoc.")],
  k="sequential", d=0.5)
S(4, 3, 'tradeoff_scenario', "Several teams optimise conflicting metrics. What helps?", [
  ("An agreed overall evaluation criterion", "Correct: OEC plus guardrails."),
  ("Each team picks the metric that makes its own change win", "Conflict."),
  ("No metrics", "No decisions."),
  ("Revenue only", "Ignores long-term health.")],
  k="oec", d=0.45)
S(4, 4, 'spot_the_flaw', "Review this plan. What's the flaw?", [
  ("Primary metric chosen after seeing data", "Correct."),
  ("Two weeks is too long for a test", "Reasonable."),
  ("50/50 is invalid", "Fine."),
  ("Nothing", "Post hoc metric choice biases.")],
  k="posthoc metric flaw", d=0.4,
  code="Run 50/50 for 2 weeks. Afterward, pick whichever of 12 metrics moved most as the headline.", lang="text")
S(4, 4, 'spot_the_flaw', "Review this marketplace test. Main concern?", [
  ("Buyer-level split with shared supply", "Correct: interference."),
  ("Discounts can't be tested", "They can."),
  ("Two weeks too short", "Not the main issue."),
  ("Nothing", "Spillover biases.")],
  k="marketplace flaw", d=0.5,
  code="Randomise buyers 50/50; treatment buyers get 20% off; same seller inventory for both", lang="text")
R(4, 1, "Order the steps of a well-run experiment.", [
  ("Write hypothesis and primary metric", "First."),
  ("Run power analysis", "Size."),
  ("Run test and check SRM", "Execute."),
  ("Analyse pre-registered metrics", "Decide.")],
  k="experiment order", d=0.35)
R(4, 3, "Order these from shortest to longest-term evidence of impact.", [
  ("Day-one metric", "Shortest."),
  ("Two-week test result", "Short."),
  ("Three-month holdout", "Longer."),
  ("Year-long holdout", "Longest.")],
  k="evidence horizon", d=0.35)
M(4, 3, "Which make good guardrail metrics for a checkout change? Select all that apply.", ok=[
  ("Page load time", "Correct."),
  ("Refund rate", "Correct."),
  ("Error rate", "Correct.")], bad=[
  ("Treatment group size", "That's an SRM check."),
  ("Number of developers", "Not a user metric.")],
  k="guardrails", d=0.35, s=100)
M(4, 2, "Which are true of Bayesian reporting? Select all that apply.", ok=[
  ("Gives probability statements on effects", "Correct."),
  ("Depends on prior choice", "Correct.")], bad=[
  ("Makes peeking free of all risk", "Not automatically."),
  ("Needs no data", "Wrong."),
  ("Always matches p-values", "Different framing.")],
  k="bayesian", d=0.5, s=100)
M(4, 1, "When is a switchback design useful? Select all that apply.", ok=[
  ("Marketplace pricing", "Correct."),
  ("Dispatch algorithms", "Correct.")], bad=[
  ("Button colour on a static page", "User-level works."),
  ("Email subject lines", "User-level works."),
  ("Font changes", "User-level works.")],
  k="switchback", d=0.5, s=100)

L(5,
  know="Experimentation culture; platform build vs buy; governance and ethics; metric frameworks; scaling velocity; long-term holdouts.",
  do="Sets experimentation strategy across an organisation.",
  indep="Leads experimentation enterprise-wide.",
  scope="Enterprise.",
  oos="Running individual tests (L1-L3).",
  mistakes=["HiPPO decisions", "No ethics review", "Platform without trust"],
  subs=[("Culture", "Decision-making."),
        ("Platform", "Build vs buy."),
        ("Ethics and governance", "Responsible testing."),
        ("Metrics framework", "OEC and long-term.")])

J(5, 1, 'case_study', "Leaders override test results with opinions. What do you do? Choose and justify.", [
  ("Pre-agreed decision rules and reviews", "Correct."),
  ("Stop running tests because leaders ignore them", "Gives up."),
  ("Hide results", "Erodes trust."),
  ("Let opinions decide", "No learning.")],
  rubric=[("Rules", 2, "Pre-agreed criteria", "Partial", "None"),
          ("Trust", 2, "Platform quality", "Partial", "None"),
          ("Sponsorship", 1, "Exec buy-in", "Brief", "None")],
  strong="Agree decision rules up front, publish trustworthy results and get executive sponsors to model the behaviour.",
  weak="Stop testing.", k="hippo", d=0.5)
J(5, 2, 'tradeoff_scenario', "Build or buy an experimentation platform? Choose and justify.", [
  ("Weigh scale, needs and ops cost", "Correct."),
  ("Build always, since vendors can't handle stats", "Many can."),
  ("Buy always, whatever the needs", "May not fit."),
  ("Spreadsheets", "Doesn't scale.")],
  rubric=[("Needs", 2, "Volume, methods", "Partial", "None"),
          ("Cost", 2, "Total cost", "Partial", "None"),
          ("Integration", 1, "Data stack", "Brief", "None")],
  strong="Compare test volume and method needs against vendor features and total cost, including data integration.",
  weak="Build.", k="build buy", d=0.5)
J(5, 3, 'case_study', "A team wants to test raising prices for some users. What governance applies? Choose and justify.", [
  ("Ethics and legal review before launch", "Correct."),
  ("Launch quietly and let the results decide", "Risky."),
  ("Ban all pricing tests", "Overly strict."),
  ("Ask engineering", "Wrong owners.")],
  rubric=[("Review", 2, "Ethics, legal", "Partial", "None"),
          ("Fairness", 2, "Customer impact", "Partial", "None"),
          ("Transparency", 1, "Policy", "Brief", "None")],
  strong="Require ethics and legal review covering fairness and customer impact, with a clear policy.",
  weak="Launch quietly.", k="ethics", d=0.55)
J(5, 4, 'tradeoff_scenario', "Short tests keep shipping wins that don't add up over a year. What do you change? Choose and justify.", [
  ("Long-term holdouts and leading indicators", "Correct."),
  ("Run even shorter tests so more ideas ship", "Worse."),
  ("Stop testing", "Loses learning."),
  ("Trust the sum of lifts", "Overstated.")],
  rubric=[("Holdout", 2, "Long-term", "Partial", "None"),
          ("Metrics", 2, "Validated proxies", "Partial", "None"),
          ("Review", 1, "Cumulative impact", "Brief", "None")],
  strong="Use long-term holdouts to measure cumulative impact and validate short-term metrics as proxies.",
  weak="Shorter tests.", k="holdout strategy", d=0.55)
J(5, 1, 'case_study', "Experiment velocity is low: one test per month. What do you do? Choose and justify.", [
  ("Self-serve platform and templates", "Correct."),
  ("Require VP sign-off on every single test", "Slower."),
  ("Skip analysis", "Unsafe."),
  ("Fewer metrics only", "Minor.")],
  rubric=[("Tooling", 2, "Self-serve", "Partial", "None"),
          ("Process", 2, "Lightweight review", "Partial", "None"),
          ("Training", 1, "Skills", "Brief", "None")],
  strong="Provide self-serve tooling and templates, lighten review for low-risk tests, and train teams.",
  weak="More sign-offs.", k="velocity", d=0.45)
S(5, 3, 'strategy_standards', "Which tests need extra review?", [
  ("Pricing, sensitive or vulnerable-user tests", "Correct."),
  ("Every test, including colour changes, by the board", "Overkill."),
  ("None", "Ethics risk."),
  ("Only failed tests", "Wrong focus.")],
  k="review scope", d=0.35)
S(5, 4, 'strategy_standards', "What should an organisation's OEC capture?", [
  ("Long-term value with guardrails", "Correct."),
  ("Whatever the most senior person cares about this quarter", "Unstable."),
  ("Clicks only", "Gameable."),
  ("Page views", "Gameable.")],
  k="oec standard", d=0.4)
S(5, 2, 'strategy_standards', "What must an experimentation platform do to be trusted?", [
  ("Automated SRM and A/A validation", "Correct."),
  ("Show green results on the dashboard by default", "Misleading."),
  ("Hide p-values", "Opaque."),
  ("Run only A/A tests", "Pointless.")],
  k="platform trust", d=0.4)
M(5, 1, "Which build a healthy experimentation culture? Select all that apply.", ok=[
  ("Sharing failed tests", "Correct."),
  ("Pre-registered decisions", "Correct."),
  ("Executive sponsorship", "Correct.")], bad=[
  ("Punishing flat results", "Discourages testing."),
  ("Hiding negative results", "Biases learning.")],
  k="culture", d=0.35, s=110)
M(5, 3, "Which belong in an experimentation policy? Select all that apply.", ok=[
  ("Ethics review criteria", "Correct."),
  ("Data privacy rules", "Correct.")], bad=[
  ("Mandatory wins per quarter", "Encourages fishing."),
  ("No documentation", "Untraceable."),
  ("Unlimited peeking", "Inflates errors.")],
  k="policy", d=0.4, s=110)
