from dsl import L, S, M, R, J
SKILL = 'AIM-064'  # Model monitoring

L(1,
  know="Why deployed models degrade; data drift vs concept drift; prediction and input monitoring; operational metrics (latency, errors); ground-truth delay; alerts.",
  do="Explains what to monitor for a deployed model and reads a monitoring dashboard.",
  indep="Reads dashboards with guidance.",
  scope="A single deployed model.",
  oos="Drift statistics, thresholds and root-cause analysis (L2+).",
  mistakes=["Monitoring only uptime", "Assuming accuracy stays constant", "Confusing data drift with concept drift"],
  subs=[("Why monitor", "Degradation after deployment."),
        ("Drift types", "Data vs concept drift."),
        ("What to watch", "Inputs, outputs, performance, ops."),
        ("Alerts", "Acting on signals.")])

S(1, 1, 'recall', "Why can a model's accuracy fall after deployment even if its code hasn't changed?", [
  ("The real-world data changes over time", "Correct: drift."),
  ("Model weights slowly decay while stored on disk", "Weights don't decay."),
  ("Servers get slower", "Affects latency, not accuracy."),
  ("Users read the code", "Irrelevant.")],
  k="why degrade", d=0.2, s=35)
S(1, 2, 'recall', "The distribution of an input feature shifts, e.g. more young customers. This is:", [
  ("Data (covariate) drift", "Correct."),
  ("Concept drift, by definition of any shift in inputs", "Concept drift is the input-label relationship."),
  ("Overfitting", "A training issue."),
  ("Label leakage", "A training issue.")],
  k="data drift", d=0.3, s=35)
S(1, 2, 'recall', "Fraudsters change tactics, so the same features now mean different outcomes. This is:", [
  ("Concept drift", "Correct."),
  ("Data drift in the feature store's storage format", "Not a format issue."),
  ("Latency", "Operational."),
  ("Underfitting", "A training issue.")],
  k="concept drift", d=0.3, s=35)
S(1, 3, 'recall', "Why monitor prediction distributions when labels arrive weeks later?", [
  ("They give an early warning signal", "Correct."),
  ("They replace the need to ever measure accuracy", "Labels still matter."),
  ("They reduce latency", "Unrelated."),
  ("They're required by Python", "Nonsense.")],
  k="prediction dist", d=0.3, s=35)
S(1, 3, 'recall', "Which is an operational metric for a model API?", [
  ("p95 latency", "Correct."),
  ("Feature importance computed during training", "Training artefact."),
  ("Training loss", "Training metric."),
  ("Number of features", "Static property.")],
  k="ops metric", d=0.2, s=35)
S(1, 1, 'recall', "Ground-truth delay means:", [
  ("True outcomes arrive after predictions", "Correct: e.g. loan defaults."),
  ("The model takes a long time to answer each request", "That's latency."),
  ("Labels are wrong", "That's label noise."),
  ("Training is slow", "Unrelated.")],
  k="label delay", d=0.3, s=35)
S(1, 4, 'recall', "A drift alert fires. What's a sensible first step?", [
  ("Investigate the cause", "Correct."),
  ("Retrain automatically on whatever data arrived today", "May learn a bug."),
  ("Delete the alert", "Ignores it."),
  ("Turn the model off", "Premature.")],
  k="alert first step", d=0.3, s=35)
S(1, 3, 'recall', "A sudden spike in null values for a feature most likely signals:", [
  ("An upstream data pipeline issue", "Correct."),
  ("Customers changing their behaviour overnight", "Unlikely to cause nulls."),
  ("Model overfitting", "Training issue."),
  ("Concept drift", "Not nulls.")],
  k="nulls spike", d=0.25, s=35)
S(1, 4, 'recall', "Why avoid alerting on every tiny metric fluctuation?", [
  ("Alert fatigue makes people ignore alerts", "Correct."),
  ("Monitoring tools charge per alert sent", "Not the main reason."),
  ("Small changes are always fine", "Not always."),
  ("Alerts slow the model", "They don't.")],
  k="alert fatigue", d=0.25, s=35)
