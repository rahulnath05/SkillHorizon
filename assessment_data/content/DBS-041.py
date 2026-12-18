from dsl import L, S, M, R, J
SKILL = 'DBS-041'  # Logical data modelling

L(1,
  know="Entities, attributes, identifiers, primary and foreign keys, natural versus surrogate keys, relationship cardinality and optionality, crow's foot notation, first normal form, logical versus physical models.",
  do="Reads an ER diagram correctly and drafts simple entities and relationships from a clear description, with review.",
  indep="Works under a modeller's guidance.",
  scope="Small models of a few entities.",
  oos="Modelling from requirements, 2NF/3NF, subtypes and history (L2).",
  mistakes=["Treating screens or reports as entities", "Confusing the logical model with tables and data types", "Leaving many-to-many relationships unresolved", "Thinking every key must be a number"],
  subs=[("Entities and attributes", "What entities and attributes are; logical versus physical."),
        ("Keys", "Primary, foreign, natural and surrogate keys."),
        ("Relationships", "Cardinality, associative entities and notation."),
        ("Normalisation basics", "First normal form.")])

S(1, 1, 'recall', "In a logical data model, what is an entity?", [
  ("Something the business keeps data about", "Correct: e.g. Customer, Order, Product."),
  ("A single value such as a date or amount stored in a column", "That's an attribute value."),
  ("A screen in the application where data is entered", "Screens aren't entities."),
  ("A database server that stores the tables", "That's infrastructure.")],
  k="entity meaning", d=0.2, s=35)
S(1, 1, 'recall', "Which of these is an attribute of the entity Customer?", [
  ("Date of birth", "Correct: a property describing a customer."),
  ("Order", "Order is a separate entity related to Customer."),
  ("Customer table index", "Indexes are physical design."),
  ("Sales department", "A separate entity or organisational unit.")],
  k="attribute example", d=0.2, s=30)
S(1, 1, 'recall', "What separates a logical data model from a physical one?", [
  ("It ignores the specific database technology", "Correct: no indexes, storage or vendor data types."),
  ("It contains only diagrams and never any definitions", "Logical models carry definitions."),
  ("It is always drawn after the database is built", "Usually before."),
  ("It lists the indexes and partitions for each table", "That's physical design.")],
  k="logical vs physical", d=0.3, s=35)
S(1, 2, 'recall', "What does a primary key do?", [
  ("Uniquely identifies each instance", "Correct: no two instances share it, and it is never empty."),
  ("Links an entity to its parent entity", "That's a foreign key."),
  ("Sorts the data on disk for faster reports", "Physical concern."),
  ("Encrypts the most sensitive attribute", "Unrelated.")],
  k="primary key role", d=0.2, s=30)
S(1, 2, 'recall', "What is a foreign key?", [
  ("An attribute that refers to another entity's key", "Correct: it implements a relationship."),
  ("A key imported from an external system", "Origin isn't what makes it foreign."),
  ("A second primary key kept for backup", "Not a concept."),
  ("A key used only by international customers", "Not a concept.")],
  k="foreign key meaning", d=0.2, s=30)
S(1, 2, 'recall', "Which is a natural key rather than a surrogate key?", [
  ("A vehicle's registration number", "Correct: it has meaning in the real world."),
  ("A system-generated sequence number with no meaning", "That's a surrogate key."),
  ("A random UUID created by the database", "Surrogate."),
  ("A row number assigned during a data load", "Surrogate and unstable.")],
  k="natural key example", d=0.3, s=35)
S(1, 3, 'recall', "'A customer can place many orders; each order belongs to one customer.' What cardinality is this?", [
  ("One-to-many", "Correct: Customer 1 to Order many."),
  ("Many-to-many", "Each order has only one customer."),
  ("One-to-one", "A customer can have many orders."),
  ("Zero-to-zero", "Not a cardinality.")],
  k="one to many", d=0.2, s=30)
S(1, 3, 'recall', "How is a many-to-many relationship (students and courses) normally resolved in a logical model?", [
  ("With an associative entity such as Enrolment", "Correct: it holds a key from each side plus its own attributes."),
  ("By adding a list of course ids to Student", "A repeating group; breaks 1NF."),
  ("By merging Student and Course into one entity", "Mixes two different things."),
  ("By deleting one side of the relationship", "Loses information.")],
  k="associative entity", d=0.3)
