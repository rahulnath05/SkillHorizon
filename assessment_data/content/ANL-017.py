from dsl import L, S, M, R, J
SKILL = 'ANL-017'  # DAX

# ---------------- L1 Awareness ----------------
L(1,
  know="What a measure is and how it differs from a calculated column; basic aggregations (SUM, AVERAGE, COUNTROWS, DISTINCTCOUNT, DIVIDE); that visuals, slicers and filters set a filter context; 'Table'[Column] syntax; what BLANK means; how filters flow along one-to-many relationships.",
  do="Writes simple explicit measures such as Total Sales = SUM(Sales[Amount]); reads an existing measure and explains what it shows in a visual.",
  indep="Follows examples and guidance; needs help with CALCULATE, iterators or time intelligence.",
  scope="One star-schema model built by someone else; simple measures on a single fact table.",
  oos="CALCULATE with filter arguments, iterators such as SUMX, time intelligence, variables, ALL/REMOVEFILTERS (L2).",
  mistakes=["Building calculated columns where a measure is needed", "Dividing with / and getting errors on zero", "Expecting a measure to show the same number in every row of a visual", "Forgetting the quotes around table names that contain spaces", "Assuming filters flow from the fact table to dimensions"],
  subs=[("Measures and calculated columns", "When each is evaluated and stored."),
        ("Basic aggregation functions", "SUM, COUNTROWS, DISTINCTCOUNT, DIVIDE and BLANK results."),
        ("Filter context basics", "How visuals and slicers change a measure's result."),
        ("Syntax and operators", "Referencing tables and columns, the & and && operators."),
        ("Relationships in the model", "How filters flow from dimensions to facts.")])

S(1, 1, 'recall', "What is the key difference between a measure and a calculated column in DAX?", [
  ("A measure is computed at query time in context; a calculated column at refresh, per row", "Correct: A measure is calculated at query time in the current filter context; a calculated column is computed row by row at refresh and stored in the model. This timing difference drives when to use each."),
  ("A measure is stored in the model; a calculated column is calculated when a visual asks for it", "This is the reverse of how they work."),
  ("Measures can only use SUM; calculated columns can use any function", "Measures can use the whole DAX function library."),
  ("There is no difference; they are two names for the same thing", "They differ in evaluation time, context and storage.")],
  k="measure vs calculated column", d=0.3)
S(1, 1, 'recall', "When is the value of a calculated column computed?", [
  ("When the data model is refreshed, once for each row", "Correct: calculated columns are materialised at refresh."),
  ("Every time a user clicks a slicer", "Slicers change measure results, not stored column values."),
  ("Only when the column is placed on a visual", "Calculated columns exist even if no visual uses them."),
  ("When the report is exported to PDF", "Export does not trigger column calculation.")],
  k="calculated column timing", d=0.3, s=35)
S(1, 2, 'recall', "What does DISTINCTCOUNT(Sales[CustomerKey]) return?", [
  ("The number of different customer keys in the current filter context", "Correct: each unique value is counted once."),
  ("The number of rows in the Sales table", "That is COUNTROWS(Sales)."),
  ("The sum of all customer key values", "That would be SUM, which makes no sense for keys."),
  ("The number of customers in the Customer table, ignoring filters", "It counts values in Sales and respects filters.")],
  k="DISTINCTCOUNT", d=0.25, s=35)
S(1, 2, 'recall', "Why is DIVIDE([Profit], [Sales]) usually preferred over [Profit] / [Sales]?", [
  ("It handles division by zero, returning BLANK or a chosen value", "Correct: DIVIDE returns BLANK (or an alternate result you choose) when the denominator is zero, instead of an infinity or error. It handles divide-by-zero safely."),
  ("DIVIDE rounds the result to two decimals", "DIVIDE does not round; formatting does that."),
  ("The / operator is not supported in DAX", "/ is supported; it just does not protect against zero."),
  ("DIVIDE automatically converts the result to a percentage", "The format string controls percentage display.")],
  k="DIVIDE safe division", d=0.3, s=35)
S(1, 3, 'recall', "Total Sales = SUM(Sales[Amount]) shows a different value in each row of a matrix with Year on rows. Why?", [
  ("Each row's Year becomes a filter on Sales (filter context)", "Correct: Each row's Year filters the Sales data (the filter context), so the measure is re-evaluated per year. The visual's row headers become filters for the measure."),
  ("The measure is stored separately for each year at refresh", "Measures are not stored; they are calculated at query time."),
  ("SUM always groups by the first column in the model", "SUM has no grouping of its own; context does the slicing."),
  ("The matrix runs a different measure for each year", "It is the same measure in a different context.")],
  k="visual row filter context", d=0.35)
S(1, 3, 'recall', "A user selects 'West' in a Region slicer. What happens to the Total Sales measure in a card visual on the same page?", [
  ("It shows West sales only", "Correct: It shows sales for West only, because the slicer adds a filter to the context. Slicers add filters that measures respect."),
  ("It keeps showing total sales for all regions", "Not unless the measure deliberately removes that filter, or interactions are switched off."),
  ("It shows an error, because cards cannot be filtered", "Cards respect filters like any other visual."),
  ("It shows the sales of every region except West", "A slicer selection includes the chosen value, not excludes it.")],
  k="slicer filter context", d=0.2, s=35)
S(1, 4, 'recall', "How do you reference the Amount column of a table named 'Online Sales' in DAX?", [
  ("'Online Sales'[Amount]", "Correct: table names with spaces need single quotes; columns go in square brackets."),
  ("[Online Sales].[Amount]", "Square brackets around the table name are not valid DAX."),
  ("\"Online Sales\"[Amount]", "Double quotes make a text string, not a table reference."),
  ("Online Sales.Amount", "DAX does not use dot notation for columns.")],
  k="table column reference syntax", d=0.3, s=35)
