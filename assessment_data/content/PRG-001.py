from dsl import L, S, M, R, J
SKILL = 'PRG-001'  # Java

L(1,
  know="Classes and objects; primitive vs reference types; String immutability; control flow; methods; arrays and ArrayList; packages; compiling and running with the JDK.",
  do="Writes and reads simple Java classes and programs.",
  indep="Writes simple programs with guidance.",
  scope="Small programs and classes.",
  oos="Collections in depth, exceptions design, streams, concurrency (L2+).",
  mistakes=["Comparing strings with ==", "Confusing int and Integer", "Off-by-one array indexes", "Forgetting a class name must match its file"],
  subs=[("Types", "Primitives and references."),
        ("Strings", "Immutability and comparison."),
        ("Classes and methods", "Basics of OOP."),
        ("Arrays and lists", "Collections basics."),
        ("Toolchain", "javac, java, packages.")])

S(1, 1, 'recall', "Which is a primitive type in Java?", [
  ("int", "Correct."),
  ("Integer", "A wrapper class."),
  ("String", "A class."),
  ("ArrayList, used for growable lists of numbers", "A class.")],
  k="primitive int", d=0.2, s=35)
S(1, 1, 'recall', "What is the default value of an uninitialised int field in a class?", [
  ("0", "Correct (local variables have no default)."),
  ("null", "Primitives can't be null."),
  ("Random memory contents", "Java zero-initialises fields."),
  ("A compile error in every case, even for fields", "Only for locals.")],
  k="field default", d=0.35, s=35)
S(1, 2, 'recall', "How should you compare two strings' contents?", [
  ("a.equals(b)", "Correct."),
  ("a == b", "Compares references."),
  ("a.compare(b) == true, which returns a boolean", "Not a String method."),
  ("a = b", "Assignment.")],
  k="string equals", d=0.25, s=35)
S(1, 2, 'recall', "Why does s.toUpperCase() not change s?", [
  ("Strings are immutable", "Correct: assign the result."),
  ("toUpperCase only works on character arrays", "It works on strings."),
  ("A compiler bug", "Intended."),
  ("s is final", "Not required.")],
  k="string immutable", d=0.3, s=35)
S(1, 3, 'recall', "What does the keyword static on a method mean?", [
  ("It belongs to the class, not an instance", "Correct."),
  ("The method's code can never be changed by any developer", "Not what static means."),
  ("It runs faster", "Not the meaning."),
  ("It's private", "Different modifier.")],
  k="static", d=0.3, s=35)
S(1, 3, 'recall', "What is a constructor?", [
  ("A method that initialises new objects", "Correct: same name as the class."),
  ("A method that deletes objects when they are no longer needed", "That's garbage collection."),
  ("A package", "Not a package."),
  ("An interface", "Different concept.")],
  k="constructor", d=0.2, s=35)
S(1, 4, 'recall', "An array has length 5. What is the last valid index?", [
  ("4", "Correct."),
  ("5", "Out of bounds."),
  ("-1, which Java supports for the last element", "Java has no negative indexing."),
  ("6", "Out of bounds.")],
  k="last index", d=0.2, s=35)
S(1, 4, 'recall', "Which creates a growable list of strings?", [
  ("List<String> l = new ArrayList<>();", "Correct."),
  ("String[] l = new String[];", "Arrays need a size and can't grow."),
  ("List l = String[];", "Invalid."),
  ("ArrayList<string> l = new ArrayList();", "string isn't a Java type.")],
  k="arraylist", d=0.3, s=35)
S(1, 5, 'recall', "A public class Invoice must be in which file?", [
  ("Invoice.java", "Correct."),
  ("invoice.class", "That's compiled output."),
  ("Any .java file in the same folder as the main class", "Name must match."),
  ("Main.java", "Only if it's Main.")],
  k="file name", d=0.25, s=35)
S(1, 5, 'recall', "Which command compiles Hello.java?", [
  ("javac Hello.java", "Correct."),
  ("java Hello.java --compile-only", "Not the compile command."),
  ("jar Hello", "Packages jars."),
  ("run Hello.java", "Not a JDK command.")],
  k="javac", d=0.2, s=35)

