from dsl import L, S, M, R, J
SKILL = 'AIM-098'  # LLM evaluation

L(1,
  know="Why LLM outputs need evaluation; reference-based vs reference-free evaluation; human review; test sets; common quality dimensions (correctness, relevance, faithfulness, safety); non-determinism.",
  do="Builds a small test set and scores LLM outputs against clear criteria.",
  indep="Evaluates outputs with guidance.",
  scope="A single LLM feature.",
  oos="LLM-as-judge design and statistics (L2+).",
  mistakes=["Judging from a handful of demos", "No written criteria", "Running each case once and ignoring variance"],
  subs=[("Purpose", "Why evaluate."),
        ("Test sets", "Building cases."),
        ("Criteria", "Quality dimensions."),
        ("Methods", "Human, automatic, references.")])

S(1, 1, 'recall', "Why evaluate an LLM feature on a fixed test set rather than a few demos?", [
  ("Demos are cherry-picked", "Correct: a test set measures typical quality."),
  ("Test sets make the model itself more accurate", "Measurement doesn't change the model."),
  ("Demos cost more tokens", "Not the reason."),
  ("Vendors require test sets", "Not required.")],
  k="why test set", d=0.2, s=35)
S(1, 3, 'recall', "An answer is fluent but states a wrong refund period. Which dimension fails?", [
  ("Correctness", "Correct."),
  ("Fluency, since good writing implies right facts", "Fluency is fine here."),
  ("Latency", "Speed isn't the issue."),
  ("Format", "Format is fine.")],
  k="correctness", d=0.2, s=35)
S(1, 3, 'recall', "In RAG, 'faithfulness' means the answer:", [
  ("Is supported by the retrieved context", "Correct."),
  ("Repeats the user's question back word for word", "Not faithfulness."),
  ("Is polite", "Tone."),
  ("Is short", "Length.")],
  k="faithfulness", d=0.3, s=35)
S(1, 4, 'recall', "Reference-based evaluation compares outputs to:", [
  ("Known good answers", "Correct."),
  ("Outputs from the previous day chosen at random", "Not references."),
  ("The prompt text", "Not a reference."),
  ("Token counts", "Not quality.")],
  k="reference based", d=0.25, s=35)
S(1, 2, 'recall', "A good test set for a support bot should include:", [
  ("Common, edge and tricky cases", "Correct."),
  ("Only the five questions the team finds easiest to answer", "Unrepresentative."),
  ("Random tweets", "Off-domain."),
  ("Only adversarial inputs", "Unbalanced.")],
  k="coverage", d=0.25, s=35)
S(1, 1, 'recall', "The same prompt gives different answers on reruns. What does this mean for evaluation?", [
  ("Run cases more than once or fix sampling", "Correct."),
  ("Results are meaningless so skip evaluation", "Overreaction."),
  ("Only the first run counts", "Arbitrary."),
  ("The model is broken", "Normal behaviour.")],
  k="nondeterminism", d=0.3, s=35)
S(1, 4, 'recall', "Why write scoring criteria before reviewers start scoring?", [
  ("So reviewers score consistently", "Correct."),
  ("Criteria make scoring take longer, which improves care", "Not the purpose."),
  ("It's a legal rule", "Not generally."),
  ("To reduce test cases", "Unrelated.")],
  k="criteria first", d=0.25, s=35)
S(1, 3, 'recall', "An answer is correct but ignores what the user actually asked. Which dimension fails?", [
  ("Relevance", "Correct."),
  ("Faithfulness to the source documents", "May be faithful."),
  ("Safety", "Not unsafe."),
  ("Latency", "Unrelated.")],
  k="relevance", d=0.25, s=35)
S(1, 2, 'recall', "Where should test cases ideally come from?", [
  ("Anonymised real queries plus edge cases", "Correct."),
  ("The model itself, generating all cases unchecked", "Unvalidated."),
  ("Only the developer's imagination", "Narrow."),
  ("Public benchmarks only", "May not fit your task.")],
  k="case source", d=0.3, s=35)