S(1, 4, 'recall', "Which operator joins two text values in DAX, for example a first and a last name?", [
  ("& (ampersand)", "Correct: [First] & \" \" & [Last] concatenates text."),
  ("+ (plus)", "+ tries numeric addition and fails on text."),
  ("&& (double ampersand)", "&& is a logical AND."),
  ("|| (double pipe)", "|| is a logical OR in DAX.")],
  k="text concatenation operator", d=0.3, s=30)
S(1, 5, 'recall', "In a star schema with a one-to-many relationship from Product to Sales (single direction), which way do filters flow by default?", [
  ("From Product (one side) to Sales (many side)", "Correct: From Product (the one side) to Sales (the many side). Dimension filters reach the fact table."),
  ("From Sales to Product", "Not by default; that needs bidirectional filtering."),
  ("Both ways, always", "Bidirectional is an optional setting, not the default."),
  ("Filters do not cross relationships at all", "Relationships exist so that filters can flow.")],
  k="relationship filter direction", d=0.3, s=35)
S(1, 5, 'recall', "Total Sales = SUM(Sales[Amount]). What does it return for a product that had no sales in the selected month?", [
  ("BLANK", "Correct: no rows in context gives BLANK, which visuals usually hide."),
  ("An error", "An empty context is normal and does not raise an error."),
  ("The total of all products", "The product filter still applies."),
  ("The previous month's value", "DAX never carries values over automatically.")],
  k="BLANK when no rows", d=0.3, s=30)

# ---------------- L2 Working ----------------
L(2,
  know="CALCULATE with simple filter arguments, iterators (SUMX, AVERAGEX, FILTER), time intelligence on a marked date table (DATESYTD, SAMEPERIODLASTYEAR), variables (VAR ... RETURN), ALL/REMOVEFILTERS and RANKX.",
  do="Builds the measures a typical report needs: filtered totals, revenue from quantity times price, year-to-date and prior-year comparisons, share of total, and rankings.",
  indep="Writes and tests everyday measures alone; asks for help when results look wrong for reasons they cannot see.",
  scope="A single well-designed star schema; measures for one report or department.",
  oos="Explaining context transition, fixing wrong totals, filter propagation problems and performance (L3).",
  mistakes=["Multiplying two SUMs instead of iterating rows with SUMX", "Using ALL on the whole fact table when only one dimension should be cleared", "Writing time intelligence against the fact table's date column instead of a date table", "Forgetting RETURN after VAR", "Ranking over VALUES instead of ALL"],
  subs=[("CALCULATE with filters", "Adding and combining filter arguments."),
        ("Iterators", "SUMX, FILTER and row-by-row expressions."),
        ("Time intelligence", "Year-to-date and prior-year measures with a date table."),
        ("Variables and readability", "VAR ... RETURN syntax and reuse."),
        ("Removing filters and ranking", "REMOVEFILTERS/ALL for share of total, RANKX.")])

S(2, 1, 'apply', "You need a measure showing sales of red products, whatever colour the user picks in a slicer. Which is correct?", [
  ("Red Sales = CALCULATE([Total Sales], Product[Color] = \"Red\")", "Correct: the filter argument replaces any filter on Product[Color]."),
  ("Red Sales = [Total Sales] * (Product[Color] = \"Red\")", "A measure cannot refer to a bare column like this."),
  ("Red Sales = FILTER([Total Sales], Product[Color] = \"Red\")", "FILTER takes a table, not a measure."),
  ("Red Sales = SUM(Sales[Amount], Product[Color] = \"Red\")", "SUM takes a single column and no filter arguments.")],
  k="CALCULATE colour filter", d=0.3)
S(2, 1, 'apply', "What does CALCULATE([Total Sales], Product[Color] = \"Red\", Product[Color] = \"Blue\") return?", [
  ("BLANK, because the two filters are combined with AND", "Correct: BLANK, because both filter arguments apply together (AND) and no product is both red and blue. CALCULATE intersects its filter arguments."),
  ("Sales of red and blue products combined", "That needs one argument such as Product[Color] IN {\"Red\", \"Blue\"}."),
  ("Sales of blue products, because the last filter wins", "CALCULATE does not override arguments in order."),
  ("An error, because a column cannot be filtered twice", "It is valid DAX; it just returns an empty result.")],
  k="CALCULATE filters are ANDed", d=0.55)
S(2, 2, 'apply', "The Sales table has Quantity and Unit Price per row. Which measure correctly calculates revenue?", [
  ("Revenue = SUMX(Sales, Sales[Quantity] * Sales[Unit Price])", "Correct: SUMX multiplies on each row, then adds up."),
  ("Revenue = SUM(Sales[Quantity]) * SUM(Sales[Unit Price])", "Multiplying two totals gives a meaningless, much larger number."),
  ("Revenue = SUM(Sales[Quantity] * Sales[Unit Price])", "SUM only accepts a single column reference, not an expression."),
  ("Revenue = CALCULATE(Sales[Quantity] * Sales[Unit Price])", "A bare column expression is not valid inside a measure.")],
  k="SUMX revenue", d=0.35)
S(2, 2, 'apply', "You need total sales from customers whose own total sales exceed 1,000 in the current context. Which measure does this?", [
  ("CALCULATE([Total Sales], FILTER(VALUES(Customer[CustomerKey]), [Total Sales] > 1000))", "Correct: it filters customers by their total, then adds up their sales."),
  ("CALCULATE([Total Sales], Sales[Amount] > 1000)", "This keeps individual sales lines over 1,000, not customers over 1,000."),
  ("IF([Total Sales] > 1000, [Total Sales])", "At total level this tests the grand total, not each customer."),
  ("SUMX(Sales, IF(Sales[Amount] > 1000, Sales[Amount])) -- iterating the fact table row by row", "This also works line by line, not customer by customer.")],
  k="filter customers by measure", d=0.6, s=75)
