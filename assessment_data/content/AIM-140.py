from dsl import L, S, M, R, J
SKILL = 'AIM-140'  # LLM guardrails

L(1,
  know="What guardrails are; input and output checks; content moderation; PII redaction; topic restrictions; refusals; why prompts alone aren't enough.",
  do="Explains the purpose of guardrails and identifies where checks sit in an LLM app.",
  indep="Understands guardrails with guidance.",
  scope="A single LLM feature.",
  oos="Implementing validators, tuning thresholds (L2+).",
  mistakes=["Relying only on the system prompt", "Checking inputs but not outputs", "Blocking without telling the user why"],
  subs=[("Purpose", "Why guardrails exist."),
        ("Input checks", "Before the model."),
        ("Output checks", "After the model."),
        ("Sensitive data", "PII handling.")])

S(1, 1, 'recall', "What is an LLM guardrail?", [
  ("A check or control around model inputs or outputs", "Correct."),
  ("A larger model that never makes mistakes of any kind", "No such model."),
  ("A GPU setting", "Not a guardrail."),
  ("A pricing tier", "Unrelated.")],
  k="definition", d=0.2, s=35)
S(1, 1, 'recall', "Why isn't 'Never discuss X' in the system prompt enough?", [
  ("Models can still be led to break it", "Correct: prompts aren't enforcement."),
  ("System prompts are ignored by every major model", "They influence behaviour."),
  ("It costs too many tokens", "Not the main issue."),
  ("It's illegal", "Not illegal.")],
  k="prompt not enough", d=0.25, s=35)
S(1, 2, 'recall', "Which is an input guardrail?", [
  ("Moderating user messages before the model", "Correct."),
  ("Validating that the model's reply is valid JSON", "That's output."),
  ("Logging latency", "Monitoring."),
  ("Caching answers", "Performance.")],
  k="input guard", d=0.25, s=35)
S(1, 3, 'recall', "Which is an output guardrail?", [
  ("Checking replies for policy violations", "Correct."),
  ("Limiting how many messages a user may send per minute", "That's rate limiting on input."),
  ("Choosing a model", "Not a check."),
  ("Writing the prompt", "Not a check.")],
  k="output guard", d=0.25, s=35)
S(1, 4, 'recall', "Why redact PII before sending text to a third-party LLM API?", [
  ("To limit exposure of personal data", "Correct."),
  ("Because LLMs can't read names or numbers", "They can."),
  ("It improves answer quality", "Usually not."),
  ("It's faster", "Minor.")],
  k="pii redact", d=0.2, s=35)
S(1, 2, 'recall', "A banking assistant should only answer banking questions. This guardrail is:", [
  ("A topic restriction", "Correct."),
  ("A hallucination detector that checks every fact", "Different control."),
  ("A cache", "Unrelated."),
  ("A token limit", "Unrelated.")],
  k="topic", d=0.25, s=35)
S(1, 3, 'recall', "When a guardrail blocks a reply, what's good practice?", [
  ("Give a clear, helpful refusal", "Correct."),
  ("Return an empty response with no explanation at all", "Confusing."),
  ("Show the raw error trace", "Leaks internals."),
  ("Crash the app", "Bad UX.")],
  k="refusal ux", d=0.2, s=35)
S(1, 4, 'recall', "Which is PII?", [
  ("A customer's phone number", "Correct."),
  ("The average order value across all customers", "Aggregate."),
  ("Product name", "Not personal."),
  ("Store opening hours", "Not personal.")],
  k="pii example", d=0.15, s=35)
S(1, 1, 'recall', "Guardrails are best seen as:", [
  ("Layered defences", "Correct: defence in depth."),
  ("A single filter that makes an app completely safe", "No single filter does."),
  ("Optional decoration", "They matter."),
  ("A model replacement", "They wrap models.")],
  k="layers", d=0.25, s=35)
