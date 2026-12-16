from dsl import L, S, M, R, J
SKILL = 'PRG-014'  # Python programming

L(1,
  know="Core types (int, float, str, list, dict, tuple, set); control flow; functions; indentation; mutability basics; reading files; running scripts; pip.",
  do="Writes and reads short scripts using core types, loops, conditionals and functions.",
  indep="Writes simple scripts with guidance.",
  scope="Small scripts and notebooks.",
  oos="Modules, packaging, testing, classes in depth (L2+).",
  mistakes=["Confusing = and ==", "Indentation errors", "Modifying a list while iterating it", "Integer vs float division confusion"],
  subs=[("Types and values", "Core built-in types."),
        ("Control flow", "if, for, while."),
        ("Functions", "Defining and calling."),
        ("Collections", "Lists, dicts, sets."),
        ("Files and running", "Files, scripts, pip.")])

S(1, 1, 'recall', "What does 7 / 2 return in Python 3?", [
  ("3.5", "Correct: / is true division."),
  ("3", "That's 7 // 2."),
  ("4, because Python rounds half up when dividing integers", "Not how / works."),
  ("An error", "Valid expression.")],
  k="true division", d=0.2, s=35)
S(1, 1, 'recall', "Which type is immutable?", [
  ("tuple", "Correct."),
  ("list", "Mutable."),
  ("dict, as long as its keys are all strings", "Dicts are mutable."),
  ("set", "Mutable (frozenset isn't).")],
  k="immutable tuple", d=0.25, s=35)
S(1, 2, 'recall', "What does this print?", [
  ("0 1 2", "Correct: range(3) is 0, 1, 2."),
  ("1 2 3", "range starts at 0."),
  ("0 1 2 3, since range includes its end value", "End is excluded."),
  ("Nothing", "It loops three times.")],
  k="range output", d=0.25, s=35, code="for i in range(3):\n    print(i, end=' ')", lang="python")
S(1, 2, 'recall', "Which keyword skips to the next loop iteration?", [
  ("continue", "Correct."),
  ("break", "Exits the loop."),
  ("pass, which jumps straight to the next iteration of the loop", "pass does nothing."),
  ("return", "Exits a function.")],
  k="continue", d=0.25, s=35)
S(1, 3, 'recall', "What does a function return if it has no return statement?", [
  ("None", "Correct."),
  ("0", "Not a default."),
  ("The value of the last expression evaluated in its body", "Not in Python."),
  ("An error", "It's valid.")],
  k="implicit none", d=0.3, s=35)
S(1, 3, 'recall', "How do you give parameter 'sep' a default of ','?", [
  ("def f(sep=','):", "Correct."),
  ("def f(sep: ','):", "That's an annotation."),
  ("def f(sep == ','):", "Comparison, invalid here."),
  ("def f(default sep ','):", "Not Python syntax.")],
  k="default param", d=0.25, s=35)
S(1, 4, 'recall', "How do you get the value for key 'city' from dict d, or None if missing?", [
  ("d.get('city')", "Correct."),
  ("d['city']", "Raises KeyError if missing."),
  ("d.find('city'), which returns None when the key is absent", "No such dict method."),
  ("d.city", "Not attribute access.")],
  k="dict get", d=0.3, s=35)
S(1, 4, 'recall', "How do you remove duplicates from a list of hashable items quickly (order not needed)?", [
  ("set(items)", "Correct."),
  ("items.unique()", "No such list method."),
  ("sorted(items), which drops repeated values as it sorts", "Keeps duplicates."),
  ("len(items)", "Counts.")],
  k="set dedupe", d=0.3, s=35)
S(1, 5, 'recall', "Which opens a file and closes it automatically?", [
  ("with open('a.txt') as f:", "Correct: a context manager."),
  ("f = open('a.txt')", "You must close it yourself."),
  ("open('a.txt').autoclose()", "No such method."),
  ("import a.txt", "Not file reading.")],
  k="with open", d=0.3, s=35)
