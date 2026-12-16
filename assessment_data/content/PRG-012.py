from dsl import L, S, M, R, J
SKILL = 'PRG-012'  # JavaScript

L(1,
  know="Variables (let, const, var); primitive types; strict vs loose equality; arrays and objects; functions and arrow functions; template literals; basic DOM and console.",
  do="Writes and reads small scripts with variables, functions, arrays and objects.",
  indep="Writes simple scripts with guidance.",
  scope="Small scripts and page interactions.",
  oos="Async code, closures in depth, modules and tooling (L2+).",
  mistakes=["Using == and getting coercion surprises", "Reassigning const", "Confusing null and undefined", "Using var in new code"],
  subs=[("Variables and types", "let, const, primitives."),
        ("Equality and coercion", "== vs ===."),
        ("Functions", "Declarations and arrows."),
        ("Arrays and objects", "Core structures."),
        ("Strings", "Template literals.")])

S(1, 1, 'recall', "Which declaration should you use for a value that is never reassigned?", [
  ("const", "Correct."),
  ("var", "Function-scoped legacy keyword."),
  ("let, which is required for any value that is an object", "let allows reassignment; objects can be const."),
  ("static", "Not for variables.")],
  k="const", d=0.2, s=35)
S(1, 1, 'recall', "What does typeof null return?", [
  ("'object'", "Correct: a long-standing quirk."),
  ("'null'", "Not what JavaScript returns."),
  ("'undefined', since null means a value is missing", "Different value."),
  ("An error", "It returns a string.")],
  k="typeof null", d=0.4, s=35)
S(1, 2, 'recall', "What does 0 == '0' evaluate to, and 0 === '0'?", [
  ("true, then false", "Correct: == coerces types, === doesn't."),
  ("false, then true", "Reversed."),
  ("true, then true", "=== compares types too."),
  ("Both throw errors", "Both are valid.")],
  k="loose strict", d=0.35, s=35)
S(1, 2, 'recall', "Which is the reliable way to check if x is NaN?", [
  ("Number.isNaN(x)", "Correct."),
  ("x === NaN", "NaN never equals itself."),
  ("x == 'NaN', comparing against the text form", "Compares to a string."),
  ("typeof x === 'NaN'", "typeof NaN is 'number'.")],
  k="isnan", d=0.4, s=35)
S(1, 3, 'recall', "Which arrow function returns the square of n?", [
  ("n => n * n", "Correct: implicit return."),
  ("n => { n * n }", "Braces need an explicit return."),
  ("function => n * n", "Not valid syntax."),
  ("(n) -> n * n", "Wrong arrow.")],
  k="arrow return", d=0.35, s=35)
S(1, 3, 'recall', "What does a function return when it has no return statement?", [
  ("undefined", "Correct."),
  ("null", "Not the default."),
  ("0, the default numeric value in JavaScript", "No default numeric return."),
  ("The last expression", "Not in JavaScript functions.")],
  k="return undefined", d=0.3, s=35)
S(1, 4, 'recall', "Which method creates a new array with each price doubled?", [
  ("prices.map(p => p * 2)", "Correct."),
  ("prices.forEach(p => p * 2)", "Returns undefined."),
  ("prices.filter(p => p * 2)", "Keeps elements by truthiness."),
  ("prices.find(p => p * 2)", "Returns one element.")],
  k="map", d=0.3, s=35)
S(1, 4, 'recall', "How do you read property 'city' from user.address when address may be missing?", [
  ("user.address?.city", "Correct: optional chaining."),
  ("user.address.city", "Throws if address is undefined."),
  ("user[address][city]", "Uses variables, not keys."),
  ("user->address->city", "Not JavaScript.")],
  k="optional chaining", d=0.3, s=35)
S(1, 5, 'recall', "Which produces 'Hello, Asha' when name is 'Asha'?", [
  ("`Hello, ${name}`", "Correct: template literal."),
  ("'Hello, ${name}'", "Single quotes don't interpolate."),
  ("\"Hello, \" - name", "Minus doesn't join strings."),
  ("Hello + name", "Undefined identifier.")],
  k="template literal", d=0.25, s=35)