S(1, 3, 'recall', "In crow's foot notation, what does the three-pronged 'crow's foot' end mean?", [
  ("Many", "Correct: that end can have many instances."),
  ("Exactly one", "Shown by a single bar."),
  ("Optional", "Shown by a circle."),
  ("A deleted relationship", "Not a notation element.")],
  k="crows foot symbol", d=0.25, s=30)
S(1, 4, 'recall', "What does first normal form (1NF) require?", [
  ("Atomic values and no repeating groups", "Correct: one value per attribute per instance."),
  ("Every entity has a surrogate key", "1NF doesn't require surrogates."),
  ("No attribute depends on another non-key attribute", "That's 3NF."),
  ("Every table has fewer than ten columns", "Not a rule.")],
  k="1NF", d=0.3, s=35)

L(2,
  know="Deriving entities from requirements; 2NF and 3NF; optionality; surrogate versus natural keys; composite keys; recursive relationships; multi-valued attributes; supertypes and subtypes; effective-dated history.",
  do="Builds a normalised logical model from business requirements and explains the key, relationship and history choices.",
  indep="Models a project area alone, with review by a senior modeller.",
  scope="A business area of 10-30 entities.",
  oos="Reviewing others' models for traps and anomalies (L3).",
  mistakes=["Storing repeated product details on order lines", "Ignoring optionality", "Using changeable natural keys as primary keys", "Overwriting history the business needs"],
  subs=[("Modelling from requirements", "Turning statements into entities."),
        ("Key choices", "Surrogate, natural and composite keys."),
        ("Relationship modelling", "Optionality and recursive relationships."),
        ("Normalisation to 3NF", "Removing partial and transitive dependencies."),
        ("History", "Recording changes over time.")])

S(2, 1, 'apply', "'Students enrol on courses; we record the enrolment date and final grade.' Where do date and grade belong?", [
  ("On an Enrolment entity between them", "Correct: they describe the student-course pairing."),
  ("On Student, as last enrolment date and grade", "Loses other courses."),
  ("On Course, as the average grade", "Different fact."),
  ("In a free-text notes attribute on Student", "Unqueryable.")],
  k="enrolment attributes", d=0.35)
S(2, 1, 'apply', "Customers are either people (date of birth) or organisations (registration number), sharing an address and account manager. How do you model this?", [
  ("A Customer supertype with Person and Organisation subtypes", "Correct: shared attributes once, specific ones per subtype."),
  ("Two unrelated entities that duplicate the shared attributes", "Duplicates and breaks shared relationships."),
  ("One entity with every attribute, all of them optional", "Hides rules about which attributes apply."),
  ("A customer_type attribute and nothing else", "Doesn't place the specific attributes.")],
  k="supertype subtype", d=0.5)
S(2, 2, 'apply', "Customers are identified by email, but people change emails. What key design do you choose?", [
  ("A surrogate key, with email unique but changeable", "Correct: stable identity; uniqueness still enforced."),
  ("Email as the primary key, cascading changes everywhere", "Every change ripples through all references."),
  ("Name plus postcode as the primary key", "Not unique and changes too."),
  ("No key, since emails are already unique", "Every entity needs an identifier.")],
  k="unstable natural key", d=0.4)
S(2, 2, 'apply', "Students may retake a course in a later term. What identifies an Enrolment?", [
  ("Student, course and term together", "Correct: student and course alone would block retakes."),
  ("Student and course only", "Blocks the retake."),
  ("Course and term only", "Allows only one student per course per term."),
  ("Grade and term together", "Grades aren't identifiers.")],
  k="composite key retake", d=0.45)
S(2, 3, 'apply', "'Every order must have a customer; a customer may have no orders yet.' How is optionality shown?", [
  ("Mandatory at Customer, optional at the Order end", "Correct: each order needs one customer; customers can have zero orders."),
  ("Optional on both ends of the relationship", "Allows orders with no customer."),
  ("Mandatory on both ends of the relationship", "Forbids new customers with no orders."),
  ("Optionality doesn't belong in logical models", "It's a core part of them.")],
  k="optionality", d=0.45)
