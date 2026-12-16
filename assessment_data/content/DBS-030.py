from dsl import L, S, M, R, J
SKILL = 'DBS-030'  # Vector databases

L(1,
  know="Embeddings, vector dimensions, ids and metadata; cosine, dot product and Euclidean distance; exact versus approximate nearest neighbour search; HNSW and IVF indexes; top-k, recall@k; metadata filters and upserts; common stores such as pgvector, Pinecone, Milvus, Qdrant and Weaviate.",
  do="Inserts vectors with metadata and runs similarity queries with filters in an existing store, with guidance.",
  indep="Works with guidance on an existing collection.",
  scope="One development collection or table.",
  oos="Choosing metrics, tuning indexes and managing re-embedding (L2).",
  mistakes=["Mixing vectors from different models", "Dimension mismatches", "Assuming ANN results are exact", "Forgetting metadata for filtering"],
  subs=[("Core concepts", "Vectors, dimensions and top-k."),
        ("Similarity measures", "Cosine, dot and distance."),
        ("Indexes", "Exact versus ANN, HNSW and recall."),
        ("Basic operations", "Filters and upserts."),
        ("Products", "Where vector search lives.")])

S(1, 1, 'recall', "What does a vector database typically store for each item?", [
  ("An embedding, an id and metadata", "Correct: metadata enables filtering and display."),
  ("Only the original document text, with no numbers", "Search needs the vector."),
  ("A full copy of the embedding model", "The model lives elsewhere."),
  ("Just a keyword index of the document's words", "That's a keyword search index.")],
  k="vector record", d=0.25, s=35)
S(1, 1, 'recall', "An embedding model outputs 1,536 numbers per text. What must the collection's dimension be?", [
  ("1,536", "Correct: dimension must match the model."),
  ("Any size; the database resizes vectors", "Mismatches are rejected."),
  ("768, the standard for all models", "Models differ."),
  ("The number of documents", "Unrelated.")],
  k="dimension match", d=0.25, s=30)
S(1, 1, 'recall', "In a similarity query, what does top-k mean?", [
  ("Return the k most similar items", "Correct."),
  ("Return items with k matching keywords", "Keyword search idea."),
  ("Search only the first k items stored", "Search covers the whole collection or index."),
  ("Use k servers for the query", "Not what k means.")],
  k="top k", d=0.2, s=30)
S(1, 2, 'recall', "What does cosine similarity compare?", [
  ("The angle between two vectors", "Correct: direction, not length."),
  ("The number of shared words", "That's lexical overlap."),
  ("The file sizes of two documents", "Unrelated."),
  ("The time two vectors were created", "Unrelated.")],
  k="cosine angle", d=0.3, s=30)
S(1, 3, 'recall', "What does approximate nearest neighbour (ANN) search trade away for speed?", [
  ("A little accuracy", "Correct: it may miss some true nearest neighbours."),
  ("All metadata filters", "Filters still work."),
  ("The ability to store more than 1,000 vectors", "ANN is for large collections."),
  ("Durability of stored data", "Unrelated.")],
  k="ann tradeoff", d=0.3, s=35)
S(1, 3, 'recall', "What kind of index is HNSW?", [
  ("A layered graph of neighbours", "Correct: hierarchical navigable small world."),
  ("A B-tree on the first dimension", "Doesn't work for similarity."),
  ("A hash table keyed on the document title", "Hashing titles can't find similar meaning."),
  ("A full-text inverted index", "Keyword search.")],
  k="hnsw graph", d=0.35, s=35)
S(1, 3, 'recall', "What does recall@10 measure for a vector index?", [
  ("Share of the true top 10 returned", "Correct: compares ANN results to exact search."),
  ("How fast 10 queries run", "That's latency or throughput."),
  ("How many documents were stored in 10 minutes", "Ingestion rate."),
  ("How often users click the 10th result", "Click-through.")],
  k="recall at k", d=0.4)
S(1, 4, 'recall', "Why add metadata such as tenant_id and created_at to vectors?", [
  ("To filter searches", "Correct: e.g. only this tenant's recent documents."),
  ("To make vectors longer and more accurate", "Metadata isn't part of the vector."),
  ("Because similarity needs dates", "It doesn't."),
  ("To compress the vectors", "No effect.")],
  k="metadata filter", d=0.3, s=35)