S(1, 4, 'recall', "What is the length of [1, 2, 3].concat([4])?", [
  ("4", "Correct."),
  ("2, because concat adds one nested array as a single element", "concat flattens one level."),
  ("3", "concat returns a new array including 4."),
  ("Error", "Valid code.")],
  k="concat length", d=0.3, s=35)

L(2,
  know="Closures; scope and hoisting; this binding; promises and async/await; fetch; ES modules; destructuring and spread; array methods (reduce, some, every); error handling; npm basics.",
  do="Writes modular, asynchronous JavaScript with proper error handling.",
  indep="Builds features independently.",
  scope="Front-end features and Node scripts.",
  oos="Diagnosing event loop, memory and performance issues (L3).",
  mistakes=["Forgetting await", "Losing this in callbacks", "Unhandled promise rejections"],
  subs=[("Scope and closures", "Closures, hoisting."),
        ("this", "Binding rules."),
        ("Async", "Promises, async/await."),
        ("Modules and packages", "ESM and npm."),
        ("Modern syntax", "Destructuring, spread, reduce.")])

S(2, 1, 'apply', "What do two calls to inc() return?", [
  ("1 then 2", "Correct: the closure keeps count."),
  ("1 then 1, since count resets each time inc is called", "The closure keeps state."),
  ("undefined", "It returns count."),
  ("An error", "Valid code.")],
  k="closure counter", d=0.4,
  code="function counter() {\n  let count = 0;\n  return () => ++count;\n}\nconst inc = counter();\ninc(); inc();", lang="javascript")
S(2, 1, 'apply', "Why does using a let variable before its declaration throw a ReferenceError?", [
  ("Temporal dead zone", "Correct: hoisted but uninitialised."),
  ("let variables are not hoisted at all, unlike every other declaration", "They are hoisted, but in the TDZ."),
  ("Strict mode bans let", "Strict mode allows let."),
  ("A bug", "Specified behaviour.")],
  k="tdz", d=0.45)
S(2, 2, 'apply', "Inside a regular function used as a callback, this is undefined in strict mode. What preserves the outer this?", [
  ("Use an arrow function", "Correct: arrows capture lexical this."),
  ("Declare the function with var instead of function", "Doesn't bind this."),
  ("Use ===", "Equality has nothing to do with this."),
  ("Add 'use this'", "Not a directive.")],
  k="arrow this", d=0.45)
S(2, 3, 'apply', "What is wrong with this code?", [
  ("Missing await on fetch", "Correct: res is a Promise."),
  ("fetch can't be used inside async functions", "It can."),
  ("json() is synchronous", "It returns a Promise."),
  ("Nothing", "res.json is not a function on a Promise.")],
  k="missing await", d=0.35,
  code="async function load() {\n  const res = fetch('/api/orders');\n  return res.json();\n}", lang="javascript")
S(2, 3, 'apply', "Three independent API calls run one after another with await. What speeds it up?", [
  ("Promise.all", "Correct: run them concurrently."),
  ("Wrap each await in setTimeout so they start later", "Delays further."),
  ("Use var", "Declarations don't affect concurrency."),
  ("Promise.race", "Returns the first only.")],
  k="promise all", d=0.35, s=35)
S(2, 3, 'apply', "How should you handle a rejected await?", [
  ("try/catch around it", "Correct."),
  ("if (error) after the await, checking a global error variable", "No such variable."),
  ("Ignore it", "Unhandled rejection."),
  ("Use ==", "Equality doesn't handle errors.")],
  k="try catch await", d=0.25, s=35)
S(2, 4, 'apply', "Which imports the default export from './cart.js' in ES modules?", [
  ("import Cart from './cart.js'", "Correct."),
  ("import { default } from './cart.js'", "default is reserved; needs renaming."),
  ("const Cart = require('./cart.js')", "CommonJS, not ESM."),
  ("include './cart.js'", "Not JavaScript.")],
  k="esm default", d=0.35, s=35)
