from dsl import L, S, M, R, J
SKILL = 'AIM-046'  # scikit-learn

L(1,
  know="The estimator API (fit, predict, transform); train_test_split; common estimators; predict_proba; random_state; basic metrics in sklearn.metrics.",
  do="Trains, predicts and scores simple models with scikit-learn.",
  indep="Uses scikit-learn with guidance.",
  scope="Notebooks and small scripts.",
  oos="Pipelines, ColumnTransformer and search (L2+).",
  mistakes=["Calling fit on test data", "No random_state for reproducibility", "Using predict when probabilities are needed"],
  subs=[("Estimator API", "fit/predict/transform."),
        ("Splitting", "train_test_split."),
        ("Predictions", "predict vs predict_proba."),
        ("Metrics", "sklearn.metrics.")])

S(1, 1, 'recall', "Which method trains a scikit-learn estimator?", [
  ("fit(X, y)", "Correct."),
  ("train(X, y)", "Not the sklearn API."),
  ("learn(X, y)", "Not the API."),
  ("run(X, y)", "Not the API.")],
  k="fit", d=0.1, s=35)
S(1, 1, 'recall', "StandardScaler on test data should use:", [
  ("transform, with the scaler fitted on training data", "Correct."),
  ("fit_transform, refitting the scaler on the test data", "Leaks test statistics."),
  ("predict", "Scalers don't predict."),
  ("score", "Not for scaling.")],
  k="transform test", d=0.3, s=35)
S(1, 2, 'recall', "How do you keep class proportions in a train/test split?", [
  ("train_test_split(..., stratify=y)", "Correct."),
  ("train_test_split(..., shuffle=False)", "Doesn't balance classes."),
  ("train_test_split(..., balance=True)", "No such parameter."),
  ("Split by hand alphabetically", "Arbitrary.")],
  k="stratify", d=0.25, s=35)
S(1, 2, 'recall', "Why set random_state in train_test_split?", [
  ("Reproducible splits", "Correct."),
  ("Better accuracy than leaving it unset", "No systematic effect."),
  ("Faster training", "No effect."),
  ("Required argument", "Optional.")],
  k="random state", d=0.2, s=35)
S(1, 3, 'recall', "To get class probabilities from a LogisticRegression, call:", [
  ("predict_proba", "Correct."),
  ("predict, which returns probabilities by default", "Returns labels."),
  ("score", "Returns accuracy."),
  ("transform", "Not for classifiers.")],
  k="predict proba", d=0.2, s=35)
S(1, 4, 'recall', "Which function prints precision, recall and F1 per class?", [
  ("classification_report", "Correct."),
  ("confusion_report", "Not a function."),
  ("metrics.summary", "Not a function."),
  ("model.describe_metrics()", "Not a method.")],
  k="report", d=0.2, s=35)
S(1, 3, 'recall', "For a classifier, model.score(X, y) returns by default:", [
  ("Mean accuracy", "Correct."),
  ("ROC-AUC", "Needs roc_auc_score."),
  ("Weighted F1 score", "Needs f1_score."),
  ("Log loss", "Needs log_loss.")],
  k="score default", d=0.3, s=35)
S(1, 1, 'recall', "Which estimator handles regression?", [
  ("RandomForestRegressor", "Correct."),
  ("RandomForestClassifier with a numeric target", "Classification."),
  ("KMeans", "Clustering."),
  ("PCA", "Dimensionality reduction.")],
  k="regressor", d=0.15, s=35)
S(1, 4, 'recall', "Which computes the confusion matrix?", [
  ("confusion_matrix(y_true, y_pred)", "Correct: from sklearn.metrics."),
  ("sklearn.confusion(y_pred)", "Not a function."),
  ("model.matrix()", "Not a method."),
  ("np.confusion(y_true)", "Not NumPy.")],
  k="confusion", d=0.2, s=35)
S(1, 2, 'recall', "train_test_split(X, y, test_size=0.2) returns:", [
  ("X_train, X_test, y_train, y_test", "Correct order."),
  ("X_train, y_train, X_test, y_test", "Wrong order."),
  ("A single DataFrame", "Returns four parts."),
  ("Only X_test", "Returns four parts.")],
  k="split order", d=0.25, s=35)

