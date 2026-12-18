from dsl import L, S, M, R, J
SKILL = 'PRG-037'  # React

L(1,
  know="Components and JSX; props; state with useState; rendering lists with keys; handling events; conditional rendering; one-way data flow.",
  do="Builds simple function components with props, state, events and lists.",
  indep="Builds simple components with guidance.",
  scope="Single screens and small components.",
  oos="Effects, context, performance and architecture (L2+).",
  mistakes=["Mutating state directly", "Using array index as key for reorderable lists", "Changing props inside a child", "Calling hooks conditionally"],
  subs=[("Components and JSX", "Building blocks."),
        ("Props", "Passing data down."),
        ("State", "useState basics."),
        ("Lists and keys", "Rendering collections."),
        ("Events", "Handling user input.")])

S(1, 1, 'recall', "What does a React function component return?", [
  ("JSX describing the UI", "Correct (or null)."),
  ("A string of HTML that React inserts with innerHTML", "React builds elements, not HTML strings."),
  ("A CSS file", "Components return elements."),
  ("A promise of the DOM", "Not for client components.")],
  k="component return", d=0.2, s=35)
S(1, 1, 'recall', "In JSX, how do you set a CSS class on an element?", [
  ("className=\"card\"", "Correct."),
  ("class=\"card\"", "class is reserved in JavaScript."),
  ("css=\"card\"", "Not an attribute."),
  ("style=\"card\", which applies the class named card", "style takes an object.")],
  k="classname", d=0.2, s=35)
S(1, 2, 'recall', "Can a child component change the props it receives?", [
  ("No, props are read-only", "Correct: ask the parent via a callback."),
  ("Yes, by assigning a new value to props.name directly", "Props must not be mutated."),
  ("Only for numbers", "Applies to all props."),
  ("Only in class components", "Same rule.")],
  k="props read only", d=0.25, s=35)
S(1, 3, 'recall', "Which correctly increases a count held in useState?", [
  ("setCount(count + 1)", "Correct (or setCount(c => c + 1))."),
  ("count = count + 1", "Doesn't trigger a re-render."),
  ("count++", "Mutates a local only."),
  ("this.setState(count + 1) inside a function component", "No this.setState here.")],
  k="set state", d=0.2, s=35)
S(1, 3, 'recall', "Why must you not push into a state array directly?", [
  ("React won't see a change", "Correct: create a new array."),
  ("Arrays can't be stored in React state at all", "They can."),
  ("push is deprecated", "It isn't."),
  ("It throws an error", "It silently fails to re-render.")],
  k="immutable update", d=0.35, s=35)
S(1, 4, 'recall', "Why does React need a key on list items?", [
  ("To match items across renders", "Correct."),
  ("To set the item's CSS styling order on the page", "Unrelated."),
  ("For accessibility", "Not its purpose."),
  ("Keys are optional decoration", "React warns without them.")],
  k="key purpose", d=0.3, s=35)
S(1, 4, 'recall', "Which is the best key for a list of orders from an API?", [
  ("order.id", "Correct: stable and unique."),
  ("The array index", "Breaks when items reorder."),
  ("Math.random() generated during each render", "Changes every render."),
  ("The order's total", "Not unique.")],
  k="stable key", d=0.3, s=35)
S(1, 5, 'recall', "Which attaches a click handler correctly?", [
  ("onClick={handleClick}", "Correct."),
  ("onclick=\"handleClick()\"", "HTML string syntax."),
  ("onClick={handleClick()}", "Calls it during render."),
  ("click={handleClick}", "Wrong prop name.")],
  k="onclick", d=0.3, s=35)
S(1, 5, 'recall', "How do you make a text input whose value React controls?", [
  ("value plus onChange that sets state", "Correct: a controlled input."),
  ("Only defaultValue with no handler", "Uncontrolled."),
  ("Read document.getElementById on every keystroke", "Bypasses React."),
  ("Use a global variable", "Doesn't re-render.")],
  k="controlled input", d=0.35)