L(2,
  know="Collections (List, Set, Map) and choosing between them; equals and hashCode; exceptions (checked vs unchecked, try-with-resources); interfaces and inheritance; generics; streams and lambdas; Optional; build tools (Maven, Gradle); JUnit.",
  do="Builds structured Java applications with collections, exceptions, streams and tests.",
  indep="Builds features independently.",
  scope="Services and libraries.",
  oos="Diagnosing memory, concurrency and performance issues (L3).",
  mistakes=["Overriding equals without hashCode", "Catching Exception broadly", "Not closing resources"],
  subs=[("Collections", "List, Set, Map."),
        ("Exceptions", "Handling and resources."),
        ("OOP", "Interfaces and inheritance."),
        ("Streams and lambdas", "Functional style."),
        ("Build and test", "Maven, Gradle, JUnit.")])

S(2, 1, 'apply', "You need fast lookup of a customer by ID. Which collection?", [
  ("HashMap<String, Customer>", "Correct."),
  ("ArrayList<Customer>, scanned in a loop for each lookup", "O(n) per lookup."),
  ("LinkedList<Customer>", "O(n)."),
  ("Stack<Customer>", "Wrong structure.")],
  k="hashmap", d=0.25, s=35)
S(2, 1, 'apply', "You override equals in a class used as a HashMap key. What else must you override?", [
  ("hashCode", "Correct: equal objects need equal hash codes."),
  ("toString, so that the map can print its keys", "Optional."),
  ("finalize", "Deprecated."),
  ("clone", "Unrelated.")],
  k="hashcode", d=0.35, s=35)
S(2, 2, 'apply', "Which ensures a file reader is closed even if an exception occurs?", [
  ("try-with-resources", "Correct."),
  ("Calling close() at the end of the try block only", "Skipped on exception."),
  ("Setting the reader to null", "Doesn't close it."),
  ("System.gc()", "Not reliable.")],
  k="try with resources", d=0.3, s=35)
S(2, 2, 'apply', "IOException is checked. What does that mean?", [
  ("You must catch or declare it", "Correct."),
  ("It can never be thrown by any standard library method", "It often is."),
  ("It's ignored at runtime", "Checked-ness is a compile-time rule."),
  ("It's an Error", "It's an Exception.")],
  k="checked", d=0.3, s=35)
S(2, 3, 'apply', "Several unrelated classes must provide a calculateFee() method. What do you define?", [
  ("An interface", "Correct."),
  ("A deep inheritance chain from one base class for all of them", "Forces false relationships."),
  ("A static method", "No polymorphism."),
  ("An enum", "Wrong tool.")],
  k="interface", d=0.3, s=35)
S(2, 4, 'apply', "Which stream returns the names of active users?", [
  ("users.stream().filter(User::isActive).map(User::getName).toList()", "Correct (toList since Java 16)."),
  ("users.map(User::getName).filter(User::isActive).collect()", "Lists have no map; filter after map loses the user."),
  ("users.stream().forEach(u -> u.getName())", "Returns nothing."),
  ("users.stream().map(User::getName).filter(User::isActive).toList()", "Filters names, not users.")],
  k="stream filter map", d=0.35, fact=True)
S(2, 4, 'apply', "A finder may not find a user. Which return type signals that clearly?", [
  ("Optional<User>", "Correct."),
  ("User, returning null and documenting it in a comment", "Error-prone."),
  ("List<User> always", "Unclear."),
  ("Object", "Loses typing.")],
  k="optional", d=0.3, s=35)
S(2, 5, 'apply', "Where does Maven declare dependencies?", [
  ("pom.xml", "Correct."),
  ("build.gradle", "That's Gradle."),
  ("package.json, shared with front-end projects", "That's npm."),
  ("MANIFEST.MF", "Jar metadata.")],
  k="pom", d=0.2, s=35)