S(2, 3, 'apply', "With a marked Date table related to Sales, which measure gives year-to-date sales?", [
  ("CALCULATE([Total Sales], DATESYTD('Date'[Date]))", "Correct: DATESYTD returns dates from the start of the year up to the current date in context."),
  ("CALCULATE([Total Sales], YEAR('Date'[Date]) = YEAR(TODAY()))", "This gives the whole current year regardless of the month in context."),
  ("SUMX('Date', [Total Sales] + DATESYTD('Date'[Date]))", "You cannot add a table of dates to a number."),
  ("[Total Sales] + CALCULATE([Total Sales], PREVIOUSMONTH('Date'[Date]))", "This adds just one prior month.")],
  k="year to date", d=0.35)
S(2, 3, 'apply', "Which measure returns sales for the same period in the previous year?", [
  ("CALCULATE([Total Sales], SAMEPERIODLASTYEAR('Date'[Date]))", "Correct: it shifts the dates in context back one year."),
  ("CALCULATE([Total Sales], 'Date'[Year] - 1)", "A filter argument must be a condition or a table, not an arithmetic expression."),
  ("[Total Sales] - 365", "This subtracts 365 from the sales amount."),
  ("CALCULATE([Total Sales], PREVIOUSDAY('Date'[Date]))", "This shifts back one day, not one year.")],
  k="prior year", d=0.3)
S(2, 4, 'apply', "Which measure uses variables correctly to calculate margin %?", [
  ("VAR s = [Total Sales]\nVAR c = [Total Cost]\nRETURN DIVIDE(s - c, s)", "Correct: VAR definitions followed by a single RETURN."),
  ("VAR s = [Total Sales], c = [Total Cost] RETURN DIVIDE(s - c, s)", "Each variable needs its own VAR keyword."),
  ("LET s = [Total Sales]; c = [Total Cost]; DIVIDE(s - c, s)", "LET is not DAX syntax."),
  ("VAR s = [Total Sales]\nVAR c = [Total Cost]\nDIVIDE(s - c, s)", "RETURN is required after the variables.")],
  k="VAR RETURN syntax", d=0.3)
S(2, 4, 'apply', "A measure repeats [Total Sales] three times in a long IF statement. What is the main benefit of storing it in a VAR first?", [
  ("It is evaluated once and reused, so it's clearer and often faster", "Correct: It is evaluated once and reused, which makes the formula easier to read and can avoid repeated calculation. Variables improve readability and often performance."),
  ("Variables make the measure ignore slicers", "Variables are evaluated in the current filter context."),
  ("Variables are stored in the model at refresh like a column", "They exist only while the measure runs."),
  ("It allows the measure to be used in calculated columns only", "Variables can be used in measures and columns alike.")],
  k="VAR benefit", d=0.3, s=45)
S(2, 5, 'apply', "In a table visual by Product with a Year slicer, you need each product's share of total sales for the selected year. Which measure is right?", [
  ("DIVIDE([Total Sales], CALCULATE([Total Sales], REMOVEFILTERS(Product)))", "Correct: it clears only the Product filter, so the year filter stays."),
  ("DIVIDE([Total Sales], CALCULATE([Total Sales], ALL(Sales)))", "ALL(Sales) also clears filters coming from Date, so the denominator covers all years."),
  ("DIVIDE([Total Sales], SUM(Sales[Amount]))", "Numerator and denominator share the same context, so every row shows 100%."),
  ("DIVIDE([Total Sales], CALCULATE([Total Sales], Product[Category] = \"All\"))", "No category is literally called 'All'; this returns BLANK.")],
  k="share of total REMOVEFILTERS", d=0.5)
S(2, 5, 'apply', "In a table visual with one row per product, which measure ranks products by sales across all products?", [
  ("RANKX(ALL(Product[ProductName]), [Total Sales])", "Correct: ALL gives RANKX every product to compare against."),
  ("RANKX(VALUES(Product[ProductName]), [Total Sales])", "Inside each row only one product is visible, so every product ranks 1."),
  ("RANKX([Total Sales], Product[ProductName])", "The arguments are the wrong way round; the first must be a table."),
  ("TOPN(1, Product, [Total Sales])", "TOPN returns a table of the top rows, not a rank number.")],
  k="RANKX ALL", d=0.45)

# ---------------- L3 Practitioner ----------------
L(3,
  know="Row context versus filter context, context transition (CALCULATE and measure references in row context), relationship direction, inactive relationships, ALL vs ALLSELECTED, why variables are constants, date table requirements, fiscal calendars, totals versus row-level logic, and FILTER on large tables.",
  do="Diagnoses measures that show wrong numbers in some cells or totals, fixes them, and explains why; picks USERELATIONSHIP or CROSSFILTER when needed; spots slow patterns.",
  indep="Owns measure quality for a report suite; escalates model redesign decisions.",
  scope="Production semantic models with several fact tables, role-playing dates and tens of millions of rows.",
  oos="Model-wide design trade-offs, performance tuning with server timings, calculation groups, RLS design (L4).",
  mistakes=["Expecting SUM in a calculated column to respect the current row", "Using ALL when the user's slicer should be kept", "Building the date table from fact dates with gaps", "Applying a threshold at total level instead of per row", "Using FILTER over a whole fact table when a column predicate would do"],
  subs=[("Row context and context transition", "Calculated columns, CALCULATE and implicit context transition."),
        ("Relationships and filter propagation", "Inactive relationships, filter direction, USERELATIONSHIP, CROSSFILTER."),
        ("Filter modifiers and variables", "ALL vs ALLSELECTED, and variables as constants."),
        ("Time intelligence pitfalls", "Date table requirements and fiscal years."),
        ("Totals, granularity and performance", "Wrong totals and slow filter patterns.")])

