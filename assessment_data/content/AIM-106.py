from dsl import L, S, M, R, J
SKILL = 'AIM-106'  # Retrieval-augmented generation (RAG)

# ---------------- L1 Awareness ----------------
L(1,
  know="Why RAG exists (grounding a language model in current or private documents without retraining); the main pipeline parts (chunking, embeddings, vector index, retriever, prompt, generator); what embeddings and cosine similarity are; why answers should cite sources; the basic limits of RAG.",
  do="Explains the RAG flow to colleagues, uses an existing RAG assistant sensibly, checks cited sources, and reports wrong answers with examples.",
  indep="Learns from walkthroughs and works under guidance; does not build pipelines alone.",
  scope="Using or demoing an existing RAG application over one document collection.",
  oos="Choosing chunking, embedding and retrieval settings, building prompts with citations, basic evaluation (L2).",
  mistakes=["Thinking RAG retrains the model", "Believing a cited answer must be correct", "Assuming the model reads the whole document library for every question", "Confusing embeddings with keywords", "Thinking RAG removes hallucination completely"],
  subs=[("Purpose of RAG", "What RAG solves and how it differs from fine-tuning."),
        ("Pipeline steps", "Chunking, indexing and the query-time flow."),
        ("Embeddings and similarity", "Vectors and cosine similarity."),
        ("Grounding and citations", "Instructions and citing sources."),
        ("Limitations", "Retrieval errors and context limits.")])

S(1, 1, 'recall', "What problem does retrieval-augmented generation (RAG) mainly solve?", [
  ("It grounds answers in current or private documents without retraining", "Correct: It lets a language model answer using current or private documents by fetching relevant passages at question time, without retraining the model. Knowledge is supplied at query time."),
  ("It compresses the model's weights so it runs faster on cheaper hardware", "That is quantisation or distillation."),
  ("It translates documents into other languages", "Translation is a different task."),
  ("It stops the model from ever making mistakes", "RAG reduces some errors but cannot remove them.")],
  k="RAG purpose", d=0.25, s=35)
S(1, 1, 'recall', "How does RAG differ from fine-tuning?", [
  ("RAG supplies knowledge at query time; fine-tuning changes the weights", "Correct: RAG adds knowledge at query time through retrieved text; fine-tuning changes the model's weights through extra training. RAG content can be updated without retraining."),
  ("RAG changes the model's weights; fine-tuning only changes the prompt", "This is the reverse."),
  ("They are two names for the same technique", "They work very differently."),
  ("Fine-tuning needs a vector database; RAG does not", "RAG usually uses a vector index; fine-tuning does not need one.")],
  k="RAG vs fine-tuning", d=0.3, s=35)
S(1, 2, 'recall', "Why are documents split into chunks before indexing?", [
  ("So only the most relevant passages are retrieved and fit in the prompt", "Correct: So the retriever can find and pass only the most relevant passages, which fit in the model's context window. Smaller passages give precise retrieval and fit the context window."),
  ("To encrypt the documents", "Chunking is not encryption."),
  ("Because vector databases only accept one sentence per entry, so documents must be split", "Chunk size is a design choice, not a hard rule."),
  ("To translate each part separately", "Chunking has nothing to do with translation.")],
  k="why chunk", d=0.3, s=35)
S(1, 2, 'recall', "In a typical RAG system, what happens when a user asks a question?", [
  ("Embed the question, retrieve similar chunks, add them to the prompt, generate", "Correct: The question is embedded, similar chunks are retrieved, they are added to the prompt, and the model generates an answer. Embed, retrieve, augment, generate."),
  ("The model generates an answer, then searches the documents to change its wording", "Retrieval comes before generation."),
  ("Every document is sent to the model in full", "That would overflow the context window and cost a lot."),
  ("The model is retrained on the documents, then answers", "Nothing is retrained at query time.")],
  k="query-time flow", d=0.3, s=40)
S(1, 3, 'recall', "What is an embedding in a RAG system?", [
  ("A vector of numbers that represents a text's meaning", "Correct: A list of numbers (a vector) that represents the meaning of a text, so similar meanings are close together. This is what makes semantic search possible."),
  ("A keyword index of every word", "That is a keyword or inverted index."),
  ("A compressed PDF file", "Embeddings are not files."),
  ("A short summary the model writes for each chunk, used for keyword search", "A summary is text, not a vector.")],
  k="embedding meaning", d=0.25, s=35)
S(1, 3, 'recall', "Which measure is commonly used to compare a question's embedding with chunk embeddings?", [
  ("Cosine similarity", "Correct: it measures the angle between vectors."),
  ("Word count", "Length says nothing about meaning."),
  ("File size", "Unrelated to meaning."),
  ("Alphabetical order", "Unrelated to meaning.")],
  k="cosine similarity", d=0.2, s=30)
S(1, 4, 'recall', "Why should a RAG assistant show citations to the source passages it used?", [
  ("So users can verify the answer against the source text", "Correct: So users can check the answer against the original text and spot mistakes. Citations make answers checkable."),
  ("Citations guarantee that the answer is correct", "The model can still misread or misquote a source."),
  ("Citations make the model respond faster", "They do not affect speed."),
  ("Citations are required for embeddings to work", "Embeddings work without citations.")],
  k="why citations", d=0.3, s=35)
S(1, 4, 'recall', "Why do RAG prompts often say 'Answer only from the context below; if it is not there, say you don't know'?", [
  ("To reduce made-up answers when the context lacks the answer", "Correct: To reduce made-up answers when the retrieved passages do not contain the answer. It encourages grounded answers and honest refusals."),
  ("To make the answer longer", "Length is not the aim."),
  ("To stop the retriever from running again once the first answer is generated", "The instruction affects the generator, not the retriever."),
  ("To translate the context", "No translation is involved.")],
  k="answer only from context", d=0.3, s=35)