S(2, 5, 'apply', "In JUnit 5, which annotation marks a test method?", [
  ("@Test", "Correct."),
  ("@UnitTest", "Not JUnit."),
  ("@Run, imported from the org.junit.jupiter package", "Not JUnit."),
  ("@Check", "Not JUnit.")],
  k="junit test", d=0.2, s=35)
S(2, 3, 'apply', "Which describes a Java record?", [
  ("Immutable data carrier with generated methods", "Correct: since Java 16."),
  ("A mutable JavaBean with getters and setters generated", "Records are immutable."),
  ("A database row type", "Not specifically."),
  ("A logging API", "Records are data classes.")],
  k="record", d=0.35, fact=True)

L(3,
  know="JVM memory (heap, stack, GC); memory leaks; thread safety and concurrency utilities; ConcurrentModificationException; autoboxing pitfalls; profiling (JFR, VisualVM); classpath conflicts.",
  do="Diagnoses memory, concurrency and runtime issues and fixes causes.",
  indep="Debugs complex Java independently.",
  scope="Production services.",
  oos="Architecture and standards (L4-L5).",
  mistakes=["HashMap shared across threads", "Integer == comparisons", "Unbounded caches"],
  subs=[("Memory", "Heap and leaks."),
        ("Concurrency", "Threads and safety."),
        ("Runtime pitfalls", "Boxing, iteration."),
        ("Tooling", "Profiling and dependencies.")])

S(3, 1, 'analyse_debug', "A service throws OutOfMemoryError after days; heap dumps show a static Map growing. What's the cause?", [
  ("A static map holds references forever", "Correct: bound or evict."),
  ("The garbage collector is disabled by default in production JVMs", "It's on."),
  ("Too many threads", "Different symptom."),
  ("Strings are immutable", "Unrelated.")],
  k="static map leak", d=0.4)
S(3, 2, 'analyse_debug', "Removing items from an ArrayList inside a for-each loop throws an exception. Which, and fix?", [
  ("ConcurrentModificationException; use removeIf", "Correct."),
  ("NullPointerException; check every element for null first", "Different error."),
  ("StackOverflowError", "Different error."),
  ("No exception occurs", "It does.")],
  k="cme", d=0.35, s=35)
S(3, 2, 'analyse_debug', "A counter incremented by many threads ends lower than expected. Why?", [
  ("count++ isn't atomic", "Correct: use AtomicInteger or locking."),
  ("Threads in Java always run one at a time on one core", "They run in parallel."),
  ("int overflow", "Not at small counts."),
  ("GC removed increments", "GC never alters values.")],
  k="race counter", d=0.4)
S(3, 2, 'analyse_debug', "Two threads hang forever; each holds a lock the other needs. What is it and a fix?", [
  ("Deadlock; acquire locks in a fixed order", "Correct."),
  ("A livelock that resolves itself after a timeout", "They're blocked."),
  ("GC pause", "Temporary."),
  ("Memory leak", "Different.")],
  k="deadlock", d=0.4)
S(3, 3, 'analyse_debug', "Integer a = 1000, b = 1000; a == b is false, yet for 100 it's true. Why?", [
  ("== compares references; small values are cached", "Correct: use equals."),
  ("Integers over 127 are stored as strings internally", "They're Integer objects."),
  ("A JVM bug", "Specified behaviour."),
  ("Overflow", "1000 is far from the limit.")],
  k="integer cache", d=0.5)
S(3, 3, 'analyse_debug', "A method unboxes a null Integer and crashes. Which exception?", [
  ("NullPointerException", "Correct."),
  ("ClassCastException, since null isn't an Integer", "Not this case."),
  ("NumberFormatException", "For parsing strings."),
  ("No exception", "It throws.")],
  k="unboxing npe", d=0.35, s=35)
S(3, 1, 'analyse_debug', "Latency spikes line up with long GC pauses. What do you check?", [
  ("GC logs, heap sizing and collector", "Correct: e.g. G1 or ZGC."),
  ("Network cables in the data centre", "Not indicated."),
  ("Increase log verbosity everywhere", "Adds load."),
  ("Restart nightly", "Masks it.")],
  k="gc pauses", d=0.45)