S(1, 5, 'recall', "Which command installs the requests package?", [
  ("pip install requests", "Correct (python -m pip is also common)."),
  ("python requests install", "Not a command."),
  ("import requests --install, run from inside your script", "Not valid."),
  ("pip get requests", "Not a pip command.")],
  k="pip install", d=0.2, s=35)

L(2,
  know="Comprehensions; exceptions; modules and imports; virtual environments; classes and dataclasses; f-strings; pathlib; standard library (json, csv, datetime, collections); basic pytest.",
  do="Writes structured programs with functions, classes, error handling, tests and isolated environments.",
  indep="Builds small tools independently.",
  scope="Team utilities and scripts.",
  oos="Diagnosing tricky behaviour and performance (L3).",
  mistakes=["Bare except", "Global installs", "Mutable default arguments", "No tests"],
  subs=[("Comprehensions", "List and dict comprehensions."),
        ("Errors", "Exceptions."),
        ("Modules and environments", "Imports and venvs."),
        ("Classes", "Classes and dataclasses."),
        ("Standard library and tests", "json, datetime, pytest.")])

S(2, 1, 'apply', "Which builds a list of squares of even numbers in nums?", [
  ("[n*n for n in nums if n % 2 == 0]", "Correct."),
  ("[n*n if n % 2 == 0 for n in nums]", "Syntax error: if-else needs else here."),
  ("[for n in nums: n*n]", "Invalid."),
  ("map(n*n, nums)", "Wrong use of map.")],
  k="list comp filter", d=0.35)
S(2, 1, 'apply', "Which builds a dict of name -> length for names?", [
  ("{n: len(n) for n in names}", "Correct."),
  ("[n: len(n) for n in names]", "Invalid list syntax."),
  ("dict(n, len(n) for n in names)", "Invalid."),
  ("{len(n) for n in names}", "A set of lengths.")],
  k="dict comp", d=0.3, s=35)
S(2, 2, 'apply', "int(user_input) may fail. Which handles only that failure?", [
  ("except ValueError:", "Correct: catch the specific error."),
  ("except:", "Bare except hides everything, even KeyboardInterrupt."),
  ("except Exception as everything_that_could_possibly_go_wrong:", "Too broad."),
  ("finally:", "Runs always; doesn't handle.")],
  k="specific except", d=0.35)
S(2, 2, 'apply', "When does a finally block run?", [
  ("Always, error or not", "Correct."),
  ("Only when no exception was raised in the try block above it", "That's else."),
  ("Only on error", "That's except."),
  ("Never", "It runs.")],
  k="finally", d=0.3, s=35)
S(2, 3, 'apply', "Two projects need different pandas versions. What do you use?", [
  ("A virtual environment per project", "Correct: python -m venv."),
  ("Install both versions globally and hope the right one loads", "Conflicts."),
  ("Uninstall between runs", "Fragile."),
  ("Rename pandas", "Breaks imports.")],
  k="venv", d=0.25, s=35)
S(2, 3, 'apply', "What does if __name__ == '__main__': do?", [
  ("Runs code only when executed directly", "Correct: not on import."),
  ("Makes the module run faster by compiling the block ahead of time", "It has no performance effect."),
  ("Defines the main class", "It's a condition, not a class."),
  ("Imports main.py", "It imports nothing.")],
  k="name main", d=0.35)
S(2, 4, 'apply', "Which defines a simple record class with auto __init__ and __repr__?", [
  ("@dataclass", "Correct (from dataclasses)."),
  ("@staticmethod", "Different purpose."),
  ("@property applied to the class definition", "For attributes."),
  ("@record", "Not built in.")],
  k="dataclass", d=0.3, s=35)
S(2, 4, 'apply', "What is the bug in this function?", [
  ("Mutable default list is shared", "Correct: use None and create inside."),
  ("append can't be used on lists passed into functions", "It can."),
  ("Functions can't have default arguments in Python", "They can."),
  ("Missing return type", "Optional.")],
  k="mutable default", d=0.45, code="def add(item, bucket=[]):\n    bucket.append(item)\n    return bucket", lang="python")
