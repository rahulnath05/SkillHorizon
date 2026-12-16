from dsl import L, S, M, R, J
SKILL = 'AIM-107'  # Embeddings

L(1,
  know="What an embedding is; vectors and dimensions; semantic similarity; cosine similarity; word vs sentence embeddings; common uses (search, clustering, recommendations).",
  do="Explains embeddings and uses an embedding API to compare texts.",
  indep="Uses embeddings with guidance.",
  scope="Small similarity tasks.",
  oos="Model selection, normalisation and evaluation (L2+).",
  mistakes=["Comparing vectors from different models", "Expecting keyword matching", "Treating similarity scores as probabilities"],
  subs=[("Concept", "What embeddings are."),
        ("Similarity", "Cosine and distance."),
        ("Granularity", "Word vs sentence."),
        ("Uses", "Applications.")])

S(1, 1, 'recall', "A text embedding is:", [
  ("A numeric vector capturing the text's meaning", "Correct."),
  ("A compressed zip of the original text that can be unzipped", "Not reversible compression."),
  ("A list of the text's keywords", "Not keywords."),
  ("The text's word count", "Not an embedding.")],
  k="definition", d=0.15, s=35)
S(1, 2, 'recall', "Which measure is most commonly used to compare text embeddings?", [
  ("Cosine similarity", "Correct."),
  ("Levenshtein edit distance between the original strings", "That's character-level."),
  ("File size", "Irrelevant."),
  ("Word count difference", "Irrelevant.")],
  k="cosine", d=0.2, s=35)
S(1, 2, 'recall', "Cosine similarity close to 1 means two embeddings:", [
  ("Point the same way", "Correct: similar meaning."),
  ("Have exactly the same text", "Not required."),
  ("Are unrelated", "That's near 0."),
  ("Are opposites", "That's near -1.")],
  k="cosine one", d=0.25, s=35)
S(1, 1, 'recall', "'How do I reset my password?' and 'I forgot my login credentials' share few words. With good embeddings they should be:", [
  ("Close together", "Correct: similar meaning."),
  ("Far apart, since embeddings match keywords", "They capture meaning."),
  ("Identical vectors", "Close, not identical."),
  ("Impossible to compare", "They can be.")],
  k="semantic", d=0.2, s=35)
S(1, 3, 'recall', "A sentence embedding represents:", [
  ("A whole passage as one vector", "Correct."),
  ("Each character as its own vector", "Not a sentence embedding."),
  ("Only the first word", "It covers the whole text."),
  ("Grammar rules", "Vectors encode meaning, not rules.")],
  k="sentence emb", d=0.25, s=35)
S(1, 3, 'recall', "word2vec is known for producing:", [
  ("Word embeddings", "Correct."),
  ("Sentence embeddings from transformer models", "word2vec predates those."),
  ("Image embeddings", "word2vec is text-only."),
  ("Database indexes", "word2vec isn't a database.")],
  k="word2vec", d=0.3, s=35)
S(1, 4, 'recall', "Which task commonly uses embeddings?", [
  ("Semantic search", "Correct."),
  ("Sorting rows alphabetically in a spreadsheet", "No embeddings needed."),
  ("Counting rows", "Needs no semantics."),
  ("Compressing images to JPEG", "Unrelated to embeddings.")],
  k="use search", d=0.15, s=35)
S(1, 4, 'recall', "Grouping 10,000 support tickets into themes without labels can use:", [
  ("Embeddings plus clustering", "Correct."),
  ("A spreadsheet filter on ticket IDs", "No themes."),
  ("Sorting by date", "No themes."),
  ("Random sampling only", "Not grouping.")],
  k="clustering", d=0.25, s=35)
S(1, 1, 'recall', "An embedding model outputs 768-dimensional vectors. This means:", [
  ("Each text becomes 768 numbers", "Correct."),
  ("Each text is limited to 768 words", "Input limits differ."),
  ("768 texts per call", "Not batch size."),
  ("768 MB per vector", "Far smaller.")],
  k="dimensions", d=0.25, s=35)
