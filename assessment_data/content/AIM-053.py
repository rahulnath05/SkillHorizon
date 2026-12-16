from dsl import L, S, M, R, J
SKILL = 'AIM-053'  # MLflow

L(1,
  know="MLflow components (Tracking, Models, Model Registry, Projects); experiments and runs; parameters, metrics and artifacts; the MLflow UI.",
  do="Logs parameters, metrics and models for training runs and compares runs in the UI.",
  indep="Tracks experiments with guidance.",
  scope="Personal experiments.",
  oos="Registry workflows, deployment and tracking server setup (L2+).",
  mistakes=["Logging metrics as params", "Not naming experiments", "Forgetting to log the model artifact"],
  subs=[("Components", "What MLflow provides."),
        ("Runs and experiments", "Organising work."),
        ("Logging", "Params, metrics, artifacts."),
        ("UI", "Comparing runs.")])

S(1, 1, 'recall', "Which MLflow component records parameters and metrics of training runs?", [
  ("Tracking", "Correct."),
  ("Model Registry, which also stores every run's metrics", "It manages model versions."),
  ("Projects", "Packages code."),
  ("Recipes", "Templates, not tracking.")],
  k="tracking", d=0.2, s=35)
S(1, 2, 'recall', "In MLflow, what is an experiment?", [
  ("A named group of runs", "Correct."),
  ("A single execution of a training script", "That's a run."),
  ("A deployed model endpoint", "Not an experiment."),
  ("A dataset version", "Not an experiment.")],
  k="experiment", d=0.25, s=35)
S(1, 3, 'recall', "Learning rate 0.01 is best logged as a:", [
  ("Parameter", "Correct: mlflow.log_param."),
  ("Metric, so it can be plotted across training steps", "Metrics are results."),
  ("Artifact", "For files."),
  ("Tag only", "Possible, but params are standard.")],
  k="param", d=0.25, s=35)
S(1, 3, 'recall', "Validation accuracy per epoch is best logged as a:", [
  ("Metric with a step", "Correct."),
  ("Parameter, updated after each epoch with the new value", "Params are set once."),
  ("Artifact", "For files."),
  ("Experiment name", "Names group runs.")],
  k="metric step", d=0.3, s=35)
S(1, 3, 'recall', "A confusion matrix PNG should be saved with the run. How?", [
  ("Log it as an artifact", "Correct."),
  ("Log it as a parameter string", "Params are short values."),
  ("Email it to yourself", "Not tracked."),
  ("Keep it on your desktop", "Not tracked.")],
  k="artifact", d=0.2, s=35)
S(1, 4, 'recall', "Which command starts the local MLflow tracking UI?", [
  ("mlflow ui", "Correct."),
  ("mlflow start --dashboard", "Not a command."),
  ("python -m mlflow.web", "Not the usual entry point."),
  ("pip install mlflow-ui and run it", "Not needed.")],
  k="mlflow ui", d=0.2, s=35)
S(1, 2, 'recall', "Which call groups logging into one run?", [
  ("with mlflow.start_run():", "Correct."),
  ("mlflow.new_experiment_run()", "Not an API."),
  ("mlflow.begin()", "Not an API."),
  ("mlflow.open_run_session(), which creates a run per metric", "Not an API.")],
  k="start run", d=0.25, s=35)
S(1, 1, 'recall', "What does the MLflow Models format provide?", [
  ("A standard way to package models", "Correct: flavours plus pyfunc."),
  ("A hosted GPU cluster for training models", "Not this."),
  ("A labelling tool", "Not this."),
  ("A feature store", "Not this.")],
  k="models format", d=0.3, s=35)
S(1, 4, 'recall', "In the UI, how do you see which hyperparameters gave the best metric?", [
  ("Compare runs and sort by metric", "Correct."),
  ("Open each run's code file and read it line by line", "Slow."),
  ("Check the Registry", "Shows registered versions."),
  ("Check artifacts only", "Partial.")],
  k="compare runs", d=0.25, s=35)
