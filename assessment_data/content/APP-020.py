from dsl import L, S, M, R, J
SKILL = 'APP-020'  # REST API design

L(1,
  know="Resources and URIs; HTTP methods and their meaning; status code classes; JSON bodies; headers; statelessness; idempotency basics.",
  do="Reads and uses REST APIs correctly and recognises well-formed endpoints.",
  indep="Consumes APIs and builds simple endpoints with guidance.",
  scope="Simple CRUD APIs.",
  oos="Versioning, pagination, error formats, security design (L2+).",
  mistakes=["Verbs in URIs", "200 for errors", "GET that changes data", "Ignoring Content-Type"],
  subs=[("Resources and URIs", "Naming resources."),
        ("Methods", "GET, POST, PUT, PATCH, DELETE."),
        ("Status codes", "Classes and common codes."),
        ("Principles", "Statelessness and idempotency.")])

S(1, 1, 'recall', "Which URI follows REST resource naming best?", [
  ("GET /customers/42/orders", "Correct: nouns and hierarchy."),
  ("GET /getOrdersForCustomer?id=42", "Verb in the path."),
  ("POST /customers/42/fetchOrders", "Verb, and wrong method."),
  ("GET /api.php?action=orders&c=42", "RPC style.")],
  k="noun uri", d=0.25, s=35)
S(1, 1, 'recall', "Should collection names in URIs usually be plural?", [
  ("Yes, e.g. /orders and /orders/7", "Correct: a common convention."),
  ("No, plurals are forbidden by the HTTP specification", "HTTP says nothing about it."),
  ("Only for GET", "Naming doesn't change per method."),
  ("Only in XML APIs", "Unrelated to format.")],
  k="plural", d=0.2, s=35)
S(1, 2, 'recall', "Which method creates a new order in /orders where the server assigns the ID?", [
  ("POST", "Correct."),
  ("GET, sent with the order details in the query string", "GET must not create."),
  ("DELETE", "Removes."),
  ("HEAD", "Headers only.")],
  k="post create", d=0.2, s=35)
S(1, 2, 'recall', "Which method partially updates a resource, e.g. just the email?", [
  ("PATCH", "Correct."),
  ("PUT", "Replaces the whole resource."),
  ("POST to /customers/42/updateEmail", "RPC-style."),
  ("GET", "Read-only.")],
  k="patch", d=0.3, s=35)
S(1, 2, 'recall', "Which methods are defined as idempotent?", [
  ("GET, PUT and DELETE", "Correct: repeating has the same effect."),
  ("POST only", "POST isn't idempotent."),
  ("All methods, including POST", "POST and PATCH aren't guaranteed."),
  ("None", "Several are.")],
  k="idempotent methods", d=0.4, fact=True)
S(1, 3, 'recall', "A requested order doesn't exist. Which status?", [
  ("404 Not Found", "Correct."),
  ("200 OK with an empty body and an 'error' field set", "Hides the error from clients."),
  ("500", "Server fault, not missing resource."),
  ("301", "Redirect.")],
  k="404", d=0.2, s=35)
S(1, 3, 'recall', "A POST successfully created a resource. Which status fits best?", [
  ("201 Created with a Location header", "Correct."),
  ("200 OK", "Acceptable but less specific."),
  ("204, which also returns the created body", "204 has no body."),
  ("302", "Redirect.")],
  k="201", d=0.3)
S(1, 3, 'recall', "What do 5xx status codes mean?", [
  ("A server-side error", "Correct."),
  ("The client sent a request with invalid data in the body", "That's 4xx."),
  ("Success", "That's 2xx."),
  ("Redirect", "That's 3xx.")],
  k="5xx", d=0.2, s=35)
S(1, 4, 'recall', "What does 'stateless' mean in REST?", [
  ("Each request carries all it needs", "Correct: no server session required."),
  ("The server never stores any data in a database at all", "It stores resources."),
  ("Clients can't log in", "Tokens are sent per request."),
  ("Responses have no headers", "Unrelated.")],
  k="stateless", d=0.3, s=35)