S(2, 5, 'apply', "Which parses a JSON string s into Python objects?", [
  ("json.loads(s)", "Correct."),
  ("json.load(s)", "load reads from a file object."),
  ("json.dumps(s), which turns JSON text into dicts and lists", "That serialises."),
  ("eval(s)", "Unsafe.")],
  k="json loads", d=0.3, s=35)
S(2, 5, 'apply', "In pytest, how is a test function discovered by default?", [
  ("Name starts with test_ in test_*.py", "Correct."),
  ("Any function in any file that contains the assert keyword", "Not the rule."),
  ("Decorated with @test", "Not needed."),
  ("Listed in tests.txt", "pytest doesn't read such a file.")],
  k="pytest discovery", d=0.3, s=35)

L(3,
  know="Names and references; shallow vs deep copy; late binding closures; generators; GIL and concurrency; profiling; floating-point issues; encoding; dependency issues.",
  do="Diagnoses surprising behaviour, performance problems and environment issues.",
  indep="Debugs complex Python independently.",
  scope="Production services and data pipelines.",
  oos="Architecture and standards (L4-L5).",
  mistakes=["Threads for CPU-bound work", "Shallow copy surprises", "Loading huge files into memory"],
  subs=[("References and copying", "Aliasing."),
        ("Closures and generators", "Late binding, laziness."),
        ("Performance", "Profiling and concurrency."),
        ("Environment and data", "Encodings, floats, deps.")])

S(3, 1, 'analyse_debug', "Why does changing b also change a?", [
  ("b is the same list object", "Correct: use a.copy() or list(a)."),
  ("Python copies lists automatically but syncs them afterwards", "No sync exists."),
  ("append is global", "append changes one object, which both names share."),
  ("A bug in Python", "Expected behaviour.")],
  k="alias", d=0.3, s=35, code="a = [1, 2]\nb = a\nb.append(3)\nprint(a)  # [1, 2, 3]", lang="python")
S(3, 1, 'analyse_debug', "copy.copy(grid) on a list of lists; editing grid2[0][0] changes grid too. Why?", [
  ("Shallow copy shares inner lists", "Correct: use copy.deepcopy."),
  ("copy.copy never copies anything and returns the same object", "It copies the outer list."),
  ("Lists can't be nested", "They can."),
  ("Index 0 is protected", "Python has no protected indexes.")],
  k="shallow copy", d=0.4)
S(3, 2, 'analyse_debug', "Why does this print 2 2 2?", [
  ("Closures bind i late", "Correct: use lambda i=i: i."),
  ("Lambdas can only ever return the number two in a list", "They return whatever i is when called."),
  ("range is broken", "range(3) works; binding is the issue."),
  ("print buffers", "Buffering doesn't change values.")],
  k="late binding", d=0.55, code="fs = [lambda: i for i in range(3)]\nprint(*[f() for f in fs])", lang="python")
S(3, 2, 'analyse_debug', "A generator is used twice; the second loop prints nothing. Why?", [
  ("Generators are exhausted after one pass", "Correct."),
  ("The second loop has a syntax error that Python silently ignores", "Python doesn't ignore syntax errors."),
  ("Generators delete their data on purpose after a timeout", "There's no timeout; they're consumed."),
  ("Lists are faster", "Irrelevant.")],
  k="generator exhausted", d=0.4)
S(3, 3, 'analyse_debug', "A CPU-heavy calculation with 8 threads is no faster than 1 thread in CPython. Why?", [
  ("The GIL limits CPU-bound threads", "Correct: use multiprocessing or native code."),
  ("Threads always make Python code slower than running it on one thread", "Helps for I/O."),
  ("The machine has one core", "Not stated."),
  ("Python has no threads", "It does.")],
  k="gil", d=0.45, fact=True)
S(3, 3, 'analyse_debug', "A script is slow and you don't know where. What do you do first?", [
  ("Profile with cProfile", "Correct."),
  ("Rewrite the whole script in another language straight away", "Premature."),
  ("Add print statements everywhere and guess", "Imprecise."),
  ("Buy a faster laptop", "Doesn't find the cause.")],
  k="profile", d=0.3, s=35)