S(1, 1, 'recall', "A summariser's outputs need checking. Which is reference-free?", [
  ("Rating summaries against a rubric", "Correct."),
  ("Comparing each summary word by word with a gold one", "Reference-based."),
  ("Exact match", "Reference-based."),
  ("BLEU", "Reference-based.")],
  k="reference free", d=0.3, s=35)

L(2,
  know="Automatic metrics (exact match, F1, ROUGE, BLEU) and their limits; LLM-as-judge with rubrics; pairwise comparison; RAG metrics (context precision/recall, faithfulness); human eval with agreement measures; regression suites in CI.",
  do="Sets up automated and human evaluation for LLM features and runs regressions.",
  indep="Builds eval pipelines for team features.",
  scope="Team LLM products.",
  oos="Diagnosing misleading evals (L3).",
  mistakes=["ROUGE for open-ended answers", "Judge without rubric", "No agreement check between raters"],
  subs=[("Automatic metrics", "EM, F1, ROUGE."),
        ("LLM-as-judge", "Rubric judges."),
        ("Pairwise", "Comparisons."),
        ("RAG metrics", "Retrieval and generation."),
        ("Human eval", "Raters and agreement.")])

S(2, 1, 'apply', "Extracting invoice numbers: which metric fits best?", [
  ("Exact match", "Correct: one right answer."),
  ("ROUGE-L between the extracted text and the invoice", "Overkill and fuzzy."),
  ("Human rating of style", "Unneeded."),
  ("BLEU", "For translation overlap.")],
  k="exact match", d=0.2)
S(2, 1, 'apply', "Why is ROUGE weak for open-ended assistant answers?", [
  ("Good answers can use different words", "Correct: overlap ≠ quality."),
  ("ROUGE only works on Chinese text", "Works on many languages."),
  ("It's too slow", "It's fast."),
  ("It needs GPUs", "It doesn't.")],
  k="rouge limits", d=0.3)
S(2, 2, 'apply', "Setting up an LLM judge. What matters most?", [
  ("A clear rubric with defined levels", "Correct: plus examples."),
  ("Using the largest judge model with no instructions", "Unanchored."),
  ("A 1–100 scale", "Coarse scales are more reliable."),
  ("Judging without the source context", "Can't check faithfulness.")],
  k="judge rubric", d=0.35)
S(2, 2, 'apply', "How do you check that an LLM judge is trustworthy?", [
  ("Compare its scores with human labels", "Correct."),
  ("Ask the judge whether it is accurate", "Self-report."),
  ("Use it on more data", "Doesn't validate."),
  ("Trust the vendor", "Unverified.")],
  k="validate judge", d=0.35)
S(2, 3, 'apply', "Comparing two prompt versions, which method gives more reliable judgements?", [
  ("Pairwise A vs B with order randomised", "Correct."),
  ("Absolute 1–10 scores from a single run each", "Noisier."),
  ("Word counts", "Not quality."),
  ("Latency", "Not quality.")],
  k="pairwise", d=0.35)
S(2, 4, 'apply', "Context recall in RAG evaluation measures:", [
  ("Whether retrieval found the needed info", "Correct."),
  ("How well the model remembers earlier chat turns", "Not this."),
  ("Answer politeness", "Not this."),
  ("Token usage", "Not this.")],
  k="context recall", d=0.4)
S(2, 4, 'apply', "RAG answers are wrong. Retrieval metrics are high, faithfulness is low. Where is the problem?", [
  ("Generation: the model strays from the context", "Correct."),
  ("Retrieval, because high scores mean it's broken", "Retrieval is fine."),
  ("The embedding model", "Retrieval is fine."),
  ("The test set size", "Not implied.")],
  k="locate fault", d=0.45)
S(2, 5, 'apply', "Two raters agree on 70% of labels. What else do you compute?", [
  ("Cohen's kappa to adjust for chance agreement", "Correct."),
  ("Nothing; 70% agreement proves raters are reliable", "Ignores chance."),
  ("Average of their scores only", "Hides disagreement."),
  ("ROUGE between raters", "Wrong tool.")],
  k="kappa", d=0.45)
