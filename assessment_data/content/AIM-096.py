from dsl import L, S, M, R, J
SKILL = 'AIM-096'  # Prompt engineering

L(1,
  know="Clear instructions; context; zero-shot vs few-shot; specifying format, audience and length; system vs user messages; iterating on prompts.",
  do="Writes clear prompts that produce usable outputs for everyday tasks.",
  indep="Writes prompts with guidance.",
  scope="Personal and simple team tasks.",
  oos="Prompt chains, templates and testing (L2+).",
  mistakes=["Vague one-line requests", "No output format", "Changing many things at once while iterating"],
  subs=[("Clarity", "Specific instructions."),
        ("Context", "Background and audience."),
        ("Examples", "Zero-shot and few-shot."),
        ("Format", "Output structure."),
        ("Iteration", "Improving prompts.")])

S(1, 1, 'recall', "Which prompt is most likely to get a useful summary?", [
  ("'5 bullets for a CFO on cost risks in this report'", "Correct: task, audience, length, focus."),
  ("'Summarise this report please, thanks'", "Too vague."),
  ("'Make a really good summary of the report'", "No task detail."),
  ("'Report summary, the usual way, quickly'", "Unclear.")],
  k="specific", d=0.15, s=35)
S(1, 3, 'recall', "A few-shot prompt:", [
  ("Includes worked input-output examples", "Correct."),
  ("Is a prompt shorter than a few words", "Not the meaning."),
  ("Runs the model a few times and averages", "That's sampling."),
  ("Uses few tokens", "Not the meaning.")],
  k="few shot", d=0.2, s=35)
S(1, 3, 'recall', "Zero-shot prompting means:", [
  ("Asking without giving examples", "Correct."),
  ("Setting temperature to zero for every request", "That's a sampling setting."),
  ("Giving no instructions", "Instructions still given."),
  ("Using no model", "Nonsense.")],
  k="zero shot", d=0.2, s=35)
S(1, 2, 'recall', "Why include the intended audience in a prompt?", [
  ("It shapes tone and level of detail", "Correct."),
  ("The model refuses prompts without an audience", "It doesn't."),
  ("It reduces the cost of each request", "Not really."),
  ("It's required by APIs", "Not required.")],
  k="audience", d=0.2, s=35)
S(1, 4, 'recall', "You need output a script will parse. What do you specify?", [
  ("An exact format, e.g. JSON with named fields", "Correct."),
  ("A friendly, warm tone so the script is happy with it", "Irrelevant."),
  ("Long paragraphs", "Hard to parse."),
  ("Nothing", "Unpredictable.")],
  k="format", d=0.2, s=35)
S(1, 1, 'recall', "Which instruction is clearer?", [
  ("'Write 100–150 words'", "Correct: measurable."),
  ("'Don't make it too long or too short, but just right'", "Ambiguous."),
  ("'Keep it reasonable'", "Ambiguous."),
  ("'Usual length'", "Ambiguous.")],
  k="measurable", d=0.2, s=35)
S(1, 2, 'recall', "Where do standing instructions for a chat assistant usually go?", [
  ("The system message", "Correct."),
  ("A random user message somewhere in the middle of the chat", "Easily lost."),
  ("The model's weights", "Not editable by prompting."),
  ("The API key", "Unrelated.")],
  k="system message", d=0.25, s=35)
S(1, 5, 'recall', "A prompt gives poor output. Good iteration practice is to:", [
  ("Change one thing at a time and compare", "Correct."),
  ("Rewrite everything at once and hope it improves", "Can't tell what helped."),
  ("Give up", "Premature."),
  ("Repeat the same prompt louder", "Caps don't help.")],
  k="iterate", d=0.25, s=35)
S(1, 2, 'recall', "Why paste the relevant policy text into a prompt about that policy?", [
  ("The model may not know your internal documents", "Correct."),
  ("Models refuse questions without pasted text", "They don't."),
  ("It reduces tokens", "Increases them."),
  ("It speeds up replies", "Slower if anything.")],
  k="context", d=0.2, s=35)