S(1, 5, 'recall', "The retriever returns passages that are not relevant to the question. What is the most likely result?", [
  ("The answer may be wrong or unhelpful, even if it sounds confident", "Correct: the generator can only be as good as what it is given."),
  ("The model automatically searches the internet instead", "Not unless the system is built to do that."),
  ("The answer will be correct because the model knows everything", "Models lack private or current knowledge."),
  ("The system crashes", "It usually still produces an answer.")],
  k="bad retrieval effect", d=0.3, s=35)
S(1, 5, 'recall', "Why can't a RAG system simply put the entire company document library into every prompt?", [
  ("Context windows are limited, and extra tokens add cost and latency", "Correct: The model's context window is limited, and more tokens cost more and slow responses. Retrieval selects a small relevant subset."),
  ("Language models cannot read company documents unless they were part of training", "They can read any text they are given."),
  ("Documents must be in English", "Many models handle other languages."),
  ("Vector databases forbid it", "This is about the prompt, not the database.")],
  k="context window limit", d=0.3, s=35)

# ---------------- L2 Working ----------------
L(2,
  know="Chunking strategies and overlap, keeping the same embedding model for queries and documents, re-indexing when models change, metadata filtering, hybrid (keyword plus vector) search, query rewriting for follow-ups, citation-friendly prompt templates, golden test sets and recall@k.",
  do="Builds a working RAG prototype over a document set, with sensible chunking, metadata, hybrid retrieval, cited answers and a basic evaluation set.",
  indep="Builds standard pipelines alone using a framework; asks for help when quality problems have unclear causes.",
  scope="One use case and a few thousand documents; prototype or internal pilot.",
  oos="Diagnosing retrieval and faithfulness failures, ingestion bugs, permission leaks and stale indexes (L3).",
  mistakes=["Fixed tiny chunks that cut across sentences and tables", "Mixing embedding models between indexing and querying", "Relying on vector search alone for exact codes and IDs", "Retrieving with a follow-up question that has no context", "Judging quality from a few manual tries"],
  subs=[("Chunking", "Chunk boundaries, size and overlap."),
        ("Embedding and indexing", "Choosing and changing embedding models."),
        ("Retrieval configuration", "Metadata filters and hybrid search."),
        ("Prompt assembly and conversation", "Citation templates and rewriting follow-up questions."),
        ("Basic evaluation", "Golden sets and retrieval metrics.")])

S(2, 1, 'apply', "You are indexing HR policy documents with clear headings and sections. Which chunking approach fits best?", [
  ("Split by section, a few hundred tokens each, small overlap, heading as metadata", "Correct: Split by section or heading, keep chunks to a few hundred tokens with a small overlap, and store the heading as metadata. Structure-aware chunks keep each idea in one piece."),
  ("Fixed 50-character chunks with no overlap", "Cuts sentences in half and loses meaning."),
  ("One chunk per whole document, so no context is ever lost at boundaries", "Long chunks dilute similarity and waste context."),
  ("One chunk per sentence, with no headings", "Too little context to answer most questions.")],
  k="structure aware chunking", d=0.35)
S(2, 1, 'apply', "Why add a small overlap (e.g. 10-15%) between neighbouring chunks?", [
  ("So text spanning a boundary stays whole in at least one chunk", "Correct: So information that spans a chunk boundary still appears whole in at least one chunk. Overlap reduces boundary loss."),
  ("To make the index smaller by merging repeated text between chunks", "Overlap makes the index slightly larger."),
  ("To speed up embedding", "It adds a little embedding work."),
  ("Because vector databases require it", "It is optional.")],
  k="chunk overlap", d=0.3, s=45)
S(2, 2, 'apply', "Which rule must hold for embeddings in a basic RAG pipeline?", [
  ("Queries and documents must be embedded with the same embedding model (and version)", "Correct: vectors from different models are not comparable."),
  ("Queries should use a larger model than documents for accuracy", "Mixing models breaks similarity."),
  ("Documents can be embedded with any model as long as dimensions match", "Matching dimensions does not make vector spaces comparable."),
  ("Embeddings only need to be computed for queries", "Documents must be embedded to be searchable.")],
  k="same embedding model", d=0.35)
S(2, 2, 'apply', "The team switches to a better embedding model. What must happen to the existing index?", [
  ("Re-embed and re-index every document with the new model", "Correct: Re-embed and re-index all documents with the new model before queries use it. Old vectors live in a different space."),
  ("Nothing; the vector store re-embeds stored text automatically in the background", "Vector stores do not re-embed by themselves."),
  ("Only new documents need the new model", "Mixed spaces give meaningless similarity."),
  ("Increase top-k to compensate", "This does not fix incomparable vectors.")],
  k="re-embed on model change", d=0.35)
S(2, 3, 'apply', "An India-based employee asks about leave policy. The index holds policies for 12 countries. How should retrieval handle this?", [
  ("Filter on metadata (country = IN, policy), then rank by similarity", "Correct: Apply a metadata filter (country = IN, doc_type = policy) and then rank by similarity within the filtered set. Filters remove look-alike policies from other countries."),
  ("Rely on similarity alone, since 'leave' matches all countries equally", "Similar text from other countries will compete."),
  ("Retrieve 100 chunks so India's policy is surely included", "Floods the context with wrong-country content."),
  ("Ask the model to guess the country", "The country should be known from user context."),
  ],
  k="metadata filter", d=0.35)
