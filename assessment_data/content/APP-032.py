from dsl import L, S, M, R, J
SKILL = 'APP-032'  # Enterprise integration patterns

L(1,
  know="Integration styles (file transfer, shared database, RPC, messaging); queues vs topics; synchronous vs asynchronous; message, channel, endpoint; basic patterns such as router and translator.",
  do="Recognises integration styles and basic messaging patterns in existing designs.",
  indep="Works on integrations with guidance.",
  scope="Point integrations between two systems.",
  oos="Reliability patterns, orchestration and architecture (L2+).",
  mistakes=["Using a shared database as an integration layer", "Confusing queues and topics", "Assuming messages arrive once and in order"],
  subs=[("Integration styles", "File, database, RPC, messaging."),
        ("Messaging basics", "Messages, channels, endpoints."),
        ("Queues and topics", "Point-to-point and publish-subscribe."),
        ("Basic patterns", "Router, translator, filter.")])

S(1, 1, 'recall', "Which integration style shares data by having two applications read and write the same tables?", [
  ("Shared database", "Correct: simple but tightly couples schemas."),
  ("Messaging, where systems exchange data through a broker", "Different style."),
  ("File transfer", "Uses files."),
  ("Remote procedure call", "Calls functions.")],
  k="shared database", d=0.2, s=35)
S(1, 1, 'recall', "What is the main benefit of asynchronous messaging over a direct synchronous call?", [
  ("Sender doesn't wait for the receiver", "Correct: decoupled in time."),
  ("Messages are always delivered faster than any direct HTTP call", "Not necessarily faster."),
  ("No network needed", "Still uses a network."),
  ("No data format needed", "Formats still matter.")],
  k="async benefit", d=0.3, s=35)
S(1, 2, 'recall', "In messaging, what is a channel?", [
  ("The path messages travel, e.g. a queue", "Correct."),
  ("The application that creates the message in the first place", "That's a sender."),
  ("A message's body", "That's content."),
  ("A database table", "Not a channel.")],
  k="channel", d=0.25, s=35)
S(1, 3, 'recall', "Three consumers read from one queue. Each message is processed by:", [
  ("One consumer", "Correct: point-to-point (competing consumers)."),
  ("All three consumers, each getting its own copy of the message", "That's a topic."),
  ("None", "It's processed."),
  ("Only the first consumer ever started", "Load is shared.")],
  k="queue one consumer", d=0.3, s=35)
S(1, 3, 'recall', "Billing, shipping and email all need the 'OrderPlaced' message. Which channel type?", [
  ("Publish-subscribe topic", "Correct: each subscriber gets a copy."),
  ("A single queue that all three services read from in turn", "Each message goes to one."),
  ("A shared spreadsheet", "Not messaging."),
  ("A direct call to each", "Tighter coupling.")],
  k="topic", d=0.25, s=35)
S(1, 4, 'recall', "Which pattern sends a message to different channels based on its content, e.g. country?", [
  ("Content-based router", "Correct."),
  ("Message translator", "Changes format."),
  ("Aggregator, which combines related messages into one", "Combines."),
  ("Dead letter channel", "Holds failed messages.")],
  k="content router", d=0.3, s=35)
S(1, 4, 'recall', "System A sends XML; system B expects JSON with different field names. Which pattern?", [
  ("Message translator", "Correct."),
  ("Content-based router that sends XML to B anyway", "Doesn't convert."),
  ("Splitter", "Breaks messages up."),
  ("Wire tap", "Copies for monitoring.")],
  k="translator", d=0.25, s=35)
S(1, 2, 'recall', "Which part of a message usually carries metadata such as correlation ID?", [
  ("Headers", "Correct."),
  ("The body, mixed in with the business fields of the payload", "Usually headers."),
  ("The broker's config file", "Not per message."),
  ("The queue name", "Not per message.")],
  k="headers", d=0.3, s=35)