S(1, 1, 'recall', "Which renders 'Loading' only when loading is true?", [
  ("{loading && <p>Loading</p>}", "Correct."),
  ("if (loading) <p>Loading</p> inside JSX", "Statements aren't allowed in JSX."),
  ("<if loading><p>Loading</p></if>", "No such element."),
  ("{loading ? <p>Loading</p>}", "Missing the else branch.")],
  k="conditional render", d=0.3, s=35)

L(2,
  know="useEffect and dependencies; cleanup; data fetching; lifting state; context; custom hooks; useRef; forms; component composition; React Router basics.",
  do="Builds multi-component features with effects, shared state and custom hooks.",
  indep="Builds features independently.",
  scope="Application features.",
  oos="Diagnosing re-render, effect and state bugs (L3).",
  mistakes=["Missing effect dependencies", "No cleanup for subscriptions", "Context for frequently changing values"],
  subs=[("Effects", "useEffect and cleanup."),
        ("Sharing state", "Lifting and context."),
        ("Custom hooks", "Reusing logic."),
        ("Refs", "useRef."),
        ("Composition", "children and patterns.")])

S(2, 1, 'apply', "An effect fetches a user whenever userId changes. What dependency array?", [
  ("[userId]", "Correct."),
  ("[]", "Runs once; misses changes."),
  ("No array, so it re-runs after every single render", "Too often."),
  ("[fetch]", "Wrong dependency.")],
  k="effect deps", d=0.3, s=35)
S(2, 1, 'apply', "An effect starts a setInterval. What else must it do?", [
  ("Return a cleanup that clears it", "Correct."),
  ("Nothing, because intervals stop automatically on unmount", "They keep running."),
  ("Call useState", "Unrelated."),
  ("Use a key", "Unrelated.")],
  k="effect cleanup", d=0.3, s=35)
S(2, 2, 'apply', "Two sibling components need the same filter value. Where should the state live?", [
  ("Their closest common parent", "Correct: lift state up."),
  ("In each sibling separately, kept in sync with effects", "Fragile duplication."),
  ("In localStorage", "Overkill."),
  ("In a global variable", "Doesn't re-render.")],
  k="lift state", d=0.3, s=35)
S(2, 2, 'apply', "Theme is needed by components at many depths. What avoids passing it through every level?", [
  ("Context", "Correct."),
  ("Props through every intermediate component, as React requires", "Prop drilling."),
  ("A ref", "Doesn't trigger renders."),
  ("Global CSS only", "Not for values.")],
  k="context", d=0.25, s=35)
S(2, 3, 'apply', "Three components repeat the same fetch-with-loading-and-error logic. What do you create?", [
  ("A custom hook, e.g. useFetch", "Correct."),
  ("A higher-level component that renders all three together", "Couples them."),
  ("Copy-paste", "Duplication."),
  ("A context per component", "Overkill.")],
  k="custom hook", d=0.3, s=35)
S(2, 3, 'apply', "What rule must custom hooks follow?", [
  ("Name starts with use; call hooks at top level", "Correct."),
  ("They must return JSX like a component does", "Hooks return values."),
  ("They must be classes", "They're functions."),
  ("They can only call useState", "They can call any hook.")],
  k="hook rules", d=0.3, s=35)
S(2, 4, 'apply', "You need to focus an input after a button click. What do you use?", [
  ("useRef on the input", "Correct: ref.current.focus()."),
  ("useState holding the DOM element, updated every render", "Unnecessary re-renders."),
  ("document.querySelector in render", "Side effect in render."),
  ("Context", "Unrelated.")],
  k="useref focus", d=0.3, s=35)
S(2, 4, 'apply', "Which stores a value across renders without causing re-renders?", [
  ("useRef", "Correct."),
  ("useState", "Setting it re-renders."),
  ("A local variable declared inside the component body", "Reset every render."),
  ("props", "Owned by the parent.")],
  k="ref no render", d=0.35, s=35)
