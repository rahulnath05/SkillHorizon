from dsl import L, S, M, R, J
SKILL = 'AIM-095'  # LLM concepts

L(1,
  know="What a large language model is; tokens; context window; next-token prediction; prompts and responses; temperature; hallucination; knowledge cutoff.",
  do="Explains basic LLM behaviour and uses chat-based LLM tools sensibly.",
  indep="Uses LLM tools with guidance.",
  scope="Personal productivity use.",
  oos="Training methods, model selection and architecture (L2+).",
  mistakes=["Treating outputs as verified facts", "Assuming the model knows recent events", "Ignoring token limits"],
  subs=[("What LLMs are", "Next-token prediction."),
        ("Tokens and context", "Units and limits."),
        ("Generation settings", "Temperature and sampling."),
        ("Limitations", "Hallucination and cutoff.")])

S(1, 1, 'recall', "At its core, what does an LLM do when generating text?", [
  ("Predicts likely next tokens", "Correct."),
  ("Looks up each answer in a database of verified facts", "It generates, not retrieves, by default."),
  ("Runs a search engine query for every sentence", "Not inherently."),
  ("Copies whole documents from its training data verbatim", "It generates new sequences, though memorisation can occur.")],
  k="next token", d=0.2)
S(1, 2, 'recall', "What is a token?", [
  ("A chunk of text, often part of a word", "Correct."),
  ("Always exactly one full word", "Often sub-word."),
  ("A password for the API", "That's an API key."),
  ("One sentence", "Too large.")],
  k="token", d=0.25, s=35)
S(1, 2, 'recall', "What is the context window?", [
  ("Max tokens the model handles at once", "Correct: prompt plus output."),
  ("The time of day when the model is available to answer", "Not a time limit."),
  ("The model's training data", "Different."),
  ("The chat window size on screen", "Not the UI.")],
  k="context window", d=0.25, s=35)
S(1, 3, 'recall', "What does lowering temperature usually do?", [
  ("Makes output more deterministic", "Correct."),
  ("Makes the model run faster on the server", "Not its purpose."),
  ("Increases creativity", "Opposite."),
  ("Reduces cost per token", "Not directly.")],
  k="temperature", d=0.25, s=35)
S(1, 4, 'recall', "What is an LLM hallucination?", [
  ("Fluent but false or made-up output", "Correct."),
  ("When the model refuses to answer a question it considers unsafe", "That's a refusal."),
  ("A crash", "Not this."),
  ("Slow output", "Latency.")],
  k="hallucination", d=0.2, s=35)
S(1, 4, 'recall', "You ask about yesterday's news and get a confident wrong answer. Why?", [
  ("Knowledge cutoff; no live data", "Correct, unless tools or retrieval are added."),
  ("The model deliberately hides recent events from users", "No intent involved."),
  ("Temperature was zero", "Not the cause."),
  ("Too few tokens", "Not the cause.")],
  k="cutoff", d=0.3)
S(1, 1, 'recall', "What is a system prompt?", [
  ("Instructions that set the model's behaviour", "Correct."),
  ("The operating system the model runs on", "Not this."),
  ("The user's first question", "That's a user message."),
  ("An error message", "System prompts aren't errors.")],
  k="system prompt", d=0.25, s=35)
S(1, 2, 'recall', "Why do API costs usually depend on tokens?", [
  ("Compute scales with tokens in and out", "Correct."),
  ("Providers charge per question regardless of length", "Usually per token."),
  ("Tokens are taxed", "Pricing reflects compute, not tax."),
  ("Only output tokens matter", "Input usually counts too.")],
  k="token cost", d=0.3, s=35)
S(1, 4, 'recall', "Should you paste confidential customer data into a public consumer chatbot?", [
  ("Not unless policy and terms allow it", "Correct: data may be stored or used."),
  ("Yes, chatbots delete everything instantly after answering", "Not guaranteed."),
  ("Yes, if you add 'confidential'", "Labels don't protect."),
  ("Only on Fridays", "Irrelevant.")],
  k="confidential data", d=0.3)