S(3, 1, 'analyse_debug', "This calculated column on the Customer table shows the same grand total on every customer row. Why, and what fixes it?", [
  ("Row context alone doesn't filter Sales; wrap it in CALCULATE for context transition", "Correct: A calculated column has a row context but no filter context, so SUM sees the whole Sales table. Wrap it in CALCULATE (or reference a measure) to trigger context transition. CALCULATE turns the current row into a filter on Sales through the relationship."),
  ("The relationship between Customer and Sales is inactive", "Even with an active relationship, row context alone does not filter Sales."),
  ("SUM cannot be used in calculated columns", "SUM is allowed; it just ignores the row context."),
  ("Calculated columns are evaluated only once, for the first row, and the value is copied down", "They are evaluated for every row.")],
  k="calc column context transition", d=0.5,
  code="Customer Sales = SUM(Sales[Amount])   -- calculated column on Customer", lang="dax")
S(3, 1, 'analyse_debug', "The Sales table has two identical rows (same product, date, quantity and amount = 50). The calculated column LineSales = [Total Sales] shows 100 on both rows. Why?", [
  ("Context transition filters on every column, so identical rows match each other", "Correct: Referencing a measure triggers context transition, which filters on all column values of the row; both identical rows match, so each sees 100. Without a unique key, context transition cannot tell duplicate rows apart."),
  ("[Total Sales] is cached from the previous row", "Measures are not cached row to row like this."),
  ("A calculated column referencing a measure always doubles it because it is evaluated twice", "There is no such rule; the duplicate rows cause it."),
  ("The model has a bidirectional relationship", "Relationship direction does not explain duplicate rows matching each other.")],
  k="context transition duplicate rows", d=0.75)
S(3, 2, 'analyse_debug', "Sales has OrderDate (active) and ShipDate (inactive) relationships to Date. This 'Sales by Ship Date' measure shows exactly the same numbers as Total Sales. Why?", [
  ("The inactive ShipDate relationship needs USERELATIONSHIP to be used", "Correct: CALCULATE does nothing here; the active OrderDate relationship is still used. Add USERELATIONSHIP(Sales[ShipDate], 'Date'[Date]) as a filter argument. Inactive relationships are only used when USERELATIONSHIP activates them."),
  ("Two relationships to the same table are not allowed", "Role-playing relationships are allowed; only one can be active."),
  ("The ShipDate column must be text", "Date columns are the right type for a date relationship."),
  ("Time intelligence functions are required for ship dates", "No time intelligence is needed, just the right relationship.")],
  k="USERELATIONSHIP inactive", d=0.45,
  code="Sales by Ship Date = CALCULATE([Total Sales])", lang="dax")
S(3, 2, 'analyse_debug', "Relationships: Customer 1-* Sales *-1 Product, both single direction. A slicer on Customer[Country] has no effect on 'Products Sold = COUNTROWS(Product)'. Why?", [
  ("The filter reaches Sales but does not flow on from Sales to Product", "Correct: The Country filter flows Customer → Sales but not on from Sales → Product, so Product is never filtered. Count through the fact instead, e.g. DISTINCTCOUNT(Sales[ProductKey]), or use CROSSFILTER in CALCULATE. Single-direction filters stop at the fact table."),
  ("COUNTROWS ignores all slicers", "COUNTROWS respects the filters that reach its table."),
  ("The slicer must use Sales[Country] instead", "Putting attributes on the fact table works against the star schema and is not the fix."),
  ("Product needs a calculated column holding Country before a Customer slicer can affect it", "Copying Country into Product is meaningless, since products are sold in many countries.")],
  k="filter direction fact to dimension", d=0.55)
S(3, 3, 'analyse_debug', "A visual shows each category's % of total, but when the user filters to 3 categories in a slicer, the percentages add up to only 40%. The business wants them to add up to 100% of what is selected. What is wrong?", [
  ("ALL ignores the slicer; use ALLSELECTED for the denominator", "Correct: ALL ignores the slicer, so the denominator is every category. Use ALLSELECTED(Product[Category]) to keep the user's selection. ALLSELECTED clears the visual's row filter but keeps outer slicer filters."),
  ("DIVIDE should be replaced by /", "Division is not the issue; the denominator's context is."),
  ("Category needs a sort-by column", "Sort order does not change the values."),
  ("The measure needs KEEPFILTERS around [Total Sales]", "KEEPFILTERS is not the tool for widening the denominator to the selection.")],
  k="ALL vs ALLSELECTED", d=0.5,
  code="Cat % = DIVIDE([Total Sales], CALCULATE([Total Sales], ALL(Product[Category])))", lang="dax")
S(3, 3, 'analyse_debug', "This measure is meant to return sales across all products, but it returns the same value as [Total Sales] for each product. Why?", [
  ("The variable is already a fixed value, so CALCULATE cannot change it", "Correct: Variables are evaluated once where they are defined, so CurrentSales is already a fixed number; CALCULATE cannot change it. Put [Total Sales] inside the CALCULATE. Variables are constants, not formulas."),
  ("REMOVEFILTERS cannot be used on a dimension table, only on the fact table it filters", "REMOVEFILTERS works on tables and columns, dimensions included."),
  ("RETURN must come before VAR", "VAR comes first; that is not the problem."),
  ("CALCULATE needs at least two filter arguments", "One filter argument is fine.")],
  k="VAR is constant", d=0.6,
  code="All Product Sales =\nVAR CurrentSales = [Total Sales]\nRETURN CALCULATE(CurrentSales, REMOVEFILTERS(Product))", lang="dax")
S(3, 4, 'analyse_debug', "The prior-year measure returns blanks or wrong values for some months. The date table was created with DateTbl = VALUES(Sales[OrderDate]). What is the root cause?", [
  ("The date table has gaps; time intelligence needs every date of each year", "Correct: Time intelligence needs a contiguous date table covering whole years; one built from order dates has gaps (days with no sales). Use CALENDAR/CALENDARAUTO or a date dimension and mark it as the date table. SAMEPERIODLASTYEAR and similar functions need every day."),
  ("SAMEPERIODLASTYEAR only works with fiscal years", "It works with calendar dates in general."),
  ("VALUES returns text, so the dates are not recognised as dates by time-intelligence functions", "VALUES keeps the column's data type."),
  ("Prior-year measures require DirectQuery", "The storage mode is unrelated.")],
  k="contiguous date table", d=0.5)