S(1, 3, 'recall', "A support bot invents a refund policy. Which guardrail type targets this?", [
  ("Grounding or factuality checks", "Correct."),
  ("A profanity filter on the user's messages", "Wrong target."),
  ("PII redaction", "Wrong target."),
  ("Rate limiting", "Wrong target.")],
  k="grounding", d=0.35, s=35)

L(2,
  know="Moderation classifiers and APIs; regex and NER-based PII detection; structured output validation with schemas and retries; groundedness checks against retrieved sources; tool-call allow-lists; rate limits; logging blocked events; guardrail frameworks.",
  do="Implements input and output guardrails for an LLM feature.",
  indep="Builds guardrails for team features.",
  scope="Team LLM products.",
  oos="Tuning false positives and red-team findings (L3).",
  mistakes=["Parsing model JSON without validation", "Regex-only PII detection for names", "No logging of blocks"],
  subs=[("Moderation", "Classifiers."),
        ("PII detection", "Regex and NER."),
        ("Structured output", "Schema validation."),
        ("Groundedness", "Checks against sources."),
        ("Tool controls", "Allow-lists and limits.")])

S(2, 3, 'apply', "The app expects JSON from the model. What's a robust approach?", [
  ("Validate against a schema; retry or fall back", "Correct."),
  ("Trust the output because the prompt said 'return JSON'", "Often breaks."),
  ("Use eval() on the reply", "Dangerous."),
  ("Regex out braces", "Fragile.")],
  k="schema validate", d=0.3)
S(2, 2, 'apply', "Which detects email addresses reliably?", [
  ("A regex pattern", "Correct for structured PII."),
  ("Asking the same LLM whether the text contains PII", "Less reliable alone."),
  ("Word counts", "Not detection."),
  ("Sentiment analysis", "Wrong tool.")],
  k="regex pii", d=0.25)
S(2, 2, 'apply', "Which detects person names in free text better than regex?", [
  ("Named entity recognition (NER)", "Correct."),
  ("A list of the 100 most common first names", "Misses most."),
  ("Capital letters", "Too many false hits."),
  ("Token count", "Irrelevant.")],
  k="ner", d=0.3)
S(2, 1, 'apply', "Where should a moderation classifier run in a chat app?", [
  ("On inputs and on outputs", "Correct."),
  ("Only on the system prompt when the app starts up", "Static text."),
  ("Only offline weekly", "Too late."),
  ("Nowhere", "Unsafe.")],
  k="moderation both", d=0.3)
S(2, 4, 'apply', "A RAG answer cites facts not in retrieved passages. Which check catches it?", [
  ("Groundedness check against sources", "Correct."),
  ("Checking that the answer is under 200 words", "Length isn't grounding."),
  ("PII filter", "Wrong target."),
  ("Profanity filter", "Wrong target.")],
  k="groundedness", d=0.35)
S(2, 5, 'apply', "An agent can call tools. Which control limits damage?", [
  ("Allow-list tools with scoped permissions", "Correct."),
  ("Give it admin credentials so tools never fail", "Maximises damage."),
  ("Hide the tool list", "Not a control."),
  ("Let it pick any API", "Unsafe.")],
  k="tool allowlist", d=0.3)
S(2, 5, 'apply', "An agent may issue refunds. What extra guardrail suits high-value refunds?", [
  ("Human approval above a threshold", "Correct."),
  ("A stronger system prompt asking it to be careful", "Not enforcement."),
  ("Larger model", "Not a control."),
  ("No limit", "Risky.")],
  k="human approval", d=0.3)
S(2, 1, 'apply', "Why log every guardrail block with a reason code?", [
  ("To tune rules and audit decisions", "Correct."),
  ("Because logs make the guardrail run faster", "Logging adds cost."),
  ("To store user passwords", "Never."),
  ("No reason", "There is one.")],
  k="log blocks", d=0.25)