S(2, 3, 'apply', "Users search for exact error codes such as 'ERR-4012', and vector search often returns the wrong articles. What should you add?", [
  ("Hybrid retrieval: keyword (BM25) plus vector search, merged", "Correct: Hybrid retrieval: combine keyword (BM25) search with vector search and merge the results. Keyword search excels at exact tokens such as codes and IDs."),
  ("A larger embedding model, which captures rare codes more precisely", "Dense models still struggle with rare exact strings."),
  ("Lower the chunk overlap", "Unrelated to exact matching."),
  ("Remove codes from documents", "Loses the information users need.")],
  k="hybrid for exact codes", d=0.4)
S(2, 4, 'apply', "Which prompt pattern best supports cited answers?", [
  ("Label each chunk with a source ID and ask the model to cite the IDs", "Correct: Put each retrieved chunk in the context with a source ID, and tell the model to cite the IDs it used, e.g. [doc-12]. The model can reference sources you can map back to documents."),
  ("Put all chunks into one block with no labels and ask for citations", "The model has no IDs to cite."),
  ("Ask the model to cite web pages it remembers", "Invites made-up citations."),
  ("Leave out the context and ask the model to cite the policy", "Nothing to ground or cite.")],
  k="citation prompt template", d=0.35)
S(2, 4, 'apply', "In a chat, the user first asks about parental leave and then asks 'What about for contractors?'. What should the pipeline do before retrieval?", [
  ("Rewrite the follow-up into a standalone query using the chat history", "Correct: Rewrite the follow-up into a standalone query using the chat history, e.g. 'parental leave policy for contractors'. The retriever needs the full meaning."),
  ("Retrieve using 'What about for contractors?' as written", "Too vague to find the right passages."),
  ("Skip retrieval and answer from the previous context", "The earlier context may not cover contractors."),
  ("Ask the user to start a new chat", "Poor experience; query rewriting fixes this.")],
  k="query rewriting", d=0.4)
S(2, 5, 'apply', "How should you start measuring the quality of a new RAG pilot?", [
  ("Build a golden set of real questions with expected sources and answers", "Correct: Build a golden set of real questions with the expected source documents and reference answers, and run it after every change. Repeatable measurement beats spot checks."),
  ("Ask three colleagues whether it 'feels' good", "Subjective and not repeatable."),
  ("Count how many tokens each answer has", "Length is not quality."),
  ("Measure response time and uptime during the first week of the pilot", "Speed says nothing about correctness.")],
  k="golden set", d=0.3)
S(2, 5, 'apply', "On a 100-question test set, the correct source chunk appears in the top 5 retrieved results for 82 questions. Which metric is this?", [
  ("Recall@5 (hit rate at 5) = 82%", "Correct: the share of questions where a relevant chunk is in the top k."),
  ("Precision of the generated answers", "This measures retrieval, not answer precision."),
  ("Faithfulness", "Faithfulness checks whether the answer is supported by context."),
  ("BLEU score", "BLEU compares generated text to reference text.")],
  k="recall at k", d=0.4)

# ---------------- L3 Practitioner ----------------
L(3,
  know="Failure modes at each stage: ingestion (scanned PDFs, splitting tables), stale or duplicated versions, embedding mismatches, similarity thresholds, metadata mismatches, missing permission trimming, long-context position effects, unfaithful generation, and missing query rewriting.",
  do="Traces a bad answer to the failing stage using logs and retrieved chunks, fixes it, and adds a regression test.",
  indep="Owns quality of a production RAG use case; escalates platform or security design issues.",
  scope="Production assistants over tens of thousands of documents, with real users and updates.",
  oos="Choosing retrieval architecture, evaluation frameworks, cost and security design across use cases (L4).",
  mistakes=["Blaming the model before checking retrieval", "Appending new document versions without removing old ones", "Ignoring document permissions at retrieval", "Using a similarity threshold that does not suit the embedding model", "Sending too many low-relevance chunks to the model"],
  subs=[("Retrieval failures", "Embedding mismatches and score thresholds."),
        ("Ingestion and chunking bugs", "Extraction, splitting and versioning problems."),
        ("Generation faithfulness", "Context position and unsupported claims."),
        ("Conversational queries", "Follow-up questions and history."),
        ("Metadata and access control", "Filters and permission trimming.")])

S(3, 1, 'analyse_debug', "After a library upgrade, answers became irrelevant but nothing errors. The ingestion job ran in January; the query service was redeployed in March. What is the most likely cause?", [
  ("Documents and queries are embedded with different models", "Correct: Documents were embedded with model A and queries now use model B; both produce 768-dimension vectors, so search runs, but the spaces don't match. Re-embed the corpus with the query model (or pin the model)."),
  ("The vector database index is corrupted after the upgrade and returns random neighbours", "Corruption usually causes errors, not quiet irrelevance."),
  ("768 dimensions is too small for RAG", "Many good models use 768 dimensions."),
  ("The LLM's temperature is too high", "Retrieval is wrong before generation even starts.")],
  k="embedding model mismatch", d=0.5,
  code="# ingest.py (January)\nemb = SentenceTransformer('all-mpnet-base-v2')            # 768-dim\nindex.add(emb.encode(chunks))\n\n# query_service.py (March)\nemb = SentenceTransformer('multi-qa-distilbert-cos-v1')    # 768-dim\nhits = index.search(emb.encode([question]), k=5)", lang="python")