S(2, 5, 'apply', "A Card component should wrap any content passed between its tags. Which prop?", [
  ("children", "Correct."),
  ("content, which React fills in automatically", "Not automatic."),
  ("inner", "Not special."),
  ("slot", "Not a React prop.")],
  k="children", d=0.2, s=35)
S(2, 1, 'apply', "Where should you fetch data in a client component without a data library?", [
  ("In useEffect, guarding stale responses", "Correct: or use a data-fetching library."),
  ("Directly in the component body so it runs every render", "Runs repeatedly."),
  ("In the key prop", "Invalid."),
  ("In CSS", "Not possible.")],
  k="fetch in effect", d=0.4)

L(3,
  know="Re-render causes; stale closures; effect loops; StrictMode double invocation in development; key resets; derived state anti-patterns; memoisation; React DevTools Profiler.",
  do="Diagnoses rendering, state and effect bugs and performance issues.",
  indep="Debugs complex React independently.",
  scope="Large applications.",
  oos="Architecture and standards (L4-L5).",
  mistakes=["Effects that set state they depend on", "Copying props into state", "Memoising everything blindly"],
  subs=[("Effects bugs", "Loops and stale closures."),
        ("State bugs", "Derived and reset state."),
        ("Performance", "Re-renders and memo."),
        ("Dev behaviour", "StrictMode.")])

S(3, 1, 'analyse_debug', "This effect causes an infinite render loop. Why?", [
  ("It sets state its deps change on", "Correct: items changes every run."),
  ("useEffect always loops when used with arrays", "Only when deps change each time."),
  ("setItems is async", "Not the cause."),
  ("Missing key", "Unrelated.")],
  k="effect loop", d=0.45,
  code="useEffect(() => {\n  setItems([...items, 'x']);\n}, [items]);", lang="jsx")
S(3, 1, 'analyse_debug', "An interval logs the initial count forever, even as count changes. Why?", [
  ("Stale closure over the first count", "Correct: use a functional update or deps."),
  ("setInterval copies all variables once and refreshes them hourly", "No refresh exists."),
  ("count isn't state", "It is."),
  ("React blocks intervals", "It doesn't.")],
  k="stale closure", d=0.5,
  code="useEffect(() => {\n  const id = setInterval(() => console.log(count), 1000);\n  return () => clearInterval(id);\n}, []);", lang="jsx")
S(3, 4, 'analyse_debug', "In development, an effect runs twice on mount. Why?", [
  ("StrictMode re-runs effects to expose bugs", "Correct: dev-only."),
  ("The component is rendered twice in production too", "Only in development."),
  ("A bug in React", "Intended."),
  ("Wrong key", "Unrelated.")],
  k="strict mode double", d=0.4, fact=True)
S(3, 2, 'analyse_debug', "A child copies props.name into its own state; when the parent changes name, the child shows the old one. Why?", [
  ("State initialises once only", "Correct: derive from props."),
  ("Props are cached by React and never update after mount", "Props update."),
  ("The parent didn't re-render", "It did."),
  ("Wrong hook order", "Not the cause.")],
  k="props into state", d=0.45)
S(3, 2, 'analyse_debug', "Typing in one row's input moves text to another row after deleting an item. Lists use index keys. Why?", [
  ("Index keys reattach state to wrong items", "Correct: use stable IDs."),
  ("Inputs can't be used inside lists in React", "They can."),
  ("Delete is async", "Not the cause."),
  ("CSS issue", "Not the cause.")],
  k="index key bug", d=0.45)
S(3, 3, 'analyse_debug', "A memoised child (React.memo) re-renders every time. The parent passes onSelect={() => select(id)}. Why?", [
  ("A new function each render", "Correct: useCallback, if worth it."),
  ("React.memo never works with function props at all", "It does with stable references."),
  ("id is a string", "Irrelevant."),
  ("Too many props", "Not the cause.")],
  k="new function prop", d=0.5)