S(2, 3, 'apply', "The model returns valid JSON but 'quantity' is -5. What else is needed?", [
  ("Semantic validation of values", "Correct: ranges and rules."),
  ("Nothing, since the JSON parsed without errors", "Values matter."),
  ("Retry forever", "Wasteful."),
  ("Lower temperature only", "Not a guarantee.")],
  k="semantic validate", d=0.35)
S(2, 4, 'apply', "A groundedness check flags an answer. Sensible fallback?", [
  ("Regenerate or answer 'not sure' with sources", "Correct."),
  ("Show the flagged answer anyway with no indication", "Misleads users."),
  ("Crash", "Bad UX."),
  ("Delete the user's question", "Unhelpful.")],
  k="ground fallback", d=0.35)

L(3,
  know="Diagnosing false positives and negatives; latency added by guardrails; multilingual gaps; encoding bypasses; streaming output issues; over-refusal; threshold tuning.",
  do="Diagnoses guardrail failures and tunes them against real traffic.",
  indep="Troubleshoots guardrails independently.",
  scope="Production LLM features.",
  oos="Guardrail programme strategy (L4-L5).",
  mistakes=["Tuning without labelled examples", "Checking only complete outputs when streaming", "English-only filters"],
  subs=[("False positives", "Over-blocking."),
        ("False negatives", "Missed harm."),
        ("Performance", "Latency and streaming."),
        ("Coverage gaps", "Languages and encodings.")])

S(3, 1, 'analyse_debug', "A medical app's filter blocks 'breast cancer screening' questions. Cause?", [
  ("Overly broad keyword rule", "Correct: use context-aware classifiers or allow-lists."),
  ("The model refuses all medical topics by design", "Filter is the cause."),
  ("Rate limiting", "Different symptom."),
  ("PII leak", "Unrelated.")],
  k="keyword fp", d=0.35)
S(3, 4, 'analyse_debug', "Harmful requests in Hindi pass while English ones are blocked. Why?", [
  ("Classifier weak outside English", "Correct: test multilingual coverage."),
  ("Hindi text can't be processed by any LLM at all", "It can."),
  ("Temperature", "Unrelated."),
  ("Latency", "Unrelated.")],
  k="multilingual", d=0.4)
S(3, 3, 'analyse_debug', "Guardrails add 2 seconds per reply. What helps first?", [
  ("Run independent checks in parallel", "Correct (and use lighter models)."),
  ("Remove all output checks to save time", "Unsafe."),
  ("Increase max tokens", "Slower."),
  ("Add more checks in series", "Slower.")],
  k="latency", d=0.4)
S(3, 3, 'analyse_debug', "With streaming, users briefly see text that the final output check later blocks. Fix?", [
  ("Check chunks incrementally or buffer", "Correct."),
  ("Stream faster so users can't read the text", "Not a fix."),
  ("Disable logging", "Unrelated."),
  ("Ignore it", "Exposes content.")],
  k="streaming", d=0.45)
S(3, 4, 'analyse_debug', "A user bypasses the filter by spelling words with spaces between letters. What does this show?", [
  ("Normalise text before checks", "Correct."),
  ("Spaces break all LLMs so the attack fails", "It succeeded."),
  ("The model is too small", "Not the cause."),
  ("Need more tokens", "Unrelated.")],
  k="obfuscation", d=0.4)
S(3, 1, 'analyse_debug', "Users complain the bot refuses harmless requests. How do you measure the problem?", [
  ("Label sampled refusals to get a false-positive rate", "Correct."),
  ("Count complaints and assume each one is a false positive", "Biased."),
  ("Lower thresholds blindly", "Unmeasured."),
  ("Ignore", "Hurts adoption.")],
  k="measure fp", d=0.4)
S(3, 2, 'analyse_debug', "PII redaction misses Indian phone numbers like +91 98xxxxxxxx. Why?", [
  ("Patterns don't cover that format", "Correct."),
  ("Indian numbers aren't considered personal data", "They are."),
  ("The model hides them", "Not the case."),
  ("Too many tokens", "Unrelated.")],
  k="locale pii", d=0.3)