S(1, 3, 'recall', "Messaging systems commonly guarantee 'at-least-once' delivery. What does this imply?", [
  ("Duplicates can occur", "Correct: consumers must handle repeats."),
  ("Each message is delivered exactly once with no exceptions", "That's exactly-once."),
  ("Some messages are lost on purpose", "That's at-most-once."),
  ("Messages arrive in order", "Not implied.")],
  k="at least once", d=0.4)
S(1, 4, 'recall', "Which pattern removes messages a consumer doesn't care about, e.g. test orders?", [
  ("Message filter", "Correct."),
  ("Aggregator", "Combines."),
  ("Content enricher, which adds missing data to the message", "Adds data."),
  ("Splitter", "Breaks up.")],
  k="filter", d=0.25, s=35)

L(2,
  know="Splitter, aggregator, enricher; correlation IDs; dead letter queues; retries with backoff; idempotent receiver; canonical data model; request-reply over messaging; iPaaS and ESB basics.",
  do="Builds reliable integrations using standard patterns and an integration platform.",
  indep="Builds team integrations independently.",
  scope="Integrations across several systems.",
  oos="Diagnosing integration failures (L3).",
  mistakes=["Infinite retries", "No correlation IDs", "Point-to-point mappings for every pair"],
  subs=[("Composition patterns", "Splitter, aggregator, enricher."),
        ("Error handling", "Retries and dead letters."),
        ("Correlation", "Tracking across systems."),
        ("Data models", "Canonical models."),
        ("Platforms", "iPaaS and brokers.")])

S(2, 1, 'apply', "An order message has 20 lines; each line must go to a warehouse system separately. Which pattern?", [
  ("Splitter", "Correct."),
  ("Aggregator, which merges all lines into one combined message", "Opposite."),
  ("Translator", "Changes format."),
  ("Filter", "Removes messages.")],
  k="splitter", d=0.25, s=35)
S(2, 1, 'apply', "Replies for each line arrive separately; you need one 'order complete' message. Which pattern?", [
  ("Aggregator with a completion rule", "Correct: e.g. all lines or timeout."),
  ("Splitter", "Opposite."),
  ("Wire tap that copies each reply to a log", "Monitoring only."),
  ("Router", "Doesn't combine.")],
  k="aggregator", d=0.35)
S(2, 1, 'apply', "Messages contain customer ID only; the receiver needs the customer's tier. Which pattern?", [
  ("Content enricher", "Correct: look up and add."),
  ("Content filter, which strips fields the receiver doesn't need", "Removes data."),
  ("Splitter", "Breaks up."),
  ("Dead letter", "For failures.")],
  k="enricher", d=0.3, s=35)
S(2, 2, 'apply', "A message fails processing five times due to bad data. What should happen?", [
  ("Move it to a dead letter queue", "Correct: alert and investigate."),
  ("Retry forever so that it eventually goes through", "Blocks and wastes resources."),
  ("Delete it silently", "Data loss."),
  ("Restart the broker", "Doesn't fix bad data.")],
  k="dlq", d=0.3, s=35)
S(2, 2, 'apply', "An API you call is briefly unavailable. Which retry policy is best?", [
  ("Exponential backoff with jitter, capped", "Correct."),
  ("Immediate retries in a tight loop until it answers", "Overloads it."),
  ("Never retry", "Fails on blips."),
  ("Retry once a day", "Too slow.")],
  k="backoff", d=0.3, s=35)
S(2, 2, 'apply', "Consumers may get the same message twice. What should the consumer be?", [
  ("An idempotent receiver", "Correct: track processed IDs."),
  ("Faster, so duplicates don't have time to arrive", "Speed doesn't prevent duplicates."),
  ("Stateless with no checks", "Duplicates applied twice."),
  ("Disabled", "Stops processing entirely.")],
  k="idempotent receiver", d=0.35)
S(2, 3, 'apply', "Support can't trace an order across five systems. What do you add?", [
  ("A correlation ID passed in every message", "Correct."),
  ("A separate log file per system with different formats", "Hard to join."),
  ("More queues", "Doesn't trace."),
  ("Bigger messages", "Doesn't trace.")],
  k="correlation id", d=0.3, s=35)