S(3, 4, 'analyse_debug', "NoSuchMethodError at runtime though code compiled. What is likely?", [
  ("Conflicting dependency versions", "Correct: check the dependency tree."),
  ("A syntax error that the compiler missed", "It compiled."),
  ("Too little memory", "Different error."),
  ("Wrong IDE theme", "Unrelated.")],
  k="classpath conflict", d=0.45)
S(3, 4, 'analyse_debug', "Which tool records low-overhead production profiles of a running JVM?", [
  ("Java Flight Recorder", "Correct."),
  ("javac, run with the -profile flag on the live service", "javac compiles."),
  ("jar", "Packages."),
  ("Maven", "Build tool.")],
  k="jfr", d=0.35, s=35)
S(3, 1, 'analyse_debug', "Thread dumps show hundreds of threads blocked on a JDBC pool. What's likely?", [
  ("Pool exhausted by slow queries or leaks", "Correct."),
  ("The JVM limits applications to ten threads by default", "No such limit."),
  ("Strings too long", "Unrelated."),
  ("GC disabled", "GC doesn't block JDBC pools.")],
  k="pool exhaustion", d=0.45)

L(4,
  know="Framework choices (Spring Boot, Quarkus); modular design; dependency injection; virtual threads; testing strategy; build and dependency management; API design in Java services.",
  do="Designs Java service architecture and reviews others' code.",
  indep="Leads Java development for a team.",
  scope="Services and shared libraries.",
  oos="Organisation strategy (L5).",
  mistakes=["God classes", "Field injection everywhere", "Ignoring virtual threads for blocking I/O"],
  subs=[("Frameworks", "Spring and alternatives."),
        ("Concurrency model", "Platform vs virtual threads."),
        ("Design", "Structure and DI."),
        ("Review", "Spotting flaws.")])

S(4, 2, 'tradeoff_scenario', "A blocking I/O service needs to handle 20,000 concurrent requests on Java 21. What do you consider?", [
  ("Virtual threads", "Correct: cheap threads for blocking I/O."),
  ("A platform thread per request with a 20,000-thread pool", "Heavy memory use."),
  ("Single-threaded loop", "Too slow."),
  ("Rewrite in another language", "Unnecessary.")],
  k="virtual threads", d=0.5, fact=True)
S(4, 1, 'tradeoff_scenario', "Serverless functions in Java suffer slow cold starts. What helps?", [
  ("Native image or a lighter framework", "Correct: e.g. GraalVM, Quarkus."),
  ("Add more dependencies to warm the class loader up faster", "Slower."),
  ("Increase log level", "Unrelated."),
  ("Use bigger jars", "Slower.")],
  k="cold start", d=0.5)
S(4, 3, 'tradeoff_scenario', "Constructor injection or field injection in Spring?", [
  ("Constructor injection", "Correct: immutable, testable."),
  ("Field injection with @Autowired on every field, for brevity", "Harder to test."),
  ("Static singletons", "Hidden dependencies."),
  ("Service locator", "Hidden dependencies.")],
  k="constructor injection", d=0.4)
S(4, 4, 'spot_the_flaw', "Review this code. What is the main flaw?", [
  ("Resource not closed; exception swallowed", "Correct."),
  ("BufferedReader can't wrap a FileReader in Java", "It can."),
  ("Methods can't return a String from inside a try block", "They can."),
  ("Nothing", "Leaks and hides errors.")],
  k="resource flaw", d=0.4,
  code="String read(String p) {\n  try {\n    BufferedReader r = new BufferedReader(new FileReader(p));\n    return r.readLine();\n  } catch (Exception e) {\n    return null;\n  }\n}", lang="java")