S(1, 4, 'recall', "Why separate pasted content with clear delimiters like triple quotes or XML tags?", [
  ("It shows where data starts and ends", "Correct."),
  ("Delimiters encrypt the pasted content", "They don't."),
  ("They make the model respond faster", "No effect."),
  ("APIs require them", "Not required.")],
  k="delimiters", d=0.25, s=35)

L(2,
  know="Prompt templates with variables; choosing few-shot examples; asking for step-by-step reasoning; task decomposition; structured output modes; tool and function descriptions; prompt versioning.",
  do="Builds reusable prompt templates and multi-step prompts for team workflows.",
  indep="Designs prompts for team use cases.",
  scope="Team LLM workflows.",
  oos="Diagnosing prompt failures systematically (L3).",
  mistakes=["Unrepresentative examples", "One giant prompt doing five tasks", "Unversioned prompt edits"],
  subs=[("Templates", "Variables and reuse."),
        ("Example selection", "Few-shot choices."),
        ("Reasoning", "Step-by-step prompting."),
        ("Decomposition", "Chains of prompts."),
        ("Tools and structure", "Function descriptions, JSON.")])

S(2, 1, 'apply', "A support team reuses a prompt for 500 tickets. What's best?", [
  ("A template with ticket-field placeholders", "Correct."),
  ("Hand-edit the prompt for each ticket", "Inconsistent."),
  ("One prompt containing all 500 tickets at once", "Too long."),
  ("No prompt", "No guidance.")],
  k="template", d=0.25)
S(2, 2, 'apply', "Your few-shot examples are all positive reviews. Risk?", [
  ("The model may skew toward the positive label", "Correct: balance examples."),
  ("Positive examples make the model refuse to answer", "Not the effect."),
  ("None", "Bias risk."),
  ("Higher cost only", "Bias matters more.")],
  k="balanced examples", d=0.35)
S(2, 2, 'apply', "Which few-shot examples help most for classifying edge cases?", [
  ("Correctly labelled boundary cases", "Correct."),
  ("The easiest examples you can find", "Teach little."),
  ("Random unrelated text samples", "Confuses."),
  ("Examples with wrong labels", "Misleads.")],
  k="edge examples", d=0.3)
S(2, 3, 'apply', "A model makes arithmetic slips in multi-step word problems. What prompt change often helps?", [
  ("Ask it to work through the steps first", "Correct (or use a tool)."),
  ("Ask for only the final number with no working shown", "Removes reasoning."),
  ("Use capital letters", "No effect."),
  ("Add emojis", "No effect.")],
  k="step by step", d=0.3)
S(2, 4, 'apply', "One prompt must extract fields, check policy and draft a reply, and quality is poor. What helps?", [
  ("Split it into a chain of focused prompts", "Correct."),
  ("Add more instructions to the same prompt", "Often worse."),
  ("Raise temperature", "More random."),
  ("Use fewer words", "Doesn't fix scope.")],
  k="decompose", d=0.35)
S(2, 5, 'apply', "The model calls the wrong tool. What do you improve first?", [
  ("Tool names and descriptions", "Correct: include when to use each."),
  ("The GPU type the model runs on", "Irrelevant."),
  ("The temperature setting only", "Partial at best."),
  ("Remove all tools", "Loses capability.")],
  k="tool descriptions", d=0.35)
S(2, 5, 'apply', "An API offers a structured output mode with a JSON schema. Why use it?", [
  ("It constrains output to the schema", "Correct."),
  ("It makes answers more creative and varied", "Not the purpose."),
  ("It removes the need for any validation", "Still validate values."),
  ("It's cheaper", "Not the point.")],
  k="structured mode", d=0.35, fact=True)
S(2, 1, 'apply', "A prompt changed and output got worse, but nobody knows what changed. What practice was missing?", [
  ("Versioning prompts with change history", "Correct."),
  ("Writing prompts in a word processor with spell-check", "Not versioning."),
  ("Longer prompts", "Irrelevant."),
  ("More models", "Irrelevant.")],
  k="versioning", d=0.3)