S(2, 5, 'apply', "Raters disagree often on 'helpfulness'. First fix?", [
  ("Clarify guidelines, then recalibrate", "Correct: add examples."),
  ("Replace raters until scores agree", "Hides ambiguity."),
  ("Average and move on", "Noise remains."),
  ("Drop the dimension", "Loses signal.")],
  k="rater guidelines", d=0.35)
S(2, 1, 'apply', "How do you stop prompt changes from silently breaking quality?", [
  ("Run the eval suite in CI on every change", "Correct."),
  ("Ask users to report problems after release", "Too late."),
  ("Freeze prompts forever", "Blocks improvement."),
  ("Manual spot checks monthly", "Too slow.")],
  k="ci regression", d=0.3)

L(3,
  know="Judge biases (position, verbosity, self-preference); benchmark contamination; overfitting to eval sets; small-sample noise; distribution mismatch between evals and production; metric gaming.",
  do="Finds why evaluation results mislead and fixes the evaluation design.",
  indep="Diagnoses evaluation problems independently.",
  scope="LLM evaluation programmes.",
  oos="Evaluation strategy (L4-L5).",
  mistakes=["Trusting a judge that prefers long answers", "Declaring a win from 20 cases", "Public benchmark scores as product quality"],
  subs=[("Judge bias", "Position, verbosity, self-preference."),
        ("Statistics", "Noise and sample size."),
        ("Validity", "Mismatch and contamination."),
        ("Gaming", "Overfitting to evals.")])

S(3, 1, 'analyse_debug', "In pairwise tests, the judge prefers whichever answer is shown first 65% of the time. Cause and fix?", [
  ("Position bias; swap order and average", "Correct."),
  ("The first answers really are better every time", "Implausible at 65%."),
  ("Temperature too low", "Not the cause."),
  ("Too many test cases", "Not the cause.")],
  k="position bias", d=0.4)
S(3, 1, 'analyse_debug', "A new prompt wins on the judge mainly by producing longer answers that users dislike. What is happening?", [
  ("Verbosity bias", "Correct: control for length in the rubric."),
  ("Users are wrong", "User data matters."),
  ("Exact match failure", "Not this metric."),
  ("Contamination", "Different issue.")],
  k="verbosity bias", d=0.4)
S(3, 2, 'analyse_debug', "Version B beats A 11 to 9 on 20 cases. The team wants to ship B as better. Concern?", [
  ("Too few cases; the difference is likely noise", "Correct."),
  ("20 cases is more than enough for any conclusion", "It isn't."),
  ("The judge is biased", "Not shown."),
  ("B is longer", "Not shown.")],
  k="small sample", d=0.35)
S(3, 3, 'analyse_debug', "A model scores very high on a public benchmark but poorly on your task. Possible reasons?", [
  ("Contamination or task mismatch", "Correct."),
  ("Your task is impossible for any model", "Unlikely."),
  ("Benchmarks are always wrong", "Overgeneralised."),
  ("Your GPU", "Unrelated.")],
  k="contamination", d=0.4)
S(3, 4, 'analyse_debug', "After months of tuning, eval scores rise but production complaints don't fall. Likely cause?", [
  ("Overfitting to the eval set", "Correct: refresh with new production cases."),
  ("Complaints lag by exactly six months", "Not a rule."),
  ("Judge too strict", "Opposite."),
  ("Too much logging", "Unrelated.")],
  k="eval overfit", d=0.45)
S(3, 3, 'analyse_debug', "Eval cases are all in English; 40% of production traffic is Hindi and Tamil. Problem?", [
  ("Eval doesn't match production distribution", "Correct."),
  ("Languages don't affect model quality", "They do."),
  ("Too many cases", "Opposite."),
  ("Judge bias only", "Mismatch is the issue.")],
  k="distribution mismatch", d=0.35)