L(2,
  know="Pipeline and ColumnTransformer; OneHotEncoder(handle_unknown); SimpleImputer; cross_val_score and cross_validate; GridSearchCV/RandomizedSearchCV with param naming; CV splitters (StratifiedKFold, TimeSeriesSplit, GroupKFold); class_weight; joblib persistence.",
  do="Builds leakage-safe pipelines with preprocessing and tuned models.",
  indep="Builds sklearn pipelines independently.",
  scope="Team ML projects.",
  oos="Diagnosing sklearn pitfalls in depth (L3).",
  mistakes=["Preprocessing outside the pipeline", "Wrong param names in grid search", "Unknown categories crash in production"],
  subs=[("Pipelines", "Pipeline, ColumnTransformer."),
        ("Encoding and imputing", "Encoders and imputers."),
        ("Cross-validation", "Splitters and scoring."),
        ("Search", "Grid and random search."),
        ("Persistence", "Saving models.")])

S(2, 1, 'apply', "Why put scaling and the model inside one Pipeline before cross-validation?", [
  ("Preprocessing refits per fold", "Correct: avoids leakage."),
  ("Pipelines make models more accurate by default", "Not inherently."),
  ("It's required by StandardScaler", "Not required."),
  ("To use fewer lines", "Side benefit only.")],
  k="pipeline cv", d=0.35)
S(2, 1, 'apply', "Numeric columns need scaling and text categories need one-hot encoding. Which tool combines them?", [
  ("ColumnTransformer", "Correct."),
  ("FeatureUnion applied to all columns identically", "Same input to each."),
  ("VotingClassifier", "Ensembles models."),
  ("make_scorer", "For metrics.")],
  k="column transformer", d=0.3)
S(2, 2, 'apply', "Production data contains a city not seen in training and OneHotEncoder errors. Fix?", [
  ("handle_unknown='ignore'", "Correct: on OneHotEncoder."),
  ("OneHotEncoder(sparse=True)", "Sparsity doesn't handle unknowns."),
  ("Retrain on every request", "Impractical."),
  ("Drop the city column", "Loses signal.")],
  k="handle unknown", d=0.35)
S(2, 2, 'apply', "Which fills missing numeric values with the training median inside a pipeline?", [
  ("SimpleImputer(strategy='median')", "Correct."),
  ("df.fillna(df.median()) before splitting", "Leaks and sits outside the pipeline."),
  ("StandardScaler(with_nan='median')", "No such option."),
  ("dropna()", "Removes rows.")],
  k="imputer", d=0.3)
S(2, 4, 'apply', "In GridSearchCV over Pipeline([('prep', ...), ('clf', SVC())]), how do you name SVC's C parameter?", [
  ("'clf__C'", "Correct: step name, double underscore, param."),
  ("'C'", "Ambiguous inside a pipeline."),
  ("'clf.C'", "Wrong separator."),
  ("'SVC_C'", "Wrong format.")],
  k="param naming", d=0.35)
S(2, 3, 'apply', "Which splitter keeps all rows for one patient in the same fold?", [
  ("GroupKFold with groups=patient_id", "Correct."),
  ("StratifiedKFold with shuffle=True", "Ignores groups."),
  ("KFold", "Ignores groups."),
  ("ShuffleSplit", "Ignores groups.")],
  k="group kfold", d=0.35)
S(2, 3, 'apply', "Which splitter suits time-ordered data?", [
  ("TimeSeriesSplit", "Correct."),
  ("StratifiedKFold with shuffle=True", "Mixes future into training."),
  ("LeaveOneOut", "Ignores order."),
  ("RepeatedKFold", "Ignores order.")],
  k="tss", d=0.3)
