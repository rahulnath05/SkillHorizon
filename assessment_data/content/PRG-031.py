from dsl import L, S, M, R, J
SKILL = 'PRG-031'  # C#

L(1,
  know="Value vs reference types; built-in types; classes and properties; methods; control flow; strings and interpolation; List<T> and arrays; namespaces; dotnet CLI basics.",
  do="Writes and reads simple C# classes and console programs.",
  indep="Writes simple programs with guidance.",
  scope="Small programs and classes.",
  oos="LINQ, async, generics design, DI (L2+).",
  mistakes=["Confusing struct and class copy behaviour", "Public fields instead of properties", "String concatenation in loops"],
  subs=[("Types", "Value and reference types."),
        ("Classes and properties", "OOP basics."),
        ("Strings", "Interpolation and immutability."),
        ("Collections", "Arrays and List<T>."),
        ("Toolchain", "dotnet CLI.")])

S(1, 1, 'recall', "Which is a value type in C#?", [
  ("int", "Correct (structs are value types)."),
  ("string", "A reference type, though immutable."),
  ("List<int>", "A class."),
  ("object, the base of every type in .NET", "A reference type.")],
  k="value type", d=0.25, s=35)
S(1, 1, 'recall', "Assigning one struct variable to another does what?", [
  ("Copies the value", "Correct: separate copies."),
  ("Shares one object between both variables like a class", "That's reference types."),
  ("Throws an error", "Valid."),
  ("Creates a pointer", "Not by default.")],
  k="struct copy", d=0.35, s=35)
S(1, 2, 'recall', "Which declares an auto-implemented property?", [
  ("public string Name { get; set; }", "Correct."),
  ("public string Name;", "A public field."),
  ("property string Name = get set;", "Not C#."),
  ("public string Name() { get; }", "Method syntax.")],
  k="auto property", d=0.25, s=35)
S(1, 2, 'recall', "What does the 'new' keyword do with a class?", [
  ("Creates an instance", "Correct."),
  ("Declares a brand-new class type at runtime", "Classes are declared at compile time."),
  ("Deletes the old object", "new never deletes anything."),
  ("Imports a namespace", "That's using.")],
  k="new instance", d=0.2, s=35)
S(1, 3, 'recall', "Which produces 'Total: 50' when total is 50?", [
  ("$\"Total: {total}\"", "Correct: string interpolation."),
  ("\"Total: {total}\"", "No $ prefix."),
  ("'Total: ' + total, using single quotes for strings", "Single quotes are for chars."),
  ("Total + total", "Undefined identifier.")],
  k="interpolation", d=0.25, s=35)
S(1, 3, 'recall', "Building a long string in a loop of 10,000 iterations. What's efficient?", [
  ("StringBuilder", "Correct."),
  ("+= on a string in each iteration of the loop", "Creates many strings."),
  ("String.Concat once per character", "Same problem."),
  ("char[] resized manually", "Awkward.")],
  k="stringbuilder", d=0.3, s=35)
S(1, 4, 'recall', "Which creates a growable list of integers?", [
  ("var nums = new List<int>();", "Correct."),
  ("int[] nums = new int[];", "Arrays need a size."),
  ("List nums = int[];", "Invalid."),
  ("ArrayList<int> nums;", "Not generic in .NET.")],
  k="list t", d=0.25, s=35)
S(1, 4, 'recall', "What does nums.Count return for a List<int>?", [
  ("Number of elements", "Correct."),
  ("The capacity of the underlying array", "That's Capacity."),
  ("The last index", "That's Count - 1."),
  ("The sum", "Count doesn't add values.")],
  k="count", d=0.25, s=35)
S(1, 5, 'recall', "Which command creates a new console project?", [
  ("dotnet new console", "Correct."),
  ("dotnet create app --console-mode", "Not a command."),
  ("csc new", "Not a project command."),
  ("nuget new console", "Package manager.")],
  k="dotnet new", d=0.2, s=35)
