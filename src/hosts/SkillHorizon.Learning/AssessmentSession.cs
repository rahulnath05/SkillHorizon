using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Npgsql;
using SkillHorizon.Hosting;

namespace SkillHorizon.Learning;

/// <summary>An answer option as the browser sees it: an opaque id and a label. Never a rank or a correct flag.</summary>
public sealed record SittingChoice(Guid ChoiceId, string Label);

/// <summary>An evidence panel or command. The body is sent only once the person has opened it.</summary>
public sealed record SittingPanel(string PanelId, string Title, string? Body);

public sealed record SittingItem(
    Guid ItemId,
    string SkillCode,
    string SkillName,
    string Prompt,
    string? Screen,
    string Format,
    IReadOnlyList<SittingChoice> Choices,
    bool FreeText,
    IReadOnlyList<SittingPanel> Panels,
    int OpenLimit,
    int OpensLeft,
    int SecondsLeft,
    int ItemSeconds);

public sealed record SittingProgress(int SkillNumber, int SkillCount, int ItemNumber, int SittingSecondsLeft);

public sealed record OpenSitting(Guid SittingId, SittingItem? Item, bool ReadyToSeal, SittingProgress? Progress, string? Notice, SittingFollowUp? FollowUp = null);

public sealed record OpenedPanel(string PanelId, string Title, string Body, int OpensLeft);

public sealed record SealedSitting(Guid ResultId, IReadOnlyList<SkillGapView> Gap, IReadOnlyList<SealedSkillView> Skills, IReadOnlyList<FollowUpSummary>? FollowUps = null);

public sealed record SealedSkillView(string SkillCode, string SkillName, bool Measured, decimal? Estimate, int ItemsUsed, int Rank, string LevelName);

public sealed record SkillGapView(string SkillName, string CurrentName, int CurrentRank, string TargetName, int TargetRank);