S(2, 3, 'apply', "Each employee may have one manager, who is also an employee. How do you model it?", [
  ("A recursive relationship on Employee", "Correct: e.g. a manager key referring to Employee."),
  ("A separate Manager entity copying employee attributes", "Duplicates people who are both."),
  ("A manager_name text attribute", "No integrity; names aren't identifiers."),
  ("A many-to-many relationship between Employee and Department", "Different relationship.")],
  k="recursive relationship", d=0.35)
S(2, 4, 'apply', "OrderLine(order_id, product_id, product_name, quantity) has key (order_id, product_id). Which normal form is broken and how do you fix it?", [
  ("2NF: move product_name to Product", "Correct: it depends on part of the key."),
  ("1NF: split quantity into many attributes", "Quantity is atomic."),
  ("3NF: move quantity to Order", "Quantity depends on the whole key."),
  ("BCNF: merge Product into Order", "Wrong direction.")],
  k="2NF partial dependency", d=0.45)
S(2, 4, 'apply', "Employee(employee_id, name, dept_id, dept_name). What is the 3NF fix?", [
  ("Move dept_name to a Department entity", "Correct: dept_name depends on dept_id, not on the employee."),
  ("Make dept_name part of the employee key", "Doesn't remove the transitive dependency."),
  ("Delete dept_id and keep dept_name", "Loses the reference."),
  ("Split name into first and last name", "Unrelated to 3NF.")],
  k="3NF transitive", d=0.4)
S(2, 4, 'apply', "A customer can have any number of phone numbers, each with a type (mobile, work). How do you model it?", [
  ("A Phone entity related one-to-many to Customer", "Correct: no limit and no repeating group."),
  ("Attributes phone1, phone2 and phone3 on Customer", "Repeating group with a hard limit."),
  ("One phone attribute with numbers comma-separated", "Not atomic; breaks 1NF."),
  ("A Phone entity related one-to-one to Customer", "Allows only one number.")],
  k="multivalued attribute", d=0.35)
S(2, 5, 'apply', "Product prices change, and finance must know the price on any past date. How do you model price?", [
  ("A Price History entity with effective dates", "Correct: each row says when a price applied."),
  ("Overwrite the price attribute on each change", "Loses history."),
  ("Add price_2025 and price_2026 attributes", "Repeating group; grows forever."),
  ("Keep history only in the audit log", "Hard to use as business data.")],
  k="effective dated price", d=0.4)

L(3,
  know="Update, insert and delete anomalies; BCNF; fan and chasm traps; key uniqueness tests; polymorphic references; EAV; intentional snapshots versus redundancy.",
  do="Reviews logical models and schemas, finds anomalies and traps, and proposes corrected structures with reasons.",
  indep="Reviews models for a project and resolves most issues alone.",
  scope="Project and application models.",
  oos="Enterprise patterns, temporal strategy and modelling standards (L4-L5).",
  mistakes=["Calling every duplicate a normalisation error", "Missing fan and chasm traps", "Keys built from names", "EAV for everything"],
  subs=[("Normalisation problems", "Anomalies, repeating groups and BCNF."),
        ("Relationship traps", "Fan traps, chasm traps and wrong cardinality."),
        ("Keys and integrity", "Weak keys and polymorphic references."),
        ("Design patterns", "Snapshots and EAV.")])

S(3, 1, 'analyse_debug', "What problem does this structure have?", [
  ("A repeating group; add an OrderLine entity", "Correct: limits lines to three and complicates queries."),
  ("Too few attributes for an order", "The issue is the repeating group."),
  ("The key should be the order date", "Not unique."),
  ("Quantities must be stored as text", "Data type isn't the structural problem here.")],
  k="repeating group", d=0.3,
  code="Order(order_id PK, order_date,\n      item1_sku, item1_qty,\n      item2_sku, item2_qty,\n      item3_sku, item3_qty)", lang="text")
S(3, 1, 'analyse_debug', "A supplier moved office and staff had to update the address on 4,000 rows of PurchaseLine. What does this reveal?", [
  ("Redundant data causing an update anomaly", "Correct: the address belongs on Supplier."),
  ("A need for more indexes on PurchaseLine", "Indexes don't fix redundancy."),
  ("That addresses should never be stored", "They should be stored once."),
  ("A missing primary key on Supplier", "Not what the symptom shows.")],
  k="update anomaly", d=0.35)
