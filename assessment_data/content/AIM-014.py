from dsl import L, S, M, R, J
SKILL = 'AIM-014'  # Model evaluation & validation

L(1,
  know="Train, validation and test sets; overfitting; confusion matrix; accuracy, precision, recall; MAE and RMSE; baselines.",
  do="Splits data correctly and reports standard metrics for a model.",
  indep="Evaluates models with guidance.",
  scope="Single models on clean data.",
  oos="Cross-validation design, leakage diagnosis, calibration (L2+).",
  mistakes=["Reporting training accuracy", "Accuracy on imbalanced data", "No baseline"],
  subs=[("Splits", "Train/validation/test."),
        ("Classification metrics", "Confusion matrix family."),
        ("Regression metrics", "MAE, RMSE."),
        ("Baselines", "Comparisons.")])

S(1, 1, 'recall', "Why keep a test set untouched until the end?", [
  ("For an unbiased estimate of performance on new data", "Correct."),
  ("Because test data is lower quality than training data", "It isn't."),
  ("To save compute during training", "Not the reason."),
  ("Libraries require it", "Not required.")],
  k="test set", d=0.2, s=35)
S(1, 1, 'recall', "Training accuracy 99%, test accuracy 70%. This suggests:", [
  ("Overfitting", "Correct."),
  ("Underfitting, since test accuracy is the lower one", "Underfitting shows low training accuracy too."),
  ("Data drift", "Not from this split alone."),
  ("A perfect model", "The gap says otherwise.")],
  k="overfit", d=0.2, s=35)
S(1, 2, 'recall', "Precision answers:", [
  ("Of predicted positives, how many were right", "Correct."),
  ("Of actual positives, how many the model found", "That's recall."),
  ("Overall share of correct predictions", "That's accuracy."),
  ("How fast the model runs", "Not a quality metric.")],
  k="precision", d=0.25, s=35)
S(1, 2, 'recall', "Recall answers:", [
  ("Of actual positives, how many were found", "Correct."),
  ("Of predicted positives, how many were right", "That's precision."),
  ("Average error size", "Regression."),
  ("Share of negatives", "Class balance.")],
  k="recall", d=0.25, s=35)
S(1, 2, 'recall', "Only 1% of transactions are fraud. A model predicting 'not fraud' always has 99% accuracy. Lesson?", [
  ("Accuracy misleads on imbalanced data", "Correct."),
  ("The model is excellent and ready to deploy", "It finds no fraud."),
  ("Fraud models need 100% accuracy", "Not the lesson."),
  ("Use RMSE", "Regression metric.")],
  k="imbalance", d=0.25, s=35)
S(1, 3, 'recall', "Which regression metric penalises large errors more heavily?", [
  ("RMSE", "Correct: squaring weights large errors."),
  ("MAE, because it uses absolute values", "MAE treats errors linearly."),
  ("Accuracy", "Classification."),
  ("Recall", "Classification.")],
  k="rmse", d=0.3, s=35)
S(1, 3, 'recall', "MAE of 5 for house prices in lakhs means:", [
  ("Predictions are off by 5 lakh on average", "Correct."),
  ("5% of predictions are wrong", "Not a percentage."),
  ("The model is 5 times better than average", "Not a ratio."),
  ("Errors are always exactly 5 lakh", "It's an average.")],
  k="mae read", d=0.25, s=35)
S(1, 4, 'recall', "Why compare a model with a simple baseline like 'predict the mean'?", [
  ("To show the model adds value", "Correct."),
  ("Baselines are always more accurate than models", "Not necessarily."),
  ("Regulators ban models without them", "Not the main reason."),
  ("To use fewer features", "Unrelated.")],
  k="baseline", d=0.2, s=35)
S(1, 2, 'recall', "In a confusion matrix, a false negative is:", [
  ("An actual positive predicted as negative", "Correct."),
  ("An actual negative predicted as positive", "False positive."),
  ("A correct negative", "True negative."),
  ("A missing value", "Not a matrix cell.")],
  k="false negative", d=0.2, s=35)