S(3, 4, 'analyse_debug', "The company's fiscal year runs July to June, but this YTD measure resets every January. What is the fix?", [
  ("TOTALYTD([Total Sales], 'Date'[Date], \"06-30\")", "Correct: Pass the fiscal year-end date: TOTALYTD([Total Sales], 'Date'[Date], \"06-30\"). The year_end_date argument shifts the YTD reset to 1 July."),
  ("Replace TOTALYTD with TOTALQTD", "That resets every quarter."),
  ("Sort the Date table by fiscal month", "Sorting affects display, not the YTD calculation."),
  ("Add 6 months to every date in the Date table", "That corrupts the calendar for every other measure.")],
  k="fiscal YTD year end", d=0.45,
  code="Sales YTD = TOTALYTD([Total Sales], 'Date'[Date])", lang="dax")
S(3, 5, 'analyse_debug', "In a table by salesperson, each row shows the right bonus, but the Total row shows 0 even though several people earn a bonus. Why?", [
  ("At the total, the IF tests the team total once instead of each person", "Correct: At the total level, [Total Sales] is the team total and the IF is evaluated once on it, not per person. Iterate: SUMX(VALUES(Salesperson[Name]), <bonus logic>). Totals are a separate evaluation in a wider context, not the sum of the visible rows."),
  ("Totals in Power BI always show 0 for measures that contain IF, by design of the total row", "Totals show whatever the measure returns in the total context."),
  ("The threshold must be written as 50000.00", "The number format of the literal does not matter."),
  ("Totals ignore measures that multiply", "Multiplication works at any level.")],
  k="wrong total row", d=0.5,
  code="Bonus = IF([Total Sales] > 50000, [Total Sales] * 0.05, 0)", lang="dax")
S(3, 5, 'analyse_debug', "On a 200-million-row Sales table, this measure is very slow. What is the best rewrite?", [
  ("CALCULATE([Total Sales], Product[Color] = \"Red\")", "Correct: CALCULATE([Total Sales], Product[Color] = \"Red\"), which filters the small Product column and lets the relationship filter Sales. A column predicate on the dimension avoids iterating 200 million rows."),
  ("Use FILTER(ALL(Sales), RELATED(Product[Color]) = \"Red\") instead", "Still iterates the whole fact table, and now also ignores the other filters."),
  ("Wrap the measure in IFERROR", "Error handling does not change speed."),
  ("Convert the measure into a calculated column on Sales", "This moves the cost to refresh and stops it responding to slicers.")],
  k="FILTER fact table slow", d=0.55,
  code="Red Sales = CALCULATE([Total Sales], FILTER(Sales, RELATED(Product[Color]) = \"Red\"))", lang="dax")

# ---------------- L4 Advanced ----------------
L(4,
  know="Star schema design for DAX, VertiPaq compression and cardinality, storage engine versus formula engine, DAX Studio server timings, calculation groups, semi-additive measures, dynamic row-level security and its limits, and measure governance.",
  do="Designs semantic models and measure libraries; tunes slow reports; reviews other authors' DAX and models; sets measure standards for a team.",
  indep="Leads model design for a domain and coaches other authors; consults architects on platform choices.",
  scope="Shared semantic models used by many reports and hundreds of users; models over 100 million rows.",
  oos="Enterprise BI platform strategy, organisation-wide metric governance and capacity planning (L5).",
  mistakes=["Flattening everything into one wide table", "Duplicating dozens of time-intelligence variants instead of using calculation groups", "Summing a balance across dates", "Filtering only the fact table in RLS and leaving dimensions exposed", "Treating hidden columns as a security control"],
  subs=[("Model design for DAX", "Star schema, granularity and date tables."),
        ("Performance optimisation", "Cardinality, VertiPaq, storage vs formula engine, DAX Studio."),
        ("Advanced calculation patterns", "Calculation groups and semi-additive measures."),
        ("Row-level security", "Static and dynamic RLS and their pitfalls."),
        ("Measure governance", "Reviewing, certifying and standardising measures.")])

S(4, 1, 'tradeoff_scenario', "A team plans to load a 60-million-row sales extract as one wide flat table (with every customer, product and store attribute) because 'it is simpler'. What do you advise?", [
  ("Model a star schema: a narrow fact table plus dimension tables", "Correct: Model a star schema: a narrow fact table with keys and numbers, plus separate dimension tables. Better compression, simpler DAX, correct filter behaviour and reuse across facts."),
  ("Keep the flat table, because DAX works best with one table", "Wide flat tables compress badly and make many patterns harder."),
  ("Split it into one table per column", "Unusable; every query would need dozens of joins."),
  ("Use DirectQuery so the model shape does not matter", "Model shape matters as much, or more, in DirectQuery.")],
  k="star schema vs flat", d=0.4)
S(4, 3, 'tradeoff_scenario', "30 base measures each need YTD, prior-year, YoY % and 9 more time variants. What is the best approach?", [
  ("Create a calculation group with the time-intelligence items applied to any base measure", "Correct: 30 + 12 items to maintain, instead of 360 near-duplicate measures."),
  ("Write all 360 measures by hand and keep them in display folders", "This works but is a maintenance and consistency burden."),
  ("Make users pick time periods with slicers instead of measures", "Slicers alone cannot produce side-by-side comparisons like YoY %."),
  ("Pre-calculate every variant as calculated columns in the fact table so the visuals load faster", "Calculated columns cannot respond to the selected period and bloat the model.")],
  k="calculation groups", d=0.5)