S(1, 1, 'recall', "With nullable reference types enabled, what does string? mean?", [
  ("The string may be null", "Correct."),
  ("The string is optional in method calls and can be omitted", "That's default parameters."),
  ("A char", "char is a separate type."),
  ("Immutable string", "Strings are already immutable.")],
  k="nullable ref", d=0.3, s=35)

L(2,
  know="LINQ; async/await and Task; exceptions and using/IDisposable; interfaces and generics; records; pattern matching; dependency injection in ASP.NET Core; NuGet; xUnit.",
  do="Builds structured C# applications with LINQ, async I/O, DI and tests.",
  indep="Builds features independently.",
  scope="Services and libraries.",
  oos="Diagnosing async, memory and performance issues (L3).",
  mistakes=["async void", "Blocking on .Result", "Not disposing resources"],
  subs=[("LINQ", "Querying collections."),
        ("Async", "Task and await."),
        ("Resources", "IDisposable and using."),
        ("Types", "Records, generics, patterns."),
        ("DI and testing", "ASP.NET Core DI and xUnit.")])

S(2, 1, 'apply', "Which LINQ gets names of customers in Pune, sorted?", [
  ("customers.Where(c => c.City == \"Pune\").OrderBy(c => c.Name).Select(c => c.Name)", "Correct."),
  ("customers.Select(c => c.Name).Where(c => c.City == \"Pune\")", "City is gone after Select."),
  ("customers.Filter(\"Pune\").Sort()", "Not LINQ."),
  ("from c in customers select c where Pune", "Invalid query syntax.")],
  k="linq where", d=0.3)
S(2, 1, 'apply', "When does a LINQ query over IEnumerable execute?", [
  ("When enumerated", "Correct: deferred execution."),
  ("Immediately when the query expression is written", "It's deferred."),
  ("At compile time", "LINQ runs at runtime."),
  ("Never", "It runs on enumeration.")],
  k="deferred", d=0.4, s=35)
S(2, 2, 'apply', "Which signature suits an async method returning an order?", [
  ("async Task<Order> GetOrderAsync()", "Correct."),
  ("async void GetOrderAsync(), so callers don't need to await", "async void can't be awaited."),
  ("Task GetOrder() returning Order", "Type mismatch."),
  ("async Order GetOrder()", "Invalid return type.")],
  k="async task", d=0.3, s=35)
S(2, 2, 'apply', "Three independent async calls should run concurrently. What do you use?", [
  ("await Task.WhenAll(a, b, c)", "Correct."),
  ("await each one in sequence on separate lines", "Sequential."),
  ("Task.WaitAny", "Waits for one."),
  ("Thread.Sleep", "Blocks.")],
  k="whenall", d=0.3, s=35)
S(2, 3, 'apply', "Which guarantees a FileStream is disposed?", [
  ("using var fs = File.OpenRead(path);", "Correct."),
  ("Setting fs = null when done with the stream", "Doesn't dispose."),
  ("GC.Collect()", "Not deterministic."),
  ("A finalizer you write", "Not deterministic.")],
  k="using", d=0.3, s=35)
S(2, 4, 'apply', "Which declares an immutable data type with value equality concisely?", [
  ("public record Money(decimal Amount, string Currency);", "Correct."),
  ("public class Money { public decimal Amount; }", "Mutable, reference equality."),
  ("public struct Money;", "No members."),
  ("public enum Money", "Not data.")],
  k="record", d=0.3, s=35)
S(2, 4, 'apply', "Which pattern-matching expression returns 'big' for orders over 1000?", [
  ("order switch { { Total: > 1000 } => \"big\", _ => \"small\" }", "Correct: property pattern."),
  ("switch (order.Total > 1000) case true: \"big\"", "Invalid syntax."),
  ("order is big", "Not a type."),
  ("order.Total ?? \"big\"", "Null-coalescing.")],
  k="pattern match", d=0.45)
S(2, 5, 'apply', "In ASP.NET Core, how should a controller get an IOrderService?", [
  ("Constructor injection", "Correct: register it in Program.cs."),
  ("new OrderService() inside each action method", "Tight coupling."),
  ("A static global", "Hidden dependency."),
  ("Service locator in every method", "Anti-pattern.")],
  k="di ctor", d=0.3, s=35)
