from dsl import L, S, M, R, J
SKILL = 'PRG-013'  # TypeScript

L(1,
  know="Type annotations; primitive types; arrays and tuples; interfaces and type aliases; optional properties; union types; any vs unknown; compiling with tsc.",
  do="Adds basic types to functions and objects and fixes simple compiler errors.",
  indep="Writes typed code with guidance.",
  scope="Small modules.",
  oos="Generics, narrowing patterns and config (L2+).",
  mistakes=["Using any to silence errors", "Thinking types exist at runtime", "Confusing optional and undefined-able"],
  subs=[("Annotations", "Basic types."),
        ("Object shapes", "Interfaces and aliases."),
        ("Unions", "Union types."),
        ("any and unknown", "Escape hatches."),
        ("Compilation", "tsc basics.")])

S(1, 1, 'recall', "Which annotates a function taking a number and returning a string?", [
  ("function f(n: number): string", "Correct."),
  ("function f(number n) -> string", "Not TypeScript syntax."),
  ("function f(n): number => string", "Wrong placement."),
  ("function f<number>(n): string, using generics for the parameter", "Generics aren't needed here.")],
  k="function annotation", d=0.2, s=35)
S(1, 1, 'recall', "What is the type of [1, 'a'] if declared as a tuple of number then string?", [
  ("[number, string]", "Correct."),
  ("number[] | string[]", "Two separate array types."),
  ("Array<any>", "Loses types."),
  ("(number | string)[], which also fixes each position's type", "Doesn't fix positions.")],
  k="tuple", d=0.3, s=35)
S(1, 2, 'recall', "How do you mark 'phone' as optional in an interface?", [
  ("phone?: string", "Correct."),
  ("phone: string?", "Not TypeScript syntax."),
  ("optional phone: string", "Not a keyword."),
  ("phone: maybe string", "Not TypeScript.")],
  k="optional prop", d=0.2, s=35)
S(1, 2, 'recall', "Which declares an object shape for reuse?", [
  ("interface User { id: number; name: string }", "Correct (a type alias also works)."),
  ("class User = { id: number }", "Invalid syntax."),
  ("struct User { id: number }", "Not TypeScript."),
  ("const User: shape = { id: number }", "Not a shape declaration.")],
  k="interface", d=0.2, s=35)
S(1, 3, 'recall', "What does status: 'open' | 'closed' allow?", [
  ("Only those two strings", "Correct: a union of literal types."),
  ("Any string starting with 'open' or 'closed'", "Exact literals only."),
  ("Booleans", "Not allowed."),
  ("Any value", "Restricted.")],
  k="literal union", d=0.25, s=35)
S(1, 4, 'recall', "What is the difference between any and unknown?", [
  ("unknown must be narrowed before use", "Correct: safer than any."),
  ("They are identical aliases kept for backward compatibility", "They behave differently."),
  ("any is safer", "Opposite."),
  ("unknown only holds strings", "It holds anything.")],
  k="any vs unknown", d=0.4, s=35)
S(1, 4, 'recall', "Why is heavy use of any discouraged?", [
  ("It turns off type checking", "Correct."),
  ("It makes the compiled JavaScript run much more slowly", "No runtime effect."),
  ("It's deprecated", "Not deprecated."),
  ("It causes syntax errors", "It doesn't.")],
  k="avoid any", d=0.25, s=35)
S(1, 5, 'recall', "Do TypeScript types exist at runtime?", [
  ("No, they are erased", "Correct: output is plain JavaScript."),
  ("Yes, and the runtime throws when types don't match", "No runtime checks."),
  ("Only in browsers", "Erased everywhere."),
  ("Only interfaces", "All types erased.")],
  k="type erasure", d=0.35, s=35)
S(1, 5, 'recall', "Which command compiles a TypeScript project using tsconfig.json?", [
  ("tsc", "Correct."),
  ("node --types", "Not a compile step."),
  ("npm typescript build-all, the standard command", "Not a real command."),
  ("ts compile", "Not a real command.")],
  k="tsc", d=0.2, s=35)