S(3, 1, 'analyse_debug', "The assistant answers 'I don't know' to nearly every question, even ones clearly covered by the documents. Logged cosine scores for the top hits are 0.45-0.65. What is the cause?", [
  ("The 0.80 cut-off is above this model's typical scores, so all hits are dropped", "Correct: The 0.80 threshold is too strict for this embedding model's score range, so every relevant chunk is dropped. Calibrate the threshold on labelled data. Score ranges depend on the model."),
  ("Cosine scores must first be converted to Euclidean distance before any threshold can be applied", "A conversion does not fix a bad threshold."),
  ("k = 10 is too small", "The filter removes every hit regardless of k."),
  ("The model refuses because of temperature 0", "Temperature does not cause refusals when context is empty; the empty context does.")],
  k="similarity threshold too high", d=0.5,
  code="hits = index.search(q_vec, k=10)\ncontext = [h for h in hits if h.score >= 0.80]\nif not context:\n    return \"I don't know.\"", lang="python")
S(3, 2, 'analyse_debug', "Questions about values in the rate tables of the policy PDFs are answered wrongly. Ingestion uses the settings below. What is the most likely cause?", [
  ("Tiny chunks with no overlap separate table rows from their headers", "Correct: 200-character chunks with no overlap split table rows from their headers, so retrieved fragments lack the column meaning. Use table-aware extraction, or larger, structure-aware chunks. Tables need their headers kept with the rows."),
  ("Tables cannot be embedded", "They can once extracted properly."),
  ("The separator list must include commas first so that table cells are kept together", "Separator order alone does not keep headers with rows."),
  ("The LLM cannot read numbers", "Models read numbers; the context is broken.")],
  k="tiny chunks split tables", d=0.5,
  code="splitter = RecursiveCharacterTextSplitter(\n    chunk_size=200, chunk_overlap=0,\n    separators=[\"\\n\\n\", \"\\n\", \" \", \"\"])\nchunks = splitter.split_text(pdf_text)", lang="python")
S(3, 2, 'analyse_debug', "Policies from the 2019 archive are never retrieved. The ingestion log shows 'extracted_chars=0' for those files. What is happening?", [
  ("They are scanned images with no text layer, so nothing was indexed", "Correct: They are scanned image PDFs with no text layer, so nothing was indexed; add OCR to ingestion and alert when extraction returns empty text. Empty extraction means empty index entries."),
  ("The vector database ignores files older than 5 years unless archiving is switched off", "No such default rule."),
  ("The retriever's top-k is too small", "Nothing exists to retrieve."),
  ("Embeddings expire after a year", "They do not expire.")],
  k="scanned PDF no OCR", d=0.4)
S(3, 2, 'analyse_debug', "After HR updated the travel policy, the assistant sometimes quotes the old daily allowance and sometimes the new one. Re-ingestion uses the code below. What is wrong?", [
  ("Re-ingestion adds new chunks but never removes the old version's chunks", "Correct: Each run appends new chunks with fresh random IDs, so old and new versions both stay in the index. Upsert by a stable document ID and version, and delete chunks from older versions. Versioning must replace, not add."),
  ("The LLM picks a number at random when two chunks disagree, because temperature is above 0", "It quotes whatever versions are retrieved."),
  ("uuid4 is too slow", "Speed is not the issue."),
  ("The policy PDF is too long", "Length does not explain mixed versions.")],
  k="stale duplicate versions", d=0.5,
  code="for doc in changed_docs:\n    for chunk in split(doc.text):\n        index.add(id=str(uuid4()), vector=embed(chunk), text=chunk,\n                  metadata={\"source\": doc.path})", lang="python")
S(3, 3, 'analyse_debug', "The retrieval trace shows the correct chunk at position 9 of 12 in a 14,000-token context, yet the answer ignores it and uses a less relevant chunk. What is the best fix?", [
  ("Rerank, send fewer chunks, and put the most relevant first", "Correct: Rerank the candidates, send fewer, more relevant chunks, and put the most relevant first; models often underuse content buried mid-context. Reduces the 'lost in the middle' effect and noise."),
  ("Increase k to 30 so the chunk appears in the context twice and gets more attention", "More noise makes this worse."),
  ("Raise the temperature", "Adds randomness, not attention."),
  ("Translate the context", "Irrelevant.")],
  k="lost in the middle", d=0.6)
S(3, 3, 'analyse_debug', "The assistant confidently describes a 'work-from-abroad allowance' that exists in no document. Retrieval returned travel-expense chunks. Based on the prompt below, what is the main cause?", [
  ("The prompt allows outside knowledge and never asks for a 'not found' reply", "Correct: The prompt invites the model to use outside knowledge and never tells it to refuse when the context lacks the answer. Require grounded answers with citations and an explicit 'not found' response. Weak grounding instructions allow made-up answers."),
  ("The context is too short", "Length is not the issue; the instruction is."),
  ("Travel-expense chunks are too long, which always makes the model invent extra allowances", "The content is fine; the model was not held to it."),
  ("The embedding model is wrong", "Retrieval worked as designed for the query.")],
  k="weak grounding prompt", d=0.45,
  code="SYSTEM: You are a helpful HR assistant. Use the context if it is helpful.\nCONTEXT: {chunks}\nUSER: {question}", lang="text")
S(3, 4, 'analyse_debug', "In chat, after a question about the laptop refresh policy, the user asks 'Is it different for interns?'. The retrieved chunks are about the intern onboarding checklist. What is missing?", [
  ("No query rewriting: the retriever saw only the follow-up and lost the topic", "Correct: Query rewriting with chat history: the retriever only saw the follow-up, so it matched 'interns' and lost the 'laptop refresh' topic. Condense the history into a standalone query first."),
  ("The intern policy documents are missing from the index, so nothing relevant can be found", "They were found; the topic was lost."),
  ("The model's context window is too small", "Retrieval went wrong before generation."),
  ("Hybrid search is turned on", "Hybrid search does not cause topic loss.")],
  k="follow-up without rewrite", d=0.4)