S(1, 4, 'recall', "What does an upsert do in a vector store?", [
  ("Inserts, or replaces by id", "Correct."),
  ("Deletes every vector in the collection first", "Upsert touches only the given id."),
  ("Moves vectors up the index graph", "Not what it means."),
  ("Increases the vector's dimensions", "Dimensions are fixed by the model.")],
  k="upsert", d=0.25, s=30)
S(1, 5, 'recall', "What is pgvector?", [
  ("A PostgreSQL extension for vectors", "Correct: adds a vector type, distance operators and indexes."),
  ("A hosted vector service separate from PostgreSQL", "It runs inside PostgreSQL."),
  ("A Python library for plotting vectors", "It's a database extension, not plotting."),
  ("A PostgreSQL backup and restore tool", "Backups use pg_dump or physical backups.")],
  k="pgvector", d=0.25, s=30)

L(2,
  know="Choosing distance metrics with normalised embeddings; pgvector operators; HNSW ef_search and IVF probes; quantization; tenant isolation; document updates; re-embedding on model change; hybrid search; batch ingestion.",
  do="Builds and tunes a vector collection for a known use case, manages updates and adds keyword search where needed.",
  indep="Works alone on routine vector search engineering.",
  scope="A product feature's vector collections.",
  oos="Diagnosing relevance, latency and data integrity problems (L3).",
  mistakes=["Mixing old and new model vectors", "Leaving stale chunks after updates", "Single-vector inserts at scale", "Tuning without measuring recall"],
  subs=[("Similarity and querying", "Metrics, operators and hybrid search."),
        ("Index tuning", "HNSW, IVF and quantization."),
        ("Data management", "Updates, re-embedding and ingestion."),
        ("Multi-tenancy", "Separating tenants.")])

S(2, 1, 'apply', "Your embeddings are normalised to length 1. Which metric gives the same ranking as cosine but cheaper?", [
  ("Inner (dot) product", "Correct: for unit vectors, dot product equals cosine similarity."),
  ("Hamming distance", "For binary vectors."),
  ("Jaccard similarity", "For sets."),
  ("Manhattan distance", "Different ranking in general.")],
  k="normalised dot", d=0.45)
S(2, 1, 'apply', "In pgvector, how do you get the 5 nearest rows by cosine distance?", [
  ("ORDER BY embedding <=> $1 LIMIT 5", "Correct: <=> is cosine distance, smallest first."),
  ("ORDER BY embedding <=> $1 DESC LIMIT 5", "DESC returns the least similar."),
  ("WHERE embedding = $1 LIMIT 5", "Exact equality, not similarity."),
  ("ORDER BY embedding <-> $1 DESC LIMIT 5", "L2 distance, and descending.")],
  k="pgvector cosine", d=0.45)
S(2, 1, 'apply', "Users search for exact product codes like 'XJ-4410', which vector search handles poorly. What do you add?", [
  ("Hybrid keyword (BM25) search", "Correct: fuse keyword and vector results, e.g. with RRF."),
  ("A bigger embedding model", "Still weak on exact codes."),
  ("More dimensions", "Doesn't help exact matching."),
  ("A lower top-k", "Doesn't fix it.")],
  k="hybrid search", d=0.4)
S(2, 2, 'apply', "An HNSW index returns good speed but recall is too low. Which query-time setting raises recall?", [
  ("Increase ef_search", "Correct: explores more candidates, at some latency cost."),
  ("Decrease ef_search to 1", "Lower recall."),
  ("Reduce the vector dimension", "Changes the model."),
  ("Turn off metadata", "Unrelated.")],
  k="ef search", d=0.5)
S(2, 2, 'apply', "With an IVF index, recall is low. Which query setting helps?", [
  ("Probe more lists (nprobe / ivfflat.probes)", "Correct: searches more clusters."),
  ("Probe a single list per query to save time", "Lower recall."),
  ("Drop the index and rely on exact search", "Exact search is slow at scale."),
  ("Lower top-k so fewer results are compared", "Doesn't improve recall.")],
  k="ivf probes", d=0.5)