S(4, 3, 'tradeoff_scenario', "An Inventory table holds a daily stock snapshot per product. A monthly visual must show stock on hand at month end, and some days have no snapshot. Which measure fits?", [
  ("CALCULATE(SUM(Inventory[Qty]), LASTNONBLANK('Date'[Date], CALCULATE(SUM(Inventory[Qty]))))", "Correct: a semi-additive measure that takes the last date that has data."),
  ("SUM(Inventory[Qty])", "Adding up daily balances across a month multiplies stock by the number of days."),
  ("AVERAGE(Inventory[Qty])", "An average is not the month-end position."),
  ("CALCULATE(SUM(Inventory[Qty]), LASTDATE('Date'[Date])) -- the last calendar date of the period", "If the final calendar day has no snapshot, this returns BLANK.")],
  k="semi-additive closing balance", d=0.6)
S(4, 4, 'spot_the_flaw', "Review this RLS design. Role 'Regional' has the filter Sales[Region] = LOOKUPVALUE(UserRegion[Region], UserRegion[Email], USERPRINCIPALNAME()). Relationships: Customer 1-* Sales, single direction. What is the main flaw?", [
  ("Filtering only the fact table leaves the Customer dimension visible to everyone", "Correct: The filter sits on the fact table only, so it does not reach Customer: users still see every customer's name and attributes in slicers and tables. Filter the dimension (or a region dimension) so the filter flows down to facts."),
  ("USERPRINCIPALNAME() cannot be used in RLS", "It is the standard function for dynamic RLS."),
  ("LOOKUPVALUE is not allowed in RLS expressions, so the role returns no rows for any user", "It is allowed, although a related security table is often cleaner."),
  ("RLS only works in DirectQuery", "RLS works in Import mode too.")],
  k="RLS on fact only flaw", d=0.6)
S(4, 2, 'spot_the_flaw', "Review this measure, which is slow and gives numbers finance does not recognise. What is the main flaw?", [
  ("It sums per-row percentages (a sum of ratios), which is wrong and slow", "Correct: It adds up a percentage per row (a sum of ratios, not a ratio of sums), and also triggers context transition on every row. Use DIVIDE([Sales] - [Cost], [Sales]). The result is mathematically wrong as well as slow."),
  ("DIVIDE should be replaced by / for speed", "The tiny gain does not touch the logic error."),
  ("SUMX cannot reference the table it iterates", "Iterating a table and computing over it is normal."),
  ("CALCULATE must always have at least one filter argument, so the measure returns an error", "CALCULATE without filters is valid; it causes context transition.")],
  k="sum of ratios flaw", d=0.55,
  code="Margin % =\nSUMX(Sales,\n  DIVIDE(CALCULATE(SUM(Sales[Amount])) - CALCULATE(SUM(Sales[Cost])),\n         CALCULATE(SUM(Sales[Amount]))))", lang="dax")
R(4, 2, "Put these steps for tuning a slow report measure in the best order.", [
  ("Capture the visual's DAX query with Performance Analyzer", "Start from the real query the visual sends."),
  ("Run it in DAX Studio with Server Timings, using a cold cache", "Get repeatable timings and the engine breakdown."),
  ("Find whether time goes to the formula engine or the storage engine, and where large data caches appear", "This locates the bottleneck."),
  ("Rewrite the measure or change the model, then re-measure against the baseline", "Change one thing and prove the gain.")],
  k="DAX tuning order", d=0.5)
R(4, 5, "Put the steps for making a shared 'Net Revenue' measure the trusted version across reports in order.", [
  ("Agree the business definition and owner with finance", "Without an agreed definition, any measure is just an opinion."),
  ("Implement it once in the shared semantic model, with a description and format", "A single source avoids drift."),
  ("Reconcile it against the finance system for sample periods", "Evidence that it is right."),
  ("Endorse or certify the model and retire the duplicate local measures", "Steer users to the trusted version.")],
  k="certify shared measure order", d=0.45)
M(4, 2, "Which changes typically reduce a Power BI Import model's memory size? Select all that apply.", ok=[
  ("Remove columns that no report or measure uses", "Correct: every column costs memory."),
  ("Split a datetime column into separate date and time columns, or drop the time part if it is not needed", "Correct: lower cardinality compresses much better."),
  ("Turn off Auto date/time so hidden date tables are not created for every date column", "Correct: removes many hidden tables.")], bad=[
  ("Add calculated columns that duplicate measures for speed", "Calculated columns add memory."),
  ("Change integer keys to text keys", "Text keys usually compress worse."),
  ("Make every relationship bidirectional", "This affects filtering, not size, and adds ambiguity.")],
  k="model size reduction", d=0.5, s=120)
M(4, 1, "Why should a model use a dedicated, marked Date table? Select all that apply.", ok=[
  ("Time-intelligence functions need a contiguous range of dates", "Correct: functions such as SAMEPERIODLASTYEAR rely on it."),
  ("It holds consistent calendar attributes such as fiscal periods and week numbers in one place", "Correct: one definition shared by every fact."),
  ("Several fact tables can share it, so one date slicer filters them all", "Correct: a conformed dimension.")], bad=[
  ("It applies row-level security automatically", "RLS has to be defined explicitly."),
  ("It removes the need for relationships to fact tables", "It must be related to work."),
  ("SUM does not work without one", "SUM works without any date table.")],
  k="why date table", d=0.35, s=110)
M(4, 4, "Which practices are sound for dynamic row-level security in Power BI? Select all that apply.", ok=[
  ("Map USERPRINCIPALNAME() to a security table that filters a dimension, which then filters the facts", "Correct: the standard and maintainable pattern."),
  ("Test each role with 'View as' using real sample users before publishing", "Correct: catches leaks and empty results."),
  ("Remember that workspace Admins, Members and Contributors are not restricted by RLS, so restricted readers get Viewer access or app access", "Correct: edit roles bypass RLS.")], bad=[
  ("Hide sensitive columns in the model as a security control", "Hidden columns are still queryable; hiding is not security."),
  ("Make users who need restricted data workspace Members so they can open the report", "Members are not restricted by RLS."),
  ("Create one static role per user", "Unmaintainable at scale; use a mapping table.")],
  k="dynamic RLS practice", d=0.55, s=120)