S(1, 3, 'recall', "Running the same prompt twice gives different answers. Why?", [
  ("Sampling adds randomness", "Correct."),
  ("The model retrains itself between the two requests", "No live retraining."),
  ("The internet changed", "Not involved."),
  ("A bug", "Expected.")],
  k="sampling randomness", d=0.3, s=35)

L(2,
  know="Transformer and attention basics; pretraining vs fine-tuning vs instruction tuning; RLHF and preference tuning; retrieval augmentation; tool use; model sizes and open vs closed models; top-p; structured output.",
  do="Chooses appropriate techniques (prompting, RAG, fine-tuning) and settings for a use case.",
  indep="Builds simple LLM features independently.",
  scope="Team LLM applications.",
  oos="Diagnosing quality, cost and latency issues (L3).",
  mistakes=["Fine-tuning to add facts", "Biggest model by default", "Free-text output where JSON is needed"],
  subs=[("Architecture", "Transformers and attention."),
        ("Training stages", "Pretraining, tuning, RLHF."),
        ("Adaptation choices", "Prompt, RAG, fine-tune."),
        ("Model choice", "Size and openness."),
        ("Output control", "Sampling and structure.")])

S(2, 1, 'apply', "What does self-attention let a transformer do?", [
  ("Weigh relationships between all tokens", "Correct."),
  ("Pay attention only to the most recent word in a sentence", "It looks across the context."),
  ("Store a database", "Attention doesn't store data."),
  ("Run code", "Attention is a weighting mechanism.")],
  k="attention", d=0.35, s=35)
S(2, 2, 'apply', "What does instruction tuning add to a pretrained model?", [
  ("Following instructions and chat formats", "Correct."),
  ("Fresh knowledge of every event since pretraining finished", "Not its purpose."),
  ("Faster inference", "Not its purpose."),
  ("Smaller size", "Tuning doesn't shrink the model.")],
  k="instruction tuning", d=0.4, s=35)
S(2, 2, 'apply', "What is RLHF used for?", [
  ("Aligning outputs with human preferences", "Correct."),
  ("Compressing the model so it fits on mobile phones", "That's quantisation or distillation."),
  ("Tokenising text", "A separate preprocessing step."),
  ("Retrieval", "RAG handles retrieval.")],
  k="rlhf", d=0.4, s=35)
S(2, 3, 'apply', "A bot must answer from your company's policy documents, which change monthly. Best approach?", [
  ("RAG over the documents", "Correct: retrieve current text at query time."),
  ("Fine-tune the model every month on the policy documents", "Costly and still hallucinates."),
  ("Paste all documents into every prompt", "Often exceeds context or cost."),
  ("Use temperature 2", "Unrelated.")],
  k="rag vs finetune", d=0.4)
S(2, 3, 'apply', "When does fine-tuning make most sense?", [
  ("Consistent style or task behaviour", "Correct: format, tone, narrow tasks."),
  ("Whenever the model lacks a fact that appeared in last week's news", "RAG fits better."),
  ("For every project by default", "Costly."),
  ("To reduce hallucination to zero", "Not achievable.")],
  k="when finetune", d=0.45)
S(2, 4, 'apply', "A simple classification task runs on the largest model and costs too much. What do you try?", [
  ("A smaller model, evaluated on the task", "Correct."),
  ("A larger model, since bigger always means cheaper per task", "Costlier."),
  ("Higher temperature", "Unrelated."),
  ("Longer prompts", "More cost.")],
  k="smaller model", d=0.35)
S(2, 4, 'apply', "Data must stay on-premises. Which model option fits?", [
  ("Self-hosted open-weight model", "Correct (licence permitting)."),
  ("A public consumer chatbot accessed through a browser", "Data leaves."),
  ("Any SaaS API", "Data leaves."),
  ("Email the data to a vendor", "Data leaves your control.")],
  k="open weights", d=0.35)