S(3, 1, 'analyse_debug', "Teaching(student, course, instructor), key (student, course). Each instructor teaches exactly one course. What is wrong?", [
  ("It isn't in BCNF: instructor determines course", "Correct: split into (student, instructor) and (instructor, course)."),
  ("It isn't in 1NF because names are repeated", "Values are atomic."),
  ("It needs a surrogate key to be valid", "Surrogates don't fix dependencies."),
  ("Nothing; 3NF is always sufficient", "This is the classic 3NF-but-not-BCNF case.")],
  k="BCNF violation", d=0.65)
S(3, 2, 'analyse_debug', "Department 1:M Employee and Department 1:M Project. Users ask which employees work on which projects. What is wrong?", [
  ("A fan trap; the link is missing", "Correct: add an Assignment between Employee and Project."),
  ("Departments should not have projects", "They can."),
  ("Employee needs a project name attribute", "Limits each employee to one project."),
  ("Nothing; join through Department", "That pairs everyone with everything in the department.")],
  k="fan trap", d=0.55)
S(3, 2, 'analyse_debug', "Branch 1:M Staff, and Staff 0..1:M Property (managed by). Some properties have no manager yet. What can't the model answer?", [
  ("Which branch owns unmanaged properties", "Correct: a chasm trap; relate Branch to Property directly."),
  ("How many staff a branch has", "Answerable."),
  ("Which staff manage which properties", "Answerable."),
  ("The address of each branch", "Answerable.")],
  k="chasm trap", d=0.6)
S(3, 2, 'analyse_debug', "Product has a category_id attribute, but the business says a product can sit in several categories. What is wrong?", [
  ("The relationship is really many-to-many", "Correct: add a ProductCategory associative entity."),
  ("Categories should be free text", "Loses integrity."),
  ("category_id should become the product key", "Nonsense key."),
  ("Products should have no category", "Contradicts the requirement.")],
  k="wrong cardinality", d=0.35)
S(3, 3, 'analyse_debug', "Person is identified by (first_name, last_name, date_of_birth). What is the risk?", [
  ("The key isn't guaranteed unique and can change", "Correct: use a stable identifier."),
  ("Dates can't be part of a key", "They can."),
  ("Three-part keys are not allowed", "Composite keys are allowed."),
  ("Names must be stored in upper case", "Irrelevant.")],
  k="name based key", d=0.3)
S(3, 3, 'analyse_debug', "Comment(comment_id, target_type, target_id), where target_id points to Post or Photo depending on target_type. What is the problem?", [
  ("No foreign key can enforce the reference", "Correct: use separate nullable keys or a common supertype."),
  ("Comments can't belong to photos", "They can."),
  ("target_type should be numeric", "Type isn't the issue."),
  ("It breaks 1NF", "Values are atomic.")],
  k="polymorphic reference", d=0.55)
S(3, 4, 'analyse_debug', "Order stores the delivery address copied from Customer at order time. A reviewer calls it denormalisation. Is it?", [
  ("No, it records the address used on that order", "Correct: a deliberate snapshot."),
  ("Yes, always reference the customer's current address", "History would change when customers move."),
  ("Yes, addresses can't appear on two entities", "No such rule."),
  ("It depends on the number of customers", "Irrelevant.")],
  k="snapshot not redundancy", d=0.55)
S(3, 4, 'analyse_debug', "All product attributes are held in ProductAttribute(product_id, attribute_name, value_text). Which problem will it cause?", [
  ("No typing, constraints or simple queries", "Correct: keep EAV for truly user-defined, sparse attributes."),
  ("It uses too few rows", "It uses many rows."),
  ("Products can't have more than ten attributes", "No limit, which is part of the appeal."),
  ("It forces every attribute to be mandatory", "The opposite.")],
  k="eav issues", d=0.5)