S(1, 2, 'recall', "Is a cosine similarity of 0.82 'an 82% chance of being relevant'?", [
  ("No; it's a similarity score, not a probability", "Correct."),
  ("Yes, scores are calibrated probabilities", "They aren't."),
  ("Yes, for every model", "Varies by model."),
  ("Only above 0.5", "Still not probability.")],
  k="not probability", d=0.35, s=35)

L(2,
  know="Choosing embedding models (domain, language, dimension, cost); the same model for queries and documents; query/passage prefixes for asymmetric models; normalisation and dot product; batching; storage cost; benchmarks like MTEB.",
  do="Selects and applies embedding models for search, clustering and classification.",
  indep="Builds embedding features for team products.",
  scope="Team AI features.",
  oos="Diagnosing embedding quality issues (L3).",
  mistakes=["Mixing models in one index", "Ignoring required prefixes", "Choosing by leaderboard rank alone"],
  subs=[("Model choice", "Fit to task."),
        ("Usage rules", "Same model, prefixes."),
        ("Math", "Normalisation, dot product."),
        ("Cost and storage", "Dimensions and batching."),
        ("Downstream uses", "Classification features.")])

S(2, 2, 'apply', "Documents were embedded with model A. Queries must be embedded with:", [
  ("The same model A", "Correct: vector spaces differ between models."),
  ("Any model with the same dimension", "Different spaces still."),
  ("A larger model for better queries", "Incompatible space."),
  ("No embedding", "Can't compare.")],
  k="same model", d=0.25)
S(2, 2, 'apply', "An asymmetric model's docs say to prefix 'query: ' and 'passage: '. You skip them. Effect?", [
  ("Retrieval quality drops", "Correct: the model was trained with them."),
  ("No effect; prefixes are cosmetic", "They matter."),
  ("Vectors get longer", "Dimension fixed."),
  ("API errors", "Usually silent.")],
  k="prefixes", d=0.4, fact=True)
S(2, 3, 'apply', "Vectors are L2-normalised. Which equals cosine similarity?", [
  ("Dot product", "Correct."),
  ("Euclidean distance itself", "Related, but not equal."),
  ("Sum of elements", "Not a similarity."),
  ("Max element", "Not a similarity.")],
  k="normalised dot", d=0.35)
S(2, 4, 'apply', "10 million chunks with 1,536-dim float32 vectors need roughly how much raw storage?", [
  ("About 61 GB", "Correct: 10M x 1536 x 4 bytes."),
  ("About 6 MB", "Far too small."),
  ("About 6 TB", "Too large."),
  ("About 600 KB", "Far too small.")],
  k="storage math", d=0.45)
S(2, 1, 'apply', "Legal documents in English and Hindi need cross-language search. Which model fits?", [
  ("A multilingual embedding model tested on your data", "Correct."),
  ("An English-only model with translation skipped", "Hindi poorly represented."),
  ("word2vec trained on news", "Not cross-lingual."),
  ("Any model; language doesn't matter", "It does.")],
  k="multilingual", d=0.35)
S(2, 1, 'apply', "How should you use MTEB-style leaderboard results?", [
  ("To shortlist, then test on your own data", "Correct."),
  ("Pick the top model; leaderboards reflect every domain", "Domain fit varies."),
  ("Ignore them", "Useful for shortlisting."),
  ("Use the most downloaded", "Popularity isn't fit.")],
  k="mteb", d=0.35, fact=True)
S(2, 4, 'apply', "Embedding 2 million texts via API is slow. What helps?", [
  ("Batch requests within rate limits", "Correct."),
  ("Send one text per request in a loop", "Slowest."),
  ("Use bigger texts", "May exceed limits."),
  ("Embed each text twice", "Wasteful.")],
  k="batching", d=0.25)