S(2, 2, 'apply', "200 million float32 vectors don't fit in RAM. What reduces memory with small accuracy loss?", [
  ("Quantize the vectors", "Correct: scalar or product quantization."),
  ("Store vectors as JSON text", "Larger, not smaller."),
  ("Duplicate the index for safety", "Doubles memory."),
  ("Increase dimensions", "Uses more memory.")],
  k="quantization", d=0.5)
S(2, 3, 'apply', "A document was edited and now has 12 chunks instead of 15. How do you update the store?", [
  ("Delete old chunks, upsert new", "Correct: otherwise stale chunks stay searchable."),
  ("Upsert the 12 new chunks only", "Three stale chunks remain."),
  ("Re-index the whole collection", "Wasteful for one document."),
  ("Do nothing until next month", "Serves stale content.")],
  k="update chunks", d=0.45)
S(2, 3, 'apply', "You switch to a new embedding model. What must happen to existing vectors?", [
  ("Re-embed them with the new model", "Correct: vectors from different models aren't comparable."),
  ("Nothing; vectors are universal", "They're model-specific."),
  ("Scale them by a fixed factor", "Doesn't make spaces compatible."),
  ("Keep old ones and embed only new documents", "Mixes incompatible spaces.")],
  k="model change reembed", d=0.4)
S(2, 3, 'apply', "Ingesting 5 million chunks one at a time takes days. What do you change first?", [
  ("Batch the embeddings and upserts", "Correct: far fewer round trips."),
  ("Lower the vector dimension", "Changes the model."),
  ("Disable all metadata", "Little gain."),
  ("Add more replicas for writes", "Reads scale, writes not much.")],
  k="batch ingest", d=0.35)
S(2, 4, 'apply', "A SaaS product has 200 tenants whose data must never mix in results. What is a sound design?", [
  ("Per-tenant namespaces or enforced filters", "Correct: isolation by design."),
  ("One shared index with no filter", "Leaks across tenants."),
  ("Trust the LLM to ignore other tenants", "Not a control."),
  ("Random ids per tenant", "Ids don't isolate.")],
  k="tenant isolation", d=0.45)

L(3,
  know="IVF retraining, filtered ANN behaviour, model version mismatch, memory and paging, pgvector operator classes, idempotent ids, distance ordering, dimension errors, deletes and compaction, tenant leakage paths.",
  do="Diagnoses poor relevance, slow queries and data problems in vector stores and fixes them.",
  indep="Owns troubleshooting for vector search in a product.",
  scope="Production vector collections.",
  oos="Platform choice and standards (L4-L5).",
  mistakes=["Building IVF on a tiny sample", "Post-filtering restrictive filters", "Random ids on re-ingest", "Ordering distance descending"],
  subs=[("Relevance problems", "Recall, filters, models, ordering."),
        ("Performance", "Memory and index use."),
        ("Data integrity", "Duplicates, dimensions, deletes."),
        ("Security", "Tenant leakage.")])

S(3, 1, 'analyse_debug', "An IVF index was built when the table had 10,000 rows. It now has 20 million and recall fell sharply. Why?", [
  ("Its clusters came from the small early sample", "Correct: rebuild it on representative data."),
  ("IVF indexes stop working above a million rows", "No hard limit."),
  ("The embedding model changed by itself", "Models don't change by themselves."),
  ("Recall always falls with more data", "Not like this.")],
  k="ivf trained small", d=0.55)
S(3, 1, 'analyse_debug', "With a restrictive tenant filter, HNSW queries often return 2 results when k=10. What is happening?", [
  ("Filtering after ANN drops most candidates", "Correct: use pre-filtering or a filter-aware index, or raise ef."),
  ("The tenant has only 2 documents", "Possible, but check; usually it's post-filtering."),
  ("HNSW can't return more than 2 results", "It can."),
  ("The vector dimension is too small", "Unrelated.")],
  k="post filter starvation", d=0.6)