S(4, 4, 'spot_the_flaw', "Review this class. What is the main concern?", [
  ("A god class with too many responsibilities", "Correct."),
  ("Classes can't have more than five methods", "No such rule."),
  ("Services can't send email", "They can."),
  ("Nothing", "Hard to maintain.")],
  k="god class", d=0.35,
  code="class OrderService {\n  // 4,800 lines: pricing, tax, PDF generation, email, payment, stock, reporting\n}", lang="java")
R(4, 1, "Order the layers of a typical Spring service, outermost first.", [
  ("Controller", "HTTP layer."),
  ("Service", "Business logic."),
  ("Repository", "Data access."),
  ("Database", "Storage.")],
  k="layer order", d=0.3)
R(4, 3, "Order a refactor of a god class.", [
  ("Add characterisation tests", "Safety net."),
  ("Identify responsibilities", "Plan."),
  ("Extract classes one at a time", "Change."),
  ("Remove dead code", "Clean up.")],
  k="refactor order", d=0.4)
M(4, 3, "Which improve Java code quality? Select all that apply.", ok=[
  ("Static analysis (e.g. SpotBugs)", "Correct."),
  ("Unit tests in CI", "Correct."),
  ("Code reviews", "Correct.")], bad=[
  ("Suppressing all warnings", "Hides problems."),
  ("Catching Throwable everywhere", "Hides failures.")],
  k="java quality", d=0.35, s=100)
M(4, 2, "When do virtual threads help? Select all that apply.", ok=[
  ("Many blocking I/O calls", "Correct."),
  ("Thread-per-request servers", "Correct.")], bad=[
  ("CPU-bound number crunching", "No gain."),
  ("Single-threaded batch math", "No gain."),
  ("Reducing GC pauses", "Unrelated.")],
  k="virtual thread fit", d=0.5, s=100, fact=True)
M(4, 1, "Which reduce dependency conflicts? Select all that apply.", ok=[
  ("A BOM for versions", "Correct."),
  ("Dependency convergence checks", "Correct.")], bad=[
  ("Adding every library version", "Conflicts."),
  ("Shading randomly", "Hides problems."),
  ("Ignoring the tree", "Conflicts persist.")],
  k="dependency conflicts", d=0.45, s=100)

L(5,
  know="JDK version strategy (LTS); framework standards; platform engineering; observability; modernisation of legacy Java; skills.",
  do="Sets organisation Java strategy and standards.",
  indep="Sets direction across the enterprise.",
  scope="Enterprise Java estate.",
  oos="Writing code (L1-L3).",
  mistakes=["Staying on old JDKs", "Framework sprawl", "Big-bang rewrites"],
  subs=[("Version strategy", "LTS upgrades."),
        ("Modernisation", "Legacy apps."),
        ("Platform", "Golden paths."),
        ("Standards", "Rules.")])

J(5, 1, 'case_study', "Half the estate runs Java 8. What do you do? Choose and justify.", [
  ("Plan upgrades to a current LTS", "Correct."),
  ("Leave them, since Java 8 still compiles fine", "Missing features, security and support."),
  ("Rewrite all in another language", "Costly."),
  ("Upgrade everything in one weekend", "Risky.")],
  rubric=[("Policy", 2, "LTS target", "Partial", "None"),
          ("Plan", 2, "Phased by risk", "Partial", "None"),
          ("Tooling", 1, "OpenRewrite, tests", "Brief", "None")],
  strong="Target a current LTS, upgrade in waves by risk, and use automated migration tools with tests.",
  weak="Leave it.", k="jdk upgrade", d=0.5, fact=True)
J(5, 3, 'tradeoff_scenario', "Should you provide a golden-path Java service template? Choose and justify.", [
  ("Yes: framework, observability, CI built in", "Correct."),
  ("No; each team should design its own setup from scratch", "Duplication."),
  ("Only docs", "Less adoption."),
  ("Mandate without support", "Resistance.")],
  rubric=[("Contents", 2, "Defaults built in", "Partial", "None"),
          ("Adoption", 2, "Easy to use", "Partial", "None"),
          ("Maintenance", 1, "Owned", "Brief", "None")],
  strong="A maintained template with framework, logging, tracing and CI makes good defaults the easy path.",
  weak="Teams decide.", k="golden path", d=0.45)