S(3, 3, 'analyse_debug', "Typing in a search box re-renders a 5,000-row table and lags. What helps?", [
  ("Virtualise rows; defer the filter", "Correct: e.g. useDeferredValue."),
  ("Wrap every component in the app with React.memo without measuring", "Blind memo."),
  ("Remove keys", "Worse."),
  ("Use class components", "No benefit.")],
  k="large list lag", d=0.5)
S(3, 3, 'analyse_debug', "Updating a context value re-renders the whole app on every keystroke. Why?", [
  ("All consumers re-render on change", "Correct: split context or move state down."),
  ("Context is only read once at startup", "Consumers subscribe."),
  ("Keys are missing", "Unrelated."),
  ("CSS-in-JS", "Not the cause.")],
  k="context rerender", d=0.5)
S(3, 2, 'analyse_debug', "A form should reset when switching between users, but keeps old input. What's a simple fix?", [
  ("Give the form key={userId}", "Correct: a new key remounts it."),
  ("Call window.location.reload() on every user switch", "Heavy-handed."),
  ("Use index keys", "Wrong tool."),
  ("Add more state", "More complexity.")],
  k="key reset", d=0.45)
S(3, 4, 'analyse_debug', "Which tool shows which components re-rendered and why?", [
  ("React DevTools Profiler", "Correct."),
  ("The browser's Network panel listing all requests", "Shows requests."),
  ("console.log of props only", "Partial."),
  ("Lighthouse", "Page-level metrics.")],
  k="profiler", d=0.3, s=35)

L(4,
  know="State management choices (local, context, server cache, stores); server components and frameworks; data fetching libraries; testing (React Testing Library); accessibility; component libraries and design systems.",
  do="Designs React application architecture and reviews others' code.",
  indep="Leads React development for a team.",
  scope="Large applications and shared component libraries.",
  oos="Organisation strategy (L5).",
  mistakes=["Global store for everything", "Testing implementation details", "Inaccessible custom widgets"],
  subs=[("State architecture", "Where state lives."),
        ("Rendering strategy", "Client, server, frameworks."),
        ("Testing", "Behaviour-focused tests."),
        ("Review", "Spotting flaws.")])

S(4, 1, 'tradeoff_scenario', "Most app state is server data (orders, users). Global store or server-cache library?", [
  ("Server-cache library like TanStack Query", "Correct: caching and refetching built in."),
  ("Put all server data in a global store and sync it by hand", "Reinvents caching."),
  ("Context for everything", "Re-render heavy."),
  ("localStorage", "Not a cache strategy.")],
  k="server state", d=0.5)
S(4, 2, 'tradeoff_scenario', "A content-heavy marketing site needs fast first load and SEO. Client-only SPA or server rendering?", [
  ("Server rendering (e.g. Next.js)", "Correct."),
  ("Client-only rendering, since search engines handle JavaScript perfectly", "Slower first paint and SEO risk."),
  ("Static images only", "No interactivity."),
  ("iframes", "Poor SEO.")],
  k="ssr choice", d=0.45)
S(4, 3, 'tradeoff_scenario', "Tests check component internal state values. Keep or change?", [
  ("Test behaviour users see", "Correct: React Testing Library style."),
  ("Keep them, since internal state is the most reliable thing to test", "Brittle on refactor."),
  ("Delete all tests", "No safety net."),
  ("Snapshot everything", "Brittle, low signal.")],
  k="behaviour tests", d=0.4)
S(4, 4, 'spot_the_flaw', "Review this component. What is the main flaw?", [
  ("A div 'button' isn't accessible", "Correct: use <button>."),
  ("onClick can't be used on divs", "It can, but that's the problem."),
  ("Classes are wrong", "Not the issue."),
  ("Nothing", "Keyboard users can't use it.")],
  k="a11y flaw", d=0.4,
  code="<div className=\"btn\" onClick={save}>Save</div>", lang="jsx")