S(3, 1, 'analyse_debug', "After a release, search results became nonsensical. The query service now uses embedding model v3; documents were embedded with v2. What is wrong?", [
  ("Query and document models differ", "Correct: re-embed or pin the query model."),
  ("The index needs VACUUM", "Not the cause."),
  ("The top-k is too high", "Doesn't explain nonsense."),
  ("Metadata filters are case-sensitive", "Unrelated.")],
  k="model mismatch", d=0.4)
S(3, 1, 'analyse_debug', "This pgvector query returns the least relevant documents. Why?", [
  ("DESC puts the farthest first", "Correct: order ascending by distance."),
  ("<=> computes Euclidean distance", "It's cosine distance."),
  ("LIMIT 5 is too small", "Not the issue."),
  ("Vectors must be cast to text before sorting", "Casting would break distance ordering.")],
  k="distance desc bug", d=0.4,
  code="SELECT id FROM chunks\nORDER BY embedding <=> $1 DESC\nLIMIT 5;", lang="sql")
S(3, 2, 'analyse_debug', "Query latency jumps from 20 ms to 2 s as the collection grows; the host is swapping. Why?", [
  ("The index no longer fits in RAM", "Correct: add memory, quantize, or shard."),
  ("Too many metadata fields", "Minor."),
  ("Cosine is slower than dot product by 100x", "Not that much."),
  ("Top-k is too low", "Unrelated.")],
  k="index ram", d=0.45)
S(3, 2, 'analyse_debug', "A pgvector HNSW index exists, but EXPLAIN shows a sequential scan. Why?", [
  ("Operator doesn't match the opclass", "Correct: index uses cosine ops; query uses <-> (L2)."),
  ("HNSW indexes are never used", "They are when operators match."),
  ("LIMIT disables indexes", "ORDER BY ... LIMIT is the indexed pattern."),
  ("The table is too large", "Size favours the index.")],
  k="opclass mismatch", d=0.6,
  code="CREATE INDEX ON chunks USING hnsw (embedding vector_cosine_ops);\nSELECT id FROM chunks ORDER BY embedding <-> $1 LIMIT 5;", lang="sql")
S(3, 3, 'analyse_debug', "After re-running ingestion, each chunk appears three times in results. What is the likely cause?", [
  ("Random ids are made on every run", "Correct: use deterministic ids, e.g. doc id plus chunk number."),
  ("The index returns results too quickly", "Speed doesn't create copies."),
  ("Top-k is set to 3", "Unrelated to duplicates."),
  ("Cosine similarity duplicates vectors", "It doesn't.")],
  k="nondeterministic ids", d=0.4)
S(3, 3, 'analyse_debug', "Inserts fail with: expected 1536 dimensions, not 3072. What happened?", [
  ("A larger model's vectors hit the old index", "Correct: dimensions must match."),
  ("The database ran out of disk", "Different error."),
  ("Vectors must be normalised first", "Normalising doesn't change dimension."),
  ("Metadata is too long", "Different error.")],
  k="dimension error", d=0.3)
S(3, 3, 'analyse_debug', "Deleted documents still show up in search for hours. The store marks deletes and compacts later. What do you do?", [
  ("Filter deleted items until compaction", "Correct: or force compaction for urgent removals."),
  ("Increase top-k", "Shows more stale items."),
  ("Re-embed everything", "Doesn't remove them."),
  ("Switch metric to dot product", "Unrelated.")],
  k="delete visibility", d=0.5)
S(3, 4, 'analyse_debug', "A customer saw another tenant's document in results. One API path builds the query without the tenant filter. What fix is most robust?", [
  ("Enforce the tenant at the data layer", "Correct: namespaces or mandatory server-side filters."),
  ("Add a code comment reminding developers", "Not enforcement."),
  ("Lower top-k", "Still leaks."),
  ("Ask the LLM to hide other tenants", "Not a control.")],
  k="tenant leak fix", d=0.5)

