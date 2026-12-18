from dsl import L, S, M, R, J
SKILL = 'AIM-011'  # Supervised learning

L(1,
  know="Labelled data; features and target; classification vs regression; common algorithms (linear and logistic regression, decision trees, k-nearest neighbours); training vs inference.",
  do="Frames a business problem as classification or regression and trains a simple model.",
  indep="Builds simple models with guidance.",
  scope="Small tabular problems.",
  oos="Ensembles, regularisation, imbalance handling (L2+).",
  mistakes=["Treating categories as numbers", "Using regression for yes/no outcomes", "Forgetting the target must be known at training time"],
  subs=[("Framing", "Classification or regression."),
        ("Data", "Features and labels."),
        ("Algorithms", "Basic model families."),
        ("Workflow", "Train and predict.")])

S(1, 1, 'recall', "Predicting whether a customer will churn next month (yes/no) is:", [
  ("Classification", "Correct."),
  ("Regression, because the probability is a number", "The target is a category."),
  ("Clustering", "Unsupervised."),
  ("Reinforcement learning", "Different paradigm.")],
  k="classify", d=0.15, s=35)
S(1, 1, 'recall', "Predicting next week's sales in units is:", [
  ("Regression", "Correct."),
  ("Classification into one of many number labels", "Continuous target."),
  ("Clustering", "Unsupervised."),
  ("Dimensionality reduction", "Different task.")],
  k="regress", d=0.15, s=35)
S(1, 2, 'recall', "What makes learning 'supervised'?", [
  ("Training examples have known target labels", "Correct."),
  ("A human watches the model while it trains", "Not the meaning."),
  ("The model is checked by a manager", "Not the meaning."),
  ("It uses a GPU", "Unrelated.")],
  k="supervised", d=0.15, s=35)
S(1, 2, 'recall', "In a house price model, 'number of bedrooms' is a:", [
  ("Feature", "Correct."),
  ("Label, since it describes the house", "Price is the label."),
  ("Hyperparameter", "Set for the algorithm."),
  ("Metric", "Measures performance.")],
  k="feature", d=0.15, s=35)
S(1, 3, 'recall', "Logistic regression is mainly used for:", [
  ("Binary classification", "Correct, despite the name."),
  ("Predicting continuous values like house prices", "That's linear regression."),
  ("Clustering", "Unsupervised."),
  ("Image generation", "Not its use.")],
  k="logistic", d=0.25, s=35)
S(1, 3, 'recall', "A decision tree predicts by:", [
  ("Following if-then splits on features", "Correct."),
  ("Averaging all training labels equally", "That's a mean baseline."),
  ("Drawing a straight line", "Linear model."),
  ("Finding nearest neighbours", "That's k-NN.")],
  k="tree", d=0.2, s=35)
S(1, 3, 'recall', "k-nearest neighbours classifies a new point by:", [
  ("Majority label of the k closest points", "Correct."),
  ("Fitting coefficients for each feature", "Linear models."),
  ("Building a tree", "Trees."),
  ("Random guess", "k-NN uses neighbours, not chance.")],
  k="knn", d=0.2, s=35)
S(1, 2, 'recall', "City names like 'Pune' and 'Chennai' are encoded as 1, 2, 3 for a linear model. Problem?", [
  ("Implies a false order; use one-hot encoding", "Correct."),
  ("Linear models can't take any numeric input", "They can."),
  ("Too many features", "Not the issue."),
  ("No problem", "False ordering.")],
  k="encoding", d=0.3, s=35)
S(1, 4, 'recall', "What happens at inference time?", [
  ("The trained model predicts on new data", "Correct."),
  ("The model is trained again from scratch on that data", "That's retraining."),
  ("Labels are collected", "Separate step."),
  ("Features are deleted", "Inference reads features.")],
  k="inference", d=0.15, s=35)