L(4,
  know="Logical versus analytical denormalisation; party/role patterns; bitemporal modelling; derived attributes; reference data management; model review criteria; normal form hierarchy.",
  do="Leads modelling for a programme, chooses patterns that fit, reviews others' models and sets modelling practice.",
  indep="Leads modelling across projects and coaches modellers.",
  scope="Programme or domain-level models.",
  oos="Enterprise-wide model strategy and governance (L5).",
  mistakes=["Denormalising the logical model for reports", "Generic patterns everywhere", "Storing derived values that go stale", "Reference codes hard-coded in apps"],
  subs=[("Modelling trade-offs", "Patterns and their costs."),
        ("Model review", "Finding flaws in proposed models."),
        ("Practice and process", "How good models are built."),
        ("Reference data", "Codes and lookups.")])

S(4, 1, 'tradeoff_scenario', "Report writers want the logical model denormalised so reports need fewer joins. What do you advise?", [
  ("Keep it normalised; denormalise in analytic models", "Correct: the logical model captures meaning; reporting layers optimise reads."),
  ("Denormalise the logical model to match reports", "Bakes report needs into the core model."),
  ("Drop the logical model and model reports directly", "Loses shared business meaning."),
  ("Add every report column to every entity", "Chaos.")],
  k="normalised logical", d=0.45)
S(4, 1, 'tradeoff_scenario', "Many organisations are both customers and suppliers. Party/role pattern, or separate Customer and Supplier entities?", [
  ("Party with roles; harder to read and query", "Correct: one record per organisation, at the cost of abstraction."),
  ("Separate entities, duplicating shared organisations", "Duplicates the same organisation's details."),
  ("One entity with a customer_or_supplier flag", "Can't be both."),
  ("Store suppliers as a type of product", "Nonsense.")],
  k="party role", d=0.55)
S(4, 1, 'tradeoff_scenario', "An insurer must know what a policy said on a date and what the company believed on that date, after back-dated corrections. What do you model?", [
  ("Bitemporal history: valid and recorded time", "Correct: answers both questions; adds complexity."),
  ("Only valid-from and valid-to dates", "Loses what was believed before corrections."),
  ("Overwrite with each correction", "Loses history."),
  ("Nightly full copies of the tables", "Clumsy and lossy between copies.")],
  k="bitemporal", d=0.65)
S(4, 2, 'spot_the_flaw', "Review this proposed key. What is the flaw?", [
  ("Two orders on the same day would clash", "Correct: the key isn't unique."),
  ("Dates should never appear in keys", "They can, if unique."),
  ("Order needs a customer name", "Names don't fix the key."),
  ("customer_id should be optional", "Unrelated.")],
  k="date customer key flaw", d=0.35,
  code="Order(customer_id PK, order_date PK, total, status)", lang="text")
S(4, 2, 'spot_the_flaw', "Review this entity. What is the flaw?", [
  ("Age is derived and goes stale", "Correct: store date_of_birth and derive age."),
  ("Person needs an email attribute", "Not a flaw."),
  ("Names should be one attribute", "Splitting names is fine."),
  ("person_id should be text", "Type choice isn't the issue.")],
  k="derived age flaw", d=0.3,
  code="Person(person_id PK, first_name, last_name, age, city)", lang="text")
R(4, 3, "Order these steps for building a logical model from requirements.", [
  ("Identify entities from requirements and the glossary", "Start with business concepts."),
  ("Define relationships and cardinalities", "Then how they connect."),
  ("Add attributes and identifiers", "Then the detail."),
  ("Normalise and validate with sample data", "Finally check against real cases.")],
  k="modelling steps", d=0.4)
R(4, 3, "Order these normal forms from least to most strict.", [
  ("1NF", "Atomic values."),
  ("2NF", "No partial dependencies."),
  ("3NF", "No transitive dependencies."),
  ("BCNF", "Every determinant is a candidate key.")],
  k="normal form order", d=0.3)
M(4, 3, "Which are good logical modelling practices? Select all that apply.", ok=[
  ("Names taken from the business glossary", "Correct."),
  ("A written definition for each entity", "Correct."),
  ("Recording natural keys even when surrogates exist", "Correct: keeps business uniqueness visible.")], bad=[
  ("Modelling one entity per application screen", "Screens aren't entities."),
  ("Choosing database data types first", "Physical concern."),
  ("Making every attribute optional for flexibility", "Hides rules.")],
  k="modelling practices", d=0.4, s=100)