L(4,
  know="pgvector versus dedicated stores; HNSW versus IVF-PQ at scale; tenant isolation models; deterministic ingestion; evaluation with labelled queries; memory footprints and quantization; relevance improvements; backups and monitoring; zero-downtime re-embedding.",
  do="Designs vector search for products and reviews others' designs.",
  indep="Leads vector search design for a product area.",
  scope="Production vector search for several features.",
  oos="Organisation-wide vector platform strategy (L5).",
  mistakes=["Adding a new database without need", "Tuning without labelled queries", "No backups", "In-place model swaps"],
  subs=[("Technology choice", "Store and index choice."),
        ("Multi-tenancy", "Isolation models."),
        ("Design review", "Spotting flaws."),
        ("Evaluation and relevance", "Measuring and improving."),
        ("Operations", "Memory, readiness and migration.")])

S(4, 1, 'tradeoff_scenario', "You have 2 million vectors and already run PostgreSQL well. Use pgvector or a dedicated vector database?", [
  ("pgvector, until needs outgrow it", "Correct: no new platform; joins with app data."),
  ("A dedicated vector DB, as always", "Adds a platform without need."),
  ("A spreadsheet of vectors shared with the team", "Not a search system."),
  ("Exact search in application memory", "Doesn't scale or persist.")],
  k="pgvector vs dedicated", d=0.45)
S(4, 1, 'tradeoff_scenario', "One billion vectors must be served with limited memory. HNSW in float32, or IVF with product quantization?", [
  ("IVF-PQ, accepting lower recall", "Correct: fits memory; may need reranking."),
  ("HNSW float32 on one server", "Needs terabytes of RAM."),
  ("No index; exact search", "Too slow."),
  ("Store vectors as text", "Bigger and slower.")],
  k="hnsw vs ivfpq", d=0.6)
S(4, 2, 'tradeoff_scenario', "5,000 tenants, most tiny, a few huge. Namespace per tenant, or one shared index with tenant filters?", [
  ("Shared index for small; own index for large", "Correct: balances overhead and filter performance."),
  ("A namespace for every tenant, regardless of size", "Thousands of tiny indexes to manage."),
  ("One shared index with no filter", "Leaks."),
  ("A separate database server per tenant", "Costly.")],
  k="tenancy model", d=0.6)
S(4, 3, 'spot_the_flaw', "Review this ingestion code. What is the flaw?", [
  ("Random ids duplicate on re-runs", "Correct: derive ids from doc and chunk."),
  ("uuid4 is too slow", "Speed isn't the issue."),
  ("Metadata should be empty", "Metadata is useful."),
  ("Upsert should be insert", "Upsert is right with stable ids.")],
  k="random id flaw", d=0.4,
  code="for i, chunk in enumerate(chunks):\n    store.upsert(id=str(uuid.uuid4()),\n                 vector=embed(chunk),\n                 metadata={'doc': doc_id, 'n': i})", lang="python")
S(4, 3, 'spot_the_flaw', "Review this search service config. What is the flaw?", [
  ("Query and index models differ", "Correct: vectors aren't comparable."),
  ("top_k should be 100", "Not the flaw."),
  ("Cosine is wrong for text", "Common and fine."),
  ("The index name is too long", "Irrelevant.")],
  k="model config flaw", d=0.35,
  code="index: docs_v2   # built with embed-model-2024 (1536 dims)\nquery_embedding_model: embed-model-2026   # 1536 dims\nmetric: cosine\ntop_k: 8", lang="yaml")
R(4, 4, "Order the steps to evaluate a vector search change.", [
  ("Build a labelled query set", "Ground truth first."),
  ("Measure baseline recall and ranking", "Know where you start."),
  ("Apply the change", "Model, chunking or parameters."),
  ("Compare quality, latency and cost", "Decide with evidence.")],
  k="eval order", d=0.4)
R(4, 5, "Order these representations by memory per vector, largest first.", [
  ("float32", "4 bytes per dimension."),
  ("float16", "2 bytes."),
  ("int8 scalar quantization", "1 byte."),
  ("Binary quantization", "1 bit.")],
  k="memory order", d=0.4)
M(4, 5, "Which belong in production readiness for a vector store? Select all that apply.", ok=[
  ("Backups or snapshots with tested restore", "Correct."),
  ("Monitoring of latency and recall", "Correct."),
  ("Access control per tenant", "Correct.")], bad=[
  ("Rebuilding indexes on every query", "Absurdly slow."),
  ("Single copy on a laptop", "No durability.")],
  k="vector readiness", d=0.35, s=100)