S(1, 3, 'recall', "A variable may be a string or null. Which type?", [
  ("string | null", "Correct."),
  ("string & null", "Intersection, effectively never."),
  ("nullable string", "Not TypeScript."),
  ("string?", "Only valid on properties and parameters.")],
  k="nullable union", d=0.3, s=35)

L(2,
  know="Narrowing (typeof, in, instanceof, discriminants); generics; utility types (Partial, Pick, Omit, Record, Readonly); strict mode options; type guards; as const; enums vs unions.",
  do="Writes generic, well-narrowed types and uses utility types to avoid duplication.",
  indep="Builds typed features independently.",
  scope="Application features and shared modules.",
  oos="Diagnosing complex type errors (L3).",
  mistakes=["Type assertions instead of narrowing", "Duplicate types instead of utility types", "Strict mode off"],
  subs=[("Narrowing", "typeof, in, discriminants."),
        ("Generics", "Reusable typed code."),
        ("Utility types", "Partial, Pick, Omit."),
        ("Config", "strict options."),
        ("Literal types", "as const and enums.")])

S(2, 1, 'apply', "x is string | number. How do you safely call x.toUpperCase()?", [
  ("Check typeof x === 'string' first", "Correct: narrowing."),
  ("Cast with (x as string).toUpperCase() in every case", "Unsafe when x is a number."),
  ("Use any", "Loses safety."),
  ("Call it directly", "Compiler error.")],
  k="typeof narrow", d=0.3, s=35)
S(2, 1, 'apply', "Shapes have kind: 'circle' | 'square'. What pattern lets TypeScript narrow each case in a switch?", [
  ("Discriminated union", "Correct."),
  ("A class hierarchy with instanceof checks in every function", "Works but heavier."),
  ("any", "Loses safety."),
  ("Enums only", "Not required.")],
  k="discriminated union", d=0.4, s=35)
S(2, 2, 'apply', "Which generic function returns the first element of any array type?", [
  ("function first<T>(a: T[]): T | undefined", "Correct."),
  ("function first(a: any[]): any", "Loses the element type."),
  ("function first<T>(a: T): T[]", "Wrong shape."),
  ("function first(a: T[]): T", "T is undeclared.")],
  k="generic first", d=0.35)
S(2, 2, 'apply', "How do you require that T has an id property?", [
  ("<T extends { id: string }>", "Correct: a constraint."),
  ("<T implements Id>", "Not generic syntax."),
  ("<T: { id }>", "Not TypeScript."),
  ("<T = { id: string }>", "That's a default, not a constraint.")],
  k="generic constraint", d=0.4, s=35)
S(2, 3, 'apply', "An update function accepts any subset of User fields. Which type?", [
  ("Partial<User>", "Correct."),
  ("Required<User>", "Opposite."),
  ("User[]", "An array."),
  ("Record<User, string>, mapping each field to text", "Wrong shape.")],
  k="partial", d=0.25, s=35)
S(2, 3, 'apply', "You need User without its password field. Which type?", [
  ("Omit<User, 'password'>", "Correct."),
  ("Pick<User, 'password'>", "Keeps only password."),
  ("Exclude<User, 'password'>", "For union members."),
  ("User - 'password'", "Not valid.")],
  k="omit", d=0.35, s=35)
S(2, 3, 'apply', "A lookup from country code to name. Which type?", [
  ("Record<string, string>", "Correct."),
  ("Array<string>", "Not keyed."),
  ("Partial<string>", "Not meaningful."),
  ("Tuple<string, string>, which is the built-in map type", "Not a built-in.")],
  k="record", d=0.3, s=35)
S(2, 4, 'apply', "Which tsconfig option enables the full set of strict checks?", [
  ("\"strict\": true", "Correct."),
  ("\"noEmit\": true", "Stops output."),
  ("\"allowJs\": true", "Allows JS files."),
  ("\"target\": \"strict\", which raises the language level", "Not a valid target.")],
  k="strict", d=0.3, s=35)