S(1, 4, 'recall', "Why can't you train a churn model on customers who joined yesterday?", [
  ("Their churn outcome isn't known yet", "Correct: no label."),
  ("New customers have no data of any kind", "They have some."),
  ("The model would be too accurate", "Not the issue."),
  ("Algorithms reject new rows", "They accept new rows fine.")],
  k="label availability", d=0.25, s=35)

L(2,
  know="Ensembles (random forest, gradient boosting); regularisation (L1, L2); feature scaling; handling missing values; class weights and resampling; hyperparameters (depth, learning rate, number of trees); interpreting feature importance.",
  do="Chooses and tunes suitable algorithms for tabular problems.",
  indep="Builds models for team projects.",
  scope="Team tabular ML.",
  oos="Diagnosing poor generalisation (L3).",
  mistakes=["Unscaled features for distance-based models", "Deep unpruned trees", "Upsampling before splitting"],
  subs=[("Ensembles", "Bagging and boosting."),
        ("Regularisation", "L1 and L2."),
        ("Preprocessing", "Scaling, missing values."),
        ("Imbalance", "Weights and resampling."),
        ("Hyperparameters", "Key settings.")])

S(2, 1, 'apply', "Random forests reduce overfitting compared with a single deep tree mainly by:", [
  ("Averaging many randomised trees", "Correct: bootstrap samples and feature subsets lower variance."),
  ("Using one very deep tree", "Higher variance."),
  ("Removing all features", "Forests keep features."),
  ("Training sequentially on errors", "That's boosting.")],
  k="bagging", d=0.3)
S(2, 1, 'apply', "Gradient boosting builds trees:", [
  ("Sequentially, each fitting the remaining errors", "Correct."),
  ("Independently in parallel and then averages them", "That's bagging."),
  ("Only one tree", "Many trees."),
  ("Without any loss function", "Uses a loss.")],
  k="boosting", d=0.3)
S(2, 2, 'apply', "You want a linear model that drops irrelevant features automatically. Which regularisation?", [
  ("L1 (Lasso)", "Correct: drives some coefficients to zero."),
  ("L2 (Ridge), which zeros out weak features exactly", "Ridge shrinks but rarely zeros."),
  ("No regularisation", "Keeps all."),
  ("Dropout", "Neural nets.")],
  k="lasso", d=0.35)
S(2, 3, 'apply', "Income ranges 0–10,000,000 and age 18–90. Which model needs scaling most?", [
  ("k-NN", "Correct: distances are dominated by income."),
  ("Random forest", "Trees are scale-invariant."),
  ("Gradient-boosted trees", "Scale-invariant."),
  ("Decision tree", "Scale-invariant.")],
  k="scaling", d=0.35)
S(2, 3, 'apply', "5% of 'income' values are missing. A reasonable first step?", [
  ("Impute and add a missing-indicator feature", "Correct."),
  ("Drop the whole income column immediately", "Loses signal."),
  ("Fill with zero silently", "Distorts meaning."),
  ("Drop all rows with any missing value", "May lose too much.")],
  k="missing", d=0.3)
S(2, 4, 'apply', "Fraud is 0.5% of rows. Which training adjustment often helps?", [
  ("Class weights favouring the rare class", "Correct."),
  ("Removing fraud cases so classes look cleaner", "Loses signal."),
  ("Doubling learning rate", "Unrelated."),
  ("Nothing", "Model may ignore fraud.")],
  k="class weights", d=0.35)
S(2, 4, 'apply', "When should oversampling (e.g. SMOTE) be applied?", [
  ("Only on training folds after splitting", "Correct: avoids leakage."),
  ("On the whole dataset before splitting", "Leaks synthetic copies into test."),
  ("On the test set", "Distorts evaluation."),
  ("Never on any data", "It can help.")],
  k="smote", d=0.45)
S(2, 5, 'apply', "A gradient boosting model overfits. Which change helps?", [
  ("Lower learning rate and early stopping", "Correct: shallower trees help too."),
  ("More and deeper trees", "Worse."),
  ("Remove the validation set", "No early stopping."),
  ("Raise the learning rate to converge sooner", "Faster overfit.")],
  k="gbm tune", d=0.4)