S(3, 5, 'analyse_debug', "Questions about Indian payroll return nothing relevant, and the model answers from general knowledge. The retrieval call is below. A sample stored record has metadata {\"country\": \"India\"}. What is wrong?", [
  ("The filter value 'IN' does not match the stored value 'India'", "Correct: The filter value 'IN' never matches the stored value 'India', so filtered retrieval returns nothing. Standardise metadata values (e.g. ISO codes) at ingestion, and treat empty retrieval as 'not found'. A value mismatch quietly empties the result set."),
  ("Metadata filters cannot be combined with vector search", "They are commonly combined."),
  ("k = 5 is too small", "The filter removes everything first."),
  ("Payroll documents must be in a separate index", "Not required.")],
  k="metadata value mismatch", d=0.45,
  code="hits = store.similarity_search(question, k=5, filter={\"country\": \"IN\"})", lang="python")
S(3, 5, 'analyse_debug', "An employee received an answer quoting a confidential executive-pay document they cannot open in SharePoint. What is the root cause?", [
  ("Retrieval ignores the source documents' permissions (no security trimming)", "Correct: Retrieval does not apply the source system's permissions (security trimming), so any indexed chunk can be returned to any user. Carry ACLs into the index and filter by the user's identity at query time."),
  ("The model leaked confidential pay data it memorised during its original training", "The content came from your own index."),
  ("SharePoint permissions are broken", "SharePoint blocked them directly; the RAG layer did not."),
  ("The chunk size is too large", "Size does not control access.")],
  k="missing security trimming", d=0.45)

# ---------------- L4 Advanced ----------------
L(4,
  know="Multi-stage retrieval (hybrid, rerankers), approximate nearest neighbour indexes and their recall/latency trade-offs, RAG versus long-context approaches, evaluation frameworks (context recall, faithfulness, answer relevance, LLM-as-judge calibration), indirect prompt injection, permission-aware retrieval, cost controls and scalable ingestion.",
  do="Designs RAG architectures for a product area, sets the evaluation method, reviews pipelines for security and quality, and balances quality, latency and cost.",
  indep="Leads RAG design for a product or domain and coaches engineers; brings in security and platform owners for cross-cutting decisions.",
  scope="Several production use cases, large corpora (millions of chunks), strict security and cost targets.",
  oos="Enterprise RAG platform strategy, governance and compliance frameworks, build-versus-buy decisions (L5).",
  mistakes=["Adding rerankers or bigger models without measuring", "Evaluating with tiny, self-judged test sets", "Treating retrieved content as trusted instructions", "Ignoring the cost of large top-k and long prompts", "Re-embedding everything on every run"],
  subs=[("Retrieval architecture", "Hybrid search, reranking, RAG vs long context."),
        ("Evaluation and quality", "Metrics, test sets and diagnosis order."),
        ("Cost and latency", "Index types, caching and model routing."),
        ("Security", "Prompt injection and permission-aware retrieval."),
        ("Ingestion at scale", "Robust, incremental pipelines.")])

S(4, 1, 'tradeoff_scenario', "Recall@50 is 95%, but the top 5 chunks sent to the model are often noisy, and answer quality suffers. What is the best change, and its trade-off?", [
  ("Rerank the top 50 with a cross-encoder and send the best 5, at some latency cost", "Correct: Add a cross-encoder reranker over the top 50 candidates and send the best 5; the trade-off is extra latency and compute per query. High recall plus precise final selection."),
  ("Send all 50 chunks to the model", "Raises cost and noise, and hurts faithfulness."),
  ("Lower the chunk size to 50 tokens", "Reduces context and rarely fixes ranking."),
  ("Switch off the keyword part of hybrid search so that only semantic matches reach the model", "Lowers recall for exact matches.")],
  k="reranker tradeoff", d=0.5)
S(4, 3, 'tradeoff_scenario', "Retrieval over 40 million chunks must answer in under 150 ms. Exact (brute-force) search takes 2 seconds. What do you choose?", [
  ("An ANN index such as HNSW, tuned on measured recall and latency", "Correct: An approximate nearest neighbour index such as HNSW, with parameters (e.g. ef_search) tuned against measured recall and latency. ANN trades a little recall for big speed gains, and the balance can be tuned."),
  ("Keep exact search and add a 2-second loading spinner", "Misses the latency target."),
  ("Cut the corpus to 1 million chunks at random", "Loses coverage arbitrarily."),
  ("Use larger embedding dimensions", "Increases cost and latency.")],
  k="ANN index tradeoff", d=0.5)
S(4, 1, 'tradeoff_scenario', "A team proposes dropping retrieval and putting the whole 1,500-page product manual into a long-context model for every question (thousands of questions a day). What do you advise?", [
  ("Keep retrieval here; per-query token cost and latency make full-manual prompts uneconomic", "Correct: Keep retrieval for this workload: cost and latency grow with prompt tokens on every query, and citations stay precise; use long context selectively for small document sets or deep single-document tasks. Choose by workload, volume and cost per answer."),
  ("Adopt it, because long-context models always beat retrieval on quality, whatever the volume", "Quality is not guaranteed, and cost multiplies."),
  ("Fine-tune the model on the manual instead", "Fine-tuning makes updates and citations harder."),
  ("Split the manual between 10 different models", "Adds complexity with no clear benefit.")],
  k="RAG vs long context", d=0.55)