S(2, 5, 'apply', "const roles = ['admin', 'viewer'] as const; what is typeof roles[number]?", [
  ("'admin' | 'viewer'", "Correct: literals preserved."),
  ("string", "Without as const."),
  ("string[]", "That's the array type."),
  ("any, since as const disables inference", "as const narrows instead.")],
  k="as const", d=0.45, s=35)
S(2, 1, 'apply', "A type guard function tells the compiler a value is a Cat. Which return type?", [
  ("pet is Cat", "Correct: a type predicate."),
  ("boolean", "Doesn't narrow."),
  ("Cat", "Returns a Cat, not a check."),
  ("asserts Cat, without naming the parameter", "Wrong syntax.")],
  k="type predicate", d=0.45, s=35)

L(3,
  know="Reading complex errors; structural typing surprises; excess property checks; variance; widening; declaration files; runtime validation of external data; strictNullChecks issues.",
  do="Diagnoses confusing type errors and gaps between types and runtime data.",
  indep="Debugs complex TypeScript independently.",
  scope="Large codebases and libraries.",
  oos="Standards and strategy (L4-L5).",
  mistakes=["Trusting API responses typed with as", "Fighting errors with any", "Misreading structural typing"],
  subs=[("Structural typing", "Shape-based compatibility."),
        ("Runtime boundaries", "Validating external data."),
        ("Inference", "Widening and inference issues."),
        ("Declarations", "Types for libraries.")])

S(3, 1, 'analyse_debug', "A Point3D {x, y, z} is accepted where Point {x, y} is expected. Why?", [
  ("Structural typing: extra props are fine", "Correct."),
  ("TypeScript ignores types when passing objects to functions", "It checks shape."),
  ("A compiler bug", "Intended."),
  ("Because of any", "No any involved.")],
  k="structural", d=0.35, s=35)
S(3, 1, 'analyse_debug', "Passing { x: 1, y: 2, z: 3 } inline to a Point parameter errors, but passing a variable doesn't. Why?", [
  ("Excess property checks on literals", "Correct."),
  ("Variables are never type-checked when passed to functions", "They are, structurally."),
  ("z is reserved", "z isn't a reserved name."),
  ("Inline objects are always any", "Literals get precise types.")],
  k="excess property", d=0.55)
S(3, 2, 'analyse_debug', "const user = (await res.json()) as User; production crashes on user.name.first. Why didn't TypeScript catch it?", [
  ("as only asserts; no runtime check", "Correct: validate with a schema such as Zod."),
  ("TypeScript checks JSON at runtime but missed this field", "No runtime checks."),
  ("json() returns User automatically", "It returns any."),
  ("The compiler was out of date", "Not the reason.")],
  k="as at boundary", d=0.45)
S(3, 3, 'analyse_debug', "let status = 'open'; passing status to a parameter of type 'open' | 'closed' errors. Why?", [
  ("let widened it to string", "Correct: use const or annotate."),
  ("Literal types can never be assigned to union parameters", "They can."),
  ("Quotes are wrong", "Quote style doesn't matter."),
  ("A bug", "Intended widening.")],
  k="widening", d=0.45)
S(3, 2, 'analyse_debug', "After enabling strictNullChecks, hundreds of errors appear. What do they reveal?", [
  ("Possible null/undefined uses", "Correct: real bug risks."),
  ("The option is broken and should be disabled again", "It's working."),
  ("Wrong TypeScript version", "Not the cause."),
  ("Syntax errors", "They're type errors.")],
  k="strict null", d=0.35)
S(3, 4, 'analyse_debug', "Importing an untyped JS library gives 'Could not find a declaration file'. Fix?", [
  ("Install @types or write a .d.ts", "Correct."),
  ("Rename the library's files from .js to .ts by hand", "Not appropriate."),
  ("Turn off TypeScript", "Overreaction."),
  ("Use require only", "Still untyped.")],
  k="declaration file", d=0.35, s=35)