S(2, 4, 'apply', "Twelve systems each map directly to each other. What reduces mappings?", [
  ("A canonical data model", "Correct: each maps once."),
  ("More point-to-point mappings to cover new cases", "Grows quadratically."),
  ("A shared database", "Tight coupling."),
  ("Fewer fields", "Loses data.")],
  k="canonical model", d=0.4)
S(2, 3, 'apply', "In request-reply over queues, how does the requester match replies?", [
  ("Correlation ID plus reply-to channel", "Correct."),
  ("By the time of arrival, assuming replies come in order", "Unreliable."),
  ("By message size", "Unreliable."),
  ("It can't", "It can.")],
  k="request reply", d=0.4)
S(2, 5, 'apply', "Your team must connect SaaS apps with low code and monitoring. What fits?", [
  ("An iPaaS", "Correct: connectors, mapping, monitoring."),
  ("Custom scripts on a developer's laptop scheduled with cron", "Fragile."),
  ("Manual exports", "Not integration."),
  ("Email", "Not integration.")],
  k="ipaas", d=0.3, s=35)

L(3,
  know="Diagnosing duplicates, ordering problems, poison messages, lost messages; dual-write problems and the outbox pattern; consumer lag; schema evolution; back-pressure.",
  do="Diagnoses integration failures and fixes their causes.",
  indep="Troubleshoots integrations independently.",
  scope="Production integrations across many systems.",
  oos="Integration strategy (L4-L5).",
  mistakes=["Writing to DB and broker separately", "Assuming global ordering", "Ignoring consumer lag"],
  subs=[("Consistency", "Dual writes and outbox."),
        ("Ordering", "Sequence problems."),
        ("Failures", "Poison and lost messages."),
        ("Flow", "Lag and back-pressure.")])

S(3, 1, 'analyse_debug', "A service saves an order then publishes an event; sometimes the save succeeds but publish fails. Fix?", [
  ("Transactional outbox", "Correct: write the event in the same transaction, relay later."),
  ("Publish first, then save, and hope both always succeed", "Same problem reversed."),
  ("Retry publish forever in memory", "Lost on crash."),
  ("Remove events", "Loses integration.")],
  k="outbox", d=0.5)
S(3, 2, 'analyse_debug', "'OrderCancelled' is processed before 'OrderCreated' for the same order. Why?", [
  ("Ordering not kept per order", "Correct: partition by order ID."),
  ("Brokers always reverse the order of messages on purpose", "Brokers don't reverse order."),
  ("Cancelled is a bad name", "Unrelated."),
  ("Too few consumers", "Not the cause.")],
  k="ordering", d=0.45)
S(3, 3, 'analyse_debug', "One malformed message makes a consumer crash and restart repeatedly; the queue is stuck. What is it?", [
  ("A poison message; dead-letter it", "Correct."),
  ("A broker bug that requires reinstalling the messaging platform", "Unlikely."),
  ("Normal behaviour", "Not acceptable."),
  ("Network latency", "Not the cause.")],
  k="poison message", d=0.4)
S(3, 4, 'analyse_debug', "Consumer lag grows every day at peak and never recovers. What is likely?", [
  ("Consumers can't keep up", "Correct: scale or optimise."),
  ("The producer is sending messages that are too small to process", "Not the cause."),
  ("The broker deletes messages", "That loses, not lags."),
  ("Nothing; lag always fixes itself", "It's growing.")],
  k="consumer lag", d=0.4)
S(3, 3, 'analyse_debug', "Messages vanish when a consumer crashes mid-processing. What's likely?", [
  ("Acknowledged before processing finished", "Correct: ack after success."),
  ("The broker encrypts messages so they can't be read again", "Not the cause."),
  ("Queues have a maximum of ten messages", "Queues hold far more."),
  ("Wrong time zone", "Unrelated.")],
  k="early ack", d=0.45)
S(3, 4, 'analyse_debug', "A producer added a required field; old consumers fail to parse messages. What was missing?", [
  ("Compatible schema evolution", "Correct: schema registry rules."),
  ("Bigger message size limits on the broker", "Unrelated."),
  ("More consumers", "Still fail."),
  ("Encryption", "Unrelated.")],
  k="schema evolution", d=0.45)