S(3, 3, 'analyse_debug', "Checking 'if x in items' inside a loop over 100,000 items is slow; items is a list. Fix?", [
  ("Make items a set", "Correct: O(1) lookup on average."),
  ("Sort the list before every check so lookups get faster each time", "Still slow."),
  ("Use a tuple", "Same O(n)."),
  ("Use while instead of for", "No change.")],
  k="set lookup", d=0.4)
S(3, 4, 'analyse_debug', "0.1 + 0.2 == 0.3 is False. Why, and what do you use for money?", [
  ("Binary floats are inexact; use Decimal", "Correct."),
  ("Python has a bug in addition that will be fixed in a later version", "It's IEEE 754."),
  ("Use int division", "Not general."),
  ("Round randomly", "Random rounding corrupts money.")],
  k="float money", d=0.35)
S(3, 4, 'analyse_debug', "Reading a CSV raises UnicodeDecodeError. What's likely and what helps?", [
  ("File isn't UTF-8; pass its encoding", "Correct: e.g. encoding='cp1252'."),
  ("The file is too large for Python to read in one call", "Different error."),
  ("CSV module can't read text", "It can."),
  ("Wrong Python version", "Unlikely.")],
  k="encoding", d=0.35)
S(3, 4, 'analyse_debug', "Code works on your laptop but fails in CI with an ImportError for a newer library feature. What's likely?", [
  ("Unpinned dependency versions differ", "Correct: pin with a lock file."),
  ("CI servers can't install any Python packages from the internet", "Usually can."),
  ("Wrong theme", "Themes don't affect imports."),
  ("Python is too fast in CI", "Speed doesn't cause ImportError.")],
  k="unpinned deps", d=0.4)

L(4,
  know="Project structure; packaging (pyproject.toml); dependency management tools; typing and static checks; async vs threads vs processes; testing strategy; code review.",
  do="Designs maintainable Python projects and reviews others' code.",
  indep="Leads Python development for a team.",
  scope="Services and libraries.",
  oos="Organisation standards (L5).",
  mistakes=["No typing on shared code", "async for CPU work", "Tests that hit real services"],
  subs=[("Project structure", "Layout and packaging."),
        ("Concurrency choice", "async, threads, processes."),
        ("Quality tooling", "Typing, linting, tests."),
        ("Review", "Spotting flaws.")])

S(4, 2, 'tradeoff_scenario', "A service makes 5,000 HTTP calls per run. Threads, asyncio or processes?", [
  ("asyncio (or threads) for I/O", "Correct."),
  ("Processes, one per HTTP call, so each call has its own interpreter", "Heavy."),
  ("Sequential calls", "Slow."),
  ("GPU", "Irrelevant.")],
  k="io concurrency", d=0.45)
S(4, 3, 'tradeoff_scenario', "Add type hints and mypy to a shared library?", [
  ("Yes, gradually", "Correct."),
  ("No; type hints change how Python executes and slow it down", "They don't change runtime."),
  ("Only in comments", "Not checkable."),
  ("Rewrite in Java", "Overreach.")],
  k="typing adoption", d=0.4)
S(4, 1, 'tradeoff_scenario', "Team copies utility modules between repos. What do you do?", [
  ("Package it as an internal library", "Correct."),
  ("Keep copying, but email when the files change so others can update", "Drift."),
  ("One giant repo for everything", "Overreach."),
  ("Delete utilities", "Loses code.")],
  k="internal package", d=0.4)
S(4, 4, 'spot_the_flaw', "Review this code. What is the main flaw?", [
  ("Bare except swallows errors", "Correct."),
  ("requests can't be used for GET requests", "It can."),
  ("Timeouts should never be set", "They should."),
  ("Nothing", "Hides failures.")],
  k="bare except flaw", d=0.4,
  code="def fetch(url):\n    try:\n        return requests.get(url, timeout=5).json()\n    except:\n        return {}", lang="python")