S(2, 4, 'apply', "A grid has 6 x 5 x 4 combinations and each fit takes 10 minutes. What's more efficient?", [
  ("RandomizedSearchCV", "Correct: with a set n_iter."),
  ("GridSearchCV with cv=10", "Even slower."),
  ("Manual nested for loops", "Same cost."),
  ("Skip tuning entirely", "Leaves gains.")],
  k="random search", d=0.35)
S(2, 5, 'apply', "How do you save a fitted pipeline for later use?", [
  ("joblib.dump(pipe, 'model.joblib')", "Correct."),
  ("pipe.save('model')", "Not an sklearn method."),
  ("Export the predictions to CSV", "Loses the model."),
  ("print(pipe) to a log file", "Not saving.")],
  k="joblib", d=0.25)
S(2, 3, 'apply', "You need ROC-AUC across 5 folds. Which call?", [
  ("cross_val_score(..., scoring='roc_auc')", "Correct."),
  ("cross_val_score(pipe, X, y, cv=5)", "Default is accuracy for classifiers."),
  ("pipe.score(X, y, metric='auc')", "No metric argument."),
  ("roc_auc_score(pipe)", "Wrong arguments.")],
  k="cv scoring", d=0.35)

L(3,
  know="Diagnosing leakage through fit_transform; version incompatibility when loading pickles; feature order mismatches; convergence warnings; slow searches; probability calibration of SVC; pickle security.",
  do="Diagnoses scikit-learn errors and pitfalls and fixes them.",
  indep="Troubleshoots sklearn code independently.",
  scope="Production sklearn code.",
  oos="ML platform strategy (L4-L5).",
  mistakes=["Ignoring ConvergenceWarning", "Loading untrusted pickles", "Mismatched sklearn versions"],
  subs=[("Leakage bugs", "Fit on wrong data."),
        ("Persistence issues", "Versions and security."),
        ("Warnings and errors", "Convergence, shapes."),
        ("Performance", "Slow fits and searches.")])

S(3, 1, 'analyse_debug', "Code: X_all = scaler.fit_transform(X); then train_test_split(X_all, y). Problem?", [
  ("Scaler saw test data", "Correct: leakage."),
  ("fit_transform returns NaN on large data", "It doesn't."),
  ("Wrong split order", "Not the issue."),
  ("Nothing", "Leaks statistics.")],
  k="leak fit", d=0.3)
S(3, 2, 'analyse_debug', "Loading a joblib model gives InconsistentVersionWarning and odd predictions. Cause?", [
  ("Different sklearn version from training", "Correct: pin versions."),
  ("joblib files expire after 30 days", "No expiry."),
  ("Wrong file extension on the model file", "Not the cause."),
  ("Corrupt input data", "Less likely.")],
  k="version", d=0.4, fact=True)
S(3, 2, 'analyse_debug', "A user uploads a .pkl model to your service, which loads it with joblib.load. Risk?", [
  ("Unpickling can run arbitrary code", "Correct: only load trusted files."),
  ("Pickles are just data and always safe", "Not safe."),
  ("Slow loading", "Minor."),
  ("Version mismatch only", "Security is the bigger issue.")],
  k="pickle security", d=0.35)
S(3, 3, 'analyse_debug', "LogisticRegression shows ConvergenceWarning on unscaled data. Fix?", [
  ("Scale features or raise max_iter", "Correct."),
  ("Ignore it; results are always fine", "May be unconverged."),
  ("Use fewer rows", "Not a fix."),
  ("Switch to KMeans", "Wrong task.")],
  k="convergence", d=0.3)
S(3, 3, 'analyse_debug', "Production DataFrame has the same columns in a different order; predictions are wrong without an error. Why?", [
  ("Model was fit on a NumPy array without names", "Correct: positions shifted."),
  ("sklearn sorts columns alphabetically", "It doesn't."),
  ("Wrong random_state", "Unrelated."),
  ("Too many rows", "Unrelated.")],
  k="column order", d=0.45)
S(3, 4, 'analyse_debug', "GridSearchCV takes hours on an 8-core machine. Quick win?", [
  ("Set n_jobs=-1", "Correct (and narrow the grid)."),
  ("Set cv=20 for better estimates", "Slower."),
  ("Add more parameters", "Slower."),
  ("Use verbose=3", "Only logs.")],
  k="n jobs", d=0.3)