S(2, 5, 'apply', "An app parses model output as JSON and often breaks. What helps?", [
  ("Structured outputs with a schema", "Correct: JSON mode or schema-constrained decoding."),
  ("Ask the model politely to try harder at formatting", "Unreliable."),
  ("Higher temperature", "Worse."),
  ("Regex any text", "Fragile.")],
  k="structured output", d=0.35)
S(2, 5, 'apply', "What does top-p (nucleus) sampling limit?", [
  ("Choice to the smallest high-probability set", "Correct."),
  ("The number of paragraphs the model writes", "Not paragraphs."),
  ("The prompt size", "Top-p affects sampling only."),
  ("Model size", "Fixed by the model, not sampling.")],
  k="top p", d=0.45, s=35)
S(2, 1, 'apply', "Why do longer contexts cost more compute in standard transformers?", [
  ("Attention compares tokens pairwise", "Correct: roughly quadratic."),
  ("Every token is stored in a separate database row", "Not how inference works."),
  ("Longer prompts use bigger fonts", "Fonts are irrelevant."),
  ("They don't", "They do.")],
  k="quadratic attention", d=0.55)

L(3,
  know="Diagnosing hallucination, refusals, inconsistency; context limits and 'lost in the middle'; tokenisation quirks; latency and cost drivers; prompt sensitivity; tool-call failures.",
  do="Diagnoses LLM behaviour problems and applies the right fix.",
  indep="Troubleshoots LLM applications independently.",
  scope="Production LLM features.",
  oos="Strategy and governance (L4-L5).",
  mistakes=["Blaming the model for retrieval gaps", "Over-long contexts", "Ignoring tokenisation for numbers"],
  subs=[("Accuracy problems", "Hallucination and grounding."),
        ("Context problems", "Length and position."),
        ("Cost and latency", "Drivers."),
        ("Behaviour quirks", "Tokens, refusals, variance.")])

S(3, 1, 'analyse_debug', "A RAG bot invents policy details. Logs show retrieval returned unrelated chunks. Where's the root cause?", [
  ("Retrieval, not generation", "Correct: fix search first."),
  ("The model is too small and must be replaced immediately", "Not shown by the logs."),
  ("Temperature only", "Partial at most."),
  ("The UI", "Unrelated.")],
  k="retrieval root cause", d=0.45)
S(3, 2, 'analyse_debug', "Facts in the middle of a very long prompt are ignored more than those at the start or end. What is this?", [
  ("'Lost in the middle'", "Correct: shorten or reorder."),
  ("A tokenisation bug in the provider's API", "It's a known attention effect."),
  ("Temperature effect", "Temperature doesn't target position."),
  ("Rate limiting", "Rate limits reject calls instead.")],
  k="lost middle", d=0.5)
S(3, 2, 'analyse_debug', "A long chat starts 'forgetting' early instructions. Why?", [
  ("Early messages fell out of context", "Correct: summarise or pin instructions."),
  ("The model gets tired after many messages", "No fatigue."),
  ("The API key expired", "Different error."),
  ("Wrong language", "Language isn't the cause.")],
  k="context overflow", d=0.4)
S(3, 3, 'analyse_debug', "Latency is high; responses average 2,000 tokens but users read the first lines. What helps?", [
  ("Stream responses; cap output length", "Correct."),
  ("Increase temperature so the model writes faster", "Temperature doesn't change speed."),
  ("Add more examples to the prompt", "Slower."),
  ("Larger model", "Slower.")],
  k="latency stream", d=0.4)
S(3, 3, 'analyse_debug', "Monthly costs doubled; prompts now include a 10,000-token style guide in every call. Fix?", [
  ("Trim it; use prompt caching", "Correct."),
  ("Switch to the largest model so it needs fewer tokens", "Costlier."),
  ("Raise temperature", "Unrelated."),
  ("Ignore", "Cost grows.")],
  k="prompt bloat", d=0.45, fact=True)
S(3, 4, 'analyse_debug', "The model miscounts letters in a word. Why?", [
  ("Tokens hide individual characters", "Correct: use code or tools."),
  ("The model was trained only on numbers", "Trained mostly on text."),
  ("Temperature was too low", "Not the cause."),
  ("Context too long", "Not for a word.")],
  k="tokenisation letters", d=0.45)