S(2, 4, 'apply', "Which file records exact installed dependency versions for npm?", [
  ("package-lock.json", "Correct."),
  ("package.json alone, through its version ranges", "Ranges allow drift."),
  ("node_modules.txt", "Not a real file."),
  (".npmrc", "Config, not a lock.")],
  k="lockfile", d=0.3, s=35)
S(2, 5, 'apply', "Which sums an array of numbers?", [
  ("nums.reduce((a, b) => a + b, 0)", "Correct."),
  ("nums.map((a, b) => a + b)", "Maps elements."),
  ("nums.sum()", "No such array method."),
  ("Math.sum(nums)", "Not a Math method.")],
  k="reduce sum", d=0.3, s=35)
S(2, 5, 'apply', "Which makes a shallow copy of an object with one property changed?", [
  ("{ ...user, name: 'Ravi' }", "Correct."),
  ("user.name = 'Ravi'", "Mutates the original."),
  ("Object.freeze(user, { name: 'Ravi' })", "Freeze doesn't copy."),
  ("[...user]", "Objects aren't iterable.")],
  k="spread copy", d=0.3, s=35)

L(3,
  know="Event loop: call stack, microtasks and macrotasks; memory leaks; floating-point precision; mutation bugs; equality of objects; performance profiling; error stacks across async code.",
  do="Diagnoses subtle runtime behaviour, leaks and performance issues.",
  indep="Debugs complex JavaScript independently.",
  scope="Production front-ends and Node services.",
  oos="Architecture and standards (L4-L5).",
  mistakes=["Blocking the event loop", "Leaking listeners", "Mutating shared state"],
  subs=[("Event loop", "Ordering and blocking."),
        ("Memory", "Leaks."),
        ("Values and mutation", "Precision and references."),
        ("Performance", "Profiling.")])

S(3, 1, 'analyse_debug', "In what order does this log?", [
  ("A, D, C, B", "Correct: sync, then microtasks, then timers."),
  ("A, B, C, D, in the order the lines appear", "Async callbacks run later."),
  ("A, D, B, C", "Promise microtasks run before timers."),
  ("D, A, C, B", "Sync code runs top to bottom.")],
  k="event loop order", d=0.55,
  code="console.log('A');\nsetTimeout(() => console.log('B'), 0);\nPromise.resolve().then(() => console.log('C'));\nconsole.log('D');", lang="javascript")
S(3, 1, 'analyse_debug', "A Node API stops responding while it hashes a large file synchronously. Why?", [
  ("The event loop is blocked", "Correct: use async APIs or worker threads."),
  ("Node can only serve one request per second at most", "No such limit."),
  ("Hashing needs a GPU", "CPUs hash fine."),
  ("Wrong port", "Port doesn't cause stalls.")],
  k="blocked loop", d=0.4)
S(3, 2, 'analyse_debug', "A single-page app slows over hours; heap snapshots show growing detached DOM nodes. Likely cause?", [
  ("Listeners or references not cleaned up", "Correct."),
  ("The browser always leaks memory and nothing can be done", "Leaks are fixable."),
  ("Too much CSS", "Not the cause."),
  ("Using const", "Declarations don't leak.")],
  k="detached dom", d=0.5)
S(3, 3, 'analyse_debug', "0.1 + 0.2 gives 0.30000000000000004 in a cart total. What's the fix for money?", [
  ("Use integer paise", "Correct: or a decimal library."),
  ("Use toFixed(2) at every step of the calculation", "Rounding repeatedly still drifts."),
  ("Use ==", "Doesn't fix precision."),
  ("Use parseInt", "Drops decimals.")],
  k="float cart", d=0.4)
S(3, 3, 'analyse_debug', "Why is {a: 1} === {a: 1} false?", [
  ("Objects compare by reference", "Correct."),
  ("The === operator is broken for objects and returns random results", "It's well defined."),
  ("Keys are unordered", "Not the reason."),
  ("Numbers differ", "They're equal.")],
  k="object identity", d=0.3, s=35)
S(3, 3, 'analyse_debug', "Sorting [10, 9, 1] with .sort() gives [1, 10, 9]. Why?", [
  ("Default sort compares strings", "Correct: pass (a, b) => a - b."),
  ("The sort method is unstable for numbers", "Not the reason."),
  ("Arrays can't hold numbers above 9", "They can."),
  ("A browser bug", "Specified behaviour.")],
  k="sort strings", d=0.35, s=35)