S(1, 2, 'recall', "Why set an experiment name instead of using the default?", [
  ("Keeps related runs together", "Correct."),
  ("MLflow refuses to log anything to the default experiment", "It logs there."),
  ("It speeds up training", "No effect."),
  ("It encrypts runs", "No effect.")],
  k="name experiment", d=0.25, s=35)

L(2,
  know="Autologging; model signatures and input examples; Model Registry versions and aliases; tracking server with backend and artifact stores; loading models via pyfunc; nested runs; tags; MLflow Projects; LLM tracing and evaluation basics.",
  do="Sets up shared tracking, registers models with signatures and loads them for inference.",
  indep="Uses MLflow end to end for team projects.",
  scope="Team ML projects.",
  oos="Diagnosing tracking and deployment issues (L3).",
  mistakes=["Local file store for a team", "No signatures", "Promoting models by copying files"],
  subs=[("Autolog and signatures", "Capturing models well."),
        ("Registry", "Versions and aliases."),
        ("Tracking server", "Shared setup."),
        ("Loading and serving", "pyfunc and serving."),
        ("Organisation", "Tags and nested runs.")])

S(2, 1, 'apply', "Which captures params, metrics and the model automatically for scikit-learn?", [
  ("mlflow.sklearn.autolog()", "Correct (or mlflow.autolog())."),
  ("mlflow.log_everything()", "Not an API."),
  ("sklearn.mlflow.enable()", "Not an API."),
  ("Manual print statements in the training loop", "Not tracked.")],
  k="autolog", d=0.3, s=35)
S(2, 1, 'apply', "Why log a model signature?", [
  ("It records expected inputs and outputs", "Correct: validated at inference."),
  ("It makes training faster by fixing column order", "Not its purpose."),
  ("It encrypts the model", "Signatures don't encrypt."),
  ("It's required to log metrics", "Metrics log without one.")],
  k="signature", d=0.35, s=35)
S(2, 2, 'apply', "In recent MLflow versions, how do you mark the version serving production?", [
  ("Set an alias like 'champion'", "Correct: aliases replace deprecated stages."),
  ("Rename the model to include the word production", "Not the mechanism."),
  ("Copy the artifact to a prod folder by hand", "Untracked."),
  ("Delete other versions", "Loses history.")],
  k="alias", d=0.45, fact=True)
S(2, 2, 'apply', "Which URI loads the model version with alias 'champion' for model 'churn'?", [
  ("models:/churn@champion", "Correct."),
  ("models:/churn/champion", "Version or legacy stage path, not alias."),
  ("runs:/churn@champion", "runs: takes a run ID."),
  ("file://churn/champion", "Not a registry URI.")],
  k="alias uri", d=0.5, fact=True)
S(2, 3, 'apply', "A team of eight needs shared tracking. What do you set up?", [
  ("Tracking server with DB backend and object store", "Correct."),
  ("Each person's local mlruns folder, zipped and emailed weekly", "No sharing."),
  ("A spreadsheet", "Not MLflow."),
  ("Git commits of mlruns", "Fragile.")],
  k="tracking server", d=0.35)
S(2, 3, 'apply', "How does client code point to the shared tracking server?", [
  ("mlflow.set_tracking_uri(...) or MLFLOW_TRACKING_URI", "Correct."),
  ("By copying the server's database file onto the laptop", "Not how it works."),
  ("mlflow.connect()", "Not an API."),
  ("Automatically", "Needs configuration.")],
  k="tracking uri", d=0.3, s=35)
S(2, 4, 'apply', "A batch job must score data with any registered model regardless of library. What do you use?", [
  ("mlflow.pyfunc.load_model", "Correct: generic predict interface."),
  ("pickle.load on whatever file is in the artifact folder", "Brittle and unsafe."),
  ("Re-train each time", "Wasteful."),
  ("Copy the training code", "Duplication.")],
  k="pyfunc", d=0.35)