S(1, 4, 'recall', "A sales forecast beats a 'same as last week' baseline by 1%. What's the takeaway?", [
  ("Small gain; weigh it against complexity", "Correct."),
  ("A huge success that proves the model works everywhere", "Overclaims."),
  ("The model is broken", "Not shown."),
  ("Baselines don't matter", "They do.")],
  k="baseline gain", d=0.3, s=35)

L(2,
  know="k-fold and stratified CV; time-series splits; group splits; ROC-AUC vs PR-AUC; F1 and F-beta; threshold selection; calibration curves; hyperparameter tuning on validation data; confidence intervals via bootstrap.",
  do="Designs validation schemes and selects metrics and thresholds for the business problem.",
  indep="Evaluates team models independently.",
  scope="Team ML projects.",
  oos="Diagnosing leakage and misleading results (L3).",
  mistakes=["Random splits on time series", "ROC-AUC for rare positives", "Tuning on the test set"],
  subs=[("Cross-validation", "k-fold, stratified."),
        ("Special splits", "Time and group splits."),
        ("Ranking metrics", "ROC-AUC, PR-AUC."),
        ("Thresholds", "Cost-based choice."),
        ("Calibration and uncertainty", "Probabilities and intervals.")])

S(2, 1, 'apply', "A classification dataset has 5% positives and 2,000 rows. Which CV is appropriate?", [
  ("Stratified k-fold", "Correct: keeps class ratio per fold."),
  ("Plain k-fold without shuffling on sorted data", "Folds may lack positives."),
  ("A single 50/50 split", "High variance."),
  ("Leave-one-out always", "Costly, high variance.")],
  k="stratified", d=0.3)
S(2, 2, 'apply', "Forecasting next month's demand. How do you validate?", [
  ("Time-based splits training on past, testing on future", "Correct."),
  ("Random k-fold across all months", "Leaks the future."),
  ("Test on the same months used for training", "Optimistic."),
  ("Skip validation and monitor in production", "Unsafe.")],
  k="time split", d=0.3)
S(2, 2, 'apply', "Medical images: several images per patient. How do you split?", [
  ("Group split by patient", "Correct: no patient in both sets."),
  ("Random split by image for maximum training data", "Leaks patient features."),
  ("Split by file name order", "Arbitrary."),
  ("Stratify by image size", "Not the issue.")],
  k="group split", d=0.4)
S(2, 3, 'apply', "With 0.5% positives, which summary metric is more informative?", [
  ("PR-AUC", "Correct: focuses on the rare class."),
  ("ROC-AUC, which ignores class imbalance entirely", "Can look high while precision is poor."),
  ("Accuracy", "Misleading."),
  ("MAE", "Regression.")],
  k="pr auc", d=0.45)
S(2, 4, 'apply', "Missing a fraud costs ₹50,000; a false alarm costs ₹200 of review. How do you set the threshold?", [
  ("Minimise expected cost on validation data", "Correct."),
  ("Always 0.5, because that is the default", "Ignores costs."),
  ("Maximise accuracy", "Ignores costs."),
  ("Maximise precision", "Misses fraud.")],
  k="cost threshold", d=0.4)
S(2, 4, 'apply', "Recall matters twice as much as precision. Which metric fits?", [
  ("F-beta with beta = 2", "Correct."),
  ("F1, which weights them equally", "Not the stated priority."),
  ("Precision only", "Wrong emphasis."),
  ("Accuracy", "Wrong metric.")],
  k="f beta", d=0.4)
S(2, 5, 'apply', "Predicted probabilities are used to price insurance. What must you check?", [
  ("Calibration", "Correct: e.g. reliability curve, Brier score."),
  ("Only ROC-AUC, since ranking is all that matters", "Pricing needs true probabilities."),
  ("Training time", "Irrelevant."),
  ("Number of features", "Irrelevant.")],
  k="calibration", d=0.45)