S(3, 3, 'analyse_debug', "A function edits the array passed to it, and the caller's data changes unexpectedly. Why?", [
  ("Both share one array object", "Correct: copy before editing."),
  ("JavaScript copies arrays deeply on every function call", "It doesn't."),
  ("const prevents changes", "const stops reassignment, not mutation."),
  ("A typo", "Expected behaviour.")],
  k="shared mutation", d=0.4)
S(3, 4, 'analyse_debug', "A page feels janky during scrolling. What do you check first?", [
  ("Performance panel for long tasks", "Correct."),
  ("Rewrite the whole site in another framework before measuring", "Premature."),
  ("Add more event listeners", "Worse."),
  ("Increase font size", "Font size doesn't fix jank.")],
  k="perf profile", d=0.35, s=35)
S(3, 1, 'analyse_debug', "A forEach with async callbacks finishes before the inner awaits. Why?", [
  ("forEach doesn't await callbacks", "Correct: use for...of or Promise.all."),
  ("async functions can't be passed to any array method", "They can; forEach ignores the promises."),
  ("await is ignored in loops", "Not in for...of."),
  ("A Node bug", "Specified behaviour.")],
  k="foreach async", d=0.45)
S(3, 2, 'analyse_debug', "A Node service's memory grows steadily; a module-level object caches every request by ID forever. Fix?", [
  ("Bound the cache or use LRU eviction", "Correct."),
  ("Restart the process every hour as a permanent solution", "Hides the leak."),
  ("Use var", "Declarations don't bound caches."),
  ("Add logging", "Doesn't fix it.")],
  k="unbounded cache", d=0.4)