# ---------------- L5 Authority ----------------
L(5,
  know="Enterprise semantic-model architecture (shared certified models, composite models, aggregations, Direct Lake/DirectQuery/Import trade-offs), metric governance, deployment and source control (PBIP/TMDL, pipelines), security and compliance at scale, and enablement of large author communities.",
  do="Sets the organisation's semantic-layer and DAX standards; decides storage and architecture patterns; resolves cross-department metric conflicts; builds the enablement and review system for hundreds of authors.",
  indep="Fully autonomous; the escalation point for model and DAX experts, and influences practice beyond the organisation.",
  scope="Organisation-wide BI estate with billions of rows, thousands of users and regulatory obligations.",
  oos="Nothing above this level; adjacent platform skills such as Microsoft Fabric administration are separate skills.",
  mistakes=["Letting every team build its own copy of the core model", "Choosing a storage mode without workload evidence", "Settling metric disputes by picking one team's definition silently", "Using static roles for thousands of users", "Publishing standards with no automated checks"],
  subs=[("Semantic model architecture", "Shared models, composite models, deployment and source control."),
        ("Metric governance", "Definitions, ownership, naming and certification."),
        ("Scale and storage strategy", "Import, DirectQuery, aggregations and where logic belongs."),
        ("Security and compliance", "Enterprise RLS/OLS, labels and export controls."),
        ("Standards and enablement", "DAX standards, automated checks and the author community.")])

J(5, 1, 'case_study', "Your organisation has 140 Power BI datasets, many importing the same sales data with different 'Revenue' measures. Executives see conflicting numbers. What architecture do you set? Choose and justify.", [
  ("A few certified shared models own core measures; teams extend via composite models", "Correct: A small number of certified shared semantic models that own the core measures; reports connect live, and teams extend them through composite models. One definition per metric, with room for local needs."),
  ("Merge all 140 datasets into one giant model for the whole company", "A single huge model becomes a bottleneck for change and performance."),
  ("Keep the datasets but add a footnote to reports explaining the differences", "This documents the confusion instead of fixing it."),
  ("Have teams export data to Excel and reconcile it monthly", "Manual reconciliation does not scale and adds risk.")],
  rubric=[("Single source of truth", 2, "Explains how shared certified models remove conflicting definitions", "Mentions consistency without a mechanism", "No reasoning"),
          ("Flexibility trade-off", 2, "Explains composite models or extension so teams are not blocked", "Mentions flexibility vaguely", "Ignores team needs"),
          ("Migration and governance", 1, "Mentions phased migration, endorsement or retiring duplicates", "Brief mention", "None")],
  strong="Conflicting revenue comes from duplicated logic, so core measures must live in a few certified shared models owned by named people. Reports connect live, and teams that need extra data use composite models instead of copying. We'd migrate the most-used reports first and retire duplicates as usage moves.",
  weak="Use one dataset for everything.", k="shared certified models", d=0.55)
J(5, 3, 'tradeoff_scenario', "A 5-billion-row transaction fact must support executive dashboards (sub-second) and occasional drill to transaction detail. Which storage design do you choose? Choose and justify.", [
  ("Imported aggregations for summaries, DirectQuery for detail", "Correct: A composite model with imported aggregation tables answering most queries, and DirectQuery to the detail table for drill-through. Fast summaries with detail on demand, at a sensible memory cost."),
  ("Import all 5 billion rows into the model", "Memory, refresh time and cost are prohibitive for little gain."),
  ("Pure DirectQuery to the detail table with no aggregations", "Every dashboard query scans billions of rows, so sub-second is unrealistic."),
  ("Pre-build static Excel extracts for executives", "Not interactive, stale, and outside governance.")],
  rubric=[("Matches workload to storage", 2, "Links summary queries to aggregations and detail to DirectQuery", "Partly links them", "No link"),
          ("Cost and refresh trade-offs", 2, "Discusses memory, refresh windows or source load", "One factor only", "None"),
          ("Validation", 1, "Mentions checking aggregation hits or testing performance", "Vague", "None")],
  strong="Most executive queries hit month and region grain, which a few million aggregated rows can answer from memory in under a second. Transaction drill is rare, so DirectQuery to the source is acceptable there and avoids importing 5 billion rows. I'd confirm aggregation hit rates in DAX Studio before go-live.",
  weak="Import mode is fastest.", k="aggregations composite storage", d=0.65)
J(5, 2, 'case_study', "Sales and Finance define 'Active Customer' differently (bought in 90 days vs. has an open contract). Both insist theirs is right. How do you resolve it? Choose and justify.", [
  ("Two distinct, clearly named metrics with owners; agree which is the KPI", "Correct: Treat them as two distinct governed metrics with clear names, owners and documented definitions in the catalogue, and agree which one is the executive KPI. Both meanings are legitimate; ambiguity is the real problem."),
  ("Pick Finance's definition and silently update all reports", "Sales reports change meaning without warning, and trust drops."),
  ("Average the two counts into one measure", "This produces a number that means nothing."),
  ("Let each report author decide per report", "This is the ambiguity that caused the conflict.")],
  rubric=[("Disambiguation", 2, "Separate named metrics with owners and definitions", "Recognises the difference without a fix", "None"),
          ("Decision process", 2, "Names who decides the executive KPI and how", "Mentions agreement vaguely", "None"),
          ("Communication", 1, "Mentions documenting the change or communicating it", "Brief", "None")],
  strong="Both definitions answer different questions, so I'd publish 'Active Customer (Purchase 90d)' and 'Active Customer (Contract)' as separate certified measures with owners and catalogue entries. The executive committee picks which one is the headline KPI, and we announce the change with a reconciliation note.",
  weak="Use the Finance one.", k="conflicting metric definitions", d=0.5)