S(1, 1, 'recall', "Model monitoring differs from ordinary app monitoring because it also tracks:", [
  ("Data and prediction quality", "Correct."),
  ("CPU usage of the database server only", "That's infra."),
  ("Number of developers", "Irrelevant."),
  ("Log file sizes", "Infra.")],
  k="ml vs app", d=0.25, s=35)

L(2,
  know="Drift statistics (PSI, KS test, Jensen-Shannon, chi-square); reference windows; thresholds; segment monitoring; training-serving skew checks; logging predictions and features; performance once labels arrive; tools.",
  do="Sets up drift and performance monitoring with sensible references and thresholds.",
  indep="Implements monitoring for team models.",
  scope="Team models in production.",
  oos="Root-cause diagnosis of degradation (L3).",
  mistakes=["Comparing to a non-representative reference", "Not logging features at inference", "One global threshold for all features"],
  subs=[("Drift statistics", "PSI, KS, chi-square."),
        ("Reference and thresholds", "Baselines and alert levels."),
        ("Logging", "What to capture."),
        ("Performance tracking", "Labels and segments."),
        ("Skew", "Training-serving skew.")])

S(2, 1, 'apply', "Which statistic is widely used in credit scoring to measure shift between two binned distributions?", [
  ("Population Stability Index (PSI)", "Correct."),
  ("R-squared between training and production means", "Not a drift measure."),
  ("F1 score", "Classification metric."),
  ("Mean absolute error", "Regression metric.")],
  k="psi", d=0.3)
S(2, 1, 'apply', "A common rule of thumb reads PSI above about 0.25 as:", [
  ("Significant shift", "Correct (0.1–0.25 moderate)."),
  ("No shift; values under 1 are always stable", "Wrong scale."),
  ("Perfect stability", "That's near 0."),
  ("Model accuracy of 25%", "PSI isn't accuracy.")],
  k="psi threshold", d=0.4, fact=True)
S(2, 1, 'apply', "Which test compares two samples of a continuous feature?", [
  ("Two-sample Kolmogorov-Smirnov", "Correct."),
  ("Chi-square on raw continuous values without binning", "Needs categories."),
  ("Accuracy", "Not a test."),
  ("Pearson correlation of IDs", "Meaningless.")],
  k="ks test", d=0.35)
S(2, 2, 'apply', "What's a good default reference window for drift checks?", [
  ("The training or validation data", "Correct (or a stable recent window)."),
  ("The single most recent hour of production traffic", "Too noisy."),
  ("A random public dataset", "Unrelated."),
  ("No reference", "Drift needs a baseline.")],
  k="reference", d=0.3)
S(2, 2, 'apply', "With 300 features, KS tests on millions of rows flag nearly everything. Fix?", [
  ("Use effect-size thresholds and prioritise key features", "Correct."),
  ("Lower the p-value cut-off to 0.05 for every feature", "Still over-flags at scale."),
  ("Ignore drift", "Unsafe."),
  ("Monitor only one feature", "Too narrow.")],
  k="large n", d=0.5)
S(2, 3, 'apply', "What should the inference service log for monitoring?", [
  ("Features, prediction, model version, ID", "Correct."),
  ("Only the final prediction label without any context", "Can't diagnose."),
  ("Nothing, to save storage", "No monitoring."),
  ("The training code", "Not inference data.")],
  k="log fields", d=0.3)
S(2, 3, 'apply', "Why log a request ID with each prediction?", [
  ("To join predictions to later labels", "Correct."),
  ("To make the predictions more accurate", "No effect."),
  ("For billing", "Not the reason."),
  ("For encryption", "Unrelated.")],
  k="join labels", d=0.25)