S(2, 5, 'apply', "You need a quick ticket-category classifier with 2,000 labelled tickets. Approach?", [
  ("Logistic regression on embeddings", "Correct: strong, cheap baseline."),
  ("Train a transformer from scratch", "Too little data."),
  ("Keyword rules only", "Weaker."),
  ("Cosine to a random ticket", "Not a classifier.")],
  k="emb classifier", d=0.35)
S(2, 4, 'apply', "Your model supports Matryoshka-style truncation. Why truncate to 256 dims?", [
  ("Cut storage and search cost", "Correct: small quality loss."),
  ("To increase accuracy beyond the full vector", "Usually slightly lower."),
  ("Required by all databases", "Not required."),
  ("To change languages", "No effect.")],
  k="truncation", d=0.5, fact=True)
S(2, 3, 'apply', "Which similarity measure is affected by vector length as well as direction?", [
  ("Unnormalised dot product", "Correct."),
  ("Cosine similarity", "Direction only."),
  ("Angle between vectors", "Direction only."),
  ("Normalised dot product", "Direction only.")],
  k="dot length", d=0.4)

L(3,
  know="Diagnosing poor similarity: domain mismatch, truncation of long inputs, model version changes, mixed spaces, anisotropy, short or boilerplate texts, bias; evaluating with recall@k.",
  do="Finds why embedding-based features underperform and fixes them.",
  indep="Troubleshoots embeddings independently.",
  scope="Production embedding systems.",
  oos="Embedding platform strategy (L4-L5).",
  mistakes=["Silent model upgrades without re-embedding", "Embedding text with boilerplate", "No evaluation set"],
  subs=[("Model issues", "Version and domain."),
        ("Input issues", "Length and boilerplate."),
        ("Evaluation", "Recall@k."),
        ("Bias and privacy", "Risks.")])

S(3, 1, 'analyse_debug', "After switching to a newer embedding model for queries only, search quality collapses. Why?", [
  ("Queries and docs are in different spaces", "Correct: re-embed the corpus."),
  ("The new model is simply worse at everything", "Mismatch is the cause."),
  ("Index corrupted", "Less likely."),
  ("Too many queries", "Unrelated.")],
  k="version mismatch", d=0.3)
S(3, 2, 'analyse_debug', "Long contracts rank poorly; key clauses are near the end. The model's max input is 512 tokens. Cause?", [
  ("Truncation drops the clauses", "Correct: chunk documents."),
  ("Cosine fails on long text", "Truncation is the cause."),
  ("Wrong prefix", "Not this symptom."),
  ("Normalisation", "Unrelated.")],
  k="truncation", d=0.35)
S(3, 2, 'analyse_debug', "All product pages score 0.9+ similarity to each other. Pages share a long legal footer. Cause?", [
  ("Boilerplate dominates", "Correct: strip shared text."),
  ("The model is excellent", "Can't discriminate."),
  ("Dimension too high", "Not the cause."),
  ("Too few pages", "Not the cause.")],
  k="boilerplate", d=0.35)
S(3, 1, 'analyse_debug', "A general model gives poor matches for medical abbreviations. Option?", [
  ("A domain-tuned model", "Correct: or fine-tune."),
  ("Increase top_k only", "Doesn't fix similarity."),
  ("Lowercase everything", "Minor."),
  ("Shorter queries", "Doesn't fix.")],
  k="domain", d=0.4)
S(3, 3, 'analyse_debug', "How do you objectively compare two embedding models for your search?", [
  ("Recall@k on labelled pairs", "Correct."),
  ("Compare average cosine scores", "Scores aren't comparable."),
  ("Ask a colleague which feels better", "Anecdotal."),
  ("Pick the larger dimension", "Not quality.")],
  k="recall at k", d=0.4)
S(3, 3, 'analyse_debug', "Model A's similarities sit between 0.7 and 0.9; model B's between 0.2 and 0.6. Conclusion?", [
  ("Ranges differ; compare rankings", "Correct."),
  ("Model A is clearly better", "Not from scores."),
  ("Model B is broken", "Not implied."),
  ("Normalise B to A", "Doesn't make them comparable.")],
  k="score ranges", d=0.45)