S(2, 4, 'apply', "Which serves a registered model as a local REST endpoint for testing?", [
  ("mlflow models serve -m models:/churn@champion", "Correct."),
  ("mlflow ui --serve-model churn --port 5001", "Not an option."),
  ("python model.pkl --serve --port 5000", "Not a server."),
  ("mlflow run serve", "Projects run code.")],
  k="models serve", d=0.4, fact=True)
S(2, 5, 'apply', "A hyperparameter search creates 50 child runs. How do you organise them?", [
  ("Nested runs under a parent run", "Correct."),
  ("A separate experiment for each of the 50 trials", "Scatters results."),
  ("Delete all but the best", "Loses evidence."),
  ("One run overwriting metrics", "Loses trials.")],
  k="nested runs", d=0.35)
S(2, 5, 'apply', "How do you mark runs with the dataset version used?", [
  ("A tag or logged dataset input", "Correct."),
  ("Put the version number in the run's random ID", "IDs are generated."),
  ("Nothing", "Loses lineage."),
  ("A metric", "Metrics are numeric results.")],
  k="dataset tag", d=0.35)

L(3,
  know="Diagnosing missing artifacts, environment mismatches, signature errors, slow tracking servers, registry permission issues; reproducibility gaps; large artifact handling.",
  do="Diagnoses MLflow tracking, registry and deployment problems and fixes causes.",
  indep="Troubleshoots MLflow independently.",
  scope="Shared ML platforms.",
  oos="Platform strategy (L4-L5).",
  mistakes=["Ignoring pip environment files", "Logging huge artifacts every step", "Local paths in artifact URIs"],
  subs=[("Artifacts and storage", "Missing or large artifacts."),
        ("Environments", "Dependency mismatches."),
        ("Inference errors", "Signature mismatches."),
        ("Reproducibility", "Re-running results.")])

S(3, 1, 'analyse_debug', "Teammates see runs but 'artifact not found' errors. The server uses ./mlruns on the server's disk with --default-artifact-root unset. Why?", [
  ("Artifacts saved to local paths others can't reach", "Correct: use a shared object store."),
  ("Artifacts are deleted automatically after 24 hours", "No such default."),
  ("Wrong browser", "Browser doesn't affect storage."),
  ("Metrics are too large", "Unrelated.")],
  k="artifact location", d=0.5)
S(3, 2, 'analyse_debug', "A loaded model fails in production with a version mismatch of scikit-learn. What helps?", [
  ("Use the logged environment files", "Correct: requirements or conda env."),
  ("Upgrade every library to the latest version and retry", "Mismatch persists."),
  ("Delete the signature", "Unrelated."),
  ("Retrain in production", "Avoids the issue.")],
  k="env mismatch", d=0.45)
S(3, 3, 'analyse_debug', "Inference fails with a schema enforcement error: column 'age' expected long, got double. What's happening?", [
  ("Input doesn't match the logged signature", "Correct: cast inputs or update the signature."),
  ("MLflow can't handle numeric columns", "It can."),
  ("The registry is offline", "Different error."),
  ("Wrong alias", "Different error.")],
  k="schema enforcement", d=0.45)
S(3, 4, 'analyse_debug', "Rerunning a 'best' run gives different metrics. Logged params match. What's likely missing?", [
  ("Seeds, data version or code version", "Correct."),
  ("MLflow randomises metrics on display", "Metrics are stored as logged."),
  ("The UI is cached", "Not the cause."),
  ("Wrong experiment", "Params match.")],
  k="reproducibility", d=0.45)
S(3, 1, 'analyse_debug', "Tracking slows training to a crawl; the script logs a 200 MB checkpoint every step. Fix?", [
  ("Log checkpoints less often", "Correct."),
  ("Log checkpoints twice per step for safety", "Worse."),
  ("Disable metrics", "Loses tracking."),
  ("Use a faster laptop", "Doesn't fix design.")],
  k="large artifacts", d=0.35)
S(3, 3, 'analyse_debug', "A data scientist can't set an alias on a registered model. What's likely?", [
  ("Lacking registry permission", "Correct."),
  ("Aliases can't be used with any model flavour", "They can."),
  ("Model too big", "Unrelated."),
  ("Too many versions", "Unrelated.")],
  k="registry permission", d=0.35)