S(3, 4, 'analyse_debug', "Arithmetic on large numbers is unreliable. What is the robust fix?", [
  ("Call a calculator or code tool", "Correct."),
  ("Ask the model to double-check its maths very carefully", "Still unreliable."),
  ("Use a longer prompt", "Length doesn't make maths exact."),
  ("Lower temperature only", "Partial.")],
  k="arithmetic tool", d=0.35)
S(3, 4, 'analyse_debug', "A model refuses harmless requests about 'killing a process' in Linux. What's happening and a fix?", [
  ("Over-refusal; add context in the prompt", "Correct, or choose another model."),
  ("The model is broken and must be retrained by your team", "Not needed."),
  ("Linux is banned", "Linux questions are fine."),
  ("Rate limits", "Different error.")],
  k="over refusal", d=0.45)
S(3, 1, 'analyse_debug', "A small wording change in the prompt flips answers on many test cases. What does this suggest?", [
  ("Prompt sensitivity; test on an eval set", "Correct."),
  ("The model has been hacked", "No evidence."),
  ("The eval set is wrong and should be rebuilt", "Not necessarily."),
  ("Nothing", "Signals fragility.")],
  k="prompt sensitivity", d=0.45)
S(3, 1, 'analyse_debug', "The model cites a document title that doesn't exist. What reduces this?", [
  ("Ground on retrieved sources; verify citations", "Correct."),
  ("Tell the model never to make mistakes", "Doesn't work reliably."),
  ("Raise temperature", "Worse."),
  ("Longer outputs", "Worse.")],
  k="fake citations", d=0.4)