S(4, 4, 'spot_the_flaw', "Review this state design. What is the main flaw?", [
  ("Derived total stored in state", "Correct: compute it during render."),
  ("useState can't hold arrays of objects", "It can."),
  ("Two useState calls is too many", "Not an issue."),
  ("Nothing", "Can get out of sync.")],
  k="derived state flaw", d=0.45,
  code="const [items, setItems] = useState([]);\nconst [total, setTotal] = useState(0);\n// every place that changes items must also call setTotal(...)", lang="jsx")
R(4, 1, "Order where to put a piece of state, first choice first.", [
  ("Local component state", "Simplest."),
  ("Lifted to a common parent", "When shared nearby."),
  ("Context", "When widely needed, rarely changing."),
  ("Global store", "Complex cross-cutting state.")],
  k="state placement order", d=0.45)
R(4, 3, "Order a testing pyramid for a React app, most numerous first.", [
  ("Unit and hook tests", "Most."),
  ("Component tests with Testing Library", "Many."),
  ("Integration tests with mocked APIs", "Fewer."),
  ("End-to-end tests", "Fewest.")],
  k="pyramid order", d=0.4)
M(4, 3, "Which are good React Testing Library practices? Select all that apply.", ok=[
  ("Query by role and label", "Correct."),
  ("Simulate user events", "Correct."),
  ("Assert visible output", "Correct.")], bad=[
  ("Assert internal state", "Implementation detail."),
  ("Query by CSS class", "Brittle.")],
  k="rtl practices", d=0.4, s=100)
M(4, 1, "Which suit React context? Select all that apply.", ok=[
  ("Theme", "Correct."),
  ("Current user", "Correct.")], bad=[
  ("Rapidly changing input text", "Re-render storm."),
  ("Server cache", "Use a cache library."),
  ("Every piece of state", "Overuse.")],
  k="context fit", d=0.45, s=100)
M(4, 2, "Which improve perceived performance? Select all that apply.", ok=[
  ("Code splitting with lazy", "Correct."),
  ("Suspense with skeletons", "Correct."),
  ("Server rendering", "Correct.")], bad=[
  ("Bigger bundles", "Slower."),
  ("Blocking on all data", "Slower.")],
  k="perceived perf", d=0.4, s=100)

L(5,
  know="Front-end architecture strategy; framework and meta-framework choice; design systems; micro-frontends; upgrade policy; skills.",
  do="Sets organisation React strategy and standards.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise React estate.",
  oos="Building components (L1-L3).",
  mistakes=["Micro-frontends by default", "No design system", "Falling far behind React versions"],
  subs=[("Architecture", "Monolith vs micro-frontends."),
        ("Design system", "Shared components."),
        ("Upgrades", "Version policy."),
        ("Standards", "Rules.")])

J(5, 1, 'case_study', "Ten teams want micro-frontends. Do you agree? Choose and justify.", [
  ("Only where team independence outweighs cost", "Correct."),
  ("Yes for every team, since micro-frontends are always better", "Adds complexity."),
  ("Never", "May fit some."),
  ("Let each team decide alone", "Fragmentation.")],
  rubric=[("Criteria", 2, "Independence vs cost", "Partial", "None"),
          ("Costs", 2, "Bundle, consistency, ops", "Partial", "None"),
          ("Alternative", 1, "Modular monolith", "Brief", "None")],
  strong="Use micro-frontends only where independent deploys justify the cost; otherwise a modular monolith with a shared design system.",
  weak="Yes, everyone.", k="micro frontends", d=0.55)
J(5, 2, 'tradeoff_scenario', "Should you build a shared component library? Choose and justify.", [
  ("Yes: accessible, owned, versioned", "Correct."),
  ("No; each team should style its own buttons and forms", "Inconsistent."),
  ("Buy and never customise", "May not fit brand."),
  ("Later", "Debt grows.")],
  rubric=[("Value", 2, "Consistency, speed", "Partial", "None"),
          ("Ownership", 2, "Team, versioning", "Partial", "None"),
          ("Accessibility", 1, "Built in", "Brief", "None")],
  strong="An owned, versioned, accessible component library speeds teams and keeps UX consistent.",
  weak="No.", k="component library", d=0.45)