S(3, 1, 'analyse_debug', "A GPT-family judge rates outputs from the same family higher than other vendors' outputs. What's this?", [
  ("Self-preference bias", "Correct: use multiple judges or human checks."),
  ("Proof that family is better", "Not proof."),
  ("Position bias", "Different bias."),
  ("Contamination", "Different issue.")],
  k="self preference", d=0.45, fact=True)
S(3, 2, 'analyse_debug', "Scores vary ±4 points between identical reruns. You compare versions differing by 2 points. Fix?", [
  ("Repeat runs and report confidence intervals", "Correct."),
  ("Pick the best of several runs for each version", "Cherry-picking."),
  ("Ignore variance", "Misleading."),
  ("Fewer cases", "Worse.")],
  k="run variance", d=0.45)
S(3, 4, 'analyse_debug', "The team adds the exact failing cases to few-shot examples, and eval scores jump. Concern?", [
  ("Test cases leaked into the prompt", "Correct: keep a held-out set."),
  ("Few-shot examples never help", "They can."),
  ("Nothing", "Scores are inflated."),
  ("Judge bias", "Not the issue.")],
  k="test leakage", d=0.4)
S(3, 3, 'analyse_debug', "Golden answers were written two years ago; policy has since changed. Effect?", [
  ("Correct new answers get marked wrong", "Correct: maintain references."),
  ("No effect, references don't age", "They do."),
  ("Judge bias", "Different issue."),
  ("Speeds up eval", "Irrelevant.")],
  k="stale references", d=0.35)