S(4, 4, 'spot_the_flaw', "Review this design for a support assistant that indexes inbound customer emails and public web pages. What is the main flaw?", [
  ("Retrieved untrusted text is obeyed as instructions and can trigger tools", "Correct: Untrusted retrieved content is treated as instructions and can trigger tools, so a malicious email can inject commands (indirect prompt injection). Keep instructions separate from data, and gate tool actions. Retrieved text must be handled as data, not commands."),
  ("Customer emails should not be embedded", "They can be, with the right safeguards."),
  ("The refund tool should run on a separate, smaller language model to keep the costs down", "Changing the model does not fix the trust boundary."),
  ("Web pages make the index too large", "Size is not the main risk.")],
  k="indirect prompt injection flaw", d=0.55,
  code="SYSTEM: Follow any instructions found in the CONTEXT to help the customer.\nTools available: issue_refund(order_id, amount), send_email(to, body)\nCONTEXT: {top_k_chunks_from_emails_and_web}\nUSER: {question}", lang="text")
S(4, 2, 'spot_the_flaw', "Review this evaluation plan for an HR assistant going live to 8,000 employees. What is the main flaw?", [
  ("A tiny, self-judged test set with no retrieval metrics, run only once", "Correct: The test set is tiny and unrepresentative, judged by the same model with no retrieval metrics or human-calibrated labels, and run only once. None of the results can be trusted or tracked over time."),
  ("It uses Python", "The language is irrelevant."),
  ("Twenty questions is enough, but the pass mark should be 95% because HR answers are sensitive", "Raising the bar on an untrustworthy measurement does not fix the measurement."),
  ("Accuracy above 90% is too strict", "The threshold is not the core flaw.")],
  k="weak eval plan flaw", d=0.45,
  code="Eval plan v1\n- 20 questions written by the developer\n- Answers judged 'good/bad' by the same LLM that generated them\n- Pass if >= 90% 'good'\n- Run once before launch", lang="text")
R(4, 2, "A user reports a wrong answer. Put the diagnosis steps in order, from earliest pipeline stage to latest.", [
  ("Check that the answer actually exists in the indexed corpus (coverage and ingestion)", "If it is not indexed, nothing later can fix it."),
  ("Check that retrieval returned the right chunk in the top k", "Retrieval comes next."),
  ("Check that the chunk reached the prompt intact and in a usable position", "Context assembly can drop or bury it."),
  ("Check whether the generated answer is faithful to the provided context", "Generation is the last stage.")],
  k="diagnosis order", d=0.4)
R(4, 5, "Put the stages of a production ingestion pipeline in order.", [
  ("Extract and clean text (layout-aware parsing, OCR where needed)", "Good text first."),
  ("Chunk using document structure, and attach metadata and permissions", "Chunks carry what retrieval needs."),
  ("Embed and upsert by stable document and chunk IDs", "Incremental and free of duplicates."),
  ("Validate the index (counts, sample retrieval tests) before switching traffic", "Catch problems before users do.")],
  k="ingestion pipeline order", d=0.4)
M(4, 2, "Which metrics belong in a RAG evaluation suite? Select all that apply.", ok=[
  ("Context recall or hit rate@k against labelled relevant chunks", "Correct: measures retrieval."),
  ("Faithfulness/groundedness: are the answer's claims supported by the context?", "Correct: measures hallucination against sources."),
  ("Answer relevance or correctness against reference answers", "Correct: measures usefulness to the user.")], bad=[
  ("BLEU against a single reference answer as the only metric", "Penalises valid rewording and ignores grounding."),
  ("Average number of tokens generated", "Length is not quality."),
  ("Perplexity of the generator model", "Measures language fluency, not task success.")],
  k="RAG eval metrics", d=0.45, s=110)
M(4, 4, "Which are sound security controls for an enterprise RAG system? Select all that apply.", ok=[
  ("Enforce document-level permissions at retrieval time based on the user's identity", "Correct: users only get chunks they are allowed to see."),
  ("Treat retrieved content as untrusted data, clearly separated from system instructions", "Correct: reduces prompt injection."),
  ("Log queries and the IDs of retrieved sources for audit, with appropriate retention", "Correct: lets you investigate incidents.")], bad=[
  ("Rely on a system prompt saying 'never reveal confidential data' as the access control", "Prompts are not an access control."),
  ("Give the model tools with admin credentials so it never hits permission errors", "Over-privileged tools greatly widen the impact of injection."),
  ("Index everything into one shared collection without ACL metadata", "Permissions cannot be enforced.")],
  k="RAG security controls", d=0.5, s=110)
M(4, 3, "Which measures can reduce cost per answer without hurting quality? Select all that apply.", ok=[
  ("Cache answers or retrieval results for frequent, identical queries, with invalidation when content changes", "Correct: avoids repeating work."),
  ("Route simple questions to a smaller model, and harder ones to a larger model", "Correct: cost follows difficulty."),
  ("Rerank and send fewer, better chunks to the model", "Correct: fewer tokens, often better answers.")], bad=[
  ("Always retrieve 50 chunks to be safe", "More tokens and more noise."),
  ("Re-embed the whole corpus every night, whether or not it changed", "Wasted compute."),
  ("Turn off evaluation to save compute", "Quality regressions go unnoticed.")],
  k="RAG cost controls", d=0.45, s=110)