S(2, 4, 'apply', "Overall AUC is stable but a new region's accuracy is poor. What should monitoring include?", [
  ("Segment-level metrics", "Correct."),
  ("Only the global average, recomputed more frequently", "Hides segments."),
  ("Fewer metrics", "Hides it."),
  ("Latency", "Unrelated.")],
  k="segments", d=0.35)
S(2, 5, 'apply', "Training used a feature computed in SQL; serving computes it in Java. What should you check?", [
  ("Training-serving skew on that feature", "Correct."),
  ("Whether Java runs models faster than Python", "Irrelevant."),
  ("Concept drift", "Not the issue."),
  ("Label delay", "Unrelated.")],
  k="skew", d=0.4)
S(2, 4, 'apply', "Labels arrive 60 days late for a loan model. How do you track performance meanwhile?", [
  ("Proxy metrics plus drift checks", "Correct."),
  ("Assume accuracy is unchanged until the labels arrive", "Blind."),
  ("Retrain daily", "Without labels?"),
  ("Shut the model down", "Overreaction.")],
  k="proxy metrics", d=0.4)

L(3,
  know="Root-causing degradation: pipeline bugs vs real drift, seasonality, feedback loops, upstream schema changes, unit changes, label quality; distinguishing alert noise.",
  do="Diagnoses why a model degraded and selects fixes.",
  indep="Investigates production model issues independently.",
  scope="Production ML systems.",
  oos="Monitoring strategy (L4-L5).",
  mistakes=["Retraining on corrupted data", "Mistaking seasonality for drift", "Ignoring feedback loops"],
  subs=[("Pipeline issues", "Schema and unit changes."),
        ("Real drift", "Behaviour changes."),
        ("Feedback loops", "Model affects data."),
        ("Noise vs signal", "Seasonality and false alarms.")])

S(3, 1, 'analyse_debug', "A price feature suddenly drifts 100x; the upstream team changed it from rupees to paise. Fix?", [
  ("Fix the unit at source or in features", "Correct: not retraining."),
  ("Retrain on the new data so the model adapts", "Learns a bug."),
  ("Ignore it", "Bad predictions."),
  ("Raise the threshold", "Hides it.")],
  k="unit change", d=0.4)
S(3, 2, 'analyse_debug', "Demand forecast errors rise every December and recover in January. Diagnosis?", [
  ("Seasonality the model doesn't capture", "Correct."),
  ("Random server failures that happen every winter", "Not plausible."),
  ("Concept drift needing a new model each month", "Overreaction."),
  ("Data leakage", "Unrelated.")],
  k="seasonality", d=0.35)
S(3, 3, 'analyse_debug', "A recommender only learns from clicks on items it showed, and variety shrinks over time. Cause?", [
  ("Feedback loop", "Correct: add exploration."),
  ("Users have stopped liking variety on their own", "Model-driven."),
  ("Latency", "Unrelated."),
  ("Too many features", "Unrelated.")],
  k="feedback loop", d=0.45)
S(3, 1, 'analyse_debug', "A categorical feature shows a new value 'UNKNOWN' for 30% of rows after a release. Most likely?", [
  ("Upstream mapping or schema change", "Correct."),
  ("30% of customers changed category overnight", "Implausible."),
  ("Model overfitting", "Training issue."),
  ("Label delay", "Unrelated.")],
  k="unknown category", d=0.35)
S(3, 2, 'analyse_debug', "Fraud model recall drops; inputs look stable. Labels show new fraud patterns. Diagnosis?", [
  ("Concept drift; retrain with new labels", "Correct."),
  ("Data drift, since input distributions must have moved", "Inputs are stable."),
  ("Latency issue", "Unrelated."),
  ("Pipeline bug", "Inputs look fine.")],
  k="concept vs data", d=0.45)
S(3, 4, 'analyse_debug', "Drift alerts fire every Monday and clear by Wednesday. What do you change?", [
  ("Compare to the same weekday reference", "Correct."),
  ("Disable monitoring on Mondays permanently", "Blind spot."),
  ("Retrain every Monday", "Wasteful."),
  ("Lower thresholds", "More noise.")],
  k="weekday pattern", d=0.4)