S(2, 5, 'apply', "In a random forest, which setting most controls each tree's complexity?", [
  ("max_depth or min samples per leaf", "Correct."),
  ("The random seed", "Reproducibility."),
  ("The number of output classes", "Fixed by data."),
  ("The file format", "Irrelevant.")],
  k="rf complexity", d=0.3)
S(2, 2, 'apply', "Strong L2 regularisation on a linear model mostly:", [
  ("Shrinks coefficients toward zero", "Correct: lowers variance."),
  ("Increases every coefficient", "Opposite."),
  ("Removes the intercept", "Intercept is usually unpenalised."),
  ("Adds features", "Regularisation doesn't add features.")],
  k="ridge", d=0.3)

L(3,
  know="Diagnosing underfitting vs overfitting with learning curves; bias-variance; feature leakage; multicollinearity; unstable importance; high-cardinality categories; label noise; extrapolation limits of trees.",
  do="Diagnoses why a model generalises poorly and selects fixes.",
  indep="Troubleshoots models independently.",
  scope="Production models.",
  oos="Modelling strategy (L4-L5).",
  mistakes=["Adding complexity to an underfit pipeline without new features", "Trusting impurity importance", "Expecting trees to extrapolate"],
  subs=[("Fit diagnosis", "Bias and variance."),
        ("Feature issues", "Collinearity, cardinality."),
        ("Label issues", "Noise."),
        ("Model limits", "Extrapolation, importance.")])

S(3, 1, 'analyse_debug', "Training and validation error are both high and close together. Diagnosis?", [
  ("Underfitting (high bias)", "Correct: add features or capacity."),
  ("Overfitting, so add regularisation", "Would worsen it."),
  ("Leakage", "Would show low error."),
  ("Perfect fit", "Errors are high.")],
  k="underfit", d=0.3)
S(3, 1, 'analyse_debug', "A learning curve shows validation error still falling as training size grows. What helps?", [
  ("More training data", "Correct."),
  ("Less training data so the model trains faster", "Worse."),
  ("More regularisation only", "Not indicated."),
  ("Nothing", "Gains remain.")],
  k="learning curve", d=0.4)
S(3, 2, 'analyse_debug', "Linear model coefficients flip sign between retrains; two features are 0.98 correlated. Cause?", [
  ("Multicollinearity", "Correct: drop one or regularise."),
  ("Random seed bug", "Not the cause."),
  ("Underfitting", "Not shown."),
  ("Label noise", "Unlikely.")],
  k="collinearity", d=0.4)
S(3, 2, 'analyse_debug', "One-hot encoding 'customer_id' created 50,000 columns and the model overfits. Fix?", [
  ("Drop the ID column", "Correct: or use careful target/frequency encoding."),
  ("Add more ID-derived columns", "Worse."),
  ("Scale the one-hot columns", "Doesn't fix."),
  ("Lower the threshold", "Unrelated.")],
  k="cardinality", d=0.4)
S(3, 4, 'analyse_debug', "A tree model trained on prices up to ₹50 lakh predicts ₹50 lakh for a ₹2 crore property. Why?", [
  ("Trees can't extrapolate", "Correct: predictions stay within the training range."),
  ("The data has a rounding error", "Not the cause."),
  ("Overfitting", "Not the mechanism."),
  ("Missing values", "Not the cause.")],
  k="extrapolate", d=0.45)
S(3, 3, 'analyse_debug', "Manual audit finds 15% of labels are wrong. Effect?", [
  ("It caps achievable accuracy", "Correct: fix labels."),
  ("No effect on a large enough model", "Noise still hurts."),
  ("Improves regularisation", "Not reliably."),
  ("Speeds training", "Irrelevant.")],
  k="label noise", d=0.35)