M(4, 4, "How should reference data such as country or status codes be handled? Select all that apply.", ok=[
  ("Code entities with descriptions", "Correct."),
  ("Effective dates when codes change over time", "Correct."),
  ("A named owner for each code set", "Correct.")], bad=[
  ("Hard-code the codes in each application", "Drifts between apps."),
  ("Free text so users can type anything", "No consistency.")],
  k="reference data", d=0.4, s=100)
M(4, 2, "Which checks belong in a logical model review? Select all that apply.", ok=[
  ("Every many-to-many relationship is resolved", "Correct."),
  ("Every entity has an identifier", "Correct."),
  ("Optionality is defined for each relationship", "Correct.")], bad=[
  ("Each entity has under 20 attributes", "Arbitrary."),
  ("Indexes are defined for every attribute", "Physical concern.")],
  k="model review checks", d=0.35, s=100)

L(5,
  know="Conceptual, logical and physical layers; enterprise and canonical models; business glossaries; industry reference models; model governance and ownership; merger integration of definitions.",
  do="Sets enterprise modelling strategy, standards and governance, and resolves cross-domain definition conflicts.",
  indep="Sets direction for modelling across the organisation.",
  scope="Enterprise-wide data models and definitions.",
  oos="Modelling individual projects (L2-L4).",
  mistakes=["Boiling the ocean with a big-bang enterprise model", "Canonical models for everything", "No owner for definitions", "Adopting reference models wholesale"],
  subs=[("Enterprise model strategy", "How to build enterprise models."),
        ("Integration and canonical models", "Shared models between systems."),
        ("Definitions and semantics", "Agreeing meaning."),
        ("Governance and ownership", "Who owns models and how."),
        ("Standards", "Notation, naming and tooling.")])

J(5, 1, 'case_study', "The CIO wants a complete enterprise data model before any new projects start. What do you propose? Choose and justify.", [
  ("A light conceptual model, detailed one domain at a time", "Correct: delivers value early and grows with projects."),
  ("Model every entity in the company first, over 18 months", "Outdated before it's finished; blocks projects."),
  ("Skip enterprise modelling entirely", "Loses shared meaning."),
  ("Buy a vendor model and impose it as is", "Rarely fits without tailoring.")],
  rubric=[("Incremental approach", 2, "Explains why big-bang enterprise models fail", "Partial", "None"),
          ("Link to delivery", 2, "Models grow through real projects", "Vague", "None"),
          ("Governance", 1, "Owners, review, glossary", "Brief", "None")],
  strong="Big-bang enterprise models go stale before they're used. I'd agree a one-page conceptual model of core concepts and a glossary, then detail each domain as projects touch it, reviewed against the shared core.",
  weak="Model everything first.", k="enterprise model approach", d=0.5)
J(5, 2, 'tradeoff_scenario', "Integration teams want one canonical model that every system message must use. What do you recommend? Choose and justify.", [
  ("Canonical only for core shared concepts", "Correct: shared meaning where it matters; domains keep autonomy."),
  ("A canonical model for every field in every message", "Huge, slow to change, everyone waits on it."),
  ("No shared definitions at all", "Every integration re-maps meaning."),
  ("Use the largest system's model as canonical", "Couples everyone to one vendor's design.")],
  rubric=[("Scope judgement", 2, "Limits canonical scope to shared concepts", "Partial", "None"),
          ("Change cost", 2, "Discusses versioning and change bottlenecks", "Partial", "None"),
          ("Mechanism", 1, "Contracts, schemas, mapping ownership", "Brief", "None")],
  strong="A canonical model for everything becomes a bottleneck. I'd define canonical shapes for core concepts like Customer, Product and Order with versioning, and let domains use their own contracts elsewhere.",
  weak="Yes, one model.", k="canonical scope", d=0.6)
J(5, 3, 'case_study', "After a merger, the two companies define 'active customer' differently and board reports conflict. What do you do? Choose and justify.", [
  ("Agree glossary definitions with an owner, then map", "Correct: one approved definition (or named variants), owned and mapped."),
  ("Pick the larger company's definition silently", "Hides the conflict."),
  ("Report both numbers side by side forever", "Confuses decisions."),
  ("Let each report author decide", "Keeps the conflict.")],
  rubric=[("Business ownership", 2, "Gets a business owner to decide", "IT-only decision", "None"),
          ("Explicit variants", 2, "Names variants if both are needed", "Partial", "None"),
          ("Implementation", 1, "Glossary, model and mapping updates", "Brief", "None")],
  strong="This is a business decision, so the commercial owner should choose the definition, or approve named variants if both are needed. It goes into the glossary, the models map to it, and reports label which one they use.",
  weak="Use ours.", k="conflicting definitions", d=0.5)