S(3, 4, 'analyse_debug', "Embeddings link 'nurse' closer to female than male terms. What does this show?", [
  ("Bias learned from training data", "Correct: test downstream effects."),
  ("A bug in cosine similarity", "Math is fine."),
  ("Too few dimensions", "Not the cause."),
  ("Normalisation error", "Not the cause.")],
  k="bias", d=0.4)
S(3, 4, 'analyse_debug', "A team says storing embeddings of customer messages is safe because 'they're just numbers'. Concern?", [
  ("Embeddings can leak or partly reconstruct text", "Correct: treat as sensitive."),
  ("No concern; vectors can't reveal anything", "Inversion attacks exist."),
  ("They take little space", "Irrelevant."),
  ("Concern only for images", "Text too.")],
  k="privacy", d=0.45)
S(3, 2, 'analyse_debug', "Single-word queries like 'refund' retrieve poor matches while full questions work well. Why?", [
  ("Short queries carry little context", "Correct: expand or use hybrid search."),
  ("The model rejects one-word inputs", "It doesn't."),
  ("Prefix bug only", "Possible, but context is key."),
  ("Index too large", "Unrelated.")],
  k="short queries", d=0.4)
S(3, 1, 'analyse_debug', "Fine-tuned embeddings improve on training pairs but hurt other queries. Cause?", [
  ("Overfitting to training pairs", "Correct: use held-out evals and hard negatives."),
  ("Fine-tuning can never help", "It can."),
  ("Wrong dimension", "Not the cause."),
  ("Index corruption", "Unlikely.")],
  k="ft overfit", d=0.45)