S(3, 4, 'analyse_debug', "Impurity-based importance ranks a random ID-like column highly. Why?", [
  ("It favours high-cardinality features", "Correct: use permutation or SHAP."),
  ("The ID truly drives the outcome", "Unlikely."),
  ("The model is underfit", "Not the reason."),
  ("Scaling", "Trees are scale-invariant.")],
  k="importance bias", d=0.5)
S(3, 1, 'analyse_debug', "A 1-NN classifier gets 100% training accuracy and 72% validation. What helps?", [
  ("Increase k", "Correct: smoother boundary."),
  ("Decrease k to zero", "Invalid."),
  ("Remove scaling", "Worse."),
  ("Add noise features", "Worse.")],
  k="knn k", d=0.35)
S(3, 3, 'analyse_debug', "Labels come from three annotators who used different definitions. Symptom?", [
  ("Inconsistent labels limit performance", "Correct: align guidelines."),
  ("Better generalisation from diversity", "Not with conflicting definitions."),
  ("Faster convergence", "Conflicting labels slow learning."),
  ("Leakage", "Different issue.")],
  k="annotators", d=0.35)
S(3, 2, 'analyse_debug', "A feature 'days_since_last_complaint' is null for customers with no complaints and filled with 0. Problem?", [
  ("Zero means 'complained today'", "Correct: use a sentinel or indicator."),
  ("Zero is always the right fill", "Misleads."),
  ("Nulls never matter", "They do."),
  ("Scaling", "Not the issue.")],
  k="fill meaning", d=0.4)