J(5, 2, 'case_study', "A 15-year-old Java monolith slows delivery. Rewrite or modernise? Choose and justify.", [
  ("Modernise incrementally (strangler)", "Correct."),
  ("Rewrite it all from scratch in a single multi-year project", "High risk."),
  ("Leave it", "Delivery stays slow."),
  ("Outsource", "Doesn't fix design.")],
  rubric=[("Approach", 2, "Incremental", "Partial", "None"),
          ("Priorities", 2, "By value", "Partial", "None"),
          ("Risk", 1, "Tests, rollback", "Brief", "None")],
  strong="Strangle the monolith: carve out high-change areas first, behind tests, with rollback.",
  weak="Rewrite.", k="modernise monolith", d=0.55)
J(5, 1, 'tradeoff_scenario', "Teams use Spring, Quarkus, Micronaut and plain Java EE. What do you set? Choose and justify.", [
  ("A default framework with exceptions", "Correct."),
  ("Let every team choose freely forever", "Fragmentation."),
  ("Force a rewrite to one", "Costly."),
  ("Ban frameworks", "Absurd.")],
  rubric=[("Default", 2, "Clear choice", "Partial", "None"),
          ("Exceptions", 2, "Criteria", "Partial", "None"),
          ("Migration", 1, "Opportunistic", "Brief", "None")],
  strong="Pick a default (often Spring Boot), allow exceptions like Quarkus for serverless, and migrate when apps need major work.",
  weak="Free choice.", k="framework default", d=0.5)
J(5, 4, 'case_study', "What Java coding standard do you set? Choose and justify.", [
  ("Automated formatting and static analysis", "Correct."),
  ("A long PDF style guide enforced by reviewers", "Slow."),
  ("None", "Inconsistent."),
  ("Per-team", "Fragmented.")],
  rubric=[("Automation", 2, "Formatter, analysis", "Partial", "None"),
          ("Quality gates", 2, "CI", "Partial", "None"),
          ("Adoption", 1, "Templates", "Brief", "None")],
  strong="Automated formatting and static analysis as CI quality gates, shipped in the template.",
  weak="PDF.", k="java standard", d=0.45)
S(5, 1, 'strategy_standards', "Which JDK versions should production use?", [
  ("Supported LTS releases", "Correct."),
  ("Whatever JDK happened to be installed on each server originally", "Unmanaged."),
  ("Early-access builds", "Unstable."),
  ("Any", "Unmanaged.")],
  k="jdk policy", d=0.3)
S(5, 3, 'strategy_standards', "What should the service template include by default?", [
  ("Health checks, metrics, tracing", "Correct."),
  ("Only a main method that prints Hello World", "Too thin."),
  ("Secrets", "Never."),
  ("Prod data", "Never.")],
  k="template contents", d=0.3)
S(5, 2, 'strategy_standards', "How should legacy modernisation be prioritised?", [
  ("By business value and change frequency", "Correct."),
  ("By the age of each application, oldest first", "Age isn't value."),
  ("Alphabetically", "Arbitrary."),
  ("Randomly", "Arbitrary.")],
  k="modernisation priority", d=0.35)
M(5, 2, "Which support safe legacy modernisation? Select all that apply.", ok=[
  ("Characterisation tests", "Correct."),
  ("Strangler pattern", "Correct."),
  ("Feature flags", "Correct.")], bad=[
  ("Big-bang cutover", "High risk."),
  ("No rollback", "High risk.")],
  k="modernisation support", d=0.4, s=110)
M(5, 1, "Which are risks of old JDKs? Select all that apply.", ok=[
  ("Unpatched security issues", "Correct."),
  ("Missing modern features", "Correct.")], bad=[
  ("Faster startup", "Not a risk."),
  ("Lower licence cost", "Not guaranteed."),
  ("Better hiring", "Usually worse.")],
  k="old jdk risks", d=0.4, s=110)