S(1, 4, 'recall', "Which header tells the server the request body is JSON?", [
  ("Content-Type: application/json", "Correct."),
  ("Accept: application/json", "That's what the client wants back."),
  ("Authorization: JSON", "Not a format header."),
  ("Body-Format: json", "Not a standard header.")],
  k="content type", d=0.3, s=35)

L(2,
  know="Pagination, filtering and sorting; versioning; error formats (RFC 9457 problem details); validation; authentication with OAuth 2.0 bearer tokens; OpenAPI; caching headers.",
  do="Designs consistent REST APIs with pagination, errors, versioning and documentation.",
  indep="Designs team APIs independently.",
  scope="Service APIs used by a few clients.",
  oos="Diagnosing API problems (L3).",
  mistakes=["Unbounded list responses", "Inconsistent error bodies", "Breaking changes without versioning"],
  subs=[("Collections", "Pagination, filter, sort."),
        ("Errors", "Error format and codes."),
        ("Versioning", "Evolving APIs."),
        ("Security", "Auth basics."),
        ("Documentation", "OpenAPI.")])

S(2, 1, 'apply', "GET /orders can return 2 million rows. What do you add?", [
  ("Pagination with a limit and cursor", "Correct."),
  ("Nothing; clients should simply wait for the full download", "Times out and wastes resources."),
  ("A larger server", "Doesn't fix unbounded responses."),
  ("Gzip only", "Still unbounded.")],
  k="pagination", d=0.3, s=35)
S(2, 1, 'apply', "Why prefer cursor pagination over offset for a fast-changing feed?", [
  ("Offsets skip or repeat rows as data shifts", "Correct, and deep offsets are slow."),
  ("Cursors are required by the HTTP standard", "HTTP doesn't require them."),
  ("Offsets can't be used with JSON", "They can."),
  ("Cursors return more rows", "Not inherently.")],
  k="cursor vs offset", d=0.45)
S(2, 1, 'apply', "How should a client filter orders by status and sort by date?", [
  ("GET /orders?status=paid&sort=-created_at", "Correct: query parameters."),
  ("GET /orders/paid/sorted-by-date", "Mixes filters into the path."),
  ("POST /orders/search for every simple filter", "Overuses POST."),
  ("GET /orders with filters in the body", "GET bodies are poorly supported.")],
  k="filter sort params", d=0.35)
S(2, 2, 'apply', "A required field is missing in a POST body. Which response?", [
  ("400 with a field-level error body", "Correct (422 is also common)."),
  ("500, because the server couldn't process the request", "It's a client error."),
  ("200 with success=false", "Hides the error."),
  ("404", "The resource path exists.")],
  k="validation 400", d=0.3, s=35)
S(2, 2, 'apply', "Teams return errors in different shapes. What do you standardise on?", [
  ("Problem Details (RFC 9457) JSON", "Correct."),
  ("Plain-text messages that differ per endpoint for flexibility", "Hard for clients to parse."),
  ("HTML error pages", "Not for APIs."),
  ("Always 200", "Hides errors.")],
  k="problem details", d=0.4, fact=True)
S(2, 3, 'apply', "You must rename a field used by many clients. What do you do?", [
  ("Add the new field, deprecate the old, then version", "Correct."),
  ("Rename it immediately and tell clients to update their code", "Breaks clients."),
  ("Keep both forever silently", "Unclear contract."),
  ("Delete the endpoint", "Breaks clients.")],
  k="breaking change", d=0.4)
S(2, 3, 'apply', "Which is a common way to version a public REST API?", [
  ("/v1/ in the path", "Correct (headers are another option)."),
  ("A different domain name for every minor release", "Hard to manage."),
  ("Changing the HTTP method per version", "Not versioning."),
  ("No versioning", "Risky for public APIs.")],
  k="version path", d=0.25, s=35)
S(2, 4, 'apply', "How should a client send an OAuth 2.0 access token?", [
  ("Authorization: Bearer <token>", "Correct."),
  ("In the URL query string so it shows in server logs", "Leaks tokens."),
  ("In a cookie named token on every API", "Not the standard for APIs."),
  ("In the JSON body of GETs", "Non-standard.")],
  k="bearer", d=0.3, s=35)