/// <summary>
/// ADR-016. The sitting, decided on the server.
///
/// The browser posts which choice it picked, by id. The service records which
/// item it served and when, accepts an answer only for that item and only
/// before its deadline, works out the outcome itself, and moves a staircase
/// estimate for the skill. The sealed level is that estimate; a skill whose
/// answers contradict each other is sealed as not measured.
/// </summary>
public sealed partial class AssessmentSession
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly NpgsqlDataSource _assessment;
    private readonly HttpClient _core;
    private readonly ProgressSteps _progress;
    private readonly string _learningKey;
    private readonly AssessmentOptions _rules;
    private readonly ILogger _logger;
    private readonly ConcurrentDictionary<string, (CoreGrant Grant, DateTimeOffset Until)> _grants = new(StringComparer.Ordinal);

    public AssessmentSession(
        NpgsqlDataSource assessment,
        HttpClient core,
        ProgressSteps progress,
        string learningKey,
        AssessmentOptions rules,
        ILogger<AssessmentSession> logger)
    {
        _assessment = assessment;
        _core = core;
        _progress = progress;
        _learningKey = learningKey;
        _rules = rules;
        _logger = logger;
    }

    public async Task<OpenSitting> OpenAsync(string token, CancellationToken cancellationToken)
    {
        var grant = await Grant(token, fresh: false, cancellationToken).ConfigureAwait(false);
        var sittingId = await ResumeOrCreate(grant, token, cancellationToken).ConfigureAwait(false);
        await EnsureEstimates(sittingId, grant, cancellationToken).ConfigureAwait(false);
        return await Current(sittingId, resume: true, notice: null, cancellationToken).ConfigureAwait(false);
    }

    public async Task<OpenSitting> AnswerAsync(
        Guid sittingId,
        string token,
        Guid itemId,
        Guid choiceId,
        string? responseBody,
        CancellationToken cancellationToken)
    {
        var grant = await Grant(token, fresh: false, cancellationToken).ConfigureAwait(false);
        await RequireOpen(sittingId, grant, cancellationToken).ConfigureAwait(false);

        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await LockSitting(connection, transaction, sittingId, cancellationToken).ConfigureAwait(false);
        var served = await OpenServed(connection, transaction, sittingId, forUpdate: true, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("No question is waiting for an answer.");
        if (served.SourceId != itemId)
            throw new InvalidOperationException("That is not the question this sitting is waiting on.");

        var now = DateTimeOffset.UtcNow;
        if (now > served.DeadlineAt)
        {
            await Close(connection, transaction, sittingId, served, Outcome.TimedOut, null, null, null, now, cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return await Current(sittingId, resume: false, "Time ran out on that question, so it counts as not answered.", cancellationToken).ConfigureAwait(false);
        }

        Outcome outcome;
        int? gradedRank = null;
        Guid? storedChoice = null;
        var thetaBefore = served.InstanceId is not null
            ? await Theta(connection, transaction, sittingId, served.SkillCode, cancellationToken).ConfigureAwait(false)
            : 0;
        if (served.InstanceId is Guid instanceId)
        {
            var correct = await InstanceKey(connection, transaction, instanceId, choiceId, cancellationToken).ConfigureAwait(false);
            outcome = correct ? Outcome.Right : Outcome.Wrong;
            storedChoice = choiceId;
        }
        else
        {
            var kind = await ItemKind(connection, transaction, served.ItemId!.Value, cancellationToken).ConfigureAwait(false);
            if (kind == "free_text")
            {
                var typed = responseBody?.Trim() ?? "";
                if (typed.Length == 0)
                    throw new InvalidOperationException("A typed answer is required.");
                var rubric = await RubricForItem(connection, transaction, served.ItemId.Value, cancellationToken).ConfigureAwait(false) ?? "";
                var mark = Rubric.Mark(rubric, typed);
                outcome = mark.Share >= 0.7 ? Outcome.Right : mark.Share >= 0.35 ? Outcome.Part : Outcome.Wrong;
                await StoreMark(connection, transaction, sittingId, served.ItemId.Value, typed, mark.Band, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                var choice = await ChoiceFor(connection, transaction, served.ItemId.Value, choiceId, cancellationToken).ConfigureAwait(false)
                    ?? throw new InvalidOperationException("That choice is not on this question.");
                storedChoice = choiceId;
                if (kind == "keyed")
                {
                    outcome = choice.IsCorrect ? Outcome.Right : Outcome.Wrong;
                }
                else
                {
                    outcome = Outcome.Graded;
                    gradedRank = choice.Rank;
                }
            }
        }

        await Close(connection, transaction, sittingId, served, outcome, storedChoice, gradedRank, responseBody, now, cancellationToken).ConfigureAwait(false);
        if (served.InstanceId is Guid answered)
            await MaybeAddWhyStep(connection, transaction, sittingId, served.ServedId, served.SkillCode, answered, choiceId, outcome, thetaBefore, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return await Current(sittingId, resume: false, "Answer saved.", cancellationToken).ConfigureAwait(false);
    }

    public async Task<OpenedPanel> OpenPanelAsync(Guid sittingId, string token, string panelId, CancellationToken cancellationToken)
    {
        var grant = await Grant(token, fresh: false, cancellationToken).ConfigureAwait(false);
        await RequireOpen(sittingId, grant, cancellationToken).ConfigureAwait(false);
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var served = await OpenServed(connection, transaction, sittingId, forUpdate: true, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("No question is waiting for an answer.");
        if (served.InstanceId is not Guid instanceId)
            throw new InvalidOperationException("This question has no evidence to open.");
        if (DateTimeOffset.UtcNow > served.DeadlineAt)
            throw new InvalidOperationException("Time ran out on that question.");

        var (panels, openLimit) = await InstancePanels(connection, transaction, instanceId, cancellationToken).ConfigureAwait(false);
        var panel = panels.SingleOrDefault(item => item.Id == panelId)
            ?? throw new InvalidOperationException("That panel is not on this question.");
        var opened = await OpenedPanels(connection, transaction, served.ServedId, cancellationToken).ConfigureAwait(false);
        var counted = opened.Count(id => panels.Any(item => item.Id == id && !item.AlwaysShow));
        if (!panel.AlwaysShow && !opened.Contains(panelId))
        {
            if (counted >= openLimit)
                throw new InvalidOperationException($"You have opened {openLimit} of {openLimit}. Answer with what you have.");
            await using var insert = new NpgsqlCommand(
                "INSERT INTO assessment.panel_open (served_id, panel_id, opened_at) VALUES ($1, $2, now())",
                connection,
                transaction);
            insert.Parameters.AddWithValue(served.ServedId);
            insert.Parameters.AddWithValue(panelId);
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            counted++;
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new OpenedPanel(panel.Id, panel.Title, panel.Body, Math.Max(0, openLimit - counted));
    }

    public async Task<SealedSitting> SealAsync(Guid sittingId, string token, string correlationId, CancellationToken cancellationToken)
    {
        var sitting = await Find(sittingId, token, cancellationToken).ConfigureAwait(false);
        var existing = await ExistingResult(sittingId, cancellationToken).ConfigureAwait(false);
        if (existing is Guid already)
            return await Publish(sitting, already, correlationId, cancellationToken).ConfigureAwait(false);

        var grant = await Grant(token, fresh: true, cancellationToken).ConfigureAwait(false);
        if (grant.AuthorizationId != sitting.AuthorizationId)
            throw new InvalidOperationException("That sitting token is not active.");

        // Time may have run out since the last answer: settle that first.
        var state = await Current(sittingId, resume: false, notice: null, cancellationToken).ConfigureAwait(false);
        if (!state.ReadyToSeal)
            throw new InvalidOperationException("Every area needs its questions answered before the result can be sealed.");

        var estimates = await Estimates(sittingId, cancellationToken).ConfigureAwait(false);
        if (grant.Skills.Any(skill => estimates.All(row => row.SkillCode != skill.SkillCode)))
            throw new InvalidOperationException("Every area needs its questions answered before the result can be sealed.");

        var resultId = Guid.NewGuid();
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (var result = new NpgsqlCommand(
            """
            INSERT INTO assessment.sealed_result (result_id, sitting_id, subject_id, benchmark_version_id, sealed_at)
            VALUES ($1, $2, $3, $4, now())
            """,
            connection,
            transaction))
        {
            result.Parameters.AddWithValue(resultId);
            result.Parameters.AddWithValue(sittingId);
            result.Parameters.AddWithValue(sitting.SubjectId);
            result.Parameters.AddWithValue(sitting.BenchmarkVersionId);
            await result.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        foreach (var skill in grant.Skills)
        {
            var row = estimates.Single(item => item.SkillCode == skill.SkillCode);
            var measured = row.Measured == true;
            var rank = measured ? Staircase.SealedRank(row.Estimate) : 0;
            var level = measured
                ? grant.Scale.SingleOrDefault(item => item.Rank == rank)
                    ?? throw new InvalidOperationException("A sealed level must be on the benchmark scale.")
                : new CoreLevel(0, "not-measured", "Not measured");
            await using var proficiency = new NpgsqlCommand(
                """
                INSERT INTO assessment.sealed_proficiency (
                    result_id, skill_code, skill_name, proficiency_rank, proficiency_code, proficiency_name,
                    measured, estimate, band, items_used)
                VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10)
                """,
                connection,
                transaction);
            proficiency.Parameters.AddWithValue(resultId);
            proficiency.Parameters.AddWithValue(skill.SkillCode);
            proficiency.Parameters.AddWithValue(skill.SkillName);
            proficiency.Parameters.AddWithValue(level.Rank);
            proficiency.Parameters.AddWithValue(level.Code);
            proficiency.Parameters.AddWithValue(level.Name);
            proficiency.Parameters.AddWithValue(measured);
            proficiency.Parameters.AddWithValue(measured ? Staircase.Rounded(row.Estimate.Theta) : DBNull.Value);
            proficiency.Parameters.AddWithValue(measured ? Staircase.Rounded(Staircase.Band(row.Estimate.ItemsUsed)) : DBNull.Value);
            proficiency.Parameters.AddWithValue(row.Estimate.ItemsUsed);
            await proficiency.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await using (var close = new NpgsqlCommand(
            "UPDATE assessment.sitting SET status = 'sealed', sealed_at = now() WHERE sitting_id = $1 AND status = 'open'",
            connection,
            transaction))
        {
            close.Parameters.AddWithValue(sittingId);
            if (await close.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0)
                throw new InvalidOperationException("That sitting is not open.");
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        _grants.TryRemove(TokenHash(token), out _);
        return await Publish(
            new OwnedSitting(grant.AuthorizationId, grant.SubjectId, grant.BenchmarkVersionId),
            resultId,
            correlationId,
            cancellationToken).ConfigureAwait(false);
    }

    // ------------------------------------------------------------------ the loop

    /// <summary>
    /// Works out what the sitting is waiting on now: the open item if it is
    /// still in time, otherwise the next item for the first unfinished skill.
    /// </summary>
    private async Task<OpenSitting> Current(Guid sittingId, bool resume, string? notice, CancellationToken cancellationToken)
    {
        // The sitting row is locked first in every path, so concurrent requests
        // for one sitting run one after another and cannot deadlock.
        {
            await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            var sitting = await LockSitting(connection, transaction, sittingId, cancellationToken).ConfigureAwait(false);
            var now = DateTimeOffset.UtcNow;
            // A follow-up to the last answer comes before the next question. It has no clock.
            if (await OpenFollowUp(connection, transaction, sittingId, cancellationToken).ConfigureAwait(false) is { } followUp)
            {
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return new OpenSitting(sittingId, null, false, null, notice, followUp);
            }

            var served = await OpenServed(connection, transaction, sittingId, forUpdate: true, cancellationToken).ConfigureAwait(false);
            if (served is not null && _rules.ObjectiveOnly && await IsWritten(connection, transaction, served, cancellationToken).ConfigureAwait(false))
            {
                // A written question served before objective-only was switched on is set aside, not scored.
                await Close(connection, transaction, sittingId, served, Outcome.Voided, null, null, null, now, cancellationToken).ConfigureAwait(false);
                notice ??= "A written question was set aside. This assessment uses choice questions only for now.";
                sitting = await LockSitting(connection, transaction, sittingId, cancellationToken).ConfigureAwait(false);
                served = null;
            }

            if (served is not null)
            {
                if (now <= served.DeadlineAt)
                {
                    var view = await View(connection, transaction, sitting, served, now, cancellationToken).ConfigureAwait(false);
                    await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                    return new OpenSitting(sittingId, view.Item, false, view.Progress, notice);
                }

                if (resume && sitting.Resumes < _rules.MaxResumes)
                {
                    // AE-12: an interrupted item is set aside, not scored. It still
                    // counts as seen, so it cannot come back, and its time is spent.
                    await Close(connection, transaction, sittingId, served, Outcome.Voided, null, null, null, now, cancellationToken).ConfigureAwait(false);
                    await using var resumed = new NpgsqlCommand(
                        "UPDATE assessment.sitting SET resumes = resumes + 1 WHERE sitting_id = $1",
                        connection,
                        transaction);
                    resumed.Parameters.AddWithValue(sittingId);
                    await resumed.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                    sitting = sitting with { Resumes = sitting.Resumes + 1 };
                    notice ??= "Welcome back. The question you left was set aside, and your progress is kept.";
                }
                else
                {
                    await Close(connection, transaction, sittingId, served, Outcome.TimedOut, null, null, null, now, cancellationToken).ConfigureAwait(false);
                    notice ??= "Time ran out on the last question, so it counts as not answered.";
                }

                sitting = await LockSitting(connection, transaction, sittingId, cancellationToken).ConfigureAwait(false);
            }

            var estimates = await Estimates(connection, transaction, sittingId, cancellationToken).ConfigureAwait(false);
            if (sitting.UsedSeconds >= sitting.LimitSeconds)
            {
                foreach (var open in estimates.Where(row => !row.Done))
                    await Finish(connection, transaction, sittingId, open, cancellationToken).ConfigureAwait(false);
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return new OpenSitting(sittingId, null, true, null, notice ?? "The time for this sitting is used up. Seal the result to finish.");
            }

            foreach (var row in estimates.OrderBy(item => item.SortOrder))
            {
                if (row.Done)
                    continue;
                if (Staircase.ShouldStop(row.Estimate, _rules.Rules))
                {
                    await Finish(connection, transaction, sittingId, row, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                var next = await Serve(connection, transaction, sitting, row, now, cancellationToken).ConfigureAwait(false);
                if (next is null)
                {
                    await Finish(connection, transaction, sittingId, row, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                var view = await View(connection, transaction, sitting, next, now, cancellationToken).ConfigureAwait(false);
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return new OpenSitting(sittingId, view.Item, false, view.Progress, notice);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return new OpenSitting(sittingId, null, true, null, notice);
        }
    }

    private async Task Close(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid sittingId,
        Served served,
        Outcome outcome,
        Guid? choiceId,
        int? gradedRank,
        string? responseBody,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var elapsed = (int)Math.Ceiling(Math.Max(0, (now - served.ServedAt).TotalSeconds));
        var spent = outcome is Outcome.Voided or Outcome.TimedOut ? served.ItemSeconds : Math.Min(elapsed, served.ItemSeconds);
        await using (var update = new NpgsqlCommand(
            """
            UPDATE assessment.served SET closed_at = $2, outcome = $3, seconds = $4
            WHERE served_id = $1 AND closed_at IS NULL
            """,
            connection,
            transaction))
        {
            update.Parameters.AddWithValue(served.ServedId);
            update.Parameters.AddWithValue(now);
            update.Parameters.AddWithValue(OutcomeNames.Name(outcome));
            update.Parameters.AddWithValue(spent);
            if (await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0)
                throw new InvalidOperationException("That question was already answered.");
        }

        await using (var time = new NpgsqlCommand(
            "UPDATE assessment.sitting SET used_seconds = used_seconds + $2 WHERE sitting_id = $1",
            connection,
            transaction))
        {
            time.Parameters.AddWithValue(sittingId);
            time.Parameters.AddWithValue(spent);
            await time.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        if (outcome == Outcome.Voided)
            return;

        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO assessment.response (
                sitting_id, item_id, skill_code, selected_rank, responded_at, served_id, choice_id, outcome, seconds)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)
            """,
            connection,
            transaction))
        {
            insert.Parameters.AddWithValue(sittingId);
            insert.Parameters.AddWithValue(served.SourceId);
            insert.Parameters.AddWithValue(served.SkillCode);
            insert.Parameters.AddWithValue(gradedRank is int rank ? rank : DBNull.Value);
            insert.Parameters.AddWithValue(now);
            insert.Parameters.AddWithValue(served.ServedId);
            insert.Parameters.AddWithValue(choiceId is Guid chosen ? chosen : DBNull.Value);
            insert.Parameters.AddWithValue(OutcomeNames.Name(outcome));
            insert.Parameters.AddWithValue(Math.Min(elapsed, served.ItemSeconds));
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        var row = (await Estimates(connection, transaction, sittingId, cancellationToken).ConfigureAwait(false))
            .Single(item => item.SkillCode == served.SkillCode);
        var moved = Staircase.Apply(row.Estimate, outcome, served.Difficulty, gradedRank);
        await using var save = new NpgsqlCommand(
            """
            UPDATE assessment.skill_estimate
            SET theta = $3, items_used = $4, max_right = $5, min_wrong = $6
            WHERE sitting_id = $1 AND skill_code = $2
            """,
            connection,
            transaction);
        save.Parameters.AddWithValue(sittingId);
        save.Parameters.AddWithValue(served.SkillCode);
        save.Parameters.AddWithValue((decimal)moved.Theta);
        save.Parameters.AddWithValue(moved.ItemsUsed);
        save.Parameters.AddWithValue(moved.MaxRight is int right ? right : DBNull.Value);
        save.Parameters.AddWithValue(moved.MinWrong is int wrong ? wrong : DBNull.Value);
        await save.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task Finish(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid sittingId, EstimateRow row, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "UPDATE assessment.skill_estimate SET done = true, measured = $3 WHERE sitting_id = $1 AND skill_code = $2",
            connection,
            transaction);
        command.Parameters.AddWithValue(sittingId);
        command.Parameters.AddWithValue(row.SkillCode);
        command.Parameters.AddWithValue(Staircase.Measured(row.Estimate, _rules.Rules));
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    // ------------------------------------------------------------------ selection

    /// <summary>
    /// Picks the next question for one skill: the unseen family or item nearest
    /// the estimate, preferring a facet this person has not met, then the one
    /// shown least, inside the exposure ceiling. A family question is a fresh
    /// instance claimed from its pool, so no instance is ever served twice.
    /// </summary>
    private async Task<Served?> Serve(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        SittingRow sitting,
        EstimateRow row,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var target = Staircase.Target(row.Estimate);
        var ceiling = await ExposureCeiling(connection, transaction, cancellationToken).ConfigureAwait(false);

        (Guid Id, int Difficulty)? item = null;
        await using (var command = new NpgsqlCommand(
            """
            SELECT item.item_id, item.difficulty
            FROM assessment.item AS item
            WHERE item.skill_code = $1
              AND item.retired_at IS NULL
              AND NOT EXISTS (SELECT 1 FROM assessment.served AS served WHERE served.sitting_id = $2 AND served.item_id = item.item_id)
              AND NOT EXISTS (SELECT 1 FROM assessment.subject_seen AS seen WHERE seen.subject_id = $3 AND seen.item_id = item.item_id)
              AND ((item.kind = 'free_text' AND NOT $6)
                   OR (item.kind = 'graded' AND (SELECT count(*) FROM assessment.choice AS choice WHERE choice.item_id = item.item_id) >= 2)
                   OR (item.kind = 'keyed' AND EXISTS (SELECT 1 FROM assessment.choice AS choice WHERE choice.item_id = item.item_id AND choice.is_correct)))
            ORDER BY abs(item.difficulty - $4), (SELECT count(*) FROM assessment.subject_seen AS shown WHERE shown.item_id = item.item_id) >= $5, (SELECT count(*) FROM assessment.subject_seen AS shown WHERE shown.item_id = item.item_id), random()
            LIMIT 1
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(row.SkillCode);
            command.Parameters.AddWithValue(sitting.SittingId);
            command.Parameters.AddWithValue(sitting.SubjectId);
            command.Parameters.AddWithValue(target);
            command.Parameters.AddWithValue(ceiling);
            command.Parameters.AddWithValue(_rules.ObjectiveOnly);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                item = (reader.GetGuid(0), reader.GetInt32(1));
        }

        var families = new List<(string FamilyId, int Level)>();
        await using (var command = new NpgsqlCommand(
            """
            WITH met AS (
                SELECT DISTINCT other.facet
                FROM assessment.subject_family AS seen
                JOIN assessment.family AS other ON other.family_id = seen.family_id
                WHERE seen.subject_id = $2),
            shown AS (
                SELECT seen.family_id, count(*) AS people
                FROM assessment.subject_family AS seen
                JOIN assessment.family AS counted ON counted.family_id = seen.family_id
                WHERE counted.skill_code = $1
                GROUP BY seen.family_id)
            SELECT family.family_id, family.level
            FROM assessment.family AS family
            LEFT JOIN shown ON shown.family_id = family.family_id
            WHERE family.skill_code = $1
              AND family.status = 'approved'
              AND NOT EXISTS (SELECT 1 FROM assessment.subject_family AS seen WHERE seen.subject_id = $2 AND seen.family_id = family.family_id)
              AND EXISTS (SELECT 1 FROM assessment.instance AS instance WHERE instance.family_id = family.family_id AND instance.served_at IS NULL)
            ORDER BY abs(family.level - $3),
                     -- Follow-up pilot: among families equally near the target, prefer one with follow-ups.
                     $5 AND EXISTS (SELECT 1 FROM assessment.followup_family AS pilot WHERE pilot.family_id = family.family_id AND pilot.enabled) DESC,
                     COALESCE(shown.people, 0) >= $4,
                     family.facet IN (SELECT facet FROM met),
                     COALESCE(shown.people, 0),
                     random()
            LIMIT 3
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue(row.SkillCode);
            command.Parameters.AddWithValue(sitting.SubjectId);
            command.Parameters.AddWithValue(target);
            command.Parameters.AddWithValue(ceiling);
            command.Parameters.AddWithValue(_rules.FollowUps && _rules.PreferFollowUpFamilies);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                families.Add((reader.GetString(0), reader.GetInt32(1)));
        }

        var remaining = Math.Max(0, sitting.LimitSeconds - sitting.UsedSeconds);
        foreach (var family in families)
        {
            if (item is { } best && Math.Abs(best.Difficulty - target) < Math.Abs(family.Level - target))
                break;
            var claimed = await Claim(connection, transaction, family.FamilyId, cancellationToken).ConfigureAwait(false);
            if (claimed is not Guid instanceId)
                continue;
            var seconds = Math.Min(_rules.SecondsFor(family.Level), remaining);
            var served = new Served(Guid.NewGuid(), row.SkillCode, null, instanceId, family.Level, seconds, now, now.AddSeconds(seconds));
            await InsertServed(connection, transaction, sitting.SittingId, served, cancellationToken).ConfigureAwait(false);
            await using (var seen = new NpgsqlCommand(
                "INSERT INTO assessment.subject_family (subject_id, family_id, seen_at) VALUES ($1, $2, now()) ON CONFLICT DO NOTHING",
                connection,
                transaction))
            {
                seen.Parameters.AddWithValue(sitting.SubjectId);
                seen.Parameters.AddWithValue(family.FamilyId);
                await seen.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await PoolAlarm(connection, transaction, family.FamilyId, cancellationToken).ConfigureAwait(false);
            return served;
        }

        if (item is not { } chosen)
            return null;
        var itemSeconds = Math.Min(_rules.SecondsFor(chosen.Difficulty), remaining);
        var next = new Served(Guid.NewGuid(), row.SkillCode, chosen.Id, null, chosen.Difficulty, itemSeconds, now, now.AddSeconds(itemSeconds));
        await InsertServed(connection, transaction, sitting.SittingId, next, cancellationToken).ConfigureAwait(false);
        await using (var seen = new NpgsqlCommand(
            "INSERT INTO assessment.subject_seen (subject_id, item_id, seen_at) VALUES ($1, $2, now()) ON CONFLICT DO NOTHING",
            connection,
            transaction))
        {
            seen.Parameters.AddWithValue(sitting.SubjectId);
            seen.Parameters.AddWithValue(chosen.Id);
            await seen.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        return next;
    }

    private static async Task<bool> IsWritten(NpgsqlConnection connection, NpgsqlTransaction transaction, Served served, CancellationToken cancellationToken)
    {
        if (served.ItemId is not Guid itemId)
            return false;
        await using var command = new NpgsqlCommand("SELECT kind = 'free_text' FROM assessment.item WHERE item_id = $1", connection, transaction);
        command.Parameters.AddWithValue(itemId);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is true;
    }

    private static async Task<Guid?> Claim(NpgsqlConnection connection, NpgsqlTransaction transaction, string familyId, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            UPDATE assessment.instance SET served_at = now()
            WHERE instance_id = (
                SELECT instance_id FROM assessment.instance
                WHERE family_id = $1 AND served_at IS NULL
                ORDER BY instance_id
                LIMIT 1
                FOR UPDATE SKIP LOCKED)
            RETURNING instance_id
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(familyId);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as Guid?;
    }

    private async Task PoolAlarm(NpgsqlConnection connection, NpgsqlTransaction transaction, string familyId, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT count(*) FILTER (WHERE served_at IS NOT NULL), count(*) FROM assessment.instance WHERE family_id = $1",
            connection,
            transaction);
        command.Parameters.AddWithValue(familyId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return;
        var used = reader.GetInt64(0);
        var total = reader.GetInt64(1);
        if (total > 0 && used * 100.0 / total >= _rules.PoolAlarmPercent)
            _logger.LogWarning("assessment.pool_low family={FamilyId} used={Used} total={Total}", familyId, used, total);
    }

    /// <summary>The most times one family or item may be shown, or no limit while the zone is too small to judge.</summary>
    private async Task<int> ExposureCeiling(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("SELECT count(*) FROM assessment.sitting", connection, transaction);
        var sittings = (long)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0L);
        if (sittings < _rules.ExposureCeilingFloor)
            return int.MaxValue;
        return (int)Math.Max(1, Math.Floor(sittings * _rules.ExposureCeilingPercent / 100.0));
    }

    private static async Task InsertServed(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid sittingId, Served served, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO assessment.served (
                served_id, sitting_id, skill_code, item_id, instance_id, difficulty, item_seconds, served_at, deadline_at)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(served.ServedId);
        command.Parameters.AddWithValue(sittingId);
        command.Parameters.AddWithValue(served.SkillCode);
        command.Parameters.AddWithValue(served.ItemId is Guid itemId ? itemId : DBNull.Value);
        command.Parameters.AddWithValue(served.InstanceId is Guid instanceId ? instanceId : DBNull.Value);
        command.Parameters.AddWithValue(served.Difficulty);
        command.Parameters.AddWithValue(served.ItemSeconds);
        command.Parameters.AddWithValue(served.ServedAt);
        command.Parameters.AddWithValue(served.DeadlineAt);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    // ------------------------------------------------------------------ what the browser sees

    private async Task<(SittingItem Item, SittingProgress Progress)> View(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        SittingRow sitting,
        Served served,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var estimates = await Estimates(connection, transaction, sitting.SittingId, cancellationToken).ConfigureAwait(false);
        var ordered = estimates.OrderBy(row => row.SortOrder).ToList();
        var index = ordered.FindIndex(row => row.SkillCode == served.SkillCode);
        var skill = ordered[index];
        var secondsLeft = (int)Math.Max(0, Math.Floor((served.DeadlineAt - now).TotalSeconds));
        var elapsed = (int)Math.Max(0, (now - served.ServedAt).TotalSeconds);
        var sittingLeft = Math.Max(0, sitting.LimitSeconds - sitting.UsedSeconds - elapsed);
        var progress = new SittingProgress(index + 1, ordered.Count, skill.Estimate.ItemsUsed + 1, sittingLeft);

        if (served.InstanceId is Guid instanceId)
        {
            await using var command = new NpgsqlCommand(
                """
                SELECT instance.stem, instance.screen, instance.choices, family.format
                FROM assessment.instance AS instance
                JOIN assessment.family AS family ON family.family_id = instance.family_id
                WHERE instance.instance_id = $1
                """,
                connection,
                transaction);
            command.Parameters.AddWithValue(instanceId);
            string stem, screen, format;
            List<SittingChoice> choices;
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
            {
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    throw new InvalidOperationException("That question is missing.");
                stem = reader.GetString(0);
                screen = reader.GetString(1);
                choices = JsonSerializer.Deserialize<List<SittingChoice>>(reader.GetString(2), Json) ?? [];
                format = reader.GetString(3);
            }

            var (panels, openLimit) = await InstancePanels(connection, transaction, instanceId, cancellationToken).ConfigureAwait(false);
            var opened = await OpenedPanels(connection, transaction, served.ServedId, cancellationToken).ConfigureAwait(false);
            var counted = opened.Count(id => panels.Any(panel => panel.Id == id && !panel.AlwaysShow));
            var shown = panels
                .Select(panel => new SittingPanel(panel.Id, panel.Title, panel.AlwaysShow || opened.Contains(panel.Id) ? panel.Body : null))
                .ToList();
            var item = new SittingItem(instanceId, served.SkillCode, skill.SkillName, stem, screen.Length == 0 ? null : screen, format, choices, false,
                shown, openLimit, Math.Max(0, openLimit - counted), secondsLeft, served.ItemSeconds);
            return (item, progress);
        }

        string prompt;
        string kind;
        await using (var command = new NpgsqlCommand("SELECT prompt, kind FROM assessment.item WHERE item_id = $1", connection, transaction))
        {
            command.Parameters.AddWithValue(served.ItemId!.Value);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("That question is missing.");
            prompt = reader.GetString(0);
            kind = reader.GetString(1);
        }

        var options = new List<SittingChoice>();
        if (kind != "free_text")
        {
            // The order is shuffled per serving, so a position cannot stand in for a rank.
            await using var choiceCommand = new NpgsqlCommand(
                "SELECT choice_id, label FROM assessment.choice WHERE item_id = $1 ORDER BY md5(choice_id::text || $2::text)",
                connection,
                transaction);
            choiceCommand.Parameters.AddWithValue(served.ItemId.Value);
            choiceCommand.Parameters.AddWithValue(served.ServedId.ToString());
            await using var reader = await choiceCommand.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                options.Add(new SittingChoice(reader.GetGuid(0), reader.GetString(1)));
        }

        var plain = new SittingItem(served.ItemId.Value, served.SkillCode, skill.SkillName, prompt, null, "standard", options, kind == "free_text",
            [], 0, 0, secondsLeft, served.ItemSeconds);
        return (plain, progress);
    }

    // ------------------------------------------------------------------ reads

    private static async Task<Served?> OpenServed(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid sittingId, bool forUpdate, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            $"""
            SELECT served_id, skill_code, item_id, instance_id, difficulty, item_seconds, served_at, deadline_at
            FROM assessment.served
            WHERE sitting_id = $1 AND closed_at IS NULL
            {(forUpdate ? "FOR UPDATE" : "")}
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(sittingId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new Served(
            reader.GetGuid(0),
            reader.GetString(1),
            reader.IsDBNull(2) ? null : reader.GetGuid(2),
            reader.IsDBNull(3) ? null : reader.GetGuid(3),
            reader.GetInt32(4),
            reader.GetInt32(5),
            reader.GetFieldValue<DateTimeOffset>(6),
            reader.GetFieldValue<DateTimeOffset>(7));
    }

    private static async Task<SittingRow> LockSitting(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid sittingId, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT subject_id, limit_seconds, used_seconds, resumes, status
            FROM assessment.sitting WHERE sitting_id = $1
            FOR UPDATE
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(sittingId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false) || reader.GetString(4) != "open")
            throw new InvalidOperationException("That sitting is not open.");
        return new SittingRow(sittingId, reader.GetString(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3));
    }

    private async Task<List<EstimateRow>> Estimates(Guid sittingId, CancellationToken cancellationToken)
    {
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await Estimates(connection, null, sittingId, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<List<EstimateRow>> Estimates(NpgsqlConnection connection, NpgsqlTransaction? transaction, Guid sittingId, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT skill_code, skill_name, sort_order, theta, top_rank, items_used, max_right, min_wrong, done, measured
            FROM assessment.skill_estimate WHERE sitting_id = $1
            ORDER BY sort_order
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(sittingId);
        var rows = new List<EstimateRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new EstimateRow(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetInt32(2),
                new Estimate(
                    (double)reader.GetDecimal(3),
                    reader.GetInt32(4),
                    reader.GetInt32(5),
                    reader.IsDBNull(6) ? null : reader.GetInt32(6),
                    reader.IsDBNull(7) ? null : reader.GetInt32(7)),
                reader.GetBoolean(8),
                reader.IsDBNull(9) ? null : reader.GetBoolean(9)));
        }

        return rows;
    }

    /// <summary>The staircase starts at the role's target level for each skill, never at a self-rating.</summary>
    private async Task EnsureEstimates(Guid sittingId, CoreGrant grant, CancellationToken cancellationToken)
    {
        var top = grant.Scale.Length == 0 ? 5 : grant.Scale.Max(level => level.Rank);
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var order = 0;
        foreach (var skill in grant.Skills)
        {
            order++;
            var start = Math.Clamp(skill.TargetRank, 1, top);
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO assessment.skill_estimate (sitting_id, skill_code, skill_name, sort_order, start_rank, top_rank, theta)
                VALUES ($1, $2, $3, $4, $5, $6, $7)
                ON CONFLICT (sitting_id, skill_code) DO NOTHING
                """,
                connection);
            command.Parameters.AddWithValue(sittingId);
            command.Parameters.AddWithValue(skill.SkillCode);
            command.Parameters.AddWithValue(skill.SkillName);
            command.Parameters.AddWithValue(order);
            command.Parameters.AddWithValue(start);
            command.Parameters.AddWithValue(top);
            command.Parameters.AddWithValue((decimal)start);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task<(List<PanelBody> Panels, int OpenLimit)> InstancePanels(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid instanceId, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT instance.panels, family.open_limit
            FROM assessment.instance AS instance
            JOIN assessment.family AS family ON family.family_id = instance.family_id
            WHERE instance.instance_id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(instanceId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("That question is missing.");
        var panels = JsonSerializer.Deserialize<List<PanelBody>>(reader.GetString(0), Json) ?? [];
        return (panels, reader.GetInt32(1));
    }

    private static async Task<HashSet<string>> OpenedPanels(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid servedId, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("SELECT panel_id FROM assessment.panel_open WHERE served_id = $1", connection, transaction);
        command.Parameters.AddWithValue(servedId);
        var opened = new HashSet<string>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            opened.Add(reader.GetString(0));
        return opened;
    }

    private static async Task<bool> InstanceKey(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid instanceId, Guid choiceId, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT correct_choice = $2,
                   EXISTS (SELECT 1 FROM jsonb_array_elements(choices) AS choice WHERE choice->>'choiceId' = $2::text)
            FROM assessment.instance WHERE instance_id = $1
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(instanceId);
        command.Parameters.AddWithValue(choiceId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false) || !reader.GetBoolean(1))
            throw new InvalidOperationException("That choice is not on this question.");
        return reader.GetBoolean(0);
    }

    private static async Task<string> ItemKind(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid itemId, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("SELECT kind FROM assessment.item WHERE item_id = $1", connection, transaction);
        command.Parameters.AddWithValue(itemId);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string
            ?? throw new InvalidOperationException("That item does not exist.");
    }

    private static async Task<(int Rank, bool IsCorrect)?> ChoiceFor(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid itemId, Guid choiceId, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT rank, is_correct FROM assessment.choice WHERE item_id = $1 AND choice_id = $2",
            connection,
            transaction);
        command.Parameters.AddWithValue(itemId);
        command.Parameters.AddWithValue(choiceId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return (reader.GetInt32(0), reader.GetBoolean(1));
    }

    private static async Task<string?> RubricForItem(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid itemId, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("SELECT body FROM assessment.rubric WHERE item_id = $1", connection, transaction);
        command.Parameters.AddWithValue(itemId);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
    }

    private static async Task StoreMark(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid sittingId, Guid itemId, string typed, int band, CancellationToken cancellationToken)
    {
        await using var mark = new NpgsqlCommand(
            """
            INSERT INTO assessment.mark (sitting_id, item_id, response_body, band, marked_at)
            VALUES ($1, $2, $3, $4, now())
            """,
            connection,
            transaction);
        mark.Parameters.AddWithValue(sittingId);
        mark.Parameters.AddWithValue(itemId);
        mark.Parameters.AddWithValue(typed);
        mark.Parameters.AddWithValue(band);
        await mark.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task RequireOpen(Guid sittingId, CoreGrant grant, CancellationToken cancellationToken)
    {
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT status FROM assessment.sitting
            WHERE sitting_id = $1 AND subject_id = $2 AND wave_id = $3
            """,
            connection);
        command.Parameters.AddWithValue(sittingId);
        command.Parameters.AddWithValue(grant.SubjectId);
        command.Parameters.AddWithValue(grant.WaveId);
        var status = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
        if (status != "open")
            throw new InvalidOperationException("That sitting is not open.");
    }

    // ------------------------------------------------------------------ core

    private async Task<SealedSitting> Publish(OwnedSitting grant, Guid resultId, string correlationId, CancellationToken cancellationToken)
    {
        var (measured, skills) = await Proficiencies(resultId, cancellationToken).ConfigureAwait(false);
        using var request = new HttpRequestMessage(HttpMethod.Post, "internal/results");
        request.Headers.TryAddWithoutValidation(LearningServiceGate.Header, _learningKey);
        if (!string.IsNullOrWhiteSpace(correlationId))
            request.Headers.TryAddWithoutValidation(SkillHorizonContext.CorrelationHeader, correlationId);
        // Only measured skills go to core. A skill that was not measured has no
        // level, and core shows it as not measured rather than as a low score.
        request.Content = JsonContent.Create(new
        {
            authorizationId = grant.AuthorizationId,
            resultId,
            proficiencies = measured
        });
        using var response = await _core.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException("The core API refused the sealed result.");
        await _progress.CompleteAssessmentAsync(grant.SubjectId, grant.BenchmarkVersionId, resultId, cancellationToken).ConfigureAwait(false);
        var document = JsonSerializer.Deserialize<GapDocument>(body, Json) ?? new GapDocument([]);
        var followUps = await FollowUpSummaries(resultId, cancellationToken).ConfigureAwait(false);
        return new SealedSitting(resultId, document.Gap ?? [], skills, followUps);
    }

    /// <summary>
    /// The sitting grant from core. It is reused for a short time so that a
    /// sitting does not call core on every answer; sealing always reads it fresh.
    /// </summary>
    private async Task<CoreGrant> Grant(string token, bool fresh, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException("That sitting token is not active.");
        var key = TokenHash(token);
        var now = DateTimeOffset.UtcNow;
        if (!fresh && _grants.TryGetValue(key, out var cached) && cached.Until > now)
            return cached.Grant;

        using var request = new HttpRequestMessage(HttpMethod.Get, "internal/sittings/authorizations");
        request.Headers.TryAddWithoutValidation(LearningServiceGate.Header, _learningKey);
        request.Headers.TryAddWithoutValidation("X-Sitting-Token", token);
        using var response = await _core.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            _grants.TryRemove(key, out _);
            throw new InvalidOperationException("That sitting token is not active.");
        }

        var grant = await response.Content.ReadFromJsonAsync<CoreGrant>(Json, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("That sitting token is not active.");
        if (_rules.GrantCacheSeconds > 0)
        {
            _grants[key] = (grant, now.AddSeconds(_rules.GrantCacheSeconds));
            if (_grants.Count > 50_000)
            {
                foreach (var stale in _grants.Where(pair => pair.Value.Until <= now).Select(pair => pair.Key).ToList())
                    _grants.TryRemove(stale, out _);
            }
        }

        return grant;
    }

    private async Task<Guid> ResumeOrCreate(CoreGrant grant, string token, CancellationToken cancellationToken)
    {
        var hash = TokenHash(token);
        var scale = JsonSerializer.Serialize(grant.Scale, Json);
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO assessment.sitting (
                sitting_id, authorization_id, token_hash, subject_id, wave_id, benchmark_version_id, scale, status, opened_at, limit_seconds)
            VALUES ($1, $2, $3, $4, $5, $6, $7::jsonb, 'open', now(), $8)
            ON CONFLICT (subject_id, wave_id) DO UPDATE
                SET token_hash = EXCLUDED.token_hash,
                    authorization_id = EXCLUDED.authorization_id
                WHERE assessment.sitting.status = 'open'
            RETURNING sitting_id
            """,
            connection);
        command.Parameters.AddWithValue(Guid.NewGuid());
        command.Parameters.AddWithValue(grant.AuthorizationId);
        command.Parameters.AddWithValue(hash);
        command.Parameters.AddWithValue(grant.SubjectId);
        command.Parameters.AddWithValue(grant.WaveId);
        command.Parameters.AddWithValue(grant.BenchmarkVersionId);
        command.Parameters.AddWithValue(scale);
        command.Parameters.AddWithValue(_rules.SittingSeconds);
        var found = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (found is not Guid sittingId)
            throw new InvalidOperationException("This wave already has a sealed result.");
        return sittingId;
    }

    private async Task<OwnedSitting> Find(Guid sittingId, string token, CancellationToken cancellationToken)
    {
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT authorization_id, subject_id, benchmark_version_id
            FROM assessment.sitting
            WHERE sitting_id = $1 AND token_hash = $2
            """,
            connection);
        command.Parameters.AddWithValue(sittingId);
        command.Parameters.AddWithValue(TokenHash(token));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("That sitting token is not active.");
        return new OwnedSitting(reader.GetGuid(0), reader.GetString(1), reader.GetGuid(2));
    }

    private async Task<Guid?> ExistingResult(Guid sittingId, CancellationToken cancellationToken)
    {
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            "SELECT result_id FROM assessment.sealed_result WHERE sitting_id = $1",
            connection);
        command.Parameters.AddWithValue(sittingId);
        var found = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return found is Guid resultId ? resultId : null;
    }

    private async Task<(MeasuredView[] Measured, SealedSkillView[] Skills)> Proficiencies(Guid resultId, CancellationToken cancellationToken)
    {
        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT skill_code, skill_name, proficiency_rank, proficiency_code, proficiency_name, measured, estimate, COALESCE(items_used, 0)
            FROM assessment.sealed_proficiency
            WHERE result_id = $1
            ORDER BY skill_name
            """,
            connection);
        command.Parameters.AddWithValue(resultId);
        var measured = new List<MeasuredView>();
        var skills = new List<SealedSkillView>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var isMeasured = reader.GetBoolean(5);
            if (isMeasured)
                measured.Add(new MeasuredView(reader.GetString(0), reader.GetString(1), reader.GetInt32(2), reader.GetString(3), reader.GetString(4)));
            skills.Add(new SealedSkillView(
                reader.GetString(0),
                reader.GetString(1),
                isMeasured,
                reader.IsDBNull(6) ? null : reader.GetDecimal(6),
                reader.GetInt32(7),
                reader.GetInt32(2),
                reader.GetString(4)));
        }

        return (measured.ToArray(), skills.ToArray());
    }

    private static string TokenHash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private sealed record Served(
        Guid ServedId,
        string SkillCode,
        Guid? ItemId,
        Guid? InstanceId,
        int Difficulty,
        int ItemSeconds,
        DateTimeOffset ServedAt,
        DateTimeOffset DeadlineAt)
    {
        public Guid SourceId => ItemId ?? InstanceId!.Value;
    }

    private sealed record SittingRow(Guid SittingId, string SubjectId, int LimitSeconds, int UsedSeconds, int Resumes);

    private sealed record EstimateRow(string SkillCode, string SkillName, int SortOrder, Estimate Estimate, bool Done, bool? Measured);

    private sealed record PanelBody(string Id, string Title, string Body, bool AlwaysShow);

    private sealed record OwnedSitting(Guid AuthorizationId, string SubjectId, Guid BenchmarkVersionId);

    private sealed record CoreSkill(Guid SkillId, string SkillCode, string SkillName, int TargetRank, string TargetCode, string TargetName);

    private sealed record CoreLevel(int Rank, string Code, string Name);

    private sealed record CoreGrant(
        Guid AuthorizationId,
        string SubjectId,
        Guid WaveId,
        Guid BenchmarkVersionId,
        CoreSkill[] Skills,
        CoreLevel[] Scale);

    private sealed record MeasuredView(string SkillCode, string SkillName, int Rank, string Code, string Name);

    private sealed record GapDocument(SkillGapView[]? Gap);
}

/// <summary>
/// ET-02. Free text is marked against the rubric the SME published. Each line
/// is band|cue|what the band means. The share of lines met decides right,
/// partial or wrong; the highest band met is kept for the marking screen.
/// </summary>
public static class Rubric
{
    public sealed record Result(int Met, int Of, double Share, int Band);

    public static Result Mark(string rubric, string response)
    {
        var best = 1;
        var met = 0;
        var of = 0;
        foreach (var line in rubric.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split('|');
            if (parts.Length < 3 || !int.TryParse(parts[0].Trim(), out var band) || band is < 1 or > 5)
                continue;
            of++;
            var cue = parts[1].Trim();
            if (cue.Length > 0 && response.Contains(cue, StringComparison.OrdinalIgnoreCase))
            {
                met++;
                best = Math.Max(best, band);
            }
        }

        return new Result(met, of, of == 0 ? 0 : (double)met / of, best);
    }
}