S(3, 2, 'analyse_debug', "A pyfunc model with custom preprocessing works in the notebook but not when served. Why?", [
  ("Custom code not packaged with the model", "Correct: use code_paths or a pyfunc class."),
  ("Serving ignores all Python code by design", "It runs the model's code."),
  ("Wrong port", "Different error."),
  ("Metrics missing", "Unrelated.")],
  k="code paths", d=0.55, fact=True)
S(3, 4, 'analyse_debug', "Nobody knows which training data produced the 'champion' model. What practice was missing?", [
  ("Logging dataset inputs or versions", "Correct."),
  ("Using more aliases on the model", "Aliases don't record data."),
  ("Bigger artifacts", "Size doesn't record lineage."),
  ("Fewer runs", "Run count isn't lineage.")],
  k="data lineage", d=0.35)
S(3, 1, 'analyse_debug', "The tracking UI is slow with millions of runs in a SQLite backend. Fix?", [
  ("Move to a server database", "Correct: e.g. PostgreSQL."),
  ("Delete the UI and only use the API", "Same store."),
  ("Log fewer metrics", "Partial."),
  ("Restart nightly", "Masks it.")],
  k="sqlite scale", d=0.45)
S(3, 2, 'analyse_debug', "A model logged on Python 3.12 fails to load on a 3.9 server. Why?", [
  ("Python and dependency versions differ", "Correct."),
  ("MLflow models only work on Windows", "Models are cross-platform."),
  ("Signature missing", "Different error."),
  ("Wrong alias", "Different error.")],
  k="python version", d=0.4)