S(2, 4, 'apply', "A valid token lacks permission for an action. Which status?", [
  ("403 Forbidden", "Correct."),
  ("401 Unauthorized", "Means missing or invalid authentication."),
  ("404, always, so users can't guess any resource exists", "Sometimes used, but not the default."),
  ("500", "Not a server error.")],
  k="403 vs 401", d=0.4)
S(2, 5, 'apply', "What does an OpenAPI document provide?", [
  ("A machine-readable API contract", "Correct: docs, mocks, client generation."),
  ("The running server code for the API", "It describes, not implements."),
  ("A database schema", "Different thing."),
  ("A load test", "Different thing.")],
  k="openapi", d=0.25, s=35)

L(3,
  know="Diagnosing chatty APIs; N+1 calls; retries and duplicates; idempotency keys; caching problems (ETag, Cache-Control); CORS; rate limiting; timeouts.",
  do="Diagnoses API performance, reliability and integration problems and fixes their causes.",
  indep="Troubleshoots APIs independently.",
  scope="Production APIs with many clients.",
  oos="API strategy (L4-L5).",
  mistakes=["Retrying non-idempotent POSTs blindly", "Caching personalised responses publicly", "Misreading CORS errors as server bugs"],
  subs=[("Performance", "Chatty and N+1 patterns."),
        ("Reliability", "Retries and idempotency."),
        ("Caching", "Headers and staleness."),
        ("Cross-origin and limits", "CORS and rate limits.")])

S(3, 2, 'analyse_debug', "Clients retry POST /payments on timeouts; customers are charged twice. Fix?", [
  ("Accept an Idempotency-Key header", "Correct: return the first result for repeats."),
  ("Tell clients never to retry any request under any circumstances", "Loses reliability."),
  ("Increase the timeout to ten minutes", "Still duplicates on retries."),
  ("Switch to GET", "GET must not change state.")],
  k="idempotency key", d=0.45)
S(3, 1, 'analyse_debug', "A page makes 1 call for 50 orders, then 50 calls for each order's customer. What is this, and a fix?", [
  ("N+1 calls; embed or batch customers", "Correct."),
  ("Normal REST behaviour that cannot be improved", "It can be improved."),
  ("A CORS issue", "Unrelated."),
  ("A versioning issue", "Unrelated.")],
  k="n plus one api", d=0.4)
S(3, 1, 'analyse_debug', "A mobile app needs 12 calls to render one screen on slow networks. What helps?", [
  ("An aggregated endpoint for the screen", "Correct, e.g. a BFF."),
  ("Add more fields to every resource so all screens get everything", "Bloats all clients."),
  ("Remove HTTPS", "Unsafe."),
  ("Smaller fonts", "Unrelated.")],
  k="chatty mobile", d=0.4)
S(3, 3, 'analyse_debug', "Users see other users' profile data after a CDN was added. What's likely?", [
  ("Personal responses cached as public", "Correct: use Cache-Control: private or no-store."),
  ("The database mixed up user IDs during the CDN rollout", "Unlikely cause."),
  ("JSON is too large for the CDN", "Not the cause."),
  ("CORS", "Unrelated.")],
  k="cache leak", d=0.5)
S(3, 3, 'analyse_debug', "Clients poll a large resource every minute though it rarely changes. What reduces load?", [
  ("ETag with If-None-Match, returning 304", "Correct: conditional requests."),
  ("Return 500 when nothing changed so clients back off", "Misuses errors."),
  ("Increase server size", "Wasteful."),
  ("Disable caching entirely", "More load.")],
  k="etag 304", d=0.45)
S(3, 4, 'analyse_debug', "A browser app gets a CORS error but curl works. What is the cause?", [
  ("Missing Access-Control-Allow-Origin", "Correct: browsers enforce CORS."),
  ("The API is down for browsers only", "curl works, so it's up."),
  ("JSON is invalid", "Different error."),
  ("Wrong HTTP version", "Unrelated.")],
  k="cors", d=0.35, s=35)