S(2, 5, 'apply', "Which lifetime creates one instance per HTTP request?", [
  ("Scoped", "Correct."),
  ("Singleton", "One for the app."),
  ("Transient", "New each time it's requested."),
  ("Static, configured with AddStatic in Program.cs", "No such lifetime.")],
  k="scoped", d=0.35, s=35)
S(2, 5, 'apply', "In xUnit, which attribute marks a test?", [
  ("[Fact]", "Correct ([Theory] for parameterised)."),
  ("[Test]", "NUnit."),
  ("[TestMethod]", "MSTest."),
  ("[UnitTest], from the Xunit namespace", "Not xUnit.")],
  k="xunit fact", d=0.3, s=35)

L(3,
  know="Async deadlocks; async void crashes; HttpClient misuse; multiple enumeration; boxing; GC and memory (LOH); thread safety; captive dependencies in DI; profiling tools.",
  do="Diagnoses async, memory, DI and performance issues and fixes causes.",
  indep="Debugs complex C# independently.",
  scope="Production services.",
  oos="Architecture and standards (L4-L5).",
  mistakes=["Blocking on async code", "new HttpClient per request", "Scoped services injected into singletons"],
  subs=[("Async issues", "Deadlocks and async void."),
        ("Resources", "HttpClient and disposal."),
        ("DI lifetimes", "Captive dependencies."),
        ("Performance", "Enumeration, allocation, GC.")])

S(3, 1, 'analyse_debug', "A legacy ASP.NET app hangs when calling GetDataAsync().Result. Why?", [
  ("Sync-over-async deadlock", "Correct: await all the way."),
  ("Result is an invalid property on Task objects", "It exists."),
  ("The method is too slow", "It never returns."),
  ("Missing using", "Unrelated.")],
  k="result deadlock", d=0.5)
S(3, 1, 'analyse_debug', "An exception in an async void event handler crashes the process. Why?", [
  ("async void exceptions can't be caught by callers", "Correct."),
  ("async methods never throw exceptions at all", "They do."),
  ("Event handlers can't be async", "They can, as async void."),
  ("GC killed it", "GC doesn't terminate processes.")],
  k="async void crash", d=0.5)
S(3, 2, 'analyse_debug', "Under load, a service creating new HttpClient() per call gets socket errors. Fix?", [
  ("Use IHttpClientFactory or a shared client", "Correct."),
  ("Create even more HttpClient instances to spread the load", "Worse."),
  ("Disable HTTPS", "Unsafe."),
  ("Restart nightly", "Masks it.")],
  k="httpclient", d=0.45)
S(3, 3, 'analyse_debug', "A singleton service holds a scoped DbContext and sees stale data and threading errors. Why?", [
  ("A captive scoped dependency", "Correct: scope validation catches this."),
  ("DbContext must always be registered as a singleton", "Opposite."),
  ("Singletons can't have constructors", "They can."),
  ("Network issue", "Not the cause.")],
  k="captive dependency", d=0.55)
S(3, 4, 'analyse_debug', "A method enumerates an IEnumerable from a database query twice and runs two queries. Why?", [
  ("Deferred execution re-runs it", "Correct: materialise with ToList once."),
  ("The database duplicates every query automatically", "Databases run what they're sent."),
  ("LINQ caches nothing ever", "True, but the cause is re-enumeration."),
  ("A logging bug", "Logging doesn't issue queries.")],
  k="multiple enumeration", d=0.45)
S(3, 4, 'analyse_debug', "A hot loop stores ints in an ArrayList and allocates heavily. Why?", [
  ("Boxing each int", "Correct: use List<int>."),
  ("ints are always heap objects in .NET", "They're value types."),
  ("ArrayList is generic", "It isn't."),
  ("The loop is too short", "Loop length isn't the cause.")],
  k="boxing", d=0.45, s=35)