L(4,
  know="Model selection trade-offs (quality, cost, latency, privacy); hosting options; routing and cascades; context strategies; fine-tuning vs RAG vs agents; risk assessment.",
  do="Designs LLM solution approaches and reviews others' designs.",
  indep="Leads LLM solution design for a domain.",
  scope="Multiple LLM applications.",
  oos="Enterprise AI strategy (L5).",
  mistakes=["One model for every task", "Agents where a single call suffices", "Ignoring data residency"],
  subs=[("Model selection", "Quality, cost, latency."),
        ("Architecture choice", "RAG, fine-tune, agents."),
        ("Hosting", "API vs self-hosted."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "Most queries are simple; a few are hard. How do you control cost?", [
  ("Route simple queries to small models", "Correct: escalate hard ones."),
  ("Send every query to the most capable model available", "Costly."),
  ("Answer only simple ones", "Fails users."),
  ("Cache nothing", "Wasteful.")],
  k="routing", d=0.45)
S(4, 2, 'tradeoff_scenario', "A task needs one classification per email. Build an autonomous agent?", [
  ("No; a single structured call", "Correct: simpler and more reliable."),
  ("Yes, agents are always better than single calls", "More cost and failure points."),
  ("Use fine-tuning first", "Premature."),
  ("Manual only", "Misses value.")],
  k="agent overkill", d=0.45)
S(4, 3, 'tradeoff_scenario', "Regulated data; strong quality needed. API model or self-hosted?", [
  ("Depends on terms, residency and quality", "Correct: compare enterprise API terms against self-hosting."),
  ("Self-hosted always, even if quality is far below requirements", "Ignores quality."),
  ("Public consumer chat", "Unsafe."),
  ("No AI", "Overcautious.")],
  k="hosting choice", d=0.5)
S(4, 4, 'spot_the_flaw', "Review this design. What is the main flaw?", [
  ("Fine-tuning used to add changing facts", "Correct: use RAG."),
  ("Fine-tuning is never allowed for any use case", "It's useful for style."),
  ("Monthly is too frequent", "Not the core issue."),
  ("Nothing", "Facts go stale and hallucinate.")],
  k="finetune facts flaw", d=0.45,
  code="Goal: answer questions on current price list\nPlan: fine-tune model monthly on the price list; no retrieval; no citations", lang="text")
S(4, 4, 'spot_the_flaw', "Review this plan. What is missing?", [
  ("An evaluation set and metrics", "Correct."),
  ("A bigger model than the vendor demoed", "Not the gap."),
  ("Higher temperature", "Not the gap."),
  ("Nothing", "No way to measure quality.")],
  k="no eval flaw", d=0.4,
  code="Plan: pick model by vendor demo, write prompt, launch to 5,000 staff next week", lang="text")
R(4, 2, "Order these adaptation approaches from lightest to heaviest effort.", [
  ("Prompt engineering", "Lightest."),
  ("Retrieval augmentation", "More."),
  ("Fine-tuning", "Heavier."),
  ("Pretraining a model", "Heaviest.")],
  k="adaptation order", d=0.35)
R(4, 1, "Order a model selection process.", [
  ("Define task and success metrics", "First."),
  ("Build an evaluation set", "Measure."),
  ("Compare candidate models", "Test."),
  ("Weigh cost, latency, risk", "Decide.")],
  k="selection order", d=0.4)
M(4, 1, "Which factors matter when choosing an LLM? Select all that apply.", ok=[
  ("Task quality on your evals", "Correct."),
  ("Cost per request", "Correct."),
  ("Data handling terms", "Correct.")], bad=[
  ("Logo design", "Irrelevant."),
  ("Number of social media mentions", "Hype.")],
  k="selection factors", d=0.35, s=100)
M(4, 2, "When is RAG a better fit than fine-tuning? Select all that apply.", ok=[
  ("Facts change often", "Correct."),
  ("Citations needed", "Correct.")], bad=[
  ("Teaching a fixed output style", "Fine-tuning fits."),
  ("Reducing prompt length for a stable task", "Fine-tuning may fit."),
  ("Changing tone", "Prompting or tuning fits.")],
  k="rag fit", d=0.45, s=100)
M(4, 3, "Which reduce LLM latency? Select all that apply.", ok=[
  ("Streaming", "Correct."),
  ("Smaller models", "Correct."),
  ("Shorter outputs", "Correct.")], bad=[
  ("Longer prompts", "Slower."),
  ("Chaining more calls", "Slower.")],
  k="latency reducers", d=0.4, s=100)

L(5,
  know="Enterprise LLM strategy; build vs buy; vendor risk; responsible AI policy; skills; value measurement.",
  do="Sets organisation LLM strategy and policy.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise generative AI.",
  oos="Prompt writing (L1-L3).",
  mistakes=["Single-vendor lock-in", "No usage policy", "Pilots without value measures"],
  subs=[("Strategy", "Where LLMs create value."),
        ("Vendors", "Lock-in and risk."),
        ("Policy", "Responsible use."),
        ("Value", "Measuring outcomes.")])

J(5, 1, 'case_study', "Thirty LLM pilots exist; none in production. What do you do? Choose and justify.", [
  ("Pick a few by value and feasibility; scale", "Correct."),
  ("Start thirty more pilots to find a winner faster", "Spreads thin."),
  ("Stop all AI work", "Loses value."),
  ("Let each pilot continue unchanged", "No progress.")],
  rubric=[("Prioritisation", 2, "Value and feasibility", "Partial", "None"),
          ("Path to production", 2, "Platform, evals, risk", "Partial", "None"),
          ("Measures", 1, "Outcomes", "Brief", "None")],
  strong="Rank pilots by value and feasibility, fund a few with a shared platform and evals, and stop the rest.",
  weak="More pilots.", k="pilot purgatory", d=0.55)
J(5, 2, 'tradeoff_scenario', "Commit to one LLM vendor or stay multi-model? Choose and justify.", [
  ("Abstraction layer allowing model switching", "Correct."),
  ("One vendor forever for simplicity", "Lock-in."),
  ("Every model everywhere", "Chaos."),
  ("Build your own foundation model", "Rarely justified.")],
  rubric=[("Flexibility", 2, "Switch models", "Partial", "None"),
          ("Simplicity", 2, "Limited approved set", "Partial", "None"),
          ("Evaluation", 1, "Evals to compare", "Brief", "None")],
  strong="An internal gateway with an approved model set lets teams switch as quality and price change.",
  weak="One vendor.", k="vendor strategy", d=0.5)
J(5, 3, 'case_study', "Staff use public chatbots with company data. What policy? Choose and justify.", [
  ("Approved tools plus clear data rules", "Correct."),
  ("Ban all AI tools and monitor every employee's browser", "Drives shadow use."),
  ("Allow anything", "Data leaks."),
  ("Ignore", "Risk.")],
  rubric=[("Enablement", 2, "Approved tools", "Partial", "None"),
          ("Rules", 2, "Data classification", "Partial", "None"),
          ("Training", 1, "Awareness", "Brief", "None")],
  strong="Provide approved enterprise tools, publish clear data rules by classification, and train staff.",
  weak="Ban AI.", k="usage policy", d=0.5)
J(5, 4, 'tradeoff_scenario', "How do you measure LLM programme value? Choose and justify.", [
  ("Business outcomes per use case", "Correct."),
  ("Number of prompts sent by employees each month", "Activity."),
  ("Licences bought", "Input."),
  ("Model size", "Irrelevant.")],
  rubric=[("Outcomes", 2, "Time saved, quality, revenue", "Partial", "None"),
          ("Baselines", 2, "Before/after", "Partial", "None"),
          ("Cost", 1, "Net of spend", "Brief", "None")],
  strong="Measure outcomes per use case, such as handling time or error rates against baselines, net of costs.",
  weak="Prompt count.", k="llm value", d=0.5)
J(5, 1, 'case_study', "Build an in-house foundation model? Choose and justify.", [
  ("Rarely; adapt existing models", "Correct."),
  ("Yes, every large company should train its own", "Huge cost."),
  ("Yes, for prestige", "Not a reason."),
  ("Never use LLMs", "Loses value.")],
  rubric=[("Cost-benefit", 2, "Compute, data, talent", "Partial", "None"),
          ("Alternatives", 2, "RAG, fine-tune", "Partial", "None"),
          ("Exceptions", 1, "When justified", "Brief", "None")],
  strong="Adapt existing models with RAG and fine-tuning; training from scratch needs rare scale and data advantages.",
  weak="Yes.", k="build foundation", d=0.55)
S(5, 3, 'strategy_standards', "What should an enterprise LLM policy require for customer-facing outputs?", [
  ("Evaluation, monitoring and human escalation", "Correct."),
  ("No checks, since models are accurate enough today", "Risky."),
  ("Only a disclaimer", "Insufficient."),
  ("A ban", "Overcautious.")],
  k="customer facing", d=0.35)
S(5, 2, 'strategy_standards', "Where should LLM API calls go through?", [
  ("A central gateway with logging and limits", "Correct."),
  ("Directly from each app with its own personal API key", "No control."),
  ("Personal accounts", "Unsafe."),
  ("Anywhere", "Unmanaged.")],
  k="gateway", d=0.35)
S(5, 4, 'strategy_standards', "What skill-building suits an LLM programme?", [
  ("Role-based training", "Correct."),
  ("One generic video for all staff, once", "Too thin."),
  ("None", "Misuse."),
  ("Only engineers", "Too narrow.")],
  k="llm skills", d=0.3)
M(5, 3, "Which belong in a generative AI policy? Select all that apply.", ok=[
  ("Data classification rules", "Correct."),
  ("Approved tools list", "Correct."),
  ("Human oversight requirements", "Correct.")], bad=[
  ("Allow any tool with any data", "Unsafe."),
  ("No accountability", "Unsafe.")],
  k="genai policy", d=0.35, s=110)
M(5, 2, "Which reduce vendor lock-in? Select all that apply.", ok=[
  ("Model abstraction layer", "Correct."),
  ("Portable eval sets", "Correct.")], bad=[
  ("Vendor-specific prompts everywhere", "Increases lock-in."),
  ("Single multi-year exclusive deal", "Increases lock-in."),
  ("No exit plan", "Increases lock-in.")],
  k="lock in", d=0.4, s=110)