L(4,
  know="Embedding strategy: API vs self-hosted models; re-embedding plans; hybrid search with keywords; fine-tuning with contrastive learning; quantisation; cost at scale.",
  do="Designs embedding strategies and reviews others' designs.",
  indep="Leads embedding work for a product area.",
  scope="Multiple products.",
  oos="Enterprise AI platform strategy (L5).",
  mistakes=["No re-embedding plan", "Dense-only search for codes and IDs", "Ignoring quantisation tradeoffs"],
  subs=[("Hosting", "API vs self-hosted."),
        ("Lifecycle", "Re-embedding."),
        ("Search design", "Hybrid search."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "Sensitive data can't leave your network, and volume is high. Which approach?", [
  ("Self-hosted open embedding model", "Correct."),
  ("A public API with no data agreement", "Data leaves network."),
  ("No embeddings", "Loses capability."),
  ("Manual tagging", "Doesn't scale.")],
  k="self host", d=0.4)
S(4, 2, 'tradeoff_scenario', "A better embedding model arrives. How do you migrate 50M vectors?", [
  ("Re-embed to a new index, then switch", "Correct: after evaluation."),
  ("Mix old and new vectors in one index", "Incomparable spaces."),
  ("Re-embed only new docs", "Mixed spaces."),
  ("Never upgrade", "Misses gains.")],
  k="migration", d=0.45)
S(4, 3, 'tradeoff_scenario', "Users search part numbers like 'XJ-4471-B'. Dense search misses them. Design?", [
  ("Hybrid: keyword plus dense search", "Correct."),
  ("A larger embedding model only", "Still weak on codes."),
  ("Remove part numbers", "Loses function."),
  ("Increase top_k", "Doesn't fix.")],
  k="hybrid", d=0.4)
S(4, 4, 'spot_the_flaw', "Review this plan. What's the flaw?", [
  ("No model version stored", "Correct: can't manage upgrades."),
  ("Cosine is unsuitable", "Fine."),
  ("Batching is bad", "Good practice."),
  ("Nothing", "Upgrades become risky.")],
  k="version flaw", d=0.4,
  code="Store: doc_id, chunk_text, vector. Model: latest from provider (auto-updated). Batch size 100.", lang="text")
S(4, 4, 'spot_the_flaw', "Review this fine-tuning plan. What's missing?", [
  ("Held-out evaluation set", "Correct."),
  ("Contrastive loss is wrong", "It's standard."),
  ("Hard negatives hurt", "They help."),
  ("Nothing", "Can't measure gains.")],
  k="ft flaw", d=0.4,
  code="Fine-tune on 20k query-doc pairs with contrastive loss and mined hard negatives; deploy if training loss falls", lang="text")
R(4, 2, "Order an embedding model migration.", [
  ("Evaluate candidate on held-out set", "First."),
  ("Re-embed corpus into new index", "Build."),
  ("Shadow-test queries", "Verify."),
  ("Switch traffic and retire old index", "Last.")],
  k="migration order", d=0.4)
R(4, 1, "Order these vector storage options from largest to smallest per vector.", [
  ("float32", "Largest."),
  ("float16", "Half."),
  ("int8 quantised", "Quarter."),
  ("Binary quantised", "Smallest.")],
  k="quant order", d=0.4)
M(4, 3, "When does hybrid search help? Select all that apply.", ok=[
  ("Exact codes or IDs", "Correct."),
  ("Rare names", "Correct."),
  ("Mixed natural language and keywords", "Correct.")], bad=[
  ("Only paraphrased questions", "Dense alone may suffice."),
  ("Empty corpus", "Nothing to search.")],
  k="hybrid when", d=0.4, s=100)
M(4, 1, "Which favour API-hosted embeddings? Select all that apply.", ok=[
  ("Low volume", "Correct."),
  ("No ML ops team", "Correct.")], bad=[
  ("Strict data residency", "Favours self-hosting."),
  ("Very high volume", "Cost favours self-hosting."),
  ("Offline environments", "Needs local models.")],
  k="api favour", d=0.45, s=100)
M(4, 2, "What should be stored with each vector? Select all that apply.", ok=[
  ("Model name and version", "Correct."),
  ("Source document ID", "Correct.")], bad=[
  ("Raw API keys", "Insecure."),
  ("User passwords", "Insecure."),
  ("Nothing else", "Unmanageable.")],
  k="vector metadata", d=0.35, s=100)

L(5,
  know="Enterprise embedding services; standard models; data governance for vectors; cost management; build vs buy.",
  do="Sets enterprise strategy for embeddings.",
  indep="Leads embedding strategy across the organisation.",
  scope="Enterprise.",
  oos="Computing cosine (L1).",
  mistakes=["Every team its own model and index", "Vectors treated as non-sensitive", "No cost tracking"],
  subs=[("Platform", "Shared service."),
        ("Governance", "Sensitive vectors."),
        ("Cost", "Scale economics."),
        ("Standards", "Approved models.")])

J(5, 1, 'case_study', "Eight teams embed the same documents with different models and pay for each. What do you do? Choose and justify.", [
  ("Shared embedding service and indexes", "Correct."),
  ("Leave teams to manage their own embeddings", "Duplicated cost."),
  ("Ban embeddings", "Loses value."),
  ("Pick one team's model blindly", "Unassessed.")],
  rubric=[("Platform", 2, "Shared service", "Partial", "None"),
          ("Evaluation", 2, "Pick by evals", "Partial", "None"),
          ("Flex", 1, "Exceptions", "Brief", "None")],
  strong="Offer a shared embedding service with evaluated standard models and an exception path.",
  weak="Each team alone.", k="shared service", d=0.45)
J(5, 2, 'tradeoff_scenario', "Should embeddings of HR documents get the same access controls as the documents? Choose and justify.", [
  ("Yes; same sensitivity", "Correct: vectors inherit it."),
  ("No, vectors are anonymous numbers", "Can leak content."),
  ("Only for images", "Text too."),
  ("Delete HR docs", "Unneeded.")],
  rubric=[("Inheritance", 2, "Same controls", "Partial", "None"),
          ("Risk", 2, "Inversion risk", "Partial", "None"),
          ("Retrieval", 1, "Access filters", "Brief", "None")],
  strong="Apply source-level access controls to vectors and filter retrieval by user permissions.",
  weak="Numbers only.", k="vector access", d=0.5)
J(5, 3, 'case_study', "Embedding costs are rising fast. What do you change? Choose and justify.", [
  ("Dedupe, cache and right-size", "Correct: models and dimensions."),
  ("Stop embedding new content", "Breaks search."),
  ("Accept costs", "Unmanaged."),
  ("Use the largest model always", "Costlier.")],
  rubric=[("Reuse", 2, "Dedupe, cache", "Partial", "None"),
          ("Right-size", 2, "Model, dims", "Partial", "None"),
          ("Tracking", 1, "Cost visibility", "Brief", "None")],
  strong="Deduplicate and cache embeddings, right-size models and dimensions, and track cost per team.",
  weak="Stop embedding.", k="emb cost", d=0.5)
J(5, 4, 'tradeoff_scenario', "How do you choose approved embedding models? Choose and justify.", [
  ("Evaluate on internal tasks, cost, licensing", "Correct."),
  ("Approve whatever tops the public leaderboard", "Fit and licence ignored."),
  ("Approve all models", "Unmanaged."),
  ("Approve none", "Blocks work.")],
  rubric=[("Quality", 2, "Internal evals", "Partial", "None"),
          ("Cost", 2, "Total cost", "Partial", "None"),
          ("Licence", 1, "Terms", "Brief", "None")],
  strong="Approve models based on internal task evals, cost and licence terms, reviewed periodically.",
  weak="Leaderboard.", k="approved models", d=0.45)
J(5, 1, 'case_study', "A vendor wants to deprecate your embedding model in six months. What do you do? Choose and justify.", [
  ("Plan and test a migration", "Correct: budget re-embedding."),
  ("Wait and see what happens", "Outage risk."),
  ("Mix models", "Broken search."),
  ("Drop the feature", "Loses value.")],
  rubric=[("Plan", 2, "Timeline", "Partial", "None"),
          ("Testing", 2, "Evaluate replacement", "Partial", "None"),
          ("Budget", 1, "Re-embed cost", "Brief", "None")],
  strong="Plan a migration: evaluate replacements, budget re-embedding and cut over with shadow testing.",
  weak="Wait.", k="deprecation", d=0.45)
S(5, 2, 'strategy_standards', "How should vector stores be classified for data governance?", [
  ("At the sensitivity of their source data", "Correct."),
  ("As public, since vectors aren't readable", "Underestimates risk."),
  ("Not at all", "Ungoverned."),
  ("By size", "Not sensitivity.")],
  k="vector class", d=0.3)
S(5, 3, 'strategy_standards', "Which practice most controls embedding spend?", [
  ("Embed once, reuse widely", "Correct."),
  ("Re-embed everything nightly whether changed or not", "Wasteful."),
  ("Largest dimensions always", "Costly."),
  ("No tracking", "Unmanaged.")],
  k="spend", d=0.3)
S(5, 4, 'strategy_standards', "What must accompany every approved embedding model?", [
  ("Eval evidence and an owner", "Correct."),
  ("A logo on the intranet page", "Cosmetic."),
  ("Nothing", "Unmanaged."),
  ("Unlimited budget", "Not a control.")],
  k="model owner", d=0.3)
M(5, 1, "Which belong in an enterprise embedding service? Select all that apply.", ok=[
  ("Approved models", "Correct."),
  ("Access-controlled indexes", "Correct."),
  ("Cost reporting", "Correct.")], bad=[
  ("Shared admin keys for all", "Insecure."),
  ("Unversioned vectors", "Unmanageable.")],
  k="service parts", d=0.35, s=110)
M(5, 2, "Which are real risks of stored embeddings? Select all that apply.", ok=[
  ("Partial text reconstruction", "Correct."),
  ("Membership inference", "Correct.")], bad=[
  ("They spontaneously change", "They don't."),
  ("They infect databases", "Vectors are inert data."),
  ("They can't be deleted", "They can.")],
  k="emb risks", d=0.45, s=110)