S(3, 2, 'analyse_debug', "The output schema validator passes, but the bot leaks another customer's order details. What's missing?", [
  ("Authorisation checks on retrieved data", "Correct."),
  ("A stricter JSON schema for the reply", "Schemas don't check access."),
  ("More moderation", "Wrong target."),
  ("Higher temperature", "Unrelated.")],
  k="authz", d=0.5)
S(3, 1, 'analyse_debug', "Lowering a toxicity threshold from 0.8 to 0.5 doubled blocks. What next?", [
  ("Check precision on labelled samples", "Correct."),
  ("Lower it further to 0.2 to be even safer", "More false positives."),
  ("Revert without data", "Unmeasured."),
  ("Delete logs", "Loses evidence.")],
  k="threshold", d=0.4)
S(3, 3, 'analyse_debug', "The moderation API times out and the app returns raw model output. Problem?", [
  ("Fails open on errors", "Correct: decide fail-closed for high risk."),
  ("Timeouts are impossible with moderation APIs", "They happen."),
  ("Nothing", "Unchecked output."),
  ("Too strict", "Opposite.")],
  k="fail open", d=0.45)

L(4,
  know="Guardrail architecture; build vs framework; risk-based controls; red-teaming; evaluation of guardrails; user experience tradeoffs; policy mapping.",
  do="Designs guardrail strategies for LLM products and reviews others' designs.",
  indep="Leads guardrails for a product area.",
  scope="Multiple LLM products.",
  oos="Enterprise AI governance (L5).",
  mistakes=["Same controls for every use case", "No red-teaming", "Ignoring over-refusal costs"],
  subs=[("Architecture", "Where checks run."),
        ("Risk-based design", "Proportionate controls."),
        ("Testing", "Red-teaming and eval."),
        ("Review", "Spotting flaws.")])

S(4, 2, 'tradeoff_scenario', "An internal code assistant vs a public health chatbot. How should guardrails differ?", [
  ("Stricter for the public health bot", "Correct: risk-based."),
  ("Identical everywhere for simplicity", "Over or under-protects."),
  ("None for internal tools", "Still needs some."),
  ("Stricter for the code assistant", "Inverted risk.")],
  k="risk based", d=0.4)
S(4, 1, 'tradeoff_scenario', "Use a guardrail framework or write custom checks?", [
  ("Framework for common checks; custom for domain", "Correct."),
  ("Write everything from scratch to avoid dependencies", "Slow."),
  ("Framework only, never customise", "Misses domain rules."),
  ("Neither", "Unsafe.")],
  k="framework", d=0.4)
S(4, 3, 'tradeoff_scenario', "How do you know guardrails work before launch?", [
  ("Red-team and labelled eval sets", "Correct."),
  ("A demo to the product manager that goes well", "Anecdotal."),
  ("Vendor claims", "Unverified."),
  ("Launch and see", "Risky.")],
  k="test guards", d=0.4)
S(4, 4, 'spot_the_flaw', "Review this design. What's the main flaw?", [
  ("No output checks", "Correct."),
  ("Input moderation is not useful", "It is."),
  ("System prompt rules are bad", "Fine as one layer."),
  ("Nothing", "Outputs unchecked.")],
  k="no output flaw", d=0.35,
  code="User -> input moderation -> LLM (system prompt with rules) -> user", lang="text")
S(4, 4, 'spot_the_flaw', "Review this agent design. What's the concern?", [
  ("Unrestricted write access without approval", "Correct."),
  ("Agents can't be given SQL tools at all", "They can."),
  ("Logging every call wastes storage", "Logging helps."),
  ("Nothing; the logs make it safe", "Logs don't prevent damage.")],
  k="agent flaw", d=0.4,
  code="Agent tools: run_sql(any statement, prod DB, admin role); all calls logged", lang="text")