L(4,
  know="Algorithm selection; interpretability vs accuracy; simple vs complex models; when to use deep learning vs gradient boosting; feature stores; cost of maintenance.",
  do="Chooses modelling approaches and reviews modelling plans.",
  indep="Leads modelling decisions for a team.",
  scope="Multiple models.",
  oos="Enterprise ML strategy (L5).",
  mistakes=["Deep learning for small tabular data", "Black-box models in regulated decisions without explanation", "Ignoring maintenance cost"],
  subs=[("Algorithm choice", "Fit to problem."),
        ("Interpretability", "Explainability needs."),
        ("Maintainability", "Cost over time."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "50,000 rows of tabular data with mixed feature types. Which approach is usually strongest first?", [
  ("Gradient-boosted trees", "Correct."),
  ("A large deep neural network trained from scratch", "Often weaker on tabular."),
  ("k-NN on raw features", "Struggles with mixed types."),
  ("Rules only", "Limited.")],
  k="tabular choice", d=0.4)
S(4, 2, 'tradeoff_scenario', "A lender must explain each declined application. Which approach?", [
  ("An interpretable model or validated explanations", "Correct."),
  ("The most accurate black box with no explanation", "Fails requirement."),
  ("Random decisions", "Unfair."),
  ("Manual only", "Doesn't scale.")],
  k="explainable", d=0.45)
S(4, 3, 'tradeoff_scenario', "A complex stack gains 0.5% over logistic regression but needs three extra pipelines. What do you weigh?", [
  ("Value of the gain vs upkeep", "Correct."),
  ("Always pick the highest score", "Ignores cost."),
  ("Always pick the simplest", "Ignores value."),
  ("Team preference", "Not a criterion.")],
  k="complexity cost", d=0.4)
S(4, 4, 'spot_the_flaw', "Review this plan. What's the flaw?", [
  ("SMOTE before the split leaks", "Correct."),
  ("XGBoost can't handle imbalance", "It can."),
  ("Five folds is wrong", "Fine."),
  ("Nothing", "Leakage inflates scores.")],
  k="smote flaw", d=0.45,
  code="1) SMOTE on full dataset 2) 5-fold CV with XGBoost 3) report mean AUC", lang="text")
S(4, 4, 'spot_the_flaw', "Review this feature list for a 'will default in 12 months' model. What's the concern?", [
  ("collections_flag leaks", "Correct: set after default."),
  ("Income is irrelevant", "It's relevant."),
  ("Age can't be used in any model", "Depends on rules."),
  ("Nothing", "Leaks the outcome.")],
  k="feature flaw", d=0.4,
  code="features: income, loan_amount, tenure, age, collections_flag", lang="text")
R(4, 1, "Order a sensible modelling progression.", [
  ("Simple baseline", "First."),
  ("Linear or logistic model", "Interpretable."),
  ("Tree ensemble", "Stronger."),
  ("Complex stack if value justifies", "Last.")],
  k="progression", d=0.35)
R(4, 2, "Order from most to least inherently interpretable.", [
  ("Small decision tree", "Most."),
  ("Logistic regression with many features", "High."),
  ("Random forest", "Lower."),
  ("Deep neural network", "Least.")],
  k="interpret order", d=0.4)
M(4, 2, "Which help explain tree ensemble predictions? Select all that apply.", ok=[
  ("SHAP values", "Correct."),
  ("Permutation importance", "Correct."),
  ("Partial dependence plots", "Correct.")], bad=[
  ("Training loss curve", "Not an explanation."),
  ("Random seed", "Irrelevant.")],
  k="explain tools", d=0.4, s=100)
M(4, 3, "Which raise a model's maintenance cost? Select all that apply.", ok=[
  ("Many bespoke features", "Correct."),
  ("Multiple stacked models", "Correct.")], bad=[
  ("Clear documentation", "Lowers cost."),
  ("Automated retraining", "Lowers cost."),
  ("Shared feature store", "Lowers cost.")],
  k="maint cost", d=0.4, s=100)
M(4, 1, "When is deep learning a better first choice? Select all that apply.", ok=[
  ("Images", "Correct."),
  ("Free text", "Correct.")], bad=[
  ("Small tabular data", "Trees usually win."),
  ("Ten rows", "Too little."),
  ("Simple rules", "Overkill.")],
  k="when dl", d=0.4, s=100)

L(5,
  know="ML strategy; build vs buy (AutoML, vendor models); data and labelling investment; responsible ML; capability building.",
  do="Sets direction for supervised ML across the organisation.",
  indep="Leads ML strategy.",
  scope="Enterprise.",
  oos="Tuning trees (L2).",
  mistakes=["Model-first not problem-first", "Underinvesting in labels", "No responsible ML review"],
  subs=[("Problem selection", "Value-first."),
        ("Data and labels", "Investment."),
        ("Build vs buy", "AutoML and vendors."),
        ("Responsible ML", "Fairness and review.")])

J(5, 1, 'case_study', "Teams start ML projects because the tech is exciting, and many never ship. What do you change? Choose and justify.", [
  ("Prioritise by value and feasibility", "Correct."),
  ("Fund every project equally", "Wastes effort."),
  ("Stop all ML", "Overreaction."),
  ("Hire more PhDs to speed delivery", "Not the gap.")],
  rubric=[("Value", 2, "Business case", "Partial", "None"),
          ("Feasibility", 2, "Data, labels", "Partial", "None"),
          ("Gates", 1, "Stage gates", "Brief", "None")],
  strong="Prioritise projects by value and data feasibility with stage gates to stop weak ones early.",
  weak="Fund all.", k="prioritise", d=0.5)
J(5, 2, 'tradeoff_scenario', "Label quality limits several models. Where do you invest? Choose and justify.", [
  ("Labelling guidelines and QA", "Correct."),
  ("Bigger models to overcome noise", "Noise persists."),
  ("Nothing", "Quality capped."),
  ("More features only", "Doesn't fix labels.")],
  rubric=[("Process", 2, "Guidelines, QA", "Partial", "None"),
          ("Tools", 2, "Labelling platform", "Partial", "None"),
          ("Measurement", 1, "Agreement", "Brief", "None")],
  strong="Invest in labelling guidelines, tooling and QA with agreement metrics.",
  weak="Bigger models.", k="labels", d=0.45)
J(5, 3, 'case_study', "Should business analysts use AutoML for routine prediction tasks? Choose and justify.", [
  ("Yes, with guardrails and review", "Correct."),
  ("No, only data scientists may train models", "Bottleneck."),
  ("Yes, with no oversight", "Risky."),
  ("Ban AutoML", "Loses value.")],
  rubric=[("Enablement", 2, "Self-serve", "Partial", "None"),
          ("Guardrails", 2, "Review, validation", "Partial", "None"),
          ("Training", 1, "Skills", "Brief", "None")],
  strong="Enable AutoML for routine tasks with validation guardrails, review for higher risk, and training.",
  weak="Data scientists only.", k="automl", d=0.5)
J(5, 4, 'tradeoff_scenario', "How do you ensure supervised models don't discriminate? Choose and justify.", [
  ("Fairness review in the lifecycle", "Correct."),
  ("Remove protected attributes and assume fairness", "Proxies remain."),
  ("Ignore it", "Unsafe."),
  ("Leave it to legal after launch", "Too late.")],
  rubric=[("Testing", 2, "Group metrics", "Partial", "None"),
          ("Process", 2, "Lifecycle review", "Partial", "None"),
          ("Proxies", 1, "Proxy analysis", "Brief", "None")],
  strong="Build fairness testing into the lifecycle, including proxy analysis, with review before launch.",
  weak="Drop attributes.", k="fairness", d=0.55)
J(5, 1, 'case_study', "Leaders ask for 'AI' on a problem a simple rule solves well. What do you advise? Choose and justify.", [
  ("Use the rule; revisit ML if value grows", "Correct."),
  ("Build a model anyway because it sounds better", "Wasteful."),
  ("Do nothing", "Problem remains."),
  ("Buy a vendor model", "Unneeded.")],
  rubric=[("Fit", 2, "Simplest solution", "Partial", "None"),
          ("Evidence", 2, "Baseline comparison", "Partial", "None"),
          ("Future", 1, "Revisit", "Brief", "None")],
  strong="Ship the rule, measure it, and consider ML only if it would clearly beat the baseline.",
  weak="Model anyway.", k="rule first", d=0.45)
S(5, 1, 'strategy_standards', "What should come before choosing an algorithm?", [
  ("A clear problem, decision and success metric", "Correct."),
  ("Picking the newest algorithm from recent papers", "Solution-first."),
  ("Buying GPUs", "Premature."),
  ("Hiring", "Premature.")],
  k="problem first", d=0.25)
S(5, 2, 'strategy_standards', "Which investment most often improves many models at once?", [
  ("Better data and labels", "Correct."),
  ("Swapping the algorithm library every year", "Churn."),
  ("Bigger servers", "Rarely the bottleneck."),
  ("More dashboards", "Not modelling.")],
  k="data invest", d=0.3)
S(5, 4, 'strategy_standards', "When must a model have human review of decisions?", [
  ("High-impact decisions about people", "Correct."),
  ("Every model, including product recommendations", "Overkill."),
  ("Never", "Unsafe."),
  ("Only failed models", "Wrong focus.")],
  k="human review", d=0.3)
M(5, 3, "Which suit AutoML? Select all that apply.", ok=[
  ("Routine tabular prediction", "Correct."),
  ("Quick baselines", "Correct.")], bad=[
  ("Unreviewed credit decisions", "Needs oversight."),
  ("Problems with no labels", "Supervised needs labels."),
  ("Safety-critical control", "Needs expert design.")],
  k="automl fit", d=0.4, s=110)
M(5, 4, "Which belong in a responsible ML review? Select all that apply.", ok=[
  ("Fairness metrics", "Correct."),
  ("Proxy feature checks", "Correct."),
  ("Intended use statement", "Correct.")], bad=[
  ("Model's training speed", "Not responsibility."),
  ("Developer's preferred library", "Irrelevant.")],
  k="responsible", d=0.35, s=110)