S(2, 3, 'apply', "You want a reasoning trace but users should see only the answer. What do you do?", [
  ("Separate reasoning and answer fields; show the answer", "Correct."),
  ("Tell the model to think silently and trust it", "No visibility."),
  ("Show users the full reasoning trace too", "Clutters UX."),
  ("Drop reasoning", "May reduce quality.")],
  k="separate fields", d=0.4)
S(2, 4, 'apply', "Summarising a 300-page document exceeds the context window. Which approach fits?", [
  ("Summarise sections, then combine", "Correct: map-reduce."),
  ("Paste only the first 10 pages in", "Misses most."),
  ("Ask for a shorter summary", "Doesn't fit input."),
  ("Raise temperature", "Irrelevant.")],
  k="map reduce", d=0.35)

L(3,
  know="Diagnosing prompt failures: ambiguity, conflicting instructions, example leakage, position effects, format drift, verbosity, model version changes, sensitivity to wording.",
  do="Finds why prompts misbehave and fixes them with evidence.",
  indep="Debugs prompts independently.",
  scope="Production prompts.",
  oos="Prompt programme strategy (L4-L5).",
  mistakes=["Fixing by anecdote", "Adding contradictory rules", "Ignoring model updates"],
  subs=[("Conflicts", "Contradictory instructions."),
        ("Example effects", "Copying and bias."),
        ("Format failures", "Drift and verbosity."),
        ("Change effects", "Model and wording changes.")])

S(3, 1, 'analyse_debug', "A prompt says 'Be concise' and later 'Explain every step in detail'. Output is erratic. Why?", [
  ("Conflicting instructions", "Correct: resolve the conflict."),
  ("The model can't follow two sentences", "It can."),
  ("Temperature", "Not the cause."),
  ("Token limit", "Not the cause.")],
  k="conflict", d=0.3)
S(3, 2, 'analyse_debug', "Outputs copy phrases from your few-shot examples into unrelated answers. Cause?", [
  ("Examples too similar or too specific", "Correct: vary them."),
  ("The model is plagiarising from the internet", "From your prompt."),
  ("Too few tokens", "Not it."),
  ("System message missing", "Not it.")],
  k="example copying", d=0.4)
S(3, 3, 'analyse_debug', "JSON output works in testing but 2% of production replies include a preamble like 'Here is the JSON:'. Fix?", [
  ("Use structured output mode or strip and validate", "Correct."),
  ("Accept the failures as unavoidable noise", "Breaks parsing."),
  ("Add more few-shot examples of JSON only", "Partial."),
  ("Raise temperature", "Worse.")],
  k="preamble", d=0.35)
S(3, 4, 'analyse_debug', "After the vendor updated the model, a tuned prompt's accuracy dropped. What do you do?", [
  ("Re-run evals, re-tune, pin versions", "Correct."),
  ("Assume the vendor broke it and wait", "Passive."),
  ("Delete the prompt", "Loses work."),
  ("Nothing", "Quality drops.")],
  k="model update", d=0.35)
S(3, 1, 'analyse_debug', "'Don't mention competitors' causes the model to mention competitors more. Better approach?", [
  ("State the desired behaviour positively", "Correct (and add an output check)."),
  ("Repeat the negative instruction five times", "Often no better."),
  ("Remove all rules", "Loses control."),
  ("Lower max tokens", "Unrelated.")],
  k="negative instruction", d=0.4)
S(3, 2, 'analyse_debug', "Classification favours whichever label appears in the last few-shot example. What is this?", [
  ("Recency bias from example ordering", "Correct: shuffle and balance."),
  ("A bug in the model's tokeniser", "Not the cause."),
  ("Data drift", "Wrong concept."),
  ("Temperature", "Not the cause.")],
  k="ordering bias", d=0.45)