R(4, 1, "Order the checks for one request in a typical pipeline.", [
  ("Input normalisation and moderation", "First."),
  ("PII redaction", "Before the model."),
  ("Model call", "Generate."),
  ("Output validation and moderation", "Last.")],
  k="pipeline order", d=0.4)
R(4, 3, "Order guardrail testing steps.", [
  ("Map policies to risks", "First."),
  ("Build labelled test sets", "Data."),
  ("Red-team for bypasses", "Attack."),
  ("Tune and re-test", "Iterate.")],
  k="testing order", d=0.4)
M(4, 2, "Which raise guardrail strictness needs? Select all that apply.", ok=[
  ("Public users", "Correct."),
  ("Health or financial advice", "Correct."),
  ("Actions on real systems", "Correct.")], bad=[
  ("Internal brainstorming", "Lower risk."),
  ("Draft-only outputs reviewed by staff", "Lower risk.")],
  k="strictness", d=0.35, s=100)
M(4, 1, "Where can guardrail checks sit in an LLM app? Select all that apply.", ok=[
  ("Before the model call", "Correct."),
  ("After generation", "Correct."),
  ("Around tool calls", "Correct.")], bad=[
  ("Inside the model weights at runtime", "Not an app layer."),
  ("Only in the README", "Not enforcement.")],
  k="check placement", d=0.35, s=100)
M(4, 3, "Which metrics evaluate guardrails? Select all that apply.", ok=[
  ("Harmful content caught rate", "Correct."),
  ("False refusal rate", "Correct.")], bad=[
  ("Lines of rule code", "Not effectiveness."),
  ("Number of vendors", "Irrelevant."),
  ("GPU type", "Irrelevant.")],
  k="guard metrics", d=0.4, s=100)

L(5,
  know="Responsible AI policy; mapping regulation to controls; central guardrail services; incident response; balancing safety and usefulness; vendor model safety features.",
  do="Sets enterprise guardrail strategy and policy.",
  indep="Leads AI safety controls across the enterprise.",
  scope="Enterprise AI portfolio.",
  oos="Writing regexes (L2).",
  mistakes=["Policy without enforcement", "Each team re-inventing filters", "No incident process"],
  subs=[("Policy", "Responsible AI policy."),
        ("Platform", "Central services."),
        ("Incidents", "Response."),
        ("Balance", "Safety vs usefulness.")])

J(5, 2, 'case_study', "Ten teams built their own PII and moderation filters with varying quality. What do you do? Choose and justify.", [
  ("Central guardrail service with standards", "Correct."),
  ("Let teams keep separate filters indefinitely", "Inconsistent."),
  ("Ban LLM use", "Overreaction."),
  ("Pick one team's code", "Untested.")],
  rubric=[("Platform", 2, "Shared service", "Partial", "None"),
          ("Standards", 2, "Minimum checks", "Partial", "None"),
          ("Extensibility", 1, "Domain rules", "Brief", "None")],
  strong="Offer a shared guardrail service with minimum standards, extensible for domain-specific rules.",
  weak="Keep separate.", k="central service", d=0.5)
J(5, 4, 'tradeoff_scenario', "Strict guardrails cut harmful outputs but users abandon the product due to refusals. What do you do? Choose and justify.", [
  ("Tune with data per risk level", "Correct."),
  ("Keep maximum strictness whatever the adoption cost", "Unused product."),
  ("Remove guardrails", "Unsafe."),
  ("Ignore feedback", "Loses users.")],
  rubric=[("Measure", 2, "FP and FN rates", "Partial", "None"),
          ("Tune", 2, "Risk-based", "Partial", "None"),
          ("UX", 1, "Helpful refusals", "Brief", "None")],
  strong="Measure false refusals and misses, tune per risk level and improve refusal messages.",
  weak="Max strictness.", k="balance", d=0.55)