S(3, 3, 'analyse_debug', "A credit model approves fewer people, so labels come only from approved applicants. Effect?", [
  ("Selection bias in new training data", "Correct."),
  ("Better labels, because approved customers are more reliable", "Biased sample."),
  ("No effect", "It matters."),
  ("Faster training", "Irrelevant.")],
  k="selection bias", d=0.5)
S(3, 1, 'analyse_debug', "Accuracy drops after a model update, but only for requests through one API client. Check first?", [
  ("That client's feature payloads", "Correct."),
  ("Whether the model dislikes that client's users", "Data first."),
  ("GPU type", "Unlikely."),
  ("Training seed", "Unlikely.")],
  k="client payload", d=0.35)
S(3, 4, 'analyse_debug', "A drift alert fires on a feature with near-zero importance. Priority?", [
  ("Low; log and watch", "Correct."),
  ("Highest, since any drift means the model is broken", "Not necessarily."),
  ("Retrain immediately", "Unnecessary."),
  ("Delete the feature now", "Premature.")],
  k="low importance", d=0.35)
S(3, 2, 'analyse_debug', "After a marketing campaign, new users differ greatly from training users. Accuracy for them is low. Fix?", [
  ("Retrain or adapt with new-segment data", "Correct."),
  ("Stop the marketing campaign", "Not your call."),
  ("Ignore errors for the new users", "Bad experience."),
  ("Lower alert thresholds", "Doesn't fix.")],
  k="new segment", d=0.35)