S(3, 1, 'analyse_debug', "Inventory is decremented twice for some orders after a broker failover. Why?", [
  ("Redelivery hit a non-idempotent consumer", "Correct."),
  ("Customers ordered twice during the failover window", "Not the pattern."),
  ("The broker created new orders", "Brokers don't create business data."),
  ("A UI bug", "Unrelated.")],
  k="failover duplicates", d=0.45)
S(3, 2, 'analyse_debug', "Scaling a consumer from 1 to 10 instances broke per-customer ordering. Why?", [
  ("Parallel consumers lost per-key ordering", "Correct: route by key."),
  ("Ten instances is above the maximum allowed by any broker", "No such limit."),
  ("Customers changed", "Nothing about customers changed."),
  ("Messages got smaller", "Unrelated.")],
  k="scale ordering", d=0.5)
S(3, 4, 'analyse_debug', "A fast producer overwhelms a slow downstream API through an integration flow. What helps?", [
  ("Buffer and throttle consumers", "Correct: back-pressure."),
  ("Make the producer send even faster so the queue clears", "Worse."),
  ("Delete messages", "Data loss."),
  ("Disable monitoring", "Hides it.")],
  k="back pressure", d=0.4)
S(3, 1, 'analyse_debug', "Two services write to each other's databases directly to 'integrate'. Releases keep breaking. Why?", [
  ("Shared schemas couple both teams", "Correct: integrate via APIs or events."),
  ("Databases can't be written by more than one service at any time", "They can, but it couples."),
  ("Too many indexes", "Not the cause."),
  ("Wrong database vendor", "Not the cause.")],
  k="db coupling", d=0.4)