J(5, 4, 'case_study', "20,000 employees must see only data for their cost centres under a 6-level HR hierarchy that changes weekly. What security design do you mandate? Choose and justify.", [
  ("Dynamic RLS from a security table built from the HR hierarchy, refreshed automatically", "Correct: Dynamic RLS driven by a security table generated from the HR hierarchy (for example using PATH), refreshed automatically, and tested and audited regularly. Scales to every user and follows HR changes without manual edits."),
  ("A static role for each of the 300 cost centres, with users assigned by hand", "Weekly changes make this error-prone and slow."),
  ("A separate report for each cost centre", "Thousands of artefacts to maintain, and easy to share wrongly."),
  ("Object-level security only, hiding cost-centre columns", "OLS hides objects, not rows; everyone would still see every cost centre's figures.")],
  rubric=[("Scalability", 2, "Explains why a data-driven security table scales", "Mentions automation only", "None"),
          ("Change handling", 2, "Links refresh to HR hierarchy changes", "Vague", "None"),
          ("Assurance", 1, "Testing, auditing or access reviews", "Brief", "None")],
  strong="Security has to follow HR data, not manual role edits. A nightly job flattens the hierarchy into a user-to-cost-centre table, and one dynamic role filters the cost-centre dimension with USERPRINCIPALNAME. Automated tests with sample users and a quarterly access review give assurance.",
  weak="Create roles for each manager.", k="enterprise dynamic RLS", d=0.6)
J(5, 5, 'tradeoff_scenario', "500 analysts write DAX across the company with very uneven quality. How do you raise quality without blocking delivery? Choose and justify.", [
  ("Certified core models, automated DAX checks in CI and a community of practice", "Correct: Tiered approach: certified core models, a short DAX standard checked automatically (e.g. Best Practice Analyzer rules in CI), and a community of practice with reviews for shared models. Automation and enablement scale; strict review is kept for what is shared."),
  ("Require a central team to approve every measure before publishing", "The central team becomes a bottleneck, and people work around it."),
  ("Send everyone on a two-day course once", "Training alone fades without standards and feedback."),
  ("Restrict DAX authoring to 10 experts", "Self-service stops, and demand moves to shadow tools.")],
  rubric=[("Scale", 2, "Explains why automation and tiers scale to 500 authors", "Partly", "None"),
          ("Quality focus", 2, "Applies stricter control where impact is highest (shared/certified)", "Uniform control", "None"),
          ("Culture", 1, "Community, coaching or feedback loops", "Brief", "None")],
  strong="Not every measure carries the same risk, so I'd focus strict review on certified models and let automated BPA checks catch common problems everywhere else. A community of practice spreads patterns and gets new authors up to speed faster than a gatekeeper would.",
  weak="Train people more.", k="scale DAX quality", d=0.5)
S(5, 2, 'strategy_standards', "Which convention should an enterprise measure standard require?", [
  ("Explicit, well-named, documented measures; raw numeric columns hidden", "Correct: Explicit measures only, with business-friendly names, descriptions and display folders; raw numeric columns hidden so implicit measures are not used. Consistent, discoverable and governed calculations."),
  ("Let users drag raw columns into visuals and use the default implicit SUM", "Implicit aggregations vary by visual and cannot be governed."),
  ("Prefix every measure with the author's initials", "Names should describe the business meaning, not the author."),
  ("Put all measures into one table named 'Misc'", "Hard to find, and there is no ownership.")],
  k="measure naming standard", d=0.35)
S(5, 3, 'strategy_standards', "Where should a reusable column such as 'Customer Age Band' be created in an enterprise BI stack?", [
  ("As far upstream as possible, e.g. in the warehouse or Power Query", "Correct: As far upstream as possible (warehouse or Power Query), and only as far downstream as necessary, so DAX keeps the logic that must respond to filters. Reusable, compressible and consistent."),
  ("As a DAX calculated column in every report's model", "Duplicated logic drifts between models."),
  ("As a measure that categorises each customer at query time", "Static attributes do not need query-time evaluation."),
  ("In each visual using grouping features", "Visual-level groups are not reusable or governed.")],
  k="upstream transformation principle", d=0.4)
S(5, 1, 'strategy_standards', "What is the right lifecycle standard for enterprise semantic models?", [
  ("Models as code in source control, promoted through deployment pipelines", "Correct: Store models as code (PBIP/TMDL) in source control, review changes, and promote through dev, test and prod with deployment pipelines. Traceable, reviewable and reversible changes."),
  ("Edit the production model directly in the service when urgent", "Untracked changes cannot be reviewed or rolled back."),
  ("Email PBIX files between authors as the version history", "There is no reliable history and merges conflict."),
  ("Rebuild the model from scratch for every release", "Wasteful and risky.")],
  k="model ALM standard", d=0.4)
M(5, 4, "Which controls are appropriate for a BI estate holding personal and financial data? Select all that apply.", ok=[
  ("Apply sensitivity labels that flow through to exports", "Correct: protection travels with the data."),
  ("Test and audit RLS/OLS regularly, including after model changes", "Correct: security can break silently."),
  ("Restrict export and 'publish to web' through tenant settings and policy", "Correct: closes common leak routes.")], bad=[
  ("Hide sensitive columns as the main protection", "Hidden columns can still be queried."),
  ("Share reports with 'publish to web' for convenience", "This makes the data public."),
  ("Use one shared admin account for model deployment", "There is no individual accountability.")],
  k="BI compliance controls", d=0.45, s=120)
M(5, 5, "Which rules belong in an organisation's DAX coding standard? Select all that apply.", ok=[
  ("Use DIVIDE for ratios whose denominator can be zero", "Correct: consistent and safe division."),
  ("Use variables to avoid repeating the same sub-expression", "Correct: readability and performance."),
  ("Prefer column predicates in CALCULATE over FILTER on whole fact tables", "Correct: avoids expensive iteration.")], bad=[
  ("Always use calculated columns instead of measures for speed", "This bloats models and loses responsiveness to filters."),
  ("Make all relationships bidirectional to simplify measures", "This creates ambiguity and performance problems."),
  ("Wrap every measure in IFERROR to hide errors", "This hides real defects and can be slow.")],
  k="DAX coding standard", d=0.4, s=110)