S(2, 1, 'apply', "Where should hyperparameter tuning happen?", [
  ("On validation folds", "Correct."),
  ("On the test set, picking whatever scores highest there", "Biases the final estimate."),
  ("On training data scores", "Overfits."),
  ("Nowhere", "Leaves performance on the table.")],
  k="tune where", d=0.3)
S(2, 5, 'apply', "You report AUC 0.83 on a 400-row test set. How do you express uncertainty?", [
  ("Bootstrap a confidence interval", "Correct."),
  ("Round to 0.8 to sound modest", "Not uncertainty."),
  ("Report more decimals", "False precision."),
  ("No need", "Small sets vary.")],
  k="bootstrap", d=0.4)
S(2, 3, 'apply', "ROC-AUC = 0.5 means:", [
  ("No better than random ranking", "Correct."),
  ("Half of all predictions are correct", "Not what AUC measures."),
  ("Perfect model", "That's 1.0."),
  ("Inverted model", "That's below 0.5.")],
  k="auc half", d=0.25)

L(3,
  know="Diagnosing leakage (target, temporal, preprocessing), optimistic CV, selection bias in test sets, metric-business mismatch, slice failures, unstable results.",
  do="Finds why evaluation results don't hold in production and fixes the validation design.",
  indep="Diagnoses evaluation issues independently.",
  scope="Production ML models.",
  oos="Validation governance (L4-L5).",
  mistakes=["Fitting scalers on all data", "Using post-outcome features", "Ignoring slices"],
  subs=[("Leakage", "Target and preprocessing leaks."),
        ("Optimism", "Reused test sets, tuning."),
        ("Mismatch", "Metric vs business."),
        ("Slices", "Subgroup failures.")])

S(3, 1, 'analyse_debug', "A churn model has AUC 0.99. A top feature is 'account_closed_date'. Diagnosis?", [
  ("Target leakage", "Correct: the feature reveals the outcome."),
  ("An unusually strong but legitimate signal", "It's known only after churn."),
  ("Underfitting", "Opposite."),
  ("Calibration error", "Not the issue.")],
  k="target leak", d=0.3)
S(3, 1, 'analyse_debug', "A scaler and PCA were fitted on the full dataset before CV. Effect?", [
  ("Optimistic CV scores from preprocessing leakage", "Correct: fit inside folds via a pipeline."),
  ("Pessimistic scores across every fold", "Leakage inflates."),
  ("No effect, since scaling is unsupervised", "It still leaks test statistics."),
  ("Slower training, but the same scores", "Not the issue.")],
  k="preprocess leak", d=0.4)
S(3, 2, 'analyse_debug', "The team tried 200 model variants, always checking the same test set. Concern?", [
  ("Test set overfit; the score is optimistic", "Correct: keep a fresh holdout."),
  ("200 variants is too few to find a good one", "Not the issue."),
  ("Test sets can be reused freely", "Selection bias."),
  ("Nothing", "Optimistic.")],
  k="test reuse", d=0.4)
S(3, 3, 'analyse_debug', "A model improves AUC but the business sees no gain; only the top 1% of scores are acted on. Why?", [
  ("AUC improvements were outside the actioned top 1%", "Correct: use precision at k."),
  ("AUC is computed incorrectly by most libraries", "Not the issue."),
  ("Business data is wrong", "Not implied."),
  ("Need more features", "Not the diagnosis.")],
  k="precision at k", d=0.5)
S(3, 4, 'analyse_debug', "Overall recall is 85%, but recall for rural customers is 40%. What's missing from evaluation?", [
  ("Slice-level metrics", "Correct."),
  ("A higher overall threshold", "Hides it."),
  ("More regularisation", "Not the diagnosis."),
  ("Nothing", "Subgroup harm.")],
  k="slices", d=0.35)
S(3, 2, 'analyse_debug', "CV scores vary from 0.62 to 0.88 across folds. What does this suggest?", [
  ("High variance; small data or unstable model", "Correct: repeat CV and report spread."),
  ("The best fold is the true score", "Cherry-picking."),
  ("Leakage in every fold", "Not necessarily."),
  ("Perfect stability across folds", "Opposite.")],
  k="fold variance", d=0.4)