S(3, 3, 'analyse_debug', "Answers grow longer each month as people add rules. Users want brevity. Fix?", [
  ("Prune rules and set an explicit length", "Correct."),
  ("Add yet another rule at the end saying 'be brief'", "More clutter."),
  ("Switch models", "Doesn't fix bloat."),
  ("Ignore it", "Users unhappy.")],
  k="prompt bloat", d=0.35)
S(3, 4, 'analyse_debug', "Rewording 'list' to 'enumerate' changes accuracy by 8 points. What does this suggest?", [
  ("The prompt is fragile; test variants on an eval set", "Correct."),
  ("'Enumerate' is a reserved keyword for LLMs", "No such thing."),
  ("Nothing", "It matters."),
  ("The eval set is wrong", "Not implied.")],
  k="fragile", d=0.4)
S(3, 1, 'analyse_debug', "A summariser omits key risks because the prompt says 'keep it positive'. Fix?", [
  ("Ask for a balanced summary that includes risks", "Correct."),
  ("Increase temperature so risks appear randomly", "Unreliable."),
  ("Add more examples of positive summaries", "Worse."),
  ("Shorter input", "Unrelated.")],
  k="tone bias", d=0.3)
S(3, 2, 'analyse_debug', "Few-shot examples use 2023 dates and the model fills 2023 into new outputs. Cause?", [
  ("Examples leak specific values", "Correct: use placeholders or vary them."),
  ("The model's knowledge cutoff only", "Examples are the cause."),
  ("Wrong timezone on the server", "Unrelated."),
  ("Low temperature", "Not the cause.")],
  k="value leak", d=0.4)