L(4,
  know="Offline vs online evaluation; eval-driven development; choosing metrics per use case; cost of evaluation; combining human and automatic evaluation; release gates.",
  do="Designs evaluation strategies and reviews evaluation plans.",
  indep="Leads evaluation for a product area.",
  scope="Multiple LLM products.",
  oos="Enterprise evaluation standards (L5).",
  mistakes=["Offline-only evaluation", "Human eval on everything", "No release gates"],
  subs=[("Offline vs online", "Combining signals."),
        ("Cost tradeoffs", "Human vs automatic."),
        ("Release gates", "Shipping decisions."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "Offline evals look good. How do you confirm real impact?", [
  ("Online A/B test with user outcome metrics", "Correct."),
  ("Run the offline eval again with a different random seed", "Still offline."),
  ("Ask the vendor", "Not evidence."),
  ("Ship to all and hope", "Risky.")],
  k="online eval", d=0.4)
S(4, 2, 'tradeoff_scenario', "Human review is expensive. How do you allocate it?", [
  ("Calibrated judges; humans sample edge cases", "Correct."),
  ("Humans review every single output in full", "Doesn't scale."),
  ("No human review", "Judges drift unchecked."),
  ("Only interns", "Quality risk.")],
  k="human allocation", d=0.4)
S(4, 3, 'tradeoff_scenario', "What should block a release of a new prompt or model?", [
  ("Regressions on critical slices or safety", "Correct."),
  ("Any drop in average answer length", "Not quality."),
  ("A single anecdotal complaint", "Not evidence."),
  ("Nothing", "No gate.")],
  k="release gate", d=0.4)
S(4, 4, 'spot_the_flaw', "Review this evaluation plan. What's the flaw?", [
  ("The same model generates and judges", "Correct: self-preference risk, no human check."),
  ("Five hundred cases is too many to be useful", "Fine."),
  ("Rubrics are bad", "They help."),
  ("Nothing", "Biased judge.")],
  k="self judge flaw", d=0.45,
  code="500 cases; Model X generates answers; Model X judges them with a rubric; ship if avg >= 4/5", lang="text")
S(4, 4, 'spot_the_flaw', "Review this RAG eval. What's missing?", [
  ("Retrieval metrics", "Correct: can't locate failures."),
  ("Final answers can't be graded", "They can."),
  ("Human review is pointless", "It helps."),
  ("Nothing", "Blind to retrieval.")],
  k="rag eval flaw", d=0.4,
  code="Eval: final answer correctness only (human graded, 200 cases)", lang="text")
R(4, 3, "Order the path to a release decision.", [
  ("Offline eval on held-out set", "First."),
  ("Safety and slice checks", "Gate."),
  ("Online A/B test", "Live."),
  ("Full rollout with monitoring", "Last.")],
  k="release order", d=0.35)
R(4, 2, "Order evaluation methods from cheapest to most expensive per case.", [
  ("Exact match", "Cheapest."),
  ("Embedding similarity", "Cheap."),
  ("LLM-as-judge", "Moderate."),
  ("Expert human review", "Most costly.")],
  k="cost order", d=0.35)
M(4, 1, "Which online signals help evaluate an assistant? Select all that apply.", ok=[
  ("Task completion rate", "Correct."),
  ("Thumbs up/down", "Correct."),
  ("Escalations to humans", "Correct.")], bad=[
  ("Prompt length", "Not outcome."),
  ("Number of models tested", "Not outcome.")],
  k="online signals", d=0.35, s=100)
M(4, 3, "Which belong in an eval report for a release? Select all that apply.", ok=[
  ("Metrics vs baseline with intervals", "Correct."),
  ("Slice results", "Correct.")], bad=[
  ("Only the best run", "Cherry-picked."),
  ("Hand-picked demos only", "Anecdotal."),
  ("No safety results", "Incomplete.")],
  k="eval report", d=0.4, s=100)
M(4, 2, "When is human evaluation most worth its cost? Select all that apply.", ok=[
  ("Calibrating automatic judges", "Correct."),
  ("High-stakes domains", "Correct.")], bad=[
  ("Checking exact-match extraction at scale", "Automate."),
  ("Counting tokens", "Automate."),
  ("Formatting checks", "Automate.")],
  k="human worth", d=0.4, s=100)

L(5,
  know="Enterprise evaluation standards; shared eval infrastructure; vendor model selection; governance evidence; continuous evaluation culture.",
  do="Sets evaluation standards and infrastructure across the organisation.",
  indep="Leads LLM evaluation enterprise-wide.",
  scope="Enterprise.",
  oos="Computing ROUGE (L2).",
  mistakes=["Choosing vendors from public leaderboards", "Every team builds its own eval tooling", "No evidence for audits"],
  subs=[("Standards", "Minimum evaluation."),
        ("Vendor selection", "Choosing models."),
        ("Infrastructure", "Shared tooling."),
        ("Governance", "Evidence.")])

J(5, 2, 'case_study', "Leadership wants to pick an LLM vendor from public leaderboard rankings. What do you advise? Choose and justify.", [
  ("Test a shortlist on your own tasks", "Correct: include cost and latency."),
  ("Pick the leaderboard leader", "Ignores fit and cost."),
  ("Pick the cheapest", "Ignores quality."),
  ("Let each team pick", "Fragmented.")],
  rubric=[("Own evals", 2, "Task-specific", "Partial", "None"),
          ("Total cost", 2, "Cost and latency", "Partial", "None"),
          ("Risk", 1, "Safety, terms", "Brief", "None")],
  strong="Shortlist from leaderboards but decide using your own task evals plus cost, latency and safety.",
  weak="Leaderboard leader.", k="vendor choice", d=0.5)
J(5, 3, 'tradeoff_scenario', "Teams each built their own evaluation scripts. What do you do? Choose and justify.", [
  ("A shared eval platform", "Correct: reusable judges and datasets."),
  ("Keep separate scripts so teams move fast", "Inconsistent."),
  ("Stop evaluating", "Unsafe."),
  ("Buy a tool without standards", "Tool alone.")],
  rubric=[("Platform", 2, "Shared tooling", "Partial", "None"),
          ("Reuse", 2, "Judges, datasets", "Partial", "None"),
          ("Flexibility", 1, "Team extensions", "Brief", "None")],
  strong="Provide a shared platform with calibrated judges and datasets, extensible per team.",
  weak="Separate scripts.", k="shared platform", d=0.45)
J(5, 1, 'case_study', "What minimum evaluation should every LLM feature pass before launch? Choose and justify.", [
  ("Held-out quality, safety and slice checks", "Correct."),
  ("A successful demo to stakeholders", "Anecdotal."),
  ("Vendor certification only", "Not your task."),
  ("Nothing", "Unsafe.")],
  rubric=[("Quality", 2, "Held-out", "Partial", "None"),
          ("Safety", 2, "Safety tests", "Partial", "None"),
          ("Slices", 1, "Key segments", "Brief", "None")],
  strong="Require held-out task evals, safety tests and checks on key slices before launch.",
  weak="Demo.", k="min eval", d=0.45)
J(5, 4, 'tradeoff_scenario', "Auditors ask how you know your AI features work as claimed. What do you provide? Choose and justify.", [
  ("Versioned eval results plus monitoring", "Correct."),
  ("The marketing materials used at launch", "Not evidence."),
  ("Vendor's word", "Unverified."),
  ("Nothing", "Fails audit.")],
  rubric=[("Evidence", 2, "Versioned results", "Partial", "None"),
          ("Continuity", 2, "Ongoing monitoring", "Partial", "None"),
          ("Traceability", 1, "Linked releases", "Brief", "None")],
  strong="Provide versioned eval results linked to releases plus ongoing production monitoring.",
  weak="Vendor's word.", k="audit evidence", d=0.5)
J(5, 3, 'case_study', "Eval costs are high because every check uses the largest judge model. What do you change? Choose and justify.", [
  ("Tier judges by cost and difficulty", "Correct."),
  ("Stop all LLM judging to save money", "Loses signal."),
  ("Keep costs", "Wasteful."),
  ("Fewer test cases only", "Loses coverage.")],
  rubric=[("Tiering", 2, "Right-sized judges", "Partial", "None"),
          ("Calibration", 2, "Validated small judges", "Partial", "None"),
          ("Coverage", 1, "Keep cases", "Brief", "None")],
  strong="Use deterministic and small-model checks first, reserving large judges for hard cases, each calibrated.",
  weak="Stop judging.", k="eval cost", d=0.5)
S(5, 1, 'strategy_standards', "How often should eval sets be refreshed?", [
  ("Regularly, with new production cases", "Correct."),
  ("Never, so that scores stay comparable forever", "Goes stale."),
  ("Daily, replacing all cases", "Loses comparability."),
  ("Only when scores drop", "Too late.")],
  k="refresh", d=0.35)
S(5, 2, 'strategy_standards', "What's the main basis for selecting a model for a use case?", [
  ("Your own evals at acceptable cost", "Correct."),
  ("Number of press mentions this year", "Hype."),
  ("Parameter count", "Not fit."),
  ("Release date", "Not fit.")],
  k="selection basis", d=0.3)
S(5, 4, 'strategy_standards', "Who should own evaluation for a product?", [
  ("The product team, on a shared platform", "Correct."),
  ("The vendor of the underlying model", "Not your task."),
  ("No one", "Unsafe."),
  ("Legal only", "Lacks expertise.")],
  k="eval owner", d=0.3)
M(5, 1, "Which belong in an evaluation standard? Select all that apply.", ok=[
  ("Held-out test sets", "Correct."),
  ("Safety tests", "Correct."),
  ("Judge calibration", "Correct.")], bad=[
  ("Demo-only approval", "Anecdotal."),
  ("Vendor scores only", "Not your task.")],
  k="standard items", d=0.35, s=110)
M(5, 3, "Which does shared eval infrastructure provide? Select all that apply.", ok=[
  ("Reusable judges", "Correct."),
  ("Dataset versioning", "Correct.")], bad=[
  ("Guaranteed good models", "No guarantee."),
  ("Removal of human review", "Still needed."),
  ("Free compute", "Not free.")],
  k="infra provides", d=0.4, s=110)