S(3, 4, 'analyse_debug', "SVC(probability=True) is slow and probabilities seem odd. Why?", [
  ("Internal Platt scaling with CV", "Correct."),
  ("SVC can't do classification at all", "It can."),
  ("Too many features in the training set", "Not the cause."),
  ("The RBF kernel is always the wrong choice", "Not necessarily.")],
  k="svc proba", d=0.5, fact=True)
S(3, 1, 'analyse_debug', "Target encoding computed on the whole training set before CV gives great CV scores but poor test scores. Why?", [
  ("Encoding leaked fold targets", "Correct: encode inside folds."),
  ("Test data is corrupted", "Not implied."),
  ("CV is broken in sklearn", "sklearn CV works as designed."),
  ("Too few folds", "Not the cause.")],
  k="target enc leak", d=0.5)
S(3, 3, 'analyse_debug', "ValueError: X has 12 features, but the model expects 14. Cause?", [
  ("Inference features differ from training", "Correct: reuse the fitted pipeline."),
  ("sklearn limits models to 12 features", "No such limit."),
  ("Wrong random_state", "Unrelated."),
  ("Too many rows", "Unrelated.")],
  k="feature mismatch", d=0.3)
S(3, 2, 'analyse_debug', "A colleague retrains, and the saved model's predictions differ every run. What's missing?", [
  ("Fixed random_state", "Correct: in estimators and splits."),
  ("A faster computer for retraining", "Irrelevant."),
  ("A larger test set each time", "Doesn't fix randomness."),
  ("More features in the model", "Irrelevant.")],
  k="repro", d=0.3)