S(4, 4, 'spot_the_flaw', "Review this async code. What is the flaw?", [
  ("time.sleep blocks the event loop", "Correct: use await asyncio.sleep."),
  ("async functions can't contain loops", "They can."),
  ("gather can only run two tasks", "No limit."),
  ("Nothing", "Blocks.")],
  k="blocking async flaw", d=0.5,
  code="async def worker(n):\n    time.sleep(1)\n    return n\n\nawait asyncio.gather(*(worker(i) for i in range(100)))", lang="python")
R(4, 1, "Order the setup for a new Python service.", [
  ("pyproject.toml with pinned deps", "Define."),
  ("src layout and tests folder", "Structure."),
  ("Lint, type-check and test in CI", "Quality."),
  ("Build and release", "Ship.")],
  k="service setup order", d=0.4)
R(4, 2, "Order by suitability for CPU-bound parallel work in CPython, best first.", [
  ("multiprocessing / ProcessPoolExecutor", "True parallelism."),
  ("Native extensions releasing the GIL", "Fast where available."),
  ("threading", "GIL-limited."),
  ("asyncio", "For I/O, not CPU.")],
  k="cpu order", d=0.55, fact=True)
M(4, 3, "Which tools improve Python code quality in CI? Select all that apply.", ok=[
  ("A linter such as Ruff", "Correct."),
  ("A type checker such as mypy", "Correct."),
  ("pytest with coverage", "Correct.")], bad=[
  ("Deleting failing tests", "Hides bugs."),
  ("Disabling warnings", "Hides issues.")],
  k="ci quality", d=0.35, s=100)
M(4, 3, "Which are good unit test practices? Select all that apply.", ok=[
  ("Mock external services", "Correct."),
  ("One behaviour per test", "Correct.")], bad=[
  ("Call production APIs", "Flaky, unsafe."),
  ("Depend on test order", "Fragile."),
  ("Share mutable global state", "Fragile.")],
  k="unit tests", d=0.4, s=100)
M(4, 1, "Which belong in pyproject.toml? Select all that apply.", ok=[
  ("Project metadata", "Correct."),
  ("Dependencies", "Correct."),
  ("Tool config like ruff", "Correct.")], bad=[
  ("Secrets", "Never."),
  ("Production data", "Never put data in project config.")],
  k="pyproject", d=0.35, s=100)

L(5,
  know="Language strategy; Python version policy; supply-chain security; platform engineering; performance strategy; skills.",
  do="Sets organisation-wide Python standards and strategy.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise Python estate.",
  oos="Writing code (L1-L3).",
  mistakes=["No version policy", "Unvetted packages", "Python everywhere regardless of fit"],
  subs=[("Version policy", "Upgrades."),
        ("Supply chain", "Package security."),
        ("Fit", "Where Python fits."),
        ("Standards", "Enterprise rules.")])

J(5, 1, 'case_study', "Services run Python 3.7 to 3.13. What policy do you set? Choose and justify.", [
  ("Supported versions with an upgrade schedule", "Correct."),
  ("Let every team stay on whatever version it started on forever", "Security risk."),
  ("Force all to the newest overnight", "Disruptive."),
  ("Ignore", "Risk.")],
  rubric=[("Support window", 2, "Tied to upstream EOL", "Partial", "None"),
          ("Schedule", 2, "Planned upgrades", "Partial", "None"),
          ("Tooling", 1, "CI tests across versions", "Brief", "None")],
  strong="Support only versions still receiving security fixes, schedule upgrades, and test against the next version in CI.",
  weak="Use any.", k="version policy", d=0.5, fact=True)
J(5, 2, 'tradeoff_scenario', "Developers install any PyPI package. How do you manage supply-chain risk? Choose and justify.", [
  ("Proxy, scanning and lock files", "Correct."),
  ("Ban all third-party packages and build everything in-house", "Unworkable."),
  ("Trust PyPI", "Typosquatting risk."),
  ("Annual review", "Too slow.")],
  rubric=[("Controls", 2, "Proxy, scanning", "Partial", "None"),
          ("Reproducibility", 2, "Lock files, hashes", "Partial", "None"),
          ("Enablement", 1, "Fast approvals", "Brief", "None")],
  strong="Route installs through a proxy with vulnerability scanning, require lock files with hashes, and keep approvals fast.",
  weak="Ban packages.", k="supply chain", d=0.55)