J(5, 3, 'case_study', "Apps are three React major versions behind. What policy? Choose and justify.", [
  ("Stay within one major; budget upgrades", "Correct."),
  ("Upgrade only when something breaks in production", "Risky."),
  ("Never upgrade", "Security and hiring risk."),
  ("Rewrite apps", "Overkill.")],
  rubric=[("Policy", 2, "Version window", "Partial", "None"),
          ("Funding", 2, "Planned capacity", "Partial", "None"),
          ("Tooling", 1, "Codemods, tests", "Brief", "None")],
  strong="Stay within one major version, reserve capacity each quarter, and use codemods plus tests.",
  weak="Upgrade when broken.", k="upgrade policy", d=0.5)
J(5, 1, 'tradeoff_scenario', "Adopt a React meta-framework as the default? Choose and justify.", [
  ("Yes, for routing, rendering and data", "Correct: e.g. Next.js."),
  ("No; every team should assemble its own toolchain from scratch", "Duplication."),
  ("Only for marketing", "Too narrow."),
  ("Vue instead", "Unjustified switch.")],
  rubric=[("Benefit", 2, "Conventions, rendering", "Partial", "None"),
          ("Risk", 2, "Lock-in, complexity", "Partial", "None"),
          ("Exceptions", 1, "Process", "Brief", "None")],
  strong="Default to a meta-framework for routing and server rendering, with exceptions for embedded widgets.",
  weak="DIY.", k="meta framework", d=0.5)
J(5, 4, 'case_study', "What React code standards do you set? Choose and justify.", [
  ("Lint rules for hooks and a11y", "Correct."),
  ("A wiki of preferences that reviewers enforce from memory", "Inconsistent."),
  ("None", "Drift."),
  ("Ban hooks", "Absurd.")],
  rubric=[("Automation", 2, "eslint-plugin-react-hooks, jsx-a11y", "Partial", "None"),
          ("Patterns", 2, "State placement", "Partial", "None"),
          ("Adoption", 1, "Templates", "Brief", "None")],
  strong="Enforce hooks and accessibility lint rules, document state patterns, and ship templates.",
  weak="Wiki.", k="react standards", d=0.45)
S(5, 2, 'strategy_standards', "Who should own the shared component library?", [
  ("A dedicated team", "Correct."),
  ("Whichever product team needed a component most recently", "Unstable."),
  ("No one", "Decays."),
  ("Designers only", "Needs engineering.")],
  k="library owner", d=0.3)
S(5, 4, 'strategy_standards', "What accessibility rule should the React standard include?", [
  ("Semantic elements and automated a11y checks", "Correct."),
  ("Accessibility reviewed only when a customer complains", "Reactive."),
  ("None", "Excludes users."),
  ("Only colour rules", "Too narrow.")],
  k="a11y standard", d=0.35)
S(5, 1, 'strategy_standards', "When is a micro-frontend justified?", [
  ("Independent teams need independent deploys", "Correct."),
  ("Whenever an app has more than three pages in total", "Not a criterion."),
  ("Always", "Overkill."),
  ("Never", "Sometimes fits.")],
  k="mfe justified", d=0.4)
M(5, 2, "Which make a design system succeed? Select all that apply.", ok=[
  ("Dedicated owners", "Correct."),
  ("Versioning and changelog", "Correct."),
  ("Built-in accessibility", "Correct.")], bad=[
  ("No documentation", "Low adoption."),
  ("Forced breaking changes monthly", "Erodes trust.")],
  k="design system success", d=0.35, s=110)
M(5, 3, "Which reduce React upgrade pain? Select all that apply.", ok=[
  ("Good test coverage", "Correct."),
  ("Codemods", "Correct.")], bad=[
  ("Skipping majors for years", "Harder jumps."),
  ("Forking React", "Maintenance burden."),
  ("No tests", "Risky.")],
  k="upgrade pain", d=0.4, s=110)