M(4, 4, "Which improve relevance of vector search? Select all that apply.", ok=[
  ("Hybrid keyword and vector search", "Correct."),
  ("A reranker on top candidates", "Correct."),
  ("Metadata filters on obvious constraints", "Correct.")], bad=[
  ("Random extra dimensions", "Noise."),
  ("Returning top 500 to users", "Overwhelms.")],
  k="relevance improvements", d=0.4, s=100)
M(4, 5, "How do you switch embedding models without downtime? Select all that apply.", ok=[
  ("Build a new index alongside the old", "Correct."),
  ("Backfill and evaluate before switching", "Correct."),
  ("Switch reads via an alias, then retire the old", "Correct.")], bad=[
  ("Overwrite vectors in place during traffic", "Mixed spaces mid-flight."),
  ("Switch the query model first", "Breaks results immediately.")],
  k="reembed migration", d=0.5, s=110)

L(5,
  know="Platform standardisation for vector search; managed versus self-hosted; residency; embedding model lifecycle; sensitivity of embeddings; cost at scale; evaluation standards.",
  do="Sets vector search platform strategy and standards and defends the trade-offs.",
  indep="Sets direction across product teams.",
  scope="Organisation-wide vector search capability.",
  oos="Building individual collections (L2-L4).",
  mistakes=["Every team picking a different store", "Treating embeddings as non-sensitive", "No model versioning", "Unbounded vector growth"],
  subs=[("Platform strategy", "Standard stores and hosting."),
        ("Model lifecycle", "Embedding model governance."),
        ("Security and privacy", "Sensitivity of embeddings."),
        ("Cost", "Cost at scale."),
        ("Standards", "Metadata, evaluation and tenancy.")])

J(5, 1, 'case_study', "Six teams use five different vector stores. Incidents and costs are rising. What direction do you set? Choose and justify.", [
  ("One or two supported options with criteria", "Correct: fewer platforms, clear exceptions."),
  ("Let teams keep choosing freely", "Sprawl continues."),
  ("Force one store immediately for all", "May not fit all needs; risky migration."),
  ("Ban vector search", "Blocks products.")],
  rubric=[("Consolidation reasoning", 2, "Ops, security and skills costs", "Partial", "None"),
          ("Fit criteria", 2, "Scale, latency, features for exceptions", "Partial", "None"),
          ("Migration", 1, "Phased with evaluation", "Brief", "None")],
  strong="I'd support pgvector for most needs and one managed vector service for large-scale cases, with criteria to choose. Teams migrate over time, proving quality with labelled queries.",
  weak="Pick one.", k="vector platform standard", d=0.55)
J(5, 1, 'tradeoff_scenario', "Data must stay in-country. Managed vector service or self-hosted? Choose and justify.", [
  ("Managed in-region if offered; else self-host", "Correct: residency first, then minimise ops."),
  ("Any managed service regardless of region", "Breaks residency."),
  ("Self-host always", "Adds ops without need."),
  ("Store vectors on staff laptops in-country", "No durability or control.")],
  rubric=[("Residency", 2, "Where vectors and metadata live", "Partial", "None"),
          ("Ops trade-off", 2, "Managed versus self-hosted burden", "Partial", "None"),
          ("Assurance", 1, "Contracts, audits", "Brief", "None")],
  strong="Residency is the hard constraint, so a managed service with an in-country region is best. If none exists, we self-host on infrastructure we control.",
  weak="Use the cloud.", k="residency hosting", d=0.55)
J(5, 2, 'case_study', "Embedding model upgrades happen yearly and each one forces re-embedding 400 million chunks. What governance do you set? Choose and justify.", [
  ("Versioned models; upgrade on gain", "Correct: controls cost and risk."),
  ("Upgrade whenever a new model appears", "Constant re-embedding cost."),
  ("Never upgrade", "Falls behind on quality."),
  ("Let each team upgrade independently", "Inconsistent shared indexes.")],
  rubric=[("Versioning", 2, "Model version in metadata; dual indexes", "Partial", "None"),
          ("Decision rule", 2, "Evaluation gain versus cost", "Partial", "None"),
          ("Execution", 1, "Backfill plan", "Brief", "None")],
  strong="Store the model version with each vector, and upgrade only when labelled evaluation shows a clear gain worth the re-embedding cost.",
  weak="Always upgrade.", k="model lifecycle", d=0.55)