L(4,
  know="MLOps workflows with MLflow; CI/CD for models; promotion policies; Databricks/Unity Catalog integration; governance; LLMOps (tracing, evaluation); alternatives.",
  do="Designs MLflow-based MLOps processes and reviews others' setups.",
  indep="Leads MLOps for a team.",
  scope="Multiple models and teams.",
  oos="Enterprise ML platform strategy (L5).",
  mistakes=["Manual promotion", "No evaluation gates", "Tracking without governance"],
  subs=[("Promotion workflows", "Gates and aliases."),
        ("CI/CD", "Automation."),
        ("LLMOps", "Tracing and evaluation."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "How should a new model version replace the champion?", [
  ("Automated eval gate, then alias update", "Correct."),
  ("Whenever its training accuracy is higher than the current one", "Training metrics overfit."),
  ("When the data scientist feels confident", "Subjective."),
  ("Randomly", "Random promotion is ungoverned.")],
  k="promotion gate", d=0.45)
S(4, 2, 'tradeoff_scenario', "Should model training and registration run from notebooks or pipelines?", [
  ("Pipelines for production models", "Correct: notebooks for exploration."),
  ("Notebooks forever, because they're easier to read", "Not reproducible."),
  ("Neither", "No process."),
  ("Spreadsheets", "Spreadsheets aren't pipelines.")],
  k="pipelines", d=0.4)
S(4, 3, 'tradeoff_scenario', "An LLM app needs debugging of multi-step chains. What MLflow feature helps?", [
  ("Tracing", "Correct: records each step's inputs and outputs."),
  ("Model signatures, which show the chain's intermediate steps", "Signatures describe I/O only."),
  ("Projects", "Packaging."),
  ("Nested runs only", "Not step-level traces.")],
  k="llm tracing", d=0.5, fact=True)
S(4, 4, 'spot_the_flaw', "Review this promotion process. What is the flaw?", [
  ("No evaluation or approval gate", "Correct."),
  ("Aliases can't be set from scripts", "They can."),
  ("Nightly retraining is never allowed", "It can be fine."),
  ("Nothing", "Untested models reach prod.")],
  k="promotion flaw", d=0.4,
  code="Nightly job: retrain -> register new version -> set alias 'champion' automatically", lang="text")
S(4, 4, 'spot_the_flaw', "Review this tracking setup. What is the main concern?", [
  ("No access control on shared tracking", "Correct."),
  ("PostgreSQL can't back MLflow", "It can."),
  ("S3 can't store artifacts", "It can."),
  ("Nothing", "Anyone can change models.")],
  k="access flaw", d=0.45,
  code="MLflow server: PostgreSQL + S3, public URL, no authentication, all users can set aliases", lang="text")
R(4, 1, "Order the steps to promote a model.", [
  ("Train and log in a pipeline", "Produce."),
  ("Register a new version", "Version."),
  ("Run evaluation gate", "Validate."),
  ("Move the champion alias", "Promote.")],
  k="promotion order", d=0.4)
R(4, 2, "Order these from least to most reproducible.", [
  ("Ad hoc notebook, nothing logged", "Least."),
  ("Notebook with MLflow params and metrics", "Better."),
  ("Pipeline with logged environment", "Good."),
  ("Pipeline with data and code versions logged", "Most.")],
  k="repro order", d=0.4)
M(4, 1, "What should an evaluation gate check before promotion? Select all that apply.", ok=[
  ("Holdout metrics vs champion", "Correct."),
  ("Fairness or slice metrics", "Correct."),
  ("Signature compatibility", "Correct.")], bad=[
  ("Training loss only", "Overfits."),
  ("Run duration", "Not quality.")],
  k="gate checks", d=0.4, s=100)
M(4, 3, "Which MLflow features support LLM apps? Select all that apply.", ok=[
  ("Tracing", "Correct."),
  ("LLM evaluation", "Correct.")], bad=[
  ("Model Registry deleting prompts", "Not a feature."),
  ("Automatic prompt writing", "Not a feature."),
  ("GPU provisioning", "Not MLflow.")],
  k="llm features", d=0.45, s=100, fact=True)
M(4, 2, "Which belong in ML CI/CD? Select all that apply.", ok=[
  ("Unit tests for features", "Correct."),
  ("Automated training pipeline", "Correct."),
  ("Evaluation gates", "Correct.")], bad=[
  ("Manual file copies", "Error-prone."),
  ("No versioning", "Untraceable.")],
  k="ml cicd", d=0.35, s=100)

L(5,
  know="ML platform strategy; managed vs self-hosted MLflow; governance and audit; model risk management; standards.",
  do="Sets organisation strategy for experiment tracking and model management.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise ML platform.",
  oos="Logging runs (L1-L3).",
  mistakes=["Every team its own tracker", "No model inventory", "Self-hosting without capacity"],
  subs=[("Platform", "Managed vs self-hosted."),
        ("Governance", "Inventory and audit."),
        ("Standards", "Required practices."),
        ("Operating model", "Ownership.")])

J(5, 1, 'case_study', "Five teams run separate trackers and tools. What do you do? Choose and justify.", [
  ("Standardise on a shared platform", "Correct."),
  ("Let each team keep its own tracker indefinitely", "Fragmented."),
  ("Ban tracking", "Absurd."),
  ("Buy a sixth tool", "More sprawl.")],
  rubric=[("Standard", 2, "Shared tracker and registry", "Partial", "None"),
          ("Migration", 2, "Phased", "Partial", "None"),
          ("Value", 1, "Visibility, reuse", "Brief", "None")],
  strong="Move teams to one shared tracking and registry platform in phases, giving a single model inventory.",
  weak="Keep separate.", k="tracker sprawl", d=0.5)
J(5, 1, 'tradeoff_scenario', "Managed MLflow (e.g. Databricks) or self-hosted? Choose and justify.", [
  ("Weigh ops cost, integration and control", "Correct."),
  ("Self-host always, since open source is free", "Ops cost ignored."),
  ("Managed always, whatever the price", "Ignores cost."),
  ("Neither", "No tracking.")],
  rubric=[("Cost", 2, "Total cost", "Partial", "None"),
          ("Integration", 2, "Existing platform", "Partial", "None"),
          ("Control", 1, "Security needs", "Brief", "None")],
  strong="Compare total cost including operations, integration with the data platform, and security needs.",
  weak="Self-host.", k="managed vs self", d=0.5)
J(5, 2, 'case_study', "Auditors ask which models are in production and how they were validated. How do you answer reliably? Choose and justify.", [
  ("Registry inventory with linked evidence", "Correct."),
  ("Ask each team to fill in a spreadsheet before the audit", "Unreliable."),
  ("Say you don't track it", "Fails audit."),
  ("Show code", "Insufficient.")],
  rubric=[("Inventory", 2, "Registry", "Partial", "None"),
          ("Evidence", 2, "Runs, evals linked", "Partial", "None"),
          ("Process", 1, "Approvals", "Brief", "None")],
  strong="Use the registry as the inventory, linking each version to training runs, evaluations and approvals.",
  weak="Spreadsheet.", k="audit models", d=0.55)
J(5, 3, 'tradeoff_scenario', "What experiment tracking standard do you set? Choose and justify.", [
  ("Required params, data version, env, signature", "Correct."),
  ("Track whatever each data scientist thinks is useful", "Inconsistent."),
  ("Nothing", "No reproducibility."),
  ("Everything, every step", "Costly noise.")],
  rubric=[("Minimum set", 2, "Required fields", "Partial", "None"),
          ("Automation", 2, "Templates, autolog", "Partial", "None"),
          ("Checks", 1, "Gate enforcement", "Brief", "None")],
  strong="A minimum: params, data version, environment and signature, automated via templates and enforced at promotion.",
  weak="Anything.", k="tracking standard", d=0.45)
J(5, 4, 'case_study', "Who owns the ML platform and who owns models? Choose and justify.", [
  ("Platform team owns tools; product teams own models", "Correct."),
  ("The platform team owns every model in production", "Lacks domain context."),
  ("No one", "Risk."),
  ("Vendors", "Not theirs.")],
  rubric=[("Split", 2, "Clear roles", "Partial", "None"),
          ("Support", 2, "Platform SLAs", "Partial", "None"),
          ("Accountability", 1, "Model owners", "Brief", "None")],
  strong="The platform team runs MLflow and pipelines; product teams own their models and their performance.",
  weak="Platform owns all.", k="ownership split", d=0.45)
S(5, 2, 'strategy_standards', "What should every production model in the registry have?", [
  ("Owner, evaluation evidence, approval", "Correct."),
  ("A colourful description written by marketing", "Not evidence."),
  ("Nothing", "Ungoverned."),
  ("Only a name", "Insufficient.")],
  k="registry requirements", d=0.35)
S(5, 3, 'strategy_standards', "How should models reach production?", [
  ("Through automated, gated pipelines", "Correct."),
  ("By whoever has access copying files to the server", "Uncontrolled."),
  ("Email", "Uncontrolled."),
  ("USB drives", "Uncontrolled.")],
  k="prod path", d=0.3)
S(5, 1, 'strategy_standards', "What drives the managed vs self-hosted choice most?", [
  ("Total cost and integration", "Correct."),
  ("Which tool had the most conference talks this year", "Hype."),
  ("Logo", "Irrelevant."),
  ("Age", "Irrelevant.")],
  k="platform driver", d=0.35)
M(5, 2, "Which support model governance? Select all that apply.", ok=[
  ("Central model registry", "Correct."),
  ("Linked evaluation evidence", "Correct."),
  ("Access control on promotion", "Correct.")], bad=[
  ("Unlogged models", "Untraceable."),
  ("Anyone can set aliases", "Uncontrolled.")],
  k="governance support", d=0.35, s=110)
M(5, 4, "Which are platform team responsibilities? Select all that apply.", ok=[
  ("Running tracking servers", "Correct."),
  ("Pipeline templates", "Correct.")], bad=[
  ("Choosing each model's features", "Product team."),
  ("Owning model accuracy", "Product team."),
  ("Labelling business data", "Domain team.")],
  k="platform duties", d=0.4, s=110)