S(3, 4, 'analyse_debug', "Memory spikes when processing many 200 KB byte arrays. What's relevant?", [
  ("Large Object Heap; pool buffers", "Correct: e.g. ArrayPool<byte>."),
  ("Byte arrays are stored on the stack, so the stack overflows", "They're on the heap."),
  ("Strings are immutable", "Unrelated."),
  ("Disable GC", "Not possible.")],
  k="loh", d=0.55, fact=True)
S(3, 3, 'analyse_debug', "A Dictionary shared across threads throws odd exceptions. Fix?", [
  ("Use ConcurrentDictionary or locking", "Correct."),
  ("Make the dictionary static so all threads see the same copy", "Still unsafe."),
  ("Use readonly", "Only the reference."),
  ("Catch and ignore", "Corrupts state.")],
  k="thread safety", d=0.35)
S(3, 2, 'analyse_debug', "File handles leak in a long-running service. What's likely missing?", [
  ("Disposing streams", "Correct: using statements."),
  ("A larger file system cache configured in the OS", "Not the cause."),
  ("More threads", "Worse."),
  ("Nullable types", "Unrelated.")],
  k="handle leak", d=0.35, s=35)
S(3, 1, 'analyse_debug', "Which tool traces CPU and allocations in a running .NET process?", [
  ("dotnet-trace / dotnet-counters", "Correct."),
  ("dotnet new, run with the profile template", "Creates projects."),
  ("NuGet", "Packages."),
  ("csc", "Compiler.")],
  k="dotnet trace", d=0.4, s=35)