S(3, 1, 'analyse_debug', "Validation used random splits on transaction data; production accuracy is far lower. Likely?", [
  ("Temporal leakage", "Correct: use time-based splits."),
  ("Production users are less honest", "Unfounded."),
  ("Wrong metric", "Not implied."),
  ("Too much test data", "Not the issue.")],
  k="temporal leak", d=0.4)
S(3, 3, 'analyse_debug', "A loan model's test set includes only approved applicants. Effect on validation?", [
  ("Selection bias: performance on all applicants is unknown", "Correct."),
  ("Validation is more accurate because approved data is cleaner", "Biased."),
  ("No effect", "It matters."),
  ("Speeds validation", "Irrelevant.")],
  k="selection bias", d=0.5)
S(3, 4, 'analyse_debug', "A model's predicted 0.8 probability events happen 50% of the time. What's wrong?", [
  ("Poor calibration; overconfident", "Correct: recalibrate (Platt or isotonic)."),
  ("Low AUC on the test set", "AUC may still be fine."),
  ("Leakage from future data", "Not implied."),
  ("Nothing; 0.8 is close to 0.5", "Probabilities are off.")],
  k="overconfident", d=0.45)
S(3, 2, 'analyse_debug', "Duplicates of the same customer appear in train and test. Effect?", [
  ("Inflated scores from near-duplicate leakage", "Correct: dedupe or group split."),
  ("Lower scores than reality", "Opposite."),
  ("More robust estimates overall", "Not robust."),
  ("No effect on the metrics", "It inflates.")],
  k="duplicates", d=0.35)