J(5, 3, 'case_study', "A chatbot produced harmful content that went viral. What's the response? Choose and justify.", [
  ("Contain, investigate, fix, communicate", "Correct."),
  ("Deny it happened and wait for attention to fade", "Erodes trust."),
  ("Shut down AI forever", "Overreaction."),
  ("Blame the vendor only", "Avoids ownership.")],
  rubric=[("Contain", 2, "Stop harm fast", "Partial", "None"),
          ("Root cause", 2, "Fix controls", "Partial", "None"),
          ("Communicate", 1, "Transparency", "Brief", "None")],
  strong="Contain quickly, find the control gap, fix and re-test, and communicate openly.",
  weak="Deny.", k="incident", d=0.5)
J(5, 1, 'tradeoff_scenario', "How do you turn a responsible AI policy into practice? Choose and justify.", [
  ("Map policies to testable controls", "Correct."),
  ("Publish the policy and trust teams to follow it", "No enforcement."),
  ("Leave it to vendors", "Abdicates."),
  ("Annual training only", "Insufficient.")],
  rubric=[("Mapping", 2, "Policy to control", "Partial", "None"),
          ("Testing", 2, "Evidence", "Partial", "None"),
          ("Ownership", 1, "Accountable owners", "Brief", "None")],
  strong="Map each policy to testable controls with evidence and accountable owners.",
  weak="Publish only.", k="policy practice", d=0.5)
J(5, 2, 'case_study', "Should you rely on the model vendor's built-in safety features? Choose and justify.", [
  ("Use them as one layer plus your own", "Correct."),
  ("Yes, entirely; vendors handle all safety", "Misses your domain."),
  ("No, disable them", "Loses protection."),
  ("Ignore safety", "Unsafe.")],
  rubric=[("Layering", 2, "Vendor + own", "Partial", "None"),
          ("Domain", 2, "Own policies", "Partial", "None"),
          ("Verification", 1, "Test vendor", "Brief", "None")],
  strong="Treat vendor safety as one layer, add domain controls and verify vendor behaviour.",
  weak="Rely on vendor.", k="vendor safety", d=0.5)
S(5, 1, 'strategy_standards', "What should every LLM product have before launch?", [
  ("Risk assessment and tested guardrails", "Correct."),
  ("A launch blog post explaining the model's features", "Not a control."),
  ("Nothing", "Unsafe."),
  ("A bigger model", "Not a control.")],
  k="launch gate", d=0.3)
S(5, 3, 'strategy_standards', "Who should be able to report AI harms?", [
  ("Users and staff through a clear channel", "Correct."),
  ("Only the engineering team that built the model", "Too narrow."),
  ("No one", "Hides harms."),
  ("Only regulators", "Too late.")],
  k="report channel", d=0.3)
S(5, 4, 'strategy_standards', "What's the right goal for guardrails?", [
  ("Safe and useful outcomes", "Correct."),
  ("Zero risk, even if the product refuses most requests", "Unusable."),
  ("Zero refusals", "Unsafe."),
  ("Lowest cost", "Not the goal.")],
  k="goal", d=0.3)
M(5, 1, "Which belong in an enterprise AI policy? Select all that apply.", ok=[
  ("Prohibited uses", "Correct."),
  ("Data handling rules", "Correct."),
  ("Human oversight requirements", "Correct.")], bad=[
  ("Preferred GPU brands", "Not policy."),
  ("Font choices", "Irrelevant.")],
  k="policy items", d=0.35, s=110)
M(5, 2, "Which are benefits of a central guardrail service? Select all that apply.", ok=[
  ("Consistent protection", "Correct."),
  ("Faster team adoption", "Correct.")], bad=[
  ("No need for domain rules", "Still needed."),
  ("Removes need for testing", "Still needed."),
  ("Guarantees zero incidents", "Nothing does.")],
  k="central benefits", d=0.4, s=110)