S(3, 4, 'analyse_debug', "A client gets 429 errors during batch jobs. What should it do?", [
  ("Back off, honouring Retry-After", "Correct."),
  ("Retry immediately in a tight loop until requests succeed", "Makes it worse."),
  ("Switch to POST", "Unrelated."),
  ("Ignore the errors", "Loses data.")],
  k="429", d=0.3, s=35)
S(3, 2, 'analyse_debug', "An upstream API hangs; your service's threads all block and it stops responding. What was missing?", [
  ("Timeouts and a circuit breaker", "Correct."),
  ("More logging on every request so the hang is easier to see later", "Doesn't prevent it."),
  ("Bigger JSON", "Unrelated."),
  ("Versioning", "Unrelated.")],
  k="timeouts", d=0.4)
S(3, 2, 'analyse_debug', "PUT /profile from two tabs: the second save silently overwrites the first. Fix?", [
  ("ETag with If-Match; 412 on mismatch", "Correct: optimistic concurrency."),
  ("Lock the user's account while any tab is open", "Heavy-handed."),
  ("Use GET instead", "GET can't update."),
  ("Accept it", "Loses edits.")],
  k="lost update", d=0.55)
S(3, 3, 'analyse_debug', "After a deploy, clients still get an old API response for an hour. What's likely?", [
  ("A long max-age kept responses cached", "Correct."),
  ("Clients ignore HTTP and keep data forever no matter what", "Caching follows headers."),
  ("The deploy failed", "Possible but caching fits the hour."),
  ("DNS is down", "Would fail, not serve old data.")],
  k="max age stale", d=0.4)

