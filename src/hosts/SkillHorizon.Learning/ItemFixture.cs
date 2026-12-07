using Npgsql;

namespace SkillHorizon.Learning;

/// <summary>
/// Loads the local item bank.
///
/// The bank used to hold two items keyed "sql" and "modeling". No benchmark
/// target carries those codes, so a sitting admitted against a real benchmark
/// version found nothing to ask and the employee screen said, correctly, that
/// it does not invent a question bank. The items below are keyed on the anchor
/// skill codes the benchmark targets actually use.
///
/// A choice rank is the proficiency rank the sealed result records, so the
/// five choices on an item are this skill's own words for the five levels on
/// the scale. Difficulty is the situation, not the answer, which is why the
/// same five levels sit under harder and harder prompts.
/// </summary>
public sealed class ItemFixture
{
    private readonly NpgsqlDataSource _assessment;

    public ItemFixture(NpgsqlDataSource assessment)
    {
        _assessment = assessment;
    }

    private sealed record Seed(string SkillCode, int Difficulty, string Prompt, string? Rubric = null);

    private static readonly Dictionary<string, string[]> Levels = new(StringComparer.Ordinal)
    {
        ["d-05"] =
        [
            "I have seen models run but have not written one.",
            "I write models that work, with help on structure and tests.",
            "I write and test models on my own, including incremental ones.",
            "I set modelling standards for a team and review the work of others.",
            "I own the warehouse design and the standards other teams follow."
        ],
        ["d-01"] =
        [
            "I can read a schema but have not designed one.",
            "I extend an existing model under guidance.",
            "I design schemas for a domain, including keys and history.",
            "I set modelling patterns across domains and settle conflicts.",
            "I own the modelling standard and arbitrate between practices."
        ],
        ["d-04"] =
        [
            "I know quality rules exist and where they are listed.",
            "I apply rules that someone else defined.",
            "I write rules, own their alerts, and chase the breaks.",
            "I set the quality policy for a domain and who owns it.",
            "I answer for governance to a regulator or the board."
        ],
        ["d-06"] =
        [
            "I read dashboards but have not built one.",
            "I build charts that answer a question I was given.",
            "I design a dashboard around the decision it supports.",
            "I set visual standards and coach others on framing.",
            "I own how the firm presents evidence to a client."
        ],
        ["e-01"] =
        [
            "I can read code and make small guided edits.",
            "I write working code with review on structure.",
            "I write, test and review production code on my own.",
            "I set engineering standards and lead reviews.",
            "I own the technical direction across services."
        ]
    };

    private static readonly Seed[] Bank =
    [
        new("d-05", 1, "A model has run nightly for a year and nobody has changed it. Which statement describes you?"),
        new("d-05", 2, "You are asked to add a column to an existing model and keep its tests passing. Which statement describes you?"),
        new("d-05", 3, "A nightly model has started producing duplicate rows, and the table feeds a finance dashboard. Which statement describes you?"),
        new("d-05", 4, "Two teams disagree on whether cancelled orders belong in a shared metric. Which statement describes you?"),
        new("d-05", 5, "The warehouse needs one modelling standard that several practices will follow. Which statement describes you?"),

        new("d-01", 1, "You are handed a star schema you did not design. Which statement describes you?"),
        new("d-01", 2, "A dimension has to keep history rather than overwrite it. Which statement describes you?"),
        new("d-01", 3, "A fact joins a dimension on a key that is not unique, and every measure is overstated. Which statement describes you?"),
        new("d-01", 4, "Two client systems both hold a customer, defined differently, and are being merged. Which statement describes you?"),
        new("d-01", 5, "Every team has built its own copy of the same dimension. Which statement describes you?"),

        new("d-04", 1, "A rule says an order date is never in the future. Which statement describes you?"),
        new("d-04", 2, "A field is ninety eight per cent complete and the business says that is fine. Which statement describes you?"),
        new("d-04", 3, "A quality rule fires forty times a day and the team has muted the alert. Which statement describes you?"),
        new("d-04", 4, "Ownership of a failing rule is disputed between engineering and the business. Which statement describes you?"),
        new("d-04", 5, "A client asks for a record to be deleted and it sits in six downstream tables. Which statement describes you?"),

        new("d-06", 1, "A chart starts its axis near the data, so a small change looks large. Which statement describes you?"),
        new("d-06", 2, "You have one slide and three findings. Which statement describes you?"),
        new("d-06", 3, "A partner says a dashboard is too busy but cannot say what to remove. Which statement describes you?"),
        new("d-06", 4, "Your analysis says the opposite of what the client expects, and the meeting is tomorrow. Which statement describes you?"),
        new("d-06", 5, "The firm needs one way of presenting evidence across every client team. Which statement describes you?"),

        new("e-01", 1, "You are asked to read a service you did not write and say what it does. Which statement describes you?"),
        new("e-01", 2, "A function takes a mutable default argument, and state leaks between calls. Which statement describes you?"),
        new("e-01", 3, "A bug appears only in production and cannot be reproduced locally. Which statement describes you?"),
        new("e-01", 4, "A slow test suite is run only before a release. Which statement describes you?"),
        new("e-01", 5, "Several services need one standard for types, tests and review. Which statement describes you?"),

        /* One typed answer, so the marking path and the rubric screen have a
           real item behind them. Each rubric line is band, cue, and the note
           that explains the band, which is the shape MarkBand reads. */
        new(
            "d-05",
            4,
            "A partition rebuild takes forty minutes and will change a revenue figure finance signed off yesterday. Say what you do, and in what order.",
            """
            2|tell|Tells the finance owner before the number moves
            3|test|Leaves a test behind so the break cannot return unseen
            4|owner|Names the owner who has to re-approve the figure
            5|window|Holds the rebuild to a window that was agreed first
            """)
    ];

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        foreach (var seed in Bank)
            await Ensure(seed, cancellationToken).ConfigureAwait(false);
    }

    private async Task Ensure(Seed seed, CancellationToken cancellationToken)
    {
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using (var exists = new NpgsqlCommand(
            "SELECT item_id FROM assessment.item WHERE skill_code = $1 AND prompt = $2",
            connection))
        {
            exists.Parameters.AddWithValue(seed.SkillCode);
            exists.Parameters.AddWithValue(seed.Prompt);
            if (await exists.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is Guid)
                return;
        }

        var itemId = Guid.NewGuid();
        await using (var insert = new NpgsqlCommand(
            "INSERT INTO assessment.item (item_id, skill_code, prompt, difficulty) VALUES ($1, $2, $3, $4)",
            connection))
        {
            insert.Parameters.AddWithValue(itemId);
            insert.Parameters.AddWithValue(seed.SkillCode);
            insert.Parameters.AddWithValue(seed.Prompt);
            insert.Parameters.AddWithValue(seed.Difficulty);
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        if (seed.Rubric is not null)
        {
            await using var rubric = new NpgsqlCommand(
                "INSERT INTO assessment.rubric (item_id, body) VALUES ($1, $2)",
                connection);
            rubric.Parameters.AddWithValue(itemId);
            rubric.Parameters.AddWithValue(seed.Rubric);
            await rubric.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return;
        }

        var levels = Levels[seed.SkillCode];
        for (var rank = 1; rank <= levels.Length; rank++)
        {
            await using var choice = new NpgsqlCommand(
                "INSERT INTO assessment.choice (item_id, rank, label) VALUES ($1, $2, $3)",
                connection);
            choice.Parameters.AddWithValue(itemId);
            choice.Parameters.AddWithValue(rank);
            choice.Parameters.AddWithValue(levels[rank - 1]);
            await choice.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