L(4,
  know="Monitoring architecture; retraining triggers vs schedules; shadow and canary deployments; champion-challenger; SLOs for models; tooling choices; ownership.",
  do="Designs monitoring and retraining strategy and reviews setups.",
  indep="Leads model operations for a team.",
  scope="Multiple production models.",
  oos="Enterprise model risk strategy (L5).",
  mistakes=["Blind scheduled retraining", "No rollback", "Monitoring without owners"],
  subs=[("Retraining strategy", "Triggers vs schedules."),
        ("Safe rollout", "Shadow and canary."),
        ("SLOs and ownership", "Operating models."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "Retrain on a schedule or on triggers?", [
  ("Triggers with a schedule backstop", "Correct."),
  ("Daily schedule regardless of data quality or drift", "May learn bad data."),
  ("Never retrain", "Degrades."),
  ("Only when customers complain", "Too late.")],
  k="retrain policy", d=0.45)
S(4, 2, 'tradeoff_scenario', "How do you test a new model on live traffic without affecting users?", [
  ("Shadow deployment", "Correct: predictions logged, not used."),
  ("Replace the current model for everyone and watch", "Risky."),
  ("Offline test only", "Misses live data."),
  ("Ask users", "Not practical.")],
  k="shadow", d=0.4)
S(4, 3, 'tradeoff_scenario', "What should a model SLO include?", [
  ("Latency, availability and quality", "Correct."),
  ("Only uptime, since quality is the data team's job", "Misses quality."),
  ("Lines of code", "Irrelevant."),
  ("Training cost", "Not an SLO.")],
  k="model slo", d=0.4)
S(4, 4, 'spot_the_flaw', "Review this retraining pipeline. What's the flaw?", [
  ("No validation gate before deploy", "Correct."),
  ("Nightly retraining is never acceptable", "Can be fine."),
  ("Last 30 days is too little data", "Depends."),
  ("Nothing", "Bad data deploys automatically.")],
  k="retrain flaw", d=0.4,
  code="Nightly: pull last 30 days -> retrain -> deploy to 100% traffic", lang="text")
S(4, 4, 'spot_the_flaw', "Review this monitoring setup. What's missing?", [
  ("Data and prediction quality checks", "Correct."),
  ("Grafana can't show model metrics", "It can."),
  ("Too many alerts", "Not shown."),
  ("Nothing", "Model-specific issues go unseen.")],
  k="monitor flaw", d=0.35,
  code="Dashboards: CPU, memory, HTTP 5xx, p95 latency. Alerts: 5xx > 1%", lang="text")
R(4, 2, "Order a safe model rollout.", [
  ("Offline evaluation", "First."),
  ("Shadow deployment", "Live, no impact."),
  ("Canary to a small share", "Limited impact."),
  ("Full rollout", "Last.")],
  k="rollout order", d=0.35)
R(4, 1, "Order the response to a confirmed drift incident.", [
  ("Confirm with data checks", "First."),
  ("Find root cause", "Diagnose."),
  ("Fix pipeline or retrain", "Remediate."),
  ("Validate and redeploy", "Restore.")],
  k="incident order", d=0.35)
M(4, 3, "Who or what should every production model have? Select all that apply.", ok=[
  ("A named owner", "Correct."),
  ("Alert routing", "Correct."),
  ("A rollback path", "Correct.")], bad=[
  ("Unlimited auto-deploys", "Risky."),
  ("No documentation", "Unsupportable.")],
  k="model must haves", d=0.35, s=100)
M(4, 2, "Which are true of champion-challenger? Select all that apply.", ok=[
  ("Challenger is compared on live data", "Correct."),
  ("Promotion follows evidence", "Correct.")], bad=[
  ("Challenger always wins", "Not guaranteed."),
  ("Needs no metrics", "Wrong."),
  ("Replaces monitoring", "Complements it.")],
  k="champion challenger", d=0.4, s=100)
M(4, 1, "Which are good retraining triggers? Select all that apply.", ok=[
  ("Sustained performance drop", "Correct."),
  ("Significant drift on key features", "Correct.")], bad=[
  ("A single noisy alert", "Too sensitive."),
  ("A new intern joining", "Irrelevant."),
  ("Pipeline data failure", "Fix data first.")],
  k="triggers", d=0.4, s=100)

L(5,
  know="Model risk management; monitoring standards across the portfolio; regulatory expectations; tooling strategy; cost of monitoring; incident governance.",
  do="Sets enterprise monitoring standards and model risk practice.",
  indep="Leads enterprise ML operations.",
  scope="Enterprise model portfolio.",
  oos="Computing PSI (L2).",
  mistakes=["Same monitoring depth for every model", "No model inventory", "No incident review"],
  subs=[("Risk tiers", "Proportionate monitoring."),
        ("Standards", "Minimum requirements."),
        ("Tooling", "Platform choices."),
        ("Governance", "Incidents and audit.")])

J(5, 1, 'case_study', "300 models in production, monitoring varies wildly. What do you do? Choose and justify.", [
  ("Tier models by risk with monitoring per tier", "Correct."),
  ("Apply the strictest monitoring to every model", "Costly."),
  ("Monitor none", "Unsafe."),
  ("Let teams decide", "Inconsistent.")],
  rubric=[("Tiering", 2, "Risk-based tiers", "Partial", "None"),
          ("Standards", 2, "Per-tier minimums", "Partial", "None"),
          ("Inventory", 1, "Model register", "Brief", "None")],
  strong="Build a model inventory, tier by risk, and set per-tier monitoring minimums.",
  weak="Strictest for all.", k="tiering", d=0.5)
J(5, 3, 'tradeoff_scenario', "Build a monitoring platform or buy one? Choose and justify.", [
  ("Compare needs, integration and total cost", "Correct."),
  ("Build, because no vendor understands our data", "Assumption."),
  ("Buy the first tool demoed", "Unassessed."),
  ("Neither", "No monitoring.")],
  rubric=[("Needs", 2, "Coverage", "Partial", "None"),
          ("Cost", 2, "Total cost", "Partial", "None"),
          ("Integration", 1, "Stack fit", "Brief", "None")],
  strong="Assess coverage needs against tools, including integration and total cost of ownership.",
  weak="Build.", k="monitor build buy", d=0.5)
J(5, 4, 'case_study', "A biased credit model ran unnoticed for months. What governance changes? Choose and justify.", [
  ("Fairness monitoring and incident reviews", "Correct."),
  ("Fire the data scientist who built it", "Blame, not fix."),
  ("Stop using ML", "Overreaction."),
  ("Hide it", "Unethical.")],
  rubric=[("Monitoring", 2, "Fairness metrics", "Partial", "None"),
          ("Review", 2, "Blameless incidents", "Partial", "None"),
          ("Accountability", 1, "Owners", "Brief", "None")],
  strong="Add fairness metrics to monitoring, run blameless reviews, and make owners accountable.",
  weak="Fire someone.", k="fairness incident", d=0.55)
J(5, 2, 'tradeoff_scenario', "What minimum monitoring standard applies to all models? Choose and justify.", [
  ("Ops, input quality, drift, performance, owner", "Correct."),
  ("Uptime only, with anything more left optional", "Misses quality."),
  ("None", "Unsafe."),
  ("Everything at max detail", "Costly.")],
  rubric=[("Coverage", 2, "Key dimensions", "Partial", "None"),
          ("Proportion", 2, "Tier depth", "Partial", "None"),
          ("Owner", 1, "Named owner", "Brief", "None")],
  strong="Require operational, data-quality, drift and performance monitoring plus a named owner, deeper for higher tiers.",
  weak="Uptime only.", k="min standard", d=0.45)
J(5, 1, 'case_study', "Monitoring costs exceed model value for low-risk models. What do you do? Choose and justify.", [
  ("Lighter monitoring for low-risk tiers", "Correct."),
  ("Keep full monitoring everywhere regardless of cost", "Wasteful."),
  ("Turn off all monitoring", "Unsafe."),
  ("Retire all models", "Overreaction.")],
  rubric=[("Proportion", 2, "Risk-based", "Partial", "None"),
          ("Sampling", 2, "Sampled logging", "Partial", "None"),
          ("Review", 1, "Periodic", "Brief", "None")],
  strong="Use lighter, sampled monitoring for low-risk models with periodic review.",
  weak="Full everywhere.", k="monitor cost", d=0.5)
S(5, 4, 'strategy_standards', "What should a model incident review produce?", [
  ("Root cause and preventive actions", "Correct."),
  ("A list of people to blame for the outage", "Blame culture."),
  ("Nothing", "No learning."),
  ("A new model", "Not necessarily.")],
  k="incident output", d=0.3)
S(5, 2, 'strategy_standards', "Regulators ask how you know a model still performs. What do you show?", [
  ("Ongoing monitoring evidence", "Correct."),
  ("The original validation report from launch day", "Outdated."),
  ("Code", "Not evidence."),
  ("Nothing", "Fails review.")],
  k="regulator", d=0.35)
S(5, 1, 'strategy_standards', "Which models need the deepest monitoring?", [
  ("High-impact decisions on people or money", "Correct."),
  ("The newest models, whatever they're used for", "Age isn't risk."),
  ("Cheapest ones", "Wrong criterion."),
  ("Internal demos", "Low risk.")],
  k="deepest", d=0.3)
M(5, 4, "Which belong in model risk governance? Select all that apply.", ok=[
  ("Model inventory", "Correct."),
  ("Independent validation", "Correct."),
  ("Incident reviews", "Correct.")], bad=[
  ("Unrecorded models", "Ungoverned."),
  ("Self-approval", "No independence.")],
  k="risk governance", d=0.35, s=110)
M(5, 3, "Which reduce monitoring cost sensibly? Select all that apply.", ok=[
  ("Sampled logging for low tiers", "Correct."),
  ("Shared platform", "Correct.")], bad=[
  ("Disabling alerts", "Unsafe."),
  ("Deleting logs daily", "Loses evidence."),
  ("No owners", "Unsupportable.")],
  k="cost levers", d=0.4, s=110)