J(5, 3, 'case_study', "A latency-critical service in Python misses targets. Rewrite? Choose and justify.", [
  ("Profile first; optimise or rewrite hot paths", "Correct."),
  ("Rewrite the whole service in another language right away", "Costly, maybe unnecessary."),
  ("Accept it", "Misses targets."),
  ("Buy servers", "May not fix latency.")],
  rubric=[("Evidence", 2, "Profiling data", "Partial", "None"),
          ("Options", 2, "Optimise, native, rewrite", "Partial", "None"),
          ("Cost", 1, "Trade-offs", "Brief", "None")],
  strong="Profile, fix hot paths or move them to native code, and rewrite only if data shows Python can't meet the target.",
  weak="Rewrite now.", k="rewrite decision", d=0.55)
J(5, 4, 'tradeoff_scenario', "What Python coding standard do you set? Choose and justify.", [
  ("PEP 8 via formatter, linter and types", "Correct."),
  ("A long custom style guide reviewed by hand in every pull request", "Slow."),
  ("No standard", "Inconsistent."),
  ("Only comments rules", "Too narrow.")],
  rubric=[("Automation", 2, "Formatter, linter", "Partial", "None"),
          ("Typing", 2, "Shared code typed", "Partial", "None"),
          ("Adoption", 1, "Templates", "Brief", "None")],
  strong="Adopt PEP 8 enforced by a formatter and linter, require types on shared code, and ship a project template.",
  weak="Long guide.", k="coding standard", d=0.45)
J(5, 3, 'case_study', "Should Python be the default for new data services? Choose and justify.", [
  ("Default for data; other languages by fit", "Correct."),
  ("Mandate Python for every system, including mobile apps", "Poor fit."),
  ("Ban Python", "Loses ecosystem."),
  ("Let anyone choose anything", "Fragmentation.")],
  rubric=[("Fit", 2, "Data ecosystem strengths", "Partial", "None"),
          ("Limits", 2, "Where other languages fit", "Partial", "None"),
          ("Governance", 1, "Exception process", "Brief", "None")],
  strong="Python suits data work; latency-critical or mobile systems use other languages through an exception process.",
  weak="Python everywhere.", k="language fit", d=0.5)
S(5, 2, 'strategy_standards', "What should the standard require for dependencies?", [
  ("Pinned versions with scanning", "Correct."),
  ("Always install the latest version of everything at deploy time", "Unreproducible."),
  ("No rules", "Risky."),
  ("Manual zip files", "Unmanaged.")],
  k="dependency standard", d=0.35)
S(5, 1, 'strategy_standards', "When should a Python version be retired internally?", [
  ("Before upstream end of life", "Correct."),
  ("Only after a security incident proves it's no longer safe to use", "Too late."),
  ("Never", "Risky."),
  ("When a team asks", "Ad hoc.")],
  k="retire version", d=0.35)
S(5, 4, 'strategy_standards', "What should a Python project template include?", [
  ("Layout, CI, lint, tests", "Correct."),
  ("Only a README file with the project's name and nothing else", "Too thin."),
  ("Secrets", "Never."),
  ("Production data", "Never.")],
  k="project template", d=0.3)
M(5, 2, "Which reduce Python supply-chain risk? Select all that apply.", ok=[
  ("Hash-pinned lock files", "Correct."),
  ("Vulnerability scanning", "Correct."),
  ("Internal package proxy", "Correct.")], bad=[
  ("Installing from random URLs", "Risky."),
  ("Skipping updates", "Unpatched.")],
  k="supply chain controls", d=0.4, s=110)
M(5, 3, "Which signal Python is a poor fit? Select all that apply.", ok=[
  ("Hard real-time latency needs", "Correct."),
  ("Native mobile UI", "Correct.")], bad=[
  ("Data pipelines", "Good fit."),
  ("ML experimentation", "Good fit."),
  ("Automation scripts", "Good fit.")],
  k="poor fit", d=0.45, s=110)