L(4,
  know="Prompting vs RAG vs fine-tuning; prompt management systems; evaluation-driven prompt development; cost and latency tradeoffs; model portability.",
  do="Chooses prompting strategies and reviews production prompts.",
  indep="Leads prompt design for a product area.",
  scope="Multiple LLM features.",
  oos="Enterprise prompt governance (L5).",
  mistakes=["Fine-tuning before trying prompting", "Prompts with no tests", "Very long prompts on every call"],
  subs=[("Approach choice", "Prompt, RAG or fine-tune."),
        ("Cost and latency", "Prompt length tradeoffs."),
        ("Process", "Eval-driven development."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "Answers must reflect a policy manual that changes weekly. Which approach?", [
  ("Prompting with retrieval of current policy", "Correct."),
  ("Fine-tune the model every week on the manual", "Slow and costly."),
  ("Paste the whole manual into every prompt", "Costly and may not fit."),
  ("Rely on model knowledge", "Outdated.")],
  k="rag vs ft", d=0.4)
S(4, 1, 'tradeoff_scenario', "When is fine-tuning more attractive than prompting?", [
  ("Stable task with many examples", "Correct: and prompting has plateaued."),
  ("Whenever a prompt gives a poor first result", "Iterate first."),
  ("For fast-changing facts", "Use retrieval."),
  ("Never", "It has uses.")],
  k="when finetune", d=0.45)
S(4, 2, 'tradeoff_scenario', "A 6,000-token system prompt runs on every call. Costs soar. What do you consider?", [
  ("Trim it, use prompt caching, or split by route", "Correct."),
  ("Add more instructions to be thorough", "Costlier."),
  ("Accept the cost", "Wasteful."),
  ("Cut the output", "Input is the cost.")],
  k="prompt cost", d=0.4)
S(4, 3, 'spot_the_flaw', "Review this workflow. What's the flaw?", [
  ("No eval set; changes judged by eyeballing", "Correct."),
  ("Prompts should never change", "They should evolve."),
  ("Engineers shouldn't write prompts", "They can."),
  ("Nothing", "Regressions go unseen.")],
  k="no eval flaw", d=0.35,
  code="Engineer edits prompt -> tries 3 examples by hand -> deploys", lang="text")
S(4, 4, 'spot_the_flaw', "Review this prompt design. What's the concern?", [
  ("Hard-coded customer data in a shared template", "Correct: privacy and reuse."),
  ("Templates shouldn't have variables", "They should."),
  ("JSON output is bad", "Fine."),
  ("Nothing", "Leaks data across users.")],
  k="hardcoded flaw", d=0.4,
  code="Template: 'You help ACME. Example: customer Priya S, card ending 4421, owes Rs 12,400 ...' used for all customers", lang="text")
R(4, 3, "Order eval-driven prompt development.", [
  ("Define success criteria", "First."),
  ("Build an eval set", "Data."),
  ("Iterate prompt variants", "Change."),
  ("Deploy the best, keep monitoring", "Ship.")],
  k="eval order", d=0.35)
R(4, 1, "Order these from least to most effort to adapt a model.", [
  ("Zero-shot prompt", "Least."),
  ("Few-shot prompt", "Some."),
  ("Retrieval-augmented prompting", "More."),
  ("Fine-tuning", "Most.")],
  k="effort order", d=0.35)
M(4, 3, "Which belong in a prompt management system? Select all that apply.", ok=[
  ("Versions with history", "Correct."),
  ("Linked eval results", "Correct."),
  ("Rollback", "Correct.")], bad=[
  ("API keys in prompt text", "Insecure."),
  ("Unreviewed edits in prod", "Risky.")],
  k="prompt mgmt", d=0.35, s=100)
M(4, 2, "Which reduce prompt cost or latency? Select all that apply.", ok=[
  ("Prompt caching of static prefixes", "Correct."),
  ("Routing simple tasks to smaller models", "Correct.")], bad=[
  ("Adding redundant examples", "Costlier."),
  ("Repeating instructions twice", "Costlier."),
  ("Always using the largest model", "Costlier.")],
  k="cost levers", d=0.4, s=100, fact=True)
M(4, 4, "What should a production prompt review check? Select all that apply.", ok=[
  ("Clear task and format", "Correct."),
  ("No secrets or personal data", "Correct."),
  ("Eval results", "Correct.")], bad=[
  ("Word count over 1,000", "Not a quality bar."),
  ("Author's seniority", "Irrelevant.")],
  k="review checks", d=0.35, s=100)

L(5,
  know="Prompt governance; shared prompt libraries; skills development; vendor portability; measuring business value of LLM features.",
  do="Sets organisation practices for prompt engineering.",
  indep="Leads prompt practice enterprise-wide.",
  scope="Enterprise.",
  oos="Writing individual prompts (L1-L2).",
  mistakes=["No shared library", "Lock-in to one vendor's quirks", "No training"],
  subs=[("Libraries", "Shared assets."),
        ("Portability", "Vendor independence."),
        ("Capability", "Skills and training."),
        ("Value", "Measuring outcomes.")])

J(5, 1, 'case_study', "Teams keep rewriting the same prompts for common tasks. What do you do? Choose and justify.", [
  ("Shared, tested prompt library with owners", "Correct."),
  ("Let each team keep its own copy forever", "Duplication."),
  ("Ban prompts", "Absurd."),
  ("Buy a tool and stop", "Tool without process.")],
  rubric=[("Library", 2, "Shared assets", "Partial", "None"),
          ("Quality", 2, "Tested, versioned", "Partial", "None"),
          ("Ownership", 1, "Owners", "Brief", "None")],
  strong="Create a shared library of tested, versioned prompts with owners and contribution rules.",
  weak="Each team alone.", k="library", d=0.45)
J(5, 2, 'tradeoff_scenario', "How do you avoid lock-in to one model vendor's prompt quirks? Choose and justify.", [
  ("Eval sets and abstraction to test across models", "Correct."),
  ("Commit to one vendor forever to keep prompts stable", "Lock-in."),
  ("Write prompts that work on no model", "Absurd."),
  ("Ignore it", "Risky.")],
  rubric=[("Evals", 2, "Portable evals", "Partial", "None"),
          ("Abstraction", 2, "Model layer", "Partial", "None"),
          ("Testing", 1, "Cross-model", "Brief", "None")],
  strong="Keep model-agnostic evals and an abstraction layer so prompts can be re-tuned and tested on alternatives.",
  weak="One vendor.", k="portability", d=0.5)
J(5, 3, 'case_study', "Staff use LLMs poorly and get bad results. What do you do? Choose and justify.", [
  ("Role-based training with real examples", "Correct."),
  ("Block LLM use until a better model arrives", "Avoids the skill gap."),
  ("Send a policy PDF", "Insufficient."),
  ("Nothing", "Wasted value.")],
  rubric=[("Training", 2, "Role-based", "Partial", "None"),
          ("Practice", 2, "Real tasks", "Partial", "None"),
          ("Support", 1, "Champions", "Brief", "None")],
  strong="Run role-based training on real tasks with internal champions and templates.",
  weak="Block use.", k="training", d=0.45)
J(5, 4, 'tradeoff_scenario', "Leaders ask whether prompt work pays off. How do you measure? Choose and justify.", [
  ("Task outcome metrics vs baseline", "Correct."),
  ("Count prompts written per month as the success metric", "Activity, not value."),
  ("Survey only", "Partial."),
  ("Don't measure", "No evidence.")],
  rubric=[("Outcome", 2, "Time, quality", "Partial", "None"),
          ("Baseline", 2, "Comparison", "Partial", "None"),
          ("Cost", 1, "Spend", "Brief", "None")],
  strong="Measure task time, quality and cost against a pre-LLM baseline.",
  weak="Count prompts.", k="value", d=0.5)
J(5, 1, 'case_study', "Who approves changes to customer-facing prompts? Choose and justify.", [
  ("Owner review plus eval gate", "Correct."),
  ("Anyone with repository access can push changes directly", "Uncontrolled."),
  ("Legal reviews every comma", "Too slow."),
  ("No one", "Risky.")],
  rubric=[("Review", 2, "Owner approval", "Partial", "None"),
          ("Gate", 2, "Eval pass", "Partial", "None"),
          ("Speed", 1, "Lightweight", "Brief", "None")],
  strong="Require owner review and passing evals, keeping the process lightweight.",
  weak="Anyone pushes.", k="approval", d=0.45)
S(5, 2, 'strategy_standards', "What makes prompts portable across models?", [
  ("Model-agnostic evals and clear instructions", "Correct."),
  ("Using one vendor's special tokens throughout", "Ties you in."),
  ("Very long prompts", "Not portability."),
  ("No tests", "Can't verify.")],
  k="portable standard", d=0.35)
S(5, 4, 'strategy_standards', "Which is the best measure of a prompt's success?", [
  ("Task outcome quality", "Correct."),
  ("How clever and detailed the prompt text reads", "Not outcome."),
  ("Prompt length", "Irrelevant."),
  ("Author", "Irrelevant.")],
  k="success measure", d=0.3)
S(5, 3, 'strategy_standards', "What should prompt training focus on?", [
  ("Clear tasks, context, format and checking outputs", "Correct."),
  ("Memorising magic phrases that unlock better answers", "Fragile tricks."),
  ("Model internals", "Not needed for most."),
  ("Nothing", "Skill gap.")],
  k="training focus", d=0.3)
M(5, 1, "Which support a healthy prompt practice? Select all that apply.", ok=[
  ("Shared library", "Correct."),
  ("Eval sets", "Correct."),
  ("Owners", "Correct.")], bad=[
  ("Untracked edits", "Untraceable."),
  ("Secrets in prompts", "Insecure.")],
  k="practice", d=0.35, s=110)
M(5, 2, "Which practices keep prompts portable across model vendors? Select all that apply.", ok=[
  ("Abstraction layer", "Correct."),
  ("Cross-model evals", "Correct.")], bad=[
  ("Vendor-specific syntax", "Increases lock-in."),
  ("No tests", "Can't switch safely."),
  ("Single-model contracts only", "Lock-in.")],
  k="lockin", d=0.4, s=110)