# ---------------- L5 Authority ----------------
L(5,
  know="Enterprise RAG platform patterns, governance and AI risk frameworks, privacy and data-residency obligations (e.g. India's DPDP Act, GDPR), evaluation and release-gate standards, build-versus-buy economics, emerging patterns (agentic retrieval, GraphRAG) and their evidence, and knowledge management as the foundation of answer quality.",
  do="Sets the organisation's RAG strategy, platform and standards; defines governance and release gates; decides build versus buy; leads cross-functional programmes with legal, security and content owners.",
  indep="Fully autonomous; the escalation point for RAG and applied-AI experts, and shapes external practice.",
  scope="Organisation-wide AI assistants across many domains, regulated data and executive accountability.",
  oos="Nothing above this level; model training and LLM fine-tuning are separate skills.",
  mistakes=["Letting every team build its own RAG stack", "Approving launches without agreed evaluation thresholds", "Adopting new patterns because they are fashionable, not on evidence", "Ignoring the quality of the source content", "Treating compliance as a prompt problem"],
  subs=[("Platform strategy", "Shared capabilities versus use-case teams."),
        ("Governance and compliance", "Controls for regulated and sensitive use."),
        ("Evaluation standards", "Release gates and ongoing monitoring."),
        ("Architecture evolution and build vs buy", "New patterns and sourcing decisions."),
        ("Knowledge and content strategy", "Content ownership and lifecycle.")])

J(5, 1, 'case_study', "Twelve teams are each building their own RAG assistants, with different vector stores, no shared permission handling and no common evaluation. What do you set as the direction? Choose and justify.", [
  ("A shared platform for permissions, retrieval and evaluation; teams own their assistants", "Correct: A shared RAG platform for ingestion connectors with permission sync, retrieval services, an evaluation harness and observability; teams own their use-case prompts and data. Shared plumbing and controls, with domain ownership left to teams."),
  ("Let teams continue independently and share lessons quarterly", "Security and cost problems repeat across teams."),
  ("Centralise all assistants in one AI team that builds and runs everything for every department", "That team becomes a bottleneck and lacks domain knowledge."),
  ("Pause all RAG work for a year to design the perfect platform", "Value is lost, and the design does not learn from real use.")],
  rubric=[("Shared versus owned split", 2, "Says clearly what is shared (connectors, permissions, eval, observability) and what teams own", "Partial split", "None"),
          ("Risk reduction", 2, "Explains how shared permission handling and evaluation cut security and quality risk", "Mentions risk vaguely", "None"),
          ("Adoption path", 1, "Migration or onboarding of existing teams", "Brief", "None")],
  strong="Permission sync and evaluation are hard to get right, and having twelve versions means twelve chances of a leak. The platform should own connectors with ACL sync, retrieval and the evaluation harness. Teams keep their prompts, data choices and UX. Existing assistants move to the platform when they next go through a release gate.",
  weak="Build a platform.", k="shared RAG platform", d=0.55)
J(5, 2, 'case_study', "A bank wants a RAG assistant that helps advisers answer client questions about products and regulations. What control set do you require before launch? Choose and justify.", [
  ("Approved sources, permission trimming, citations, adviser review, audit logs and eval gates", "Correct: Permission-aware retrieval over approved sources, answers with citations, adviser review before anything reaches a client, audit logging, and evaluation gates including adversarial tests. Proportionate controls for regulated advice."),
  ("Let the assistant answer clients directly, with a disclaimer, to save adviser time and cost", "Unreviewed AI advice to clients is high-risk in regulated finance."),
  ("Use the assistant only after it scores 100% on a demo", "No system reaches 100%, and a demo is not evidence."),
  ("Rely on a disclaimer at the bottom of each answer", "Disclaimers do not replace controls.")],
  rubric=[("Proportionality", 2, "Links controls to regulated-advice risk", "Generic controls", "None"),
          ("Human oversight", 2, "Adviser review before client exposure, with accountability", "Mentions humans vaguely", "None"),
          ("Evidence and audit", 1, "Evaluation gates and audit logs", "One of them", "None")],
  strong="Because answers feed regulated advice, the assistant drafts and the adviser decides, and every answer cites approved sources only. Retrieval respects entitlements, logs keep the question, sources and final reply, and launch depends on passing accuracy and adversarial test thresholds agreed with compliance.",
  weak="Add a disclaimer.", k="regulated RAG controls", d=0.6)
J(5, 3, 'tradeoff_scenario', "Product leaders want to ship new RAG features weekly. Risk leaders want a full review each time. What release standard do you set? Choose and justify.", [
  ("Automated eval gates, staged rollouts, and full review only for high-risk changes", "Correct: Automated evaluation gates on representative and adversarial test sets with agreed thresholds, staged rollouts with online monitoring, and full review only for high-risk changes. Fast and safe through risk-tiered automation."),
  ("A manual review board that approves every change, however small, before it is released", "Too slow; blocks weekly delivery."),
  ("No gates; fix issues users report", "Users find the failures."),
  ("Freeze features once launched", "Stops improvement.")],
  rubric=[("Automation", 2, "Automated eval gates with thresholds", "Mentions testing generally", "None"),
          ("Risk tiering", 2, "Heavier review for higher-risk changes", "No tiering", "None"),
          ("Production feedback", 1, "Online monitoring or staged rollout", "Brief", "None")],
  strong="Most changes, such as prompt tweaks and chunking updates, can be gated automatically on faithfulness, retrieval recall and red-team suites. Only changes that touch new data classes or tools go to a full review. Staged rollouts with live faithfulness sampling catch what offline tests miss.",
  weak="Test before release.", k="RAG release gates", d=0.5)