L(4,
  know="API style choice (REST, GraphQL, gRPC, events); API gateways; backward compatibility policies; design reviews; contract testing; long-running operations.",
  do="Designs API architecture for a domain and reviews others' API designs.",
  indep="Leads API design for a domain.",
  scope="APIs used across teams and partners.",
  oos="Enterprise API strategy (L5).",
  mistakes=["REST for everything", "No compatibility policy", "Synchronous calls for hour-long jobs"],
  subs=[("Style choice", "REST vs alternatives."),
        ("Compatibility", "Evolution policies."),
        ("Long-running work", "Async patterns."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "Internal service-to-service calls need very low latency and strict contracts. REST or gRPC?", [
  ("gRPC for internal calls", "Correct: binary, typed contracts; REST stays at the edge."),
  ("REST with JSON everywhere, because it's always the right choice", "Not always optimal."),
  ("SOAP", "Heavier."),
  ("Email", "Not an API.")],
  k="grpc internal", d=0.5)
S(4, 1, 'tradeoff_scenario', "Many front-ends need different shapes of the same data. REST or GraphQL?", [
  ("GraphQL can fit; weigh caching and cost", "Correct."),
  ("REST can never serve multiple front-ends well", "It can, with care."),
  ("Neither", "One fits."),
  ("FTP", "Not suitable.")],
  k="graphql fit", d=0.55)
S(4, 3, 'tradeoff_scenario', "A report generation takes 20 minutes. How should the API handle it?", [
  ("202 Accepted plus a status resource", "Correct: async operation."),
  ("Keep the HTTP connection open for twenty minutes", "Fragile."),
  ("Return 500", "Not an error."),
  ("Email the client", "Not an API pattern.")],
  k="long running", d=0.45)
S(4, 4, 'spot_the_flaw', "Review this API design. What is the main flaw?", [
  ("Verb URIs and GET deleting data", "Correct."),
  ("JSON can't be used in REST", "It's standard."),
  ("IDs should never be in paths", "They should."),
  ("Nothing", "Several violations.")],
  k="api design flaw", d=0.35,
  code="GET  /api/getUser?id=5\nPOST /api/updateUser\nGET  /api/deleteUser?id=5\nAll responses: 200 {\"ok\": false, \"err\": \"...\"} on failure", lang="http")
S(4, 4, 'spot_the_flaw', "Review this change note. What is the flaw?", [
  ("Breaking change without versioning", "Correct."),
  ("Changing types is always allowed in REST", "Not without breaking clients."),
  ("Prices should be strings", "Not the issue."),
  ("Nothing", "It breaks clients.")],
  k="change note flaw", d=0.4,
  code="v1 change (deployed today, no notice): 'price' now an object {amount, currency} instead of a number", lang="text")
R(4, 2, "Order the steps for retiring an old API version.", [
  ("Announce deprecation with a date", "Inform."),
  ("Add Deprecation/Sunset headers", "Signal in-band."),
  ("Track remaining callers", "Measure."),
  ("Remove after the sunset date", "Retire.")],
  k="sunset order", d=0.4, fact=True)
R(4, 4, "Order an API design review flow.", [
  ("Write the OpenAPI draft", "Contract first."),
  ("Review against guidelines", "Check."),
  ("Mock and test with consumers", "Validate."),
  ("Implement and contract-test", "Build.")],
  k="review order", d=0.4)
M(4, 2, "Which changes are usually backward compatible? Select all that apply.", ok=[
  ("Adding an optional field", "Correct."),
  ("Adding a new endpoint", "Correct.")], bad=[
  ("Removing a field", "Breaks clients."),
  ("Renaming a field", "Breaks clients."),
  ("Making an optional field required", "Breaks clients.")],
  k="compatible changes", d=0.4, s=100)
M(4, 1, "Which are good reasons to use events instead of synchronous APIs? Select all that apply.", ok=[
  ("Many consumers react to one change", "Correct."),
  ("Decoupling availability", "Correct.")], bad=[
  ("The caller needs an immediate answer", "Sync fits."),
  ("Simple reads", "Sync fits."),
  ("Strict request-response validation", "Sync fits.")],
  k="events fit", d=0.45, s=100)
M(4, 3, "What does an API gateway typically provide? Select all that apply.", ok=[
  ("Authentication", "Correct."),
  ("Rate limiting", "Correct."),
  ("Routing", "Correct.")], bad=[
  ("Business logic for every domain", "Belongs in services."),
  ("Database storage", "Not its role.")],
  k="gateway", d=0.35, s=100)

L(5,
  know="API strategy and governance; API-first; design guidelines; developer experience; monetisation and partners; catalogue.",
  do="Sets organisation API strategy and standards.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise API estate.",
  oos="Endpoint design (L1-L3).",
  mistakes=["Heavy approval boards", "No catalogue", "Ignoring developer experience"],
  subs=[("Strategy", "API-first."),
        ("Governance", "Guidelines and review."),
        ("Developer experience", "Portal and docs."),
        ("Standards", "Enterprise rules.")])

J(5, 1, 'case_study', "Teams build APIs inconsistently and partners complain. What do you do? Choose and justify.", [
  ("Guidelines, linting and a light review", "Correct."),
  ("A central board that approves every endpoint", "Bottleneck."),
  ("Nothing", "Complaints grow."),
  ("One team builds all APIs", "Doesn't scale.")],
  rubric=[("Guidelines", 2, "Clear, short rules", "Partial", "None"),
          ("Automation", 2, "Spec linting", "Partial", "None"),
          ("Review", 1, "For public APIs", "Brief", "None")],
  strong="Publish short guidelines, lint OpenAPI specs in CI, and review only public and partner APIs.",
  weak="Board approval.", k="api consistency", d=0.5)
J(5, 3, 'tradeoff_scenario', "Should you invest in a developer portal? Choose and justify.", [
  ("Yes: catalogue, docs, keys, sandbox", "Correct."),
  ("No; a shared folder of PDFs is enough", "Poor experience."),
  ("Only for internal", "Partners need it."),
  ("Later", "Delays adoption.")],
  rubric=[("Value", 2, "Faster integration", "Partial", "None"),
          ("Contents", 2, "Catalogue, docs, sandbox", "Partial", "None"),
          ("Measure", 1, "Time to first call", "Brief", "None")],
  strong="A portal with a catalogue, docs, self-service keys and a sandbox cuts partner onboarding; measure time to first successful call.",
  weak="PDFs are fine.", k="dev portal", d=0.45)
J(5, 1, 'case_study', "Should the company adopt API-first? Choose and justify.", [
  ("Yes, contract first for shared capabilities", "Correct."),
  ("No; build UIs first and add APIs later if asked", "Creates rework."),
  ("Only for mobile", "Too narrow."),
  ("Only for partners", "Too narrow.")],
  rubric=[("Rationale", 2, "Reuse, parallel work", "Partial", "None"),
          ("Scope", 2, "Where it applies", "Partial", "None"),
          ("Practice", 1, "Spec reviews", "Brief", "None")],
  strong="Design contracts first for shared capabilities so teams build in parallel and reuse APIs.",
  weak="UI first.", k="api first", d=0.5)
J(5, 2, 'tradeoff_scenario', "How do you govern API lifecycle across 300 APIs? Choose and justify.", [
  ("Catalogue with owners and lifecycle states", "Correct."),
  ("A spreadsheet updated by an architect each year", "Stale."),
  ("No tracking", "Unknown estate."),
  ("Freeze all APIs", "Blocks change.")],
  rubric=[("Visibility", 2, "Catalogue", "Partial", "None"),
          ("Ownership", 2, "Owners", "Partial", "None"),
          ("Lifecycle", 1, "Deprecation rules", "Brief", "None")],
  strong="A catalogue with owners, lifecycle states and deprecation rules, fed automatically from gateways.",
  weak="Spreadsheet.", k="api lifecycle", d=0.5)
J(5, 4, 'case_study', "What should the enterprise API security standard require? Choose and justify.", [
  ("OAuth 2.0, least privilege, gateway controls", "Correct."),
  ("API keys in URLs for simplicity", "Leaks."),
  ("No auth internally", "Lateral risk."),
  ("Custom crypto", "Risky.")],
  rubric=[("Authentication", 2, "Standard protocols", "Partial", "None"),
          ("Authorisation", 2, "Scopes, least privilege", "Partial", "None"),
          ("Monitoring", 1, "Logging, limits", "Brief", "None")],
  strong="Standard OAuth 2.0 with scoped tokens, least privilege, and gateway rate limiting and logging, including internal APIs.",
  weak="Keys in URLs.", k="api security standard", d=0.55)
S(5, 4, 'strategy_standards', "What should the standard say about error responses?", [
  ("One format, such as Problem Details", "Correct."),
  ("Each team chooses its own format to suit its own clients best", "Inconsistent."),
  ("Always 200", "Hides errors."),
  ("HTML pages", "Not for APIs.")],
  k="error standard", d=0.3)
S(5, 2, 'strategy_standards', "How long should deprecated public API versions usually stay available?", [
  ("A published period, e.g. 12 months", "Correct: predictable."),
  ("Until the next deploy, whenever that happens", "Unpredictable."),
  ("Forever", "Costly."),
  ("A day", "Too short.")],
  k="deprecation period", d=0.35)
S(5, 3, 'strategy_standards', "Which metric best shows API developer experience?", [
  ("Time to first successful call", "Correct."),
  ("Number of APIs published in the catalogue", "Output."),
  ("Lines of docs", "Volume."),
  ("Gateway CPU", "Infrastructure.")],
  k="dx metric", d=0.35)
M(5, 2, "Which belong in API design guidelines? Select all that apply.", ok=[
  ("Naming and URI rules", "Correct."),
  ("Error format", "Correct."),
  ("Versioning policy", "Correct.")], bad=[
  ("Programming language mandate", "Implementation detail."),
  ("Office hours", "Irrelevant.")],
  k="guideline contents", d=0.35, s=110)
M(5, 1, "Which show an API programme is working? Select all that apply.", ok=[
  ("API reuse across teams", "Correct."),
  ("Faster partner onboarding", "Correct.")], bad=[
  ("More APIs than last year", "Output."),
  ("Bigger gateway bill", "Cost."),
  ("Longer specs", "Volume.")],
  k="api programme success", d=0.4, s=110)