L(4,
  know="Project structure; bundling and build tools; TypeScript adoption; testing (unit, integration, end-to-end); linting; Node vs browser trade-offs; dependency hygiene; security (XSS, prototype pollution).",
  do="Designs maintainable JavaScript projects and reviews others' code.",
  indep="Leads JavaScript development for a team.",
  scope="Applications and shared packages.",
  oos="Organisation-wide standards (L5).",
  mistakes=["Huge dependency trees", "innerHTML with user input", "No tests on shared code"],
  subs=[("Tooling", "Build, lint, test."),
        ("Security", "XSS and supply chain."),
        ("Architecture", "Modules and structure."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "A growing JavaScript codebase has frequent type-related bugs. What do you propose?", [
  ("Adopt TypeScript gradually", "Correct."),
  ("Add more comments describing the expected types of every variable", "Not enforced."),
  ("Rewrite in Java", "Overreach."),
  ("Ban objects", "Absurd.")],
  k="adopt ts", d=0.35)
S(4, 3, 'tradeoff_scenario', "A team wants a 300 KB library to format one date. What do you advise?", [
  ("Use Intl.DateTimeFormat or a small library", "Correct: weigh bundle size."),
  ("Install it, since bundle size never affects page load for users", "It does."),
  ("Copy its code", "Licensing and maintenance issues."),
  ("Skip dates", "Not an option.")],
  k="bundle size", d=0.4)
S(4, 2, 'tradeoff_scenario', "Marketing wants to render HTML from user comments. How?", [
  ("Sanitise with an allowlist", "Correct: avoid raw innerHTML."),
  ("Insert the comments with innerHTML directly, as users are trusted", "XSS risk."),
  ("Strip all comments", "Loses feature."),
  ("Use eval", "Worse.")],
  k="xss", d=0.4)
S(4, 4, 'spot_the_flaw', "Review this code. What is the security flaw?", [
  ("Unsafe merge allows prototype pollution", "Correct."),
  ("Object.keys can't be used on parsed JSON", "It can."),
  ("Recursion is never allowed", "Not the issue."),
  ("Nothing", "It's exploitable.")],
  k="prototype pollution", d=0.6,
  code="function merge(t, s) {\n  for (const k of Object.keys(s)) {\n    if (typeof s[k] === 'object') t[k] = merge(t[k] || {}, s[k]);\n    else t[k] = s[k];\n  }\n  return t;\n}\nmerge({}, JSON.parse(req.body));", lang="javascript")
S(4, 4, 'spot_the_flaw', "Review this test setup. What is the main flaw?", [
  ("Tests depend on a live API", "Correct: mock or use a test double."),
  ("Jest can't run async tests", "It can."),
  ("Too many assertions", "Not the issue."),
  ("Nothing", "Flaky.")],
  k="test flaw", d=0.4,
  code="test('loads orders', async () => {\n  const res = await fetch('https://prod.example.com/api/orders');\n  expect((await res.json()).length).toBe(42);\n});", lang="javascript")
R(4, 1, "Order the CI steps for a JavaScript project.", [
  ("Install from lockfile (npm ci)", "Reproducible."),
  ("Lint and type-check", "Fast feedback."),
  ("Run tests", "Verify."),
  ("Build and publish", "Ship.")],
  k="ci order", d=0.35)
R(4, 3, "Order the test types from fastest to slowest typically.", [
  ("Unit tests", "Fastest."),
  ("Integration tests", "Slower."),
  ("End-to-end tests", "Slowest."),
  ("Manual exploratory tests", "Manual.")],
  k="test speed order", d=0.3)
M(4, 2, "Which reduce JavaScript supply-chain risk? Select all that apply.", ok=[
  ("Lockfiles with npm ci", "Correct."),
  ("npm audit or similar scanning", "Correct."),
  ("Fewer dependencies", "Correct.")], bad=[
  ("Auto-updating to latest on every build", "Unpredictable."),
  ("Installing from random URLs", "Risky.")],
  k="supply chain", d=0.4, s=100)
M(4, 1, "Which belong in a lint configuration? Select all that apply.", ok=[
  ("No unused variables", "Correct."),
  ("Prefer const", "Correct.")], bad=[
  ("Allow eval everywhere", "Unsafe."),
  ("Require var", "Legacy."),
  ("Disable all rules", "Pointless.")],
  k="lint rules", d=0.35, s=100)
M(4, 3, "Which improve front-end load time? Select all that apply.", ok=[
  ("Code splitting", "Correct."),
  ("Tree shaking", "Correct."),
  ("Lazy loading routes", "Correct.")], bad=[
  ("Bundling unused libraries", "Larger."),
  ("Disabling caching", "Slower.")],
  k="load time", d=0.4, s=100)

L(5,
  know="Front-end platform strategy; framework choice; JavaScript vs TypeScript policy; dependency governance; performance budgets; skills.",
  do="Sets organisation-wide JavaScript standards and strategy.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise JavaScript estate.",
  oos="Writing code (L1-L3).",
  mistakes=["Framework churn", "No performance budgets", "Ungoverned dependencies"],
  subs=[("Platform strategy", "Frameworks and runtimes."),
        ("Language policy", "JS vs TS."),
        ("Governance", "Dependencies and budgets."),
        ("Standards", "Enterprise rules.")])

J(5, 1, 'case_study', "Teams use five front-end frameworks. What do you do? Choose and justify.", [
  ("Pick a supported default; migrate by value", "Correct."),
  ("Force every app to rewrite in one framework this year", "Costly."),
  ("Allow any new framework", "Fragmentation."),
  ("Ignore", "Costs grow.")],
  rubric=[("Default", 2, "Clear choice", "Partial", "None"),
          ("Migration", 2, "By value and risk", "Partial", "None"),
          ("Exceptions", 1, "Process", "Brief", "None")],
  strong="Choose a default framework, migrate apps when they need major work, and allow exceptions by review.",
  weak="Rewrite all.", k="framework sprawl", d=0.5)
J(5, 2, 'tradeoff_scenario', "Should TypeScript be mandatory for new projects? Choose and justify.", [
  ("Yes for shared and long-lived code", "Correct."),
  ("No; types slow developers down and add no value", "Ignores bug reduction."),
  ("Only for back-end", "Arbitrary."),
  ("Let anyone choose", "Inconsistent.")],
  rubric=[("Benefit", 2, "Fewer bugs, refactoring", "Partial", "None"),
          ("Scope", 2, "Where it applies", "Partial", "None"),
          ("Adoption", 1, "Gradual", "Brief", "None")],
  strong="Mandate TypeScript for shared and long-lived code; small scripts can stay JavaScript.",
  weak="No types.", k="ts mandate", d=0.45)
J(5, 3, 'case_study', "Pages are getting slower release by release. What do you set? Choose and justify.", [
  ("Performance budgets enforced in CI", "Correct."),
  ("Ask teams to try harder without measuring anything", "No enforcement."),
  ("Buy faster servers", "Client-side cost remains."),
  ("Ignore", "Users leave.")],
  rubric=[("Budgets", 2, "Size and timing limits", "Partial", "None"),
          ("Enforcement", 2, "CI checks", "Partial", "None"),
          ("Measure", 1, "Field data", "Brief", "None")],
  strong="Set bundle-size and Core Web Vitals budgets, fail CI when exceeded, and track field data.",
  weak="Try harder.", k="perf budgets", d=0.5)
J(5, 3, 'tradeoff_scenario', "How do you govern npm dependencies across 80 repos? Choose and justify.", [
  ("Proxy registry, scanning, update bots", "Correct."),
  ("Ban all third-party packages", "Unworkable."),
  ("No rules", "Risk."),
  ("Annual audit", "Too slow.")],
  rubric=[("Controls", 2, "Proxy, scanning", "Partial", "None"),
          ("Maintenance", 2, "Automated updates", "Partial", "None"),
          ("Policy", 1, "Licence rules", "Brief", "None")],
  strong="A proxy registry with scanning, automated update PRs, and licence rules.",
  weak="Ban packages.", k="npm governance", d=0.5)
J(5, 4, 'case_study', "What JavaScript coding standard do you set? Choose and justify.", [
  ("Shared lint and format configs", "Correct."),
  ("A long wiki page reviewed manually in each pull request", "Slow."),
  ("No standard", "Inconsistent."),
  ("Per-team rules", "Fragmented.")],
  rubric=[("Automation", 2, "ESLint, Prettier", "Partial", "None"),
          ("Sharing", 2, "Shared packages", "Partial", "None"),
          ("Adoption", 1, "Templates", "Brief", "None")],
  strong="Publish shared ESLint and Prettier configs as packages and include them in project templates.",
  weak="Wiki.", k="js standard", d=0.45)
S(5, 1, 'strategy_standards', "When should a new front-end framework be allowed?", [
  ("When the default can't meet a need", "Correct."),
  ("Whenever a developer has read about a promising new library", "Churn."),
  ("Never", "Too rigid."),
  ("Yearly", "Arbitrary.")],
  k="new framework", d=0.35)
S(5, 3, 'strategy_standards', "What should a performance budget specify?", [
  ("Size and timing limits per page", "Correct."),
  ("The total number of developers allowed to work on the front-end", "Unrelated."),
  ("Server count", "Back-end."),
  ("Colours", "Unrelated.")],
  k="budget contents", d=0.3)
S(5, 2, 'strategy_standards', "Which Node.js versions should services run?", [
  ("Supported LTS versions", "Correct."),
  ("Whatever version was installed when the service was first created", "Drifts out of support."),
  ("Nightly builds", "Unstable."),
  ("Any", "Unmanaged.")],
  k="node lts", d=0.3, fact=True)
M(5, 3, "Which belong in front-end governance? Select all that apply.", ok=[
  ("Default framework", "Correct."),
  ("Performance budgets", "Correct."),
  ("Dependency policy", "Correct.")], bad=[
  ("Banning tests", "Harmful."),
  ("Any framework anytime", "Sprawl.")],
  k="fe governance", d=0.35, s=110)
M(5, 1, "Which are costs of framework fragmentation? Select all that apply.", ok=[
  ("Duplicate components", "Correct."),
  ("Harder staff mobility", "Correct.")], bad=[
  ("Faster hiring", "Usually slower."),
  ("Simpler security", "Harder."),
  ("Lower costs", "Higher.")],
  k="fragmentation costs", d=0.4, s=110)