L(4,
  know="When sklearn fits vs other libraries (XGBoost/LightGBM, deep learning frameworks); custom transformers; serving sklearn models; model size and latency; code structure for maintainability.",
  do="Designs sklearn-based ML code and reviews it.",
  indep="Leads sklearn usage for a team.",
  scope="Multiple projects.",
  oos="Enterprise ML platform strategy (L5).",
  mistakes=["Logic outside pipelines that serving forgets", "Huge models for low-latency APIs", "Untested custom transformers"],
  subs=[("Library choice", "sklearn vs others."),
        ("Custom components", "Transformers."),
        ("Serving", "Latency and size."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "20 million rows of tabular data; training on one machine is too slow with sklearn's RandomForest. Option?", [
  ("HistGradientBoosting or LightGBM", "Correct: histogram methods scale better."),
  ("A bigger RandomForest with more trees", "Slower."),
  ("Sample to 1,000 rows", "Loses signal."),
  ("Export to Excel and fit there", "Excel can't scale to this.")],
  k="scale choice", d=0.45)
S(4, 2, 'tradeoff_scenario', "Feature engineering is custom Python run before the pipeline. Serving keeps breaking. Fix?", [
  ("Make it a pipeline transformer", "Correct."),
  ("Copy the code into the API by hand", "Drifts."),
  ("Document it in a wiki", "Doesn't enforce."),
  ("Drop the features", "Loses value.")],
  k="custom transformer", d=0.4)
S(4, 3, 'tradeoff_scenario', "A 2 GB random forest must answer in under 20 ms. What do you consider?", [
  ("Fewer, shallower trees", "Correct: or a lighter model."),
  ("A bigger server only", "Size still hurts."),
  ("More trees", "Slower."),
  ("Accept slow responses", "Misses SLA.")],
  k="latency", d=0.4)
S(4, 4, 'spot_the_flaw', "Review this training script. What's the flaw?", [
  ("Imputation fitted before split", "Correct: leakage."),
  ("Pipelines can't contain RandomForest", "They can."),
  ("cv=5 is wrong", "Fine."),
  ("Nothing", "Leakage.")],
  k="script flaw", d=0.35,
  code="X = SimpleImputer().fit_transform(X)\nscores = cross_val_score(RandomForestClassifier(), X, y, cv=5)", lang="python")
S(4, 4, 'spot_the_flaw', "Review this serving code. What's the concern?", [
  ("User-supplied model path", "Correct: pickle code execution."),
  ("joblib is too slow for serving", "Minor."),
  ("predict_proba is the wrong call", "Fine."),
  ("Nothing", "Security risk.")],
  k="serving flaw", d=0.4,
  code="model = joblib.load(request.args['model_path'])\nreturn model.predict_proba(X)", lang="python")
R(4, 2, "Order the steps to build a custom transformer.", [
  ("Subclass BaseEstimator and TransformerMixin", "First."),
  ("Implement fit returning self", "Learn state."),
  ("Implement transform", "Transform."),
  ("Unit test inside a pipeline", "Verify.")],
  k="transformer order", d=0.4)
R(4, 1, "Order a robust sklearn workflow.", [
  ("Split off a test set", "First."),
  ("Build pipeline with preprocessing", "Build."),
  ("Tune with CV on training data", "Tune."),
  ("Evaluate once on test, then save", "Finish.")],
  k="workflow order", d=0.35)
M(4, 3, "Which reduce sklearn model latency? Select all that apply.", ok=[
  ("Fewer trees", "Correct."),
  ("Smaller max_depth", "Correct."),
  ("Batching requests", "Correct.")], bad=[
  ("More estimators", "Slower."),
  ("probability=True on SVC", "Slower.")],
  k="latency levers", d=0.4, s=100)
M(4, 2, "What must a custom transformer do to work in pipelines? Select all that apply.", ok=[
  ("Implement fit and transform", "Correct."),
  ("Store learned state in attributes ending with _", "Correct convention.")], bad=[
  ("Print output", "Not required."),
  ("Read global variables", "Fragile."),
  ("Refit in transform", "Leaks.")],
  k="transformer rules", d=0.45, s=100)
M(4, 4, "What should an sklearn code review check? Select all that apply.", ok=[
  ("All preprocessing in the pipeline", "Correct."),
  ("Pinned library versions", "Correct."),
  ("Fixed random_state", "Correct.")], bad=[
  ("Variable names in caps", "Style only."),
  ("Number of comments", "Not quality.")],
  k="review", d=0.35, s=100)

L(5,
  know="Standard ML tooling stack; when sklearn is enough; templates and shared components; dependency governance; skills.",
  do="Sets tooling standards for classical ML across teams.",
  indep="Leads ML engineering standards.",
  scope="Enterprise.",
  oos="Calling fit (L1).",
  mistakes=["Every team reinventing preprocessing", "Unpinned dependencies", "Over-engineering simple problems"],
  subs=[("Tooling stack", "Standard libraries."),
        ("Shared components", "Templates."),
        ("Dependencies", "Versions and security."),
        ("Skills", "Training.")])

J(5, 1, 'case_study', "Teams use sklearn, XGBoost, LightGBM, and custom code inconsistently. What standard do you set? Choose and justify.", [
  ("A small supported stack with clear use cases", "Correct."),
  ("Allow any library, no guidance at all", "Unsupportable."),
  ("Mandate one library for everything, with no exceptions", "Too rigid."),
  ("Build an in-house library", "Costly.")],
  rubric=[("Stack", 2, "Supported set", "Partial", "None"),
          ("Guidance", 2, "When to use each", "Partial", "None"),
          ("Exceptions", 1, "Process", "Brief", "None")],
  strong="Support a small set of libraries with guidance on when to use each and an exception process.",
  weak="Anything goes.", k="stack", d=0.45)
J(5, 2, 'tradeoff_scenario', "Each team writes its own preprocessing. What do you do? Choose and justify.", [
  ("Shared, tested transformers and templates", "Correct."),
  ("Leave it to teams since data differs everywhere", "Duplication."),
  ("Ban preprocessing", "Absurd."),
  ("One giant shared script", "Brittle.")],
  rubric=[("Reuse", 2, "Shared components", "Partial", "None"),
          ("Quality", 2, "Tests", "Partial", "None"),
          ("Flex", 1, "Extensible", "Brief", "None")],
  strong="Provide shared, tested transformers and project templates that teams can extend.",
  weak="Each team alone.", k="shared prep", d=0.45)
J(5, 3, 'case_study', "A model broke in production after an unplanned sklearn upgrade. What policy do you set? Choose and justify.", [
  ("Pin versions; upgrade via tested releases", "Correct."),
  ("Always use the latest version automatically", "Unplanned breaks."),
  ("Never upgrade", "Security debt."),
  ("Let each server differ", "Inconsistent.")],
  rubric=[("Pinning", 2, "Locked deps", "Partial", "None"),
          ("Testing", 2, "Upgrade tests", "Partial", "None"),
          ("Cadence", 1, "Regular upgrades", "Brief", "None")],
  strong="Pin dependencies, test upgrades against saved models, and upgrade on a regular cadence.",
  weak="Latest always.", k="versions", d=0.45)
J(5, 4, 'tradeoff_scenario', "Should analysts be trained in sklearn or use low-code tools? Choose and justify.", [
  ("Match tool to role and task", "Correct."),
  ("Force everyone onto sklearn regardless of role", "Ignores needs."),
  ("Low-code only for all", "Limits experts."),
  ("No training", "Skill gap.")],
  rubric=[("Fit", 2, "Role-based", "Partial", "None"),
          ("Training", 2, "Paths", "Partial", "None"),
          ("Governance", 1, "Review", "Brief", "None")],
  strong="Offer role-based paths: low-code for routine analyst work, sklearn training for those building production models.",
  weak="Force sklearn.", k="skills", d=0.45)
J(5, 1, 'case_study', "A team proposes deep learning for a 5,000-row tabular problem. What do you advise? Choose and justify.", [
  ("Start with sklearn baselines and tree models", "Correct."),
  ("Approve deep learning since it's more advanced", "Usually weaker here."),
  ("Reject ML entirely", "Overreaction."),
  ("Buy a vendor model", "Unneeded.")],
  rubric=[("Baseline", 2, "Simple first", "Partial", "None"),
          ("Evidence", 2, "Compare", "Partial", "None"),
          ("Cost", 1, "Maintenance", "Brief", "None")],
  strong="Start with sklearn baselines and tree ensembles; adopt more complex models only with evidence.",
  weak="Approve DL.", k="dl small", d=0.45)
S(5, 3, 'strategy_standards', "What should the standard be for saved sklearn models?", [
  ("Pinned environment and trusted storage", "Correct."),
  ("Any pickle on any shared drive", "Insecure."),
  ("No saving; retrain on each request", "Impractical."),
  ("Email attachments", "Insecure.")],
  k="saved models", d=0.3)
S(5, 2, 'strategy_standards', "Where should preprocessing logic live?", [
  ("In the versioned pipeline", "Correct."),
  ("In each notebook separately", "Drifts."),
  ("In serving code only", "Training mismatch."),
  ("In a wiki", "Not executable.")],
  k="prep location", d=0.3)
S(5, 4, 'strategy_standards', "What's a sound rule for library choice?", [
  ("Simplest tool that meets needs", "Correct."),
  ("Newest framework available", "Hype."),
  ("Whatever is most complex", "Over-engineering."),
  ("Random", "Arbitrary.")],
  k="library rule", d=0.25)
M(5, 3, "Which reduce dependency risk? Select all that apply.", ok=[
  ("Lock files", "Correct."),
  ("Upgrade testing", "Correct."),
  ("Security scanning", "Correct.")], bad=[
  ("Auto-upgrade in prod", "Unplanned breaks."),
  ("Unpinned installs", "Drift.")],
  k="dep risk", d=0.35, s=110)
M(5, 2, "Which belong in an ML project template? Select all that apply.", ok=[
  ("Pipeline skeleton", "Correct."),
  ("Test setup", "Correct.")], bad=[
  ("Hard-coded credentials", "Insecure."),
  ("Production data copies", "Privacy risk."),
  ("Personal notebooks", "Not reusable.")],
  k="template", d=0.4, s=110)