L(4,
  know="Validation strategy for different problems; offline vs online validation; model comparison with statistical tests; fairness evaluation; documentation (model cards); independent validation.",
  do="Designs validation strategies and reviews evaluation reports.",
  indep="Leads model validation for a team.",
  scope="Multiple production models.",
  oos="Enterprise model risk frameworks (L5).",
  mistakes=["No fairness evaluation", "Self-validation", "Offline-only evidence"],
  subs=[("Strategy", "Choosing validation design."),
        ("Comparison", "Statistical comparison."),
        ("Fairness and docs", "Model cards."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "Offline metrics improve but user behaviour may change in response to the model. How do you validate?", [
  ("Offline checks then online A/B test", "Correct."),
  ("Offline metrics only, since they are reproducible", "Misses feedback effects."),
  ("Ask users", "Unreliable."),
  ("Ship and watch revenue only", "Uncontrolled.")],
  k="offline online", d=0.4)
S(4, 2, 'tradeoff_scenario', "Model B beats A by 0.4% AUC. How do you decide whether to switch?", [
  ("Test significance and weigh cost", "Correct: e.g. DeLong or bootstrap."),
  ("Always switch to any higher score", "Ignores noise and cost."),
  ("Never switch", "Blocks improvement."),
  ("Flip a coin between them", "Arbitrary, not evidence.")],
  k="compare models", d=0.45)
S(4, 3, 'tradeoff_scenario', "A hiring-screen model is ready. What evaluation must be added?", [
  ("Fairness metrics across groups", "Correct."),
  ("A larger test set only", "Not enough."),
  ("Faster inference for candidates", "Irrelevant."),
  ("Nothing further is needed", "High-risk use.")],
  k="fairness", d=0.4)
S(4, 4, 'spot_the_flaw', "Review this validation report. What's the flaw?", [
  ("Test data was used for tuning", "Correct: estimate is biased."),
  ("Five folds is too many for CV", "Fine."),
  ("AUC is never useful", "It is."),
  ("Nothing", "Optimistic estimate.")],
  k="report flaw", d=0.4,
  code="5-fold CV on train. Tuned threshold and hyperparameters on test set. Reported test AUC = 0.91.", lang="text")
S(4, 4, 'spot_the_flaw', "Review this model card summary. What is missing?", [
  ("Subgroup results and limitations", "Correct."),
  ("The model's name and version", "Present."),
  ("An overall AUC figure", "Present."),
  ("Nothing; it's complete", "Incomplete card.")],
  k="card flaw", d=0.4,
  code="Model: credit_risk_v3. Data: 2022-2024 loans. Overall AUC 0.84. Intended use: retail loans.", lang="text")
R(4, 1, "Order a sound validation workflow.", [
  ("Define metric tied to the decision", "First."),
  ("Choose split strategy", "Design."),
  ("Tune on validation folds", "Develop."),
  ("Report on untouched test set", "Last.")],
  k="workflow order", d=0.35)
R(4, 3, "Order the evidence from weakest to strongest for production readiness.", [
  ("Training score", "Weakest."),
  ("Cross-validated score", "Better."),
  ("Held-out test score", "Stronger."),
  ("Online experiment result", "Strongest.")],
  k="evidence order", d=0.35)
M(4, 3, "Which belong in a model card? Select all that apply.", ok=[
  ("Intended use", "Correct."),
  ("Evaluation data and metrics", "Correct."),
  ("Known limitations", "Correct.")], bad=[
  ("Developer's salary", "Irrelevant."),
  ("Only marketing claims", "Not evidence.")],
  k="model card", d=0.35, s=100)
M(4, 2, "Which help compare two models fairly? Select all that apply.", ok=[
  ("Same test data", "Correct."),
  ("Confidence intervals", "Correct.")], bad=[
  ("Different metrics for each", "Not comparable."),
  ("Best fold for one model", "Cherry-picked."),
  ("Tuning one on test", "Biased.")],
  k="fair compare", d=0.4, s=100)
M(4, 1, "Which suggest a time-based split is needed? Select all that apply.", ok=[
  ("Forecasting", "Correct."),
  ("Features drift over time", "Correct.")], bad=[
  ("Static image labels", "Random may be fine."),
  ("Balanced classes", "Unrelated."),
  ("Small feature count", "Unrelated.")],
  k="time needed", d=0.4, s=100)

L(5,
  know="Model risk management frameworks; independent validation functions; validation standards by risk tier; regulatory expectations (e.g. SR 11-7 style); periodic revalidation.",
  do="Sets enterprise model validation standards.",
  indep="Leads model validation enterprise-wide.",
  scope="Enterprise model portfolio.",
  oos="Computing F1 (L1).",
  mistakes=["Developers validating their own models", "Same depth for all models", "No revalidation"],
  subs=[("Independence", "Validation function."),
        ("Tiering", "Risk-based depth."),
        ("Lifecycle", "Revalidation."),
        ("Standards", "Minimum requirements.")])

J(5, 1, 'case_study', "Developers validate their own high-risk credit models. What do you change? Choose and justify.", [
  ("Independent validation for high-risk models", "Correct."),
  ("Keep self-validation since developers know the model best", "Conflict of interest."),
  ("Stop validating", "Unsafe."),
  ("Outsource everything", "Loses expertise.")],
  rubric=[("Independence", 2, "Separate function", "Partial", "None"),
          ("Scope", 2, "Risk-based", "Partial", "None"),
          ("Challenge", 1, "Effective challenge", "Brief", "None")],
  strong="Set up independent validation for high-risk models with authority to challenge, proportionate to risk.",
  weak="Self-validation.", k="independence", d=0.5)
J(5, 2, 'tradeoff_scenario', "Validation is a bottleneck: every model waits three months. What do you do? Choose and justify.", [
  ("Tier depth by risk", "Correct: light for low-risk."),
  ("Skip validation for anything urgent", "Unsafe."),
  ("Hire endlessly", "Doesn't scale."),
  ("Accept delays", "Blocks value.")],
  rubric=[("Tiering", 2, "Risk-based", "Partial", "None"),
          ("Automation", 2, "Standard tests", "Partial", "None"),
          ("Speed", 1, "SLAs", "Brief", "None")],
  strong="Tier validation by risk, automate standard tests and set SLAs per tier.",
  weak="Skip when urgent.", k="bottleneck", d=0.5)
J(5, 3, 'case_study', "Models validated at launch are never reviewed again. What do you add? Choose and justify.", [
  ("Periodic revalidation and monitoring triggers", "Correct."),
  ("Nothing; launch validation lasts forever", "Data changes."),
  ("Retrain monthly without review", "Unvalidated."),
  ("Retire all old models", "Overreaction.")],
  rubric=[("Schedule", 2, "Periodic review", "Partial", "None"),
          ("Triggers", 2, "Monitoring-based", "Partial", "None"),
          ("Ownership", 1, "Owners", "Brief", "None")],
  strong="Schedule revalidation by tier and trigger early reviews from monitoring alerts.",
  weak="Nothing.", k="revalidation", d=0.45)
J(5, 4, 'tradeoff_scenario', "What minimum validation standard should every model meet? Choose and justify.", [
  ("Sound splits, baseline, slices, limits", "Correct."),
  ("Training accuracy above 90% on all data", "Meaningless."),
  ("Whatever the developer decides", "Inconsistent."),
  ("Vendor sign-off", "Not your data.")],
  rubric=[("Method", 2, "Splits, baseline", "Partial", "None"),
          ("Fairness", 2, "Slices", "Partial", "None"),
          ("Docs", 1, "Model card", "Brief", "None")],
  strong="Require leakage-safe splits, a baseline, slice results and a model card with limitations.",
  weak="Training accuracy.", k="min validation", d=0.45)
J(5, 1, 'case_study', "A regulator asks for evidence of effective challenge on models. What do you show? Choose and justify.", [
  ("Validation reports and fixes", "Correct."),
  ("A list of models in a slide", "Not evidence."),
  ("Written assurances from developers", "Not independent."),
  ("Nothing", "Fails review.")],
  rubric=[("Reports", 2, "Documented findings", "Partial", "None"),
          ("Remediation", 2, "Tracked fixes", "Partial", "None"),
          ("Independence", 1, "Separate reviewers", "Brief", "None")],
  strong="Show independent validation reports, findings and tracked remediation.",
  weak="Slide.", k="regulator challenge", d=0.5)
S(5, 2, 'strategy_standards', "What determines validation depth?", [
  ("Model risk tier", "Correct."),
  ("How many people worked on the model", "Not risk."),
  ("Model age", "Not risk."),
  ("Algorithm popularity", "Not risk.")],
  k="depth", d=0.3)
S(5, 3, 'strategy_standards', "What should trigger an early revalidation?", [
  ("Material drift or a model change", "Correct."),
  ("A new quarter beginning, whatever happened", "Calendar only."),
  ("A new intern", "Irrelevant."),
  ("Nothing", "Too rigid.")],
  k="trigger", d=0.3)
S(5, 4, 'strategy_standards', "Which is a sound validation principle?", [
  ("Keep the test set untouched until the end", "Correct."),
  ("Tune until test score looks good", "Overfits."),
  ("Report the training score as final", "Optimistic."),
  ("Skip baselines to save time", "No context.")],
  k="principle", d=0.25)
M(5, 1, "Which make validation effective? Select all that apply.", ok=[
  ("Independent reviewers", "Correct."),
  ("Authority to block release", "Correct."),
  ("Documented findings", "Correct.")], bad=[
  ("Developer self-sign-off", "Conflict."),
  ("Verbal approvals", "No record.")],
  k="effective", d=0.35, s=110)
M(5, 3, "Which belong in a model lifecycle policy? Select all that apply.", ok=[
  ("Revalidation schedule", "Correct."),
  ("Retirement criteria", "Correct.")], bad=[
  ("Unlimited unreviewed retrains", "Ungoverned."),
  ("No owners", "Unaccountable."),
  ("No inventory", "Untracked.")],
  k="lifecycle", d=0.4, s=110)