S(3, 3, 'analyse_debug', "A switch over a union has no default; adding a new member compiles fine but isn't handled. How do you catch this?", [
  ("Assign to never in default", "Correct: exhaustiveness check."),
  ("Add any to the union so new members are always accepted", "Hides it."),
  ("Use if instead", "Same issue."),
  ("Add comments", "Not enforced.")],
  k="exhaustive never", d=0.5)
S(3, 3, 'analyse_debug', "Array.filter(x => x !== null) still types as (T | null)[] in older TS. What fixes the type?", [
  ("A type predicate callback", "Correct: (x): x is T => x !== null."),
  ("Cast the result with as any", "Loses safety."),
  ("Use map", "Doesn't filter."),
  ("Nothing can", "Predicates work.")],
  k="filter predicate", d=0.55, fact=True)
S(3, 4, 'analyse_debug', "A library's types say a function returns string, but it sometimes returns undefined at runtime. What's happening?", [
  ("Declarations don't match the code", "Correct: fix or override them."),
  ("TypeScript changes the function's return value at runtime", "Types are erased."),
  ("undefined is a string", "undefined is its own type."),
  ("Wrong tsconfig target", "Not the cause.")],
  k="wrong declarations", d=0.45)
S(3, 1, 'analyse_debug', "Two unrelated classes with the same fields are interchangeable in types. Why might that be a problem?", [
  ("IDs of different kinds can be mixed", "Correct: use branded types."),
  ("Classes with the same fields always cause compiler crashes", "They compile fine; that's the risk."),
  ("It's never a problem", "Can mix up IDs."),
  ("Runtime errors always", "Not always.")],
  k="branded types", d=0.55)