L(4,
  know="Orchestration vs choreography; sagas and compensation; event-driven architecture; CDC; integration platform selection; contract governance.",
  do="Designs integration architecture for a domain and reviews others' designs.",
  indep="Leads integration design for a domain.",
  scope="Cross-domain business processes.",
  oos="Enterprise integration strategy (L5).",
  mistakes=["Distributed transactions across services", "Choreography with no visibility", "ESB with all business logic"],
  subs=[("Process coordination", "Orchestration, choreography, sagas."),
        ("Data propagation", "CDC and events."),
        ("Platforms", "ESB, iPaaS, brokers."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "An order process spans payment, stock and shipping services. Two-phase commit or saga?", [
  ("Saga with compensations", "Correct."),
  ("Two-phase commit across all services and their databases", "Couples availability, rarely supported."),
  ("No coordination", "Inconsistent."),
  ("One shared database", "Couples teams.")],
  k="saga", d=0.5)
S(4, 1, 'tradeoff_scenario', "A 12-step process with many teams; visibility matters. Orchestration or choreography?", [
  ("Orchestration", "Correct: central view of state; choreography suits simple flows."),
  ("Choreography, since it is always simpler regardless of process size", "Hard to see state at scale."),
  ("Manual handoffs", "Slow."),
  ("Batch files", "Slow.")],
  k="orchestration", d=0.5)
S(4, 2, 'tradeoff_scenario', "A legacy app can't publish events, but others need its changes. What do you use?", [
  ("Change data capture", "Correct: stream DB changes into events."),
  ("Rewrite the legacy app before anything can integrate with it", "Slow, costly."),
  ("Nightly full exports", "Stale."),
  ("Direct DB reads by all", "Couples.")],
  k="cdc", d=0.45)
S(4, 4, 'spot_the_flaw', "Review this design. What is the main flaw?", [
  ("Business logic centralised in the ESB", "Correct: smart endpoints, dumb pipes."),
  ("ESBs can't route messages", "They can."),
  ("Too few systems", "Not the issue."),
  ("Nothing", "Creates a bottleneck.")],
  k="esb logic flaw", d=0.5,
  code="All pricing, discount and credit rules implemented in ESB flows; 40 apps call the ESB; one central team owns it", lang="text")
S(4, 4, 'spot_the_flaw', "Review this saga. What is missing?", [
  ("Compensation for earlier steps", "Correct."),
  ("Sagas must have exactly two steps", "Sagas can have any number of steps."),
  ("Payment should come last always", "Not the issue."),
  ("Nothing", "Leaves partial state.")],
  k="saga flaw", d=0.45,
  code="1. Reserve stock\n2. Charge card\n3. Book courier (fails)\n-> log error and stop", lang="text")
R(4, 1, "Order compensations when step 3 (book courier) fails after steps 1-2.", [
  ("Detect the failure", "Trigger."),
  ("Refund the card charge", "Undo step 2."),
  ("Release reserved stock", "Undo step 1."),
  ("Notify the customer", "Inform.")],
  k="compensation order", d=0.5)
R(4, 2, "Order these by coupling, loosest first.", [
  ("Events via a broker", "Loosest."),
  ("Async request via queue", "Loose."),
  ("Synchronous API call", "Tighter."),
  ("Shared database", "Tightest.")],
  k="coupling order", d=0.4)
M(4, 3, "Which factors matter in choosing an integration platform? Select all that apply.", ok=[
  ("Connector coverage", "Correct."),
  ("Monitoring and error handling", "Correct."),
  ("Team skills", "Correct.")], bad=[
  ("Logo colour", "Irrelevant."),
  ("Most expensive option", "Not a criterion.")],
  k="platform choice", d=0.35, s=100)
M(4, 2, "Which are risks of event-driven choreography? Select all that apply.", ok=[
  ("Hard to see end-to-end state", "Correct."),
  ("Hidden cyclic dependencies", "Correct.")], bad=[
  ("Too much coupling", "It reduces coupling."),
  ("No asynchrony", "It's async."),
  ("Requires 2PC", "It doesn't.")],
  k="choreography risks", d=0.5, s=100)
M(4, 1, "Which make sagas reliable? Select all that apply.", ok=[
  ("Idempotent steps", "Correct."),
  ("Persisted saga state", "Correct."),
  ("Defined compensations", "Correct.")], bad=[
  ("Global locks across services", "Defeats the pattern."),
  ("In-memory state only", "Lost on crash.")],
  k="saga reliability", d=0.45, s=100)

L(5,
  know="Integration strategy; event backbone; platform consolidation; governance of contracts; build vs buy; operating model.",
  do="Sets enterprise integration strategy.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise integration landscape.",
  oos="Building flows (L1-L3).",
  mistakes=["Too many overlapping tools", "No ownership of events", "Integration team bottleneck"],
  subs=[("Strategy", "Target integration landscape."),
        ("Platforms", "Consolidation."),
        ("Governance", "Contracts and ownership."),
        ("Operating model", "Who builds what.")])

J(5, 2, 'case_study', "The company runs three ESBs, two iPaaS tools and custom scripts. What do you do? Choose and justify.", [
  ("Target platforms with a retirement roadmap", "Correct."),
  ("Keep everything and add a sixth tool to unify the others", "More complexity."),
  ("Rip and replace in one quarter", "High risk."),
  ("Ignore", "Cost grows.")],
  rubric=[("Target state", 2, "Clear platform roles", "Partial", "None"),
          ("Roadmap", 2, "Phased migration", "Partial", "None"),
          ("Value", 1, "Costs and risks", "Brief", "None")],
  strong="Pick target platforms by use case, migrate in phases by risk, and retire the rest to cut licence and skills cost.",
  weak="Add another tool.", k="platform consolidation", d=0.55)
J(5, 1, 'tradeoff_scenario', "Should the company build an enterprise event backbone? Choose and justify.", [
  ("Yes, for key business events with owners", "Correct."),
  ("Yes, and require every system to publish every table change", "Noise."),
  ("No; point-to-point APIs are always enough", "Limits reuse."),
  ("Later", "Delays value.")],
  rubric=[("Scope", 2, "Key business events", "Partial", "None"),
          ("Ownership", 2, "Event owners", "Partial", "None"),
          ("Governance", 1, "Schemas, catalogue", "Brief", "None")],
  strong="Publish key business events with owners and registered schemas, not every row change.",
  weak="Publish everything.", k="event backbone", d=0.55)
J(5, 4, 'case_study', "A central integration team is a bottleneck. What model do you set? Choose and justify.", [
  ("Platform team plus domain builders", "Correct."),
  ("Grow the central team until it can build everything", "Still a bottleneck."),
  ("Everyone builds anything, any tool", "Chaos."),
  ("Outsource all", "Loses knowledge.")],
  rubric=[("Model", 2, "Platform plus federated build", "Partial", "None"),
          ("Guardrails", 2, "Standards, templates", "Partial", "None"),
          ("Support", 1, "Enablement", "Brief", "None")],
  strong="A platform team runs tools and standards; domain teams build their own integrations with templates.",
  weak="Bigger central team.", k="integration operating model", d=0.5)
J(5, 3, 'tradeoff_scenario', "Who owns an event's schema? Choose and justify.", [
  ("The producing domain", "Correct."),
  ("Every consumer, who can change it to fit their needs", "Chaos."),
  ("The broker vendor", "Not their data."),
  ("No one", "Drift.")],
  rubric=[("Ownership", 2, "Producer owns", "Partial", "None"),
          ("Compatibility", 2, "Evolution rules", "Partial", "None"),
          ("Consumer voice", 1, "Feedback process", "Brief", "None")],
  strong="The producing domain owns the schema, follows compatibility rules, and consults consumers on changes.",
  weak="Consumers own.", k="event ownership", d=0.5)
J(5, 1, 'case_study', "Build custom integrations or buy iPaaS for SaaS-heavy landscape? Choose and justify.", [
  ("Buy for SaaS; build where differentiating", "Correct."),
  ("Build everything in-house to avoid any vendor dependence", "Slow, costly."),
  ("Buy everything", "May not fit core."),
  ("Neither", "No integration.")],
  rubric=[("Fit", 2, "By use case", "Partial", "None"),
          ("Cost", 2, "Total cost", "Partial", "None"),
          ("Risk", 1, "Lock-in", "Brief", "None")],
  strong="Use iPaaS for SaaS connectors and build custom where integration is a differentiator.",
  weak="Build all.", k="build vs buy", d=0.5)
S(5, 3, 'strategy_standards', "What should the standard require for every published event?", [
  ("Registered schema and owner", "Correct."),
  ("A free-text description in an email sent to all developers", "Not enforceable."),
  ("Nothing", "Drift."),
  ("XML only", "Arbitrary.")],
  k="event standard", d=0.35)
S(5, 2, 'strategy_standards', "When should a new integration tool be allowed?", [
  ("When target platforms can't meet the need", "Correct."),
  ("Whenever a team prefers a different tool for any reason", "Sprawl."),
  ("Never", "Too rigid."),
  ("Randomly", "No rule.")],
  k="new tool rule", d=0.35)
S(5, 4, 'strategy_standards', "Which metric best shows integration health?", [
  ("Failed messages and time to recover", "Correct."),
  ("Number of integration flows built this year", "Output."),
  ("Licence count", "Input."),
  ("Lines of mapping code", "Volume.")],
  k="integration metric", d=0.35)
M(5, 2, "Which are costs of integration tool sprawl? Select all that apply.", ok=[
  ("Duplicate licences", "Correct."),
  ("Fragmented skills", "Correct."),
  ("Inconsistent monitoring", "Correct.")], bad=[
  ("Faster delivery", "Usually slower."),
  ("Lower risk", "Usually higher.")],
  k="sprawl costs", d=0.35, s=110)
M(5, 1, "Which belong in an integration target architecture? Select all that apply.", ok=[
  ("Event backbone", "Correct."),
  ("API gateway", "Correct.")], bad=[
  ("Shared database for all apps", "Couples."),
  ("Manual file emails", "Fragile."),
  ("Unowned scripts", "Unmanaged.")],
  k="target architecture", d=0.4, s=110)