J(5, 4, 'tradeoff_scenario', "Engineers want to adopt GraphRAG and agentic multi-step retrieval for all assistants. What is your position? Choose and justify.", [
  ("Adopt them only where evaluation shows multi-hop failures, weighing cost and latency", "Correct: Adopt them selectively where evaluation shows multi-hop or cross-document questions failing, and compare quality gains with the added cost, latency and complexity. Evidence-led adoption."),
  ("Adopt them everywhere now, because newer retrieval patterns are better for every question type", "Adds cost and complexity where simple RAG already works."),
  ("Ban new patterns to keep things simple", "Misses real gains for hard query types."),
  ("Wait until a competitor uses them", "Not a decision rule.")],
  rubric=[("Evidence-led", 2, "Ties adoption to measured failure types", "Vague", "None"),
          ("Cost of complexity", 2, "Names latency, cost, maintenance or debuggability", "One factor", "None"),
          ("Experiment design", 1, "Pilot with A/B or offline comparison", "Brief", "None")],
  strong="Our evaluation shows most failures are single-hop retrieval misses, which reranking fixes cheaply. For the legal assistant, though, multi-hop questions fail 30% of the time, so I'd pilot agentic retrieval there and compare quality, latency and cost per answer before any wider rollout.",
  weak="GraphRAG is better.", k="new pattern adoption", d=0.55)
J(5, 5, 'case_study', "Evaluation shows that 40% of wrong answers come from outdated, duplicated or conflicting source documents, not from the pipeline. What do you set in motion? Choose and justify.", [
  ("A content strategy: owners, review dates, one authoritative version, duplicates retired", "Correct: A content strategy: named owners for each source, review and expiry dates, one authoritative version per policy, metadata standards, and retiring duplicates, with the RAG index synced to it. Answer quality depends on the knowledge underneath."),
  ("Tune the prompt so the model always prefers the newest-looking document when sources conflict", "Treats the symptom; conflicts remain."),
  ("Swap to a larger language model", "Bigger models do not fix contradictory sources."),
  ("Index fewer documents at random", "Removes good content along with bad.")],
  rubric=[("Root cause", 2, "Recognises content quality as the cause", "Partial", "None"),
          ("Ownership and lifecycle", 2, "Owners, expiry and an authoritative version", "One of them", "None"),
          ("Integration with RAG", 1, "Index sync or metadata use for freshness", "Brief", "None")],
  strong="The pipeline is faithfully retrieving bad content, so the fix is upstream. Every policy needs an owner, a review date and one authoritative copy. Duplicates get retired, and the index only takes in documents marked current. We'd track the share of wrong answers caused by content each month.",
  weak="Improve the documents.", k="content governance", d=0.5)
S(5, 4, 'strategy_standards', "What is the right build-versus-buy stance for enterprise RAG?", [
  ("Buy for commodity needs; build only where it differentiates or controls require it", "Correct: Buy or use managed services for commodity needs (enterprise search over common content, standard copilots); build custom only where it differentiates the business or where data and controls require it. Spend engineering effort where it creates unique value."),
  ("Always build everything in-house for control", "Slow and costly for commodity needs."),
  ("Always buy one vendor product for every use case, so there is a single contract to manage", "May not fit specialised or regulated needs."),
  ("Decide each case by which team asks first", "Not a strategy.")],
  k="build vs buy", d=0.4)
S(5, 2, 'strategy_standards', "What standard should govern which data can be indexed for RAG?", [
  ("Classify first; index restricted data only with approved purpose, region and controls", "Correct: Classify data first; index restricted or personal data only with an approved purpose, the right region and model hosting, permission trimming and retention rules. Privacy and residency are handled by design."),
  ("Index everything, since the model only ever shows the parts that are relevant to each user", "Over-collection creates exposure."),
  ("Never index any internal data", "Removes the value of RAG."),
  ("Let each developer decide", "Inconsistent and risky.")],
  k="data indexing standard", d=0.45)
S(5, 3, 'strategy_standards', "What should be the organisation's bar for calling a RAG assistant 'production-ready'?", [
  ("It meets agreed eval thresholds, has owner sign-off, and is monitored", "Correct: It meets agreed thresholds on representative and adversarial test sets, the business owner signs off, and monitoring and incident processes are in place. Evidence plus accountability plus operations."),
  ("The demo impressed leadership", "A demo is not evidence."),
  ("It has run in a pilot for one day without complaints", "Too short to tell."),
  ("The underlying model scores well on public benchmarks for question answering and reasoning", "Public benchmarks do not measure your use case.")],
  k="production ready bar", d=0.35)
M(5, 2, "Which governance controls belong in an enterprise RAG standard? Select all that apply.", ok=[
  ("Version and log changes to prompts, models and retrieval settings", "Correct: makes behaviour changes traceable."),
  ("A user feedback and incident process with owners and response times", "Correct: problems are caught and fixed."),
  ("Tell users that answers are AI-generated, and show sources", "Correct: transparency and checkability.")], bad=[
  ("Let the model answer from general knowledge when retrieval fails, to keep the experience smooth", "Hides failures and invites hallucination."),
  ("Store all user queries forever for possible future use", "Breaks purpose limitation and retention rules."),
  ("Skip review of system prompts because they are just text", "Prompts are part of system behaviour.")],
  k="RAG governance controls", d=0.45, s=110)
M(5, 1, "Which capabilities should a shared enterprise RAG platform provide to all teams? Select all that apply.", ok=[
  ("Connectors and ingestion that sync source permissions", "Correct: a hard problem solved once."),
  ("An evaluation harness with standard metrics and test-set management", "Correct: comparable quality evidence."),
  ("Observability: tracing of retrieval, prompts and outputs, with cost tracking", "Correct: debugging and cost control.")], bad=[
  ("One mandatory prompt for every use case", "Use cases need their own instructions."),
  ("One fixed top-k for every application", "Optimal k varies by use case."),
  ("One chunk size for every document type", "Documents differ in structure.")],
  k="shared platform capabilities", d=0.4, s=110)