L(4,
  know="Clean architecture; minimal APIs vs controllers; configuration and options pattern; resilience (Polly); testing strategy; performance (Span<T>, pooling); .NET LTS upgrades.",
  do="Designs .NET service architecture and reviews others' code.",
  indep="Leads C# development for a team.",
  scope="Services and shared libraries.",
  oos="Organisation strategy (L5).",
  mistakes=["Over-layered architectures", "Hard-coded config", "No resilience policies"],
  subs=[("Architecture", "Layering and APIs."),
        ("Configuration", "Options pattern."),
        ("Resilience", "Retries and circuit breakers."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "A small internal service with five endpoints. Minimal APIs or controllers?", [
  ("Minimal APIs", "Correct: less ceremony for small services."),
  ("Controllers with a full repository and unit-of-work layer for each endpoint", "Over-engineered."),
  ("Web Forms", "Legacy."),
  ("WCF", "Legacy for this.")],
  k="minimal api", d=0.4)
S(4, 2, 'tradeoff_scenario', "Settings are read with Configuration[\"X\"] strings everywhere. What do you introduce?", [
  ("Options pattern with typed classes", "Correct: validated at startup."),
  ("More string keys, documented in a shared spreadsheet", "Still fragile."),
  ("Hard-coded constants", "Inflexible."),
  ("Environment checks in code", "Messy.")],
  k="options pattern", d=0.4)
S(4, 3, 'tradeoff_scenario', "Calls to a flaky partner API fail intermittently. What do you add?", [
  ("Retry with backoff and a circuit breaker", "Correct: e.g. Polly / resilience handlers."),
  ("Infinite retries with no delay until the partner responds", "Overloads them."),
  ("Nothing", "Fails users."),
  ("Catch and ignore", "Hides failures.")],
  k="resilience", d=0.4)
S(4, 4, 'spot_the_flaw', "Review this code. What is the main flaw?", [
  ("Blocking on async with .Result", "Correct."),
  ("GetAsync can't be used with HttpClient", "It can."),
  ("Controllers can't return strings", "They can."),
  ("Nothing", "Risks deadlock and thread starvation.")],
  k="result flaw", d=0.4,
  code="public string Get() {\n  var resp = _client.GetAsync(url).Result;\n  return resp.Content.ReadAsStringAsync().Result;\n}", lang="csharp")
S(4, 4, 'spot_the_flaw', "Review this DI registration. What is the flaw?", [
  ("Singleton depends on scoped DbContext", "Correct: captive dependency."),
  ("AddScoped can't be used for DbContext", "It's typical."),
  ("Services can't be singletons", "They can."),
  ("Nothing", "Captive dependency.")],
  k="di flaw", d=0.5,
  code="services.AddDbContext<ShopDb>();          // scoped\nservices.AddSingleton<PriceCache>();       // PriceCache(ShopDb db)", lang="csharp")
R(4, 1, "Order these from outer to inner in clean architecture.", [
  ("Web/API layer", "Outermost."),
  ("Application layer", "Use cases."),
  ("Domain layer", "Core rules."),
  ("Domain entities with no dependencies", "Innermost.")],
  k="clean arch order", d=0.45)
R(4, 3, "Order a resilience pipeline for an outbound call.", [
  ("Timeout per attempt", "Bound each call."),
  ("Retry with backoff", "Handle blips."),
  ("Circuit breaker", "Stop hammering."),
  ("Fallback", "Degrade gracefully.")],
  k="resilience order", d=0.55)
M(4, 3, "Which reduce allocations in hot paths? Select all that apply.", ok=[
  ("Span<T>", "Correct."),
  ("ArrayPool", "Correct."),
  ("Avoiding boxing", "Correct.")], bad=[
  ("String concatenation in loops", "Allocates."),
  ("LINQ in tight loops everywhere", "Allocates.")],
  k="allocations", d=0.45, s=100)
M(4, 2, "Which belong in typed options validation? Select all that apply.", ok=[
  ("Data annotations", "Correct."),
  ("ValidateOnStart", "Correct.")], bad=[
  ("Reading strings at call sites", "Unvalidated."),
  ("Hard-coded secrets", "Unsafe."),
  ("Ignoring missing values", "Fails late.")],
  k="options validation", d=0.45, s=100)
M(4, 1, "Which are good .NET test practices? Select all that apply.", ok=[
  ("WebApplicationFactory integration tests", "Correct."),
  ("Mocking external services", "Correct.")], bad=[
  ("Tests calling production", "Unsafe."),
  ("Shared static state", "Flaky."),
  ("No CI runs", "Late feedback.")],
  k="dotnet tests", d=0.4, s=100)

L(5,
  know=".NET version strategy; .NET Framework migration; platform templates; NuGet governance; cloud hosting choices; skills.",
  do="Sets organisation .NET strategy and standards.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise .NET estate.",
  oos="Writing code (L1-L3).",
  mistakes=["Staying on .NET Framework without a plan", "Unsupported versions", "Package sprawl"],
  subs=[("Version strategy", "LTS policy."),
        ("Migration", ".NET Framework to modern .NET."),
        ("Governance", "Packages and templates."),
        ("Standards", "Rules.")])

J(5, 2, 'case_study', "Many apps still run on .NET Framework 4.x. What do you plan? Choose and justify.", [
  ("Prioritised migration to modern .NET", "Correct."),
  ("Rewrite all of them in another language in one programme", "Costly."),
  ("Leave them indefinitely", "Limits hosting and features."),
  ("Migrate in one weekend", "Risky.")],
  rubric=[("Prioritisation", 2, "By value and risk", "Partial", "None"),
          ("Tooling", 2, "Upgrade assistant, tests", "Partial", "None"),
          ("Exceptions", 1, "Some stay with a plan", "Brief", "None")],
  strong="Migrate high-value, actively changed apps first using upgrade tools and tests; keep stable ones with a plan.",
  weak="Leave them.", k="framework migration", d=0.55)
J(5, 1, 'tradeoff_scenario', "LTS only, or also STS .NET releases? Choose and justify.", [
  ("LTS by default; STS when justified", "Correct."),
  ("Always the newest release the day it ships, in all apps", "Upgrade churn."),
  ("Never upgrade", "Falls out of support."),
  ("Any", "Unmanaged.")],
  rubric=[("Policy", 2, "LTS default", "Partial", "None"),
          ("Exceptions", 2, "When STS fits", "Partial", "None"),
          ("Support", 1, "End-of-support tracking", "Brief", "None")],
  strong="Default to LTS, allow STS where a feature justifies faster upgrades, and track end-of-support dates.",
  weak="Newest always.", k="lts policy", d=0.5, fact=True)
J(5, 3, 'case_study', "Teams pull unvetted NuGet packages. What do you set? Choose and justify.", [
  ("Feed proxy, scanning, lock files", "Correct."),
  ("Ban all external packages and write everything in-house", "Unworkable."),
  ("Trust all", "Risk."),
  ("Annual audit", "Slow.")],
  rubric=[("Controls", 2, "Proxy, scanning", "Partial", "None"),
          ("Reproducibility", 2, "Lock files", "Partial", "None"),
          ("Enablement", 1, "Fast approvals", "Brief", "None")],
  strong="Route NuGet through a proxy feed with vulnerability scanning, enable lock files, and keep approvals fast.",
  weak="Trust all.", k="nuget governance", d=0.5)
J(5, 3, 'tradeoff_scenario', "Should you provide a standard .NET service template? Choose and justify.", [
  ("Yes: logging, health, resilience built in", "Correct."),
  ("No; teams should assemble their own from blog posts", "Inconsistent."),
  ("Only docs", "Less adoption."),
  ("Mandate unsupported", "Resistance.")],
  rubric=[("Contents", 2, "Defaults", "Partial", "None"),
          ("Maintenance", 2, "Owner", "Partial", "None"),
          ("Adoption", 1, "dotnet new template", "Brief", "None")],
  strong="Ship a maintained dotnet new template with logging, health checks, resilience and CI.",
  weak="Teams decide.", k="dotnet template", d=0.45)
J(5, 4, 'case_study', "What C# coding standards do you set? Choose and justify.", [
  ("editorconfig, analyzers, nullable on", "Correct."),
  ("A long Word document reviewed by hand", "Slow."),
  ("None", "Inconsistent."),
  ("Per-team", "Fragmented.")],
  rubric=[("Automation", 2, "Analyzers in build", "Partial", "None"),
          ("Safety", 2, "Nullable enabled", "Partial", "None"),
          ("Adoption", 1, "Template", "Brief", "None")],
  strong="Shared .editorconfig and Roslyn analyzers in the build, nullable reference types on, all in the template.",
  weak="Word doc.", k="csharp standard", d=0.45)
S(5, 1, 'strategy_standards', "When should a .NET version be retired internally?", [
  ("Before Microsoft support ends", "Correct."),
  ("Only after a security incident on that version", "Too late."),
  ("Never", "Risky."),
  ("When a developer asks", "Ad hoc.")],
  k="retire version", d=0.3)
S(5, 4, 'strategy_standards', "Should nullable reference types be required in new projects?", [
  ("Yes", "Correct: catches null bugs at compile time."),
  ("No, because they slow down the application at runtime", "No runtime cost."),
  ("Only in tests", "Arbitrary."),
  ("Only in UI", "Arbitrary.")],
  k="nullable standard", d=0.35)
S(5, 3, 'strategy_standards', "Who should own the internal NuGet feed?", [
  ("The platform team", "Correct."),
  ("Each developer, who manages a personal feed", "Fragmented."),
  ("No one", "Unmanaged."),
  ("Vendors", "Not theirs.")],
  k="feed owner", d=0.3)
M(5, 2, "Which ease .NET Framework migration? Select all that apply.", ok=[
  ("Upgrade assistant tooling", "Correct."),
  ("Tests before changes", "Correct."),
  ("Incremental (strangler) moves", "Correct.")], bad=[
  ("Big-bang rewrite", "High risk."),
  ("No tests", "Risky.")],
  k="migration ease", d=0.4, s=110)
M(5, 1, "Which are risks of unsupported .NET versions? Select all that apply.", ok=[
  ("No security patches", "Correct."),
  ("Compliance findings", "Correct.")], bad=[
  ("Faster builds", "Not a risk."),
  ("Lower costs", "Not true."),
  ("Better tooling", "Usually worse.")],
  k="unsupported risks", d=0.4, s=110)