L(4,
  know="Monorepo and project references; incremental adoption in JS codebases; API type sharing (OpenAPI, tRPC); runtime validation strategy; build tooling; type-level complexity trade-offs.",
  do="Designs TypeScript setups for teams and reviews others' typing.",
  indep="Leads TypeScript practice for a team.",
  scope="Large codebases and shared libraries.",
  oos="Organisation strategy (L5).",
  mistakes=["Over-clever types", "No shared contract types", "Big-bang migrations"],
  subs=[("Migration", "Adopting TypeScript."),
        ("Contracts", "Sharing types across boundaries."),
        ("Complexity", "Type-level design."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "Migrate a 200k-line JS app to TypeScript. Big bang or incremental?", [
  ("Incremental with allowJs", "Correct: convert by module, tighten over time."),
  ("Big bang rewrite over one release, freezing all feature work", "High risk."),
  ("Never migrate", "Misses benefits."),
  ("Add JSDoc only, forever", "Partial.")],
  k="migration", d=0.45)
S(4, 2, 'tradeoff_scenario', "Front-end and back-end duplicate API types by hand and drift. What do you do?", [
  ("Generate shared types from the contract", "Correct: e.g. from OpenAPI."),
  ("Keep copying types and review them carefully every sprint", "Still drifts."),
  ("Use any for API data", "Loses safety."),
  ("Stop typing APIs", "Loses safety.")],
  k="shared types", d=0.45)
S(4, 3, 'tradeoff_scenario', "A developer writes a 60-line conditional type nobody else understands. Accept?", [
  ("Simplify unless the benefit is clear", "Correct: readability matters."),
  ("Accept it, as more complex types always catch more bugs", "Not always."),
  ("Replace with any", "Loses safety."),
  ("Ban generics", "Overreaction.")],
  k="type complexity", d=0.45)
S(4, 4, 'spot_the_flaw', "Review this code. What is the main flaw?", [
  ("Casts external input instead of validating", "Correct."),
  ("Interfaces can't be used for request bodies", "They can."),
  ("Express can't be typed", "It can."),
  ("Nothing", "Unsafe.")],
  k="cast input flaw", d=0.45,
  code="app.post('/orders', (req, res) => {\n  const order = req.body as Order;\n  db.save(order.items.map(i => i.price * i.qty));\n});", lang="typescript")
S(4, 4, 'spot_the_flaw', "Review this tsconfig. What is the main concern?", [
  ("strict off and skipLibCheck hides errors", "Correct."),
  ("target ES2022 is too new for any project", "Usually fine."),
  ("outDir should not exist", "It's normal."),
  ("Nothing", "Weak checks.")],
  k="tsconfig flaw", d=0.45,
  code="{\n  \"compilerOptions\": {\n    \"target\": \"ES2022\",\n    \"strict\": false,\n    \"noImplicitAny\": false,\n    \"skipLibCheck\": true,\n    \"outDir\": \"dist\"\n  }\n}", lang="json")
R(4, 1, "Order the steps of an incremental TypeScript migration.", [
  ("Add tsconfig with allowJs", "Start."),
  ("Convert leaf modules first", "Low risk."),
  ("Enable strict per area", "Tighten."),
  ("Remove allowJs when done", "Finish.")],
  k="migration order", d=0.4)
R(4, 2, "Order these from weakest to strongest guarantee for API data.", [
  ("any", "No checks."),
  ("as Type assertion", "Compile-time only."),
  ("Generated types from contract", "Aligned types."),
  ("Generated types plus runtime validation", "Strongest.")],
  k="guarantee order", d=0.5)
M(4, 2, "Which validate external data at runtime? Select all that apply.", ok=[
  ("Zod schemas", "Correct."),
  ("JSON Schema validators", "Correct.")], bad=[
  ("as assertions", "Compile-time only."),
  ("Type annotations alone", "Erased."),
  ("Comments", "Not checks.")],
  k="runtime validation", d=0.4, s=100)
M(4, 3, "Which keep TypeScript readable? Select all that apply.", ok=[
  ("Named intermediate types", "Correct."),
  ("Prefer simple unions", "Correct."),
  ("Utility types over custom magic", "Correct.")], bad=[
  ("Deeply nested conditional types", "Hard to read."),
  ("any to silence errors", "Hides bugs.")],
  k="readable types", d=0.4, s=100)
M(4, 1, "Which help large TypeScript builds? Select all that apply.", ok=[
  ("Project references", "Correct."),
  ("Incremental builds", "Correct.")], bad=[
  ("Disabling all checks", "Loses value."),
  ("One giant tsconfig for every package", "Slower."),
  ("Removing types", "Loses value.")],
  k="build scale", d=0.45, s=100)

L(5,
  know="Language policy; strictness standards; shared type libraries; tooling platform; skills.",
  do="Sets organisation TypeScript standards and strategy.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise TypeScript estate.",
  oos="Writing code (L1-L3).",
  mistakes=["No strictness baseline", "Inconsistent configs", "Ignoring runtime validation"],
  subs=[("Policy", "When TypeScript."),
        ("Strictness", "Baselines."),
        ("Shared assets", "Configs and types."),
        ("Standards", "Rules.")])

J(5, 2, 'case_study', "Projects use wildly different tsconfig settings. What do you set? Choose and justify.", [
  ("Shared base config with strict on", "Correct."),
  ("Let each team keep its own settings, however loose", "Inconsistent safety."),
  ("Mandate one config with no overrides at all", "Too rigid."),
  ("No configs", "Not possible.")],
  rubric=[("Baseline", 2, "Strict shared base", "Partial", "None"),
          ("Flexibility", 2, "Documented overrides", "Partial", "None"),
          ("Distribution", 1, "Package", "Brief", "None")],
  strong="Publish a strict base tsconfig as a package; teams extend it with documented overrides.",
  weak="Each team decides.", k="shared tsconfig", d=0.5)
J(5, 1, 'tradeoff_scenario', "Should all new JavaScript be TypeScript? Choose and justify.", [
  ("Yes, except throwaway scripts", "Correct."),
  ("No; TypeScript only adds build complexity for no real gain", "Ignores benefits."),
  ("Only for UI", "Arbitrary."),
  ("Let anyone choose", "Inconsistent.")],
  rubric=[("Benefits", 2, "Safety, refactoring", "Partial", "None"),
          ("Exceptions", 2, "Scripts", "Partial", "None"),
          ("Support", 1, "Training", "Brief", "None")],
  strong="New code is TypeScript except throwaway scripts, with training and templates.",
  weak="No.", k="ts policy", d=0.45)
J(5, 4, 'case_study', "Incidents come from unvalidated API data despite types. What standard do you set? Choose and justify.", [
  ("Validate at every trust boundary", "Correct."),
  ("Use more as assertions to tell the compiler what data looks like", "No runtime safety."),
  ("Trust clients", "Unsafe."),
  ("Remove types", "Removing types loses all safety.")],
  rubric=[("Boundaries", 2, "Where to validate", "Partial", "None"),
          ("Tools", 2, "Schema libraries", "Partial", "None"),
          ("Enforcement", 1, "Lint rules", "Brief", "None")],
  strong="Require schema validation at every trust boundary (APIs, queues, files), with lint rules against casting input.",
  weak="Use as.", k="boundary standard", d=0.5)
J(5, 3, 'tradeoff_scenario', "Build an internal shared types library? Choose and justify.", [
  ("Yes for contracts, generated where possible", "Correct."),
  ("Yes, and put every type from every app into it", "Coupling."),
  ("No sharing", "Drift."),
  ("Copy-paste", "Drift.")],
  rubric=[("Scope", 2, "Contracts only", "Partial", "None"),
          ("Generation", 2, "From specs", "Partial", "None"),
          ("Versioning", 1, "Semver", "Brief", "None")],
  strong="Share contract types generated from specs, versioned with semver; keep app-internal types local.",
  weak="Share everything.", k="shared types lib", d=0.5)
J(5, 1, 'case_study', "How do you raise TypeScript skills across 150 developers? Choose and justify.", [
  ("Tiered training and review guidance", "Correct."),
  ("One recorded video that every developer must watch once", "Weak."),
  ("Nothing", "The skills gap remains."),
  ("Hire only experts", "Unscalable.")],
  rubric=[("Training", 2, "By level", "Partial", "None"),
          ("Practice", 2, "Reviews, examples", "Partial", "None"),
          ("Measure", 1, "Fewer type escapes", "Brief", "None")],
  strong="Tiered training, review guidance and examples; track any usage and type errors over time.",
  weak="One video.", k="ts skills", d=0.45)
S(5, 2, 'strategy_standards', "What should the standard say about any?", [
  ("Disallow by lint; justify exceptions", "Correct."),
  ("Allow any freely whenever a type is difficult to write", "Erodes safety."),
  ("Ban unknown instead", "Wrong target."),
  ("No rule", "Drift.")],
  k="any standard", d=0.35)
S(5, 3, 'strategy_standards', "How should the shared base tsconfig be distributed?", [
  ("As a versioned package", "Correct."),
  ("As a file each team copies once and edits freely afterwards", "Drifts."),
  ("By email", "Untracked."),
  ("Not at all", "No baseline.")],
  k="config distribution", d=0.35)
S(5, 1, 'strategy_standards', "Which TypeScript version policy fits an enterprise?", [
  ("Stay within a few releases of current", "Correct."),
  ("Pin forever to the version used in the first project", "Falls behind."),
  ("Always nightly", "Unstable."),
  ("Any", "Unmanaged.")],
  k="ts version policy", d=0.35)
M(5, 2, "Which belong in a TypeScript standard? Select all that apply.", ok=[
  ("strict mode baseline", "Correct."),
  ("Runtime validation at boundaries", "Correct."),
  ("Lint rules on any", "Correct.")], bad=[
  ("Mandatory any for speed", "Unsafe."),
  ("No configs", "Inconsistent.")],
  k="ts standard", d=0.35, s=110)
M(5, 4, "Which indicate TypeScript adoption is paying off? Select all that apply.", ok=[
  ("Fewer type-related incidents", "Correct."),
  ("Safer large refactors", "Correct.")], bad=[
  ("More lines of code", "Not value."),
  ("More any usage", "Opposite."),
  ("Longer builds", "A cost.")],
  k="ts payoff", d=0.4, s=110)