J(5, 4, 'tradeoff_scenario', "Should data models be owned by a central architecture team or by domain teams? Choose and justify.", [
  ("Domains own models under central standards and review", "Correct: knowledge sits in domains; standards keep coherence."),
  ("A central team models everything for everyone", "Bottleneck and far from the business."),
  ("Each team models without standards", "Inconsistent definitions."),
  ("Vendors own all models", "Loses control of meaning.")],
  rubric=[("Federated reasoning", 2, "Balances domain knowledge and consistency", "Partial", "None"),
          ("Mechanisms", 2, "Standards, reviews, shared core", "Partial", "None"),
          ("Capability", 1, "Training and community", "Brief", "None")],
  strong="Domains know their data, so they should model it, but under shared naming, notation and core definitions, with a light central review for cross-domain concepts.",
  weak="Central team.", k="model ownership", d=0.5)
J(5, 1, 'case_study', "A vendor offers an industry reference data model for banking. Should you adopt it? Choose and justify.", [
  ("Use it as an accelerator and tailor it", "Correct: saves effort but needs fitting to your business."),
  ("Adopt every entity exactly as delivered", "Much won't fit and becomes clutter."),
  ("Reject it because it wasn't built in-house", "Throws away proven patterns."),
  ("Hand it to developers as the database design", "It's a logical reference, not a physical design.")],
  rubric=[("Value", 2, "Explains what reference models provide", "Partial", "None"),
          ("Tailoring", 2, "Subsets and adapts with governance", "Partial", "None"),
          ("Risks", 1, "Over-generic design, licence cost", "Brief", "None")],
  strong="Reference models capture proven patterns, so I'd use the relevant subset as a starting point and adapt names and scope to our business.",
  weak="Adopt it.", k="reference model adoption", d=0.5)
S(5, 5, 'strategy_standards', "What should the modelling notation and tooling standard require?", [
  ("One notation, models versioned and linked to the glossary", "Correct: consistent, traceable models."),
  ("Any notation, as long as diagrams look tidy", "Inconsistent."),
  ("Models only in slide decks", "Not maintainable."),
  ("Models kept on each modeller's laptop", "Not shared.")],
  k="notation tooling standard", d=0.35)
S(5, 5, 'strategy_standards', "Which naming standard is best for logical entities and attributes?", [
  ("Business terms from the glossary, no abbreviations", "Correct: readable by business and IT."),
  ("Short technical codes such as CUST_ADR_TXT", "Hard for the business."),
  ("Whatever the source system calls them", "Inconsistent."),
  ("Names in the database vendor's reserved words", "Causes errors.")],
  k="naming standard", d=0.3)
S(5, 3, 'strategy_standards', "Where should the authoritative definition of a business concept live?", [
  ("In the glossary, linked to the conceptual model", "Correct: physical models derive from it."),
  ("In the physical database comments only", "Too technical and scattered."),
  ("In each report's footnotes", "Inconsistent."),
  ("In the head of the longest-serving analyst", "Not durable.")],
  k="definition source", d=0.35)
M(5, 4, "Which belong in data model governance? Select all that apply.", ok=[
  ("Named owners for core concepts", "Correct."),
  ("A review step for changes to shared entities", "Correct."),
  ("Version history of models", "Correct.")], bad=[
  ("Approval of every column by the CIO", "Bottleneck."),
  ("Freezing models permanently once approved", "Models must evolve.")],
  k="model governance", d=0.4, s=110)
M(5, 2, "Which signs show an enterprise modelling programme is working? Select all that apply.", ok=[
  ("New projects reuse shared core entities", "Correct."),
  ("Fewer conflicting definitions in reports", "Correct."),
  ("Integration mappings get faster to build", "Correct.")], bad=[
  ("The model diagram keeps getting bigger", "Size isn't value."),
  ("More modelling meetings are held", "Activity isn't outcome.")],
  k="modelling outcomes", d=0.45, s=110)