J(5, 3, 'tradeoff_scenario', "Security says embeddings are 'just numbers' and need no protection. Do you agree? Choose and justify.", [
  ("No: treat them like their source data", "Correct: embeddings can leak information."),
  ("Yes; numbers can't reveal anything", "Inversion attacks exist."),
  ("Encrypt the model weights instead", "Different asset."),
  ("Delete source data and keep embeddings", "Still sensitive.")],
  rubric=[("Risk", 2, "Inversion and membership inference", "Partial", "None"),
          ("Controls", 2, "Same classification, access, retention", "Partial", "None"),
          ("Practicality", 1, "Erasure with source deletes", "Brief", "None")],
  strong="Embeddings can be partly inverted, so they inherit the source's classification, access control and retention. Erasure must remove them too.",
  weak="They're fine.", k="embedding sensitivity", d=0.6)
J(5, 4, 'case_study', "Vector storage costs grew 4x as collections hit 300 million vectors. What do you mandate? Choose and justify.", [
  ("Quantization, retention and tiering", "Correct: cut memory and stale data."),
  ("Buy more RAM every quarter", "Cost keeps climbing."),
  ("Delete half the vectors at random", "Hurts quality."),
  ("Stop indexing new content", "Blocks product.")],
  rubric=[("Cost drivers", 2, "Memory per vector and stale content", "Partial", "None"),
          ("Quality guard", 2, "Measures recall after changes", "Partial", "None"),
          ("Ownership", 1, "Budgets per team", "Brief", "None")],
  strong="Most cost is RAM, so quantize where recall allows, remove vectors for deleted or expired content, and tier cold collections. Budgets per team keep growth visible.",
  weak="Buy RAM.", k="vector cost", d=0.55)
S(5, 5, 'strategy_standards', "What metadata should be stored with every vector by standard?", [
  ("Source id, chunk id, model version", "Correct: enables updates, deletes and migrations."),
  ("Only the vector itself", "Can't update or migrate."),
  ("The full document text always", "Often redundant."),
  ("The engineer's name", "Not useful.")],
  k="metadata standard", d=0.35)
S(5, 5, 'strategy_standards', "What must happen before any change to chunking, model or index settings in production?", [
  ("Labelled-query evaluation", "Correct: evidence first."),
  ("A vote by the team", "Opinion."),
  ("Nothing; changes are cheap", "They affect quality."),
  ("A full re-embed regardless", "Wasteful.")],
  k="eval standard", d=0.35)
S(5, 3, 'strategy_standards', "Which tenant isolation rule should the platform enforce?", [
  ("Tenant scoping enforced server-side", "Correct: never left to callers."),
  ("Callers add filters if they remember", "Leaks."),
  ("Prompt the LLM to respect tenants", "Not a control."),
  ("Separate colours in the UI", "Cosmetic.")],
  k="tenant standard", d=0.35)
M(5, 4, "Which metrics belong in a vector platform review? Select all that apply.", ok=[
  ("Cost per million vectors", "Correct."),
  ("Recall on benchmark queries", "Correct."),
  ("p95 latency per collection", "Correct.")], bad=[
  ("Number of collections created", "Not an outcome."),
  ("Lines of ingestion code", "Irrelevant.")],
  k="vector metrics", d=0.4, s=110)
M(5, 3, "Which controls protect sensitive data in vector stores? Select all that apply.", ok=[
  ("Access control matching the source", "Correct."),
  ("Deletion when the source is deleted", "Correct."),
  ("Encryption at rest and in transit", "Correct.")], bad=[
  ("Public read access for speed", "Exposes data."),
  ("Keeping vectors forever", "Breaks retention.")],
  k="vector data controls", d=0.4, s=110)
