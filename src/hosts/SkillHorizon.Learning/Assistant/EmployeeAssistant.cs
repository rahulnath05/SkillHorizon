using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace SkillHorizon.Learning.Assistant;

public sealed record ConversationMessage(Guid MessageId, string Sender, string Kind, string Text, Card? Card, IReadOnlyList<Chip> Chips, string WordedBy, DateTimeOffset At);

// BriefedAt is when this visit's briefing was written; messages at or after it are new to the person.
public sealed record ConversationView(
    string AssistantName,
    string AssistantMeaning,
    bool FreeQuestions,
    IReadOnlyList<ConversationMessage> Messages,
    IReadOnlyList<Chip> Chips,
    DateTimeOffset? BriefedAt,
    AssistantTimelineStrip? Timeline);

public sealed record AskBody(string? Text, string? ChipId);

// Plan 07. The employee's conversation: a briefing on each visit, fixed answers,
// and free answers from a registered model, checked against the record.
public sealed class EmployeeAssistant
{
    private const int HistoryTurns = 6;
    private const int MaxQuestionLength = 500;
    private const int ShownMessages = 80;

    private readonly FactReader _facts;
    private readonly NpgsqlDataSource _progress;
    private readonly HttpClient _core;
    private readonly IAssistantModel _model;
    private readonly AssistantOptions _options;
    private readonly AssessmentOptions _assessment;
    private readonly AssistantTextStore _texts;
    private readonly ILogger<EmployeeAssistant> _log;
    private readonly object _registerGate = new();
    private (bool Registered, DateTimeOffset At)? _register;

    public EmployeeAssistant(FactReader facts, NpgsqlDataSource progress, HttpClient core, IAssistantModel model, AssistantOptions options, AssessmentOptions assessment, AssistantTextStore texts, ILogger<EmployeeAssistant> log)
    {
        _facts = facts;
        _progress = progress;
        _core = core;
        _model = model;
        _options = options;
        _assessment = assessment;
        _texts = texts;
        _log = log;
    }

    // Read live: the minimum comes from the sitting settings table.
    private int MinAnswers => Math.Max(1, _assessment.MinItems);

    public async Task<ConversationView> VisitAsync(Caller caller, CancellationToken cancellationToken)
    {
        var t = await _texts.CurrentAsync(cancellationToken).ConfigureAwait(false);
        var subject = await _facts.SubjectAsync(caller, cancellationToken).ConfigureAwait(false);
        var now = DateTimeOffset.UtcNow;
        var facts = await _facts.ReadAsync(caller, subject, DateOnly.FromDateTime(now.UtcDateTime), cancellationToken).ConfigureAwait(false);
        var factJson = FactJson.Write(facts);

        await using var connection = await _progress.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (var ensure = new NpgsqlCommand(
            "INSERT INTO progress.conversation (subject_id, started_at) VALUES ($1, $2) ON CONFLICT (subject_id) DO NOTHING",
            connection, transaction))
        {
            ensure.Parameters.AddWithValue(subject);
            ensure.Parameters.AddWithValue(now);
            await ensure.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        DateTimeOffset? lastVisit = null;
        FactSheet? before = null;
        await using (var read = new NpgsqlCommand(
            "SELECT last_visit_at, last_facts::text FROM progress.conversation WHERE subject_id = $1 FOR UPDATE",
            connection, transaction))
        {
            read.Parameters.AddWithValue(subject);
            await using var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                lastVisit = reader.IsDBNull(0) ? null : reader.GetFieldValue<DateTimeOffset>(0);
                before = reader.IsDBNull(1) ? null : FactJson.Read(reader.GetString(1));
            }
        }

        var briefing = Briefing.Build(facts, before, new BriefingContext(t, _options.Introduction, Math.Max(0, _options.DueSoonDays)));
        var quiet = before is not null
            && briefing.Count == 1
            && briefing[0].Kind == "no-change"
            && lastVisit is { } last
            && now - last < TimeSpan.FromHours(Math.Max(0, _options.QuietHours));
        if (!quiet)
        {
            var at = now;
            foreach (var message in briefing)
            {
                await InsertAsync(connection, transaction, subject, "assistant", message, factJson, "template", at, cancellationToken).ConfigureAwait(false);
                at = at.AddMilliseconds(1);
            }
        }

        await using (var update = new NpgsqlCommand(
            "UPDATE progress.conversation SET last_visit_at = $2, last_facts = $3::jsonb WHERE subject_id = $1",
            connection, transaction))
        {
            update.Parameters.AddWithValue(subject);
            update.Parameters.AddWithValue(now);
            update.Parameters.AddWithValue(factJson);
            await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        var messages = await ReadMessagesAsync(subject, ShownMessages, cancellationToken).ConfigureAwait(false);
        var free = await FreeQuestionsAsync(caller, cancellationToken).ConfigureAwait(false);
        return new ConversationView(
            _options.Name,
            _options.NameMeaning,
            free,
            messages,
            RoleReadinessAssistant.DynamicChips(facts),
            quiet ? null : now,
            TimelineReader.ToStrip(facts.RoleReadiness));
    }

    public async Task<IReadOnlyList<ConversationMessage>> AskAsync(Caller caller, AskBody body, CancellationToken cancellationToken)
    {
        var t = await _texts.CurrentAsync(cancellationToken).ConfigureAwait(false);
        var chipId = body.ChipId?.Trim() ?? "";
        var text = (body.Text ?? "").Trim();
        if (chipId.Length == 0 && text.Length > 0)
        {
            var intent = RoleReadinessAssistant.MatchFreeTextIntent(text);
            if (intent is not null)
                chipId = intent;
        }

        if (chipId.Length > 0 && !FixedAnswers.IsKnown(chipId))
            throw new InvalidOperationException(t.Say("error.unknown-question"));
        if (chipId.Length == 0 && text.Length == 0)
            throw new InvalidOperationException(t.Say("error.empty-question"));
        if (text.Length > MaxQuestionLength)
            throw new InvalidOperationException(t.Say("error.long-question", ("max", MaxQuestionLength)));

        var subject = await _facts.SubjectAsync(caller, cancellationToken).ConfigureAwait(false);
        var now = DateTimeOffset.UtcNow;
        var facts = await _facts.ReadAsync(caller, subject, DateOnly.FromDateTime(now.UtcDateTime), cancellationToken).ConfigureAwait(false);
        var factJson = FactJson.Write(facts);
        var question = chipId.Length > 0 ? FixedAnswers.Question(chipId, t) : text;

        BriefingMessage reply;
        var wordedBy = "template";
        if (chipId.Length > 0)
        {
            reply = FixedAnswers.Answer(chipId, facts, t, MinAnswers);
        }
        else if (!await FreeQuestionsAsync(caller, cancellationToken).ConfigureAwait(false))
        {
            reply = new BriefingMessage(
                "not-connected",
                t.Say("free.off"),
                null,
                FixedChips(t));
        }
        else
        {
            (reply, wordedBy) = await FreeAnswerAsync(subject, facts, question, t, cancellationToken).ConfigureAwait(false);
        }

        await using var connection = await _progress.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (var ensure = new NpgsqlCommand(
            "INSERT INTO progress.conversation (subject_id, started_at) VALUES ($1, $2) ON CONFLICT (subject_id) DO NOTHING",
            connection, transaction))
        {
            ensure.Parameters.AddWithValue(subject);
            ensure.Parameters.AddWithValue(now);
            await ensure.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        var asked = await InsertAsync(connection, transaction, subject, "person", new BriefingMessage(chipId.Length > 0 ? "chip" : "question", question, null, []), null, "person", now, cancellationToken).ConfigureAwait(false);
        var answered = await InsertAsync(connection, transaction, subject, "assistant", reply, factJson, wordedBy, now.AddMilliseconds(1), cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return [asked, answered];
    }

    private async Task<(BriefingMessage Reply, string WordedBy)> FreeAnswerAsync(string subject, FactSheet facts, string question, AssistantTexts t, CancellationToken cancellationToken)
    {
        if (await TokensUsedTodayAsync(subject, cancellationToken).ConfigureAwait(false) >= _options.DailyTokenBudget)
            return (new BriefingMessage("budget", t.Say("free.budget"), null, FixedChips(t)), "template");

        var history = await ReadHistoryAsync(subject, cancellationToken).ConfigureAwait(false);
        ModelReply answer;
        try
        {
            answer = await _model.AnswerAsync(
                new ModelRequest(t.Say("model.instructions", ("name", _options.Name)), PromptFacts(facts), history, question, _options.MaxOutputTokens),
                cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is InvalidOperationException or HttpRequestException or TaskCanceledException or JsonException)
        {
            _log.LogWarning("assistant.model_failed {Model} {Reason}", _model.ModelName, exception.GetType().Name);
            return (Fallback(facts, t, "fallback.unreachable"), "template");
        }

        await RecordUsageAsync(subject, answer, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(answer.Text))
            return (Fallback(facts, t, "fallback.empty"), "template");

        var check = ReplyCheck.Check(answer.Text, facts, question, t.List("check.level-words"));
        if (!check.Passed)
        {
            // The reply named something the record does not hold. It is not shown (ADR-019).
            _log.LogInformation("assistant.reply_rejected {Model} {Unknown}", _model.ModelName, check.Unknown.Count);
            return (Fallback(facts, t, "fallback.unchecked"), "template");
        }

        var text = answer.Text.Length > 1500 ? answer.Text[..1500] : answer.Text;
        return (new BriefingMessage("answer", text, null, []), _model.ModelName);
    }

    private BriefingMessage Fallback(FactSheet facts, AssistantTexts t, string openingKey)
    {
        var next = FixedAnswers.Answer(FixedAnswers.WhatNext, facts, t, MinAnswers);
        return new BriefingMessage("fallback", t.Say("fallback.frame", ("opening", t.Say(openingKey)), ("answer", next.Text)), next.Card, next.Chips.Concat(FixedChips(t)).ToList());
    }

    private static IReadOnlyList<Chip> FixedChips(AssistantTexts t) =>
        FixedAnswers.All.Select(id => Chip.Ask(id, FixedAnswers.Question(id, t))).ToList();


    // The model sees the record without ids. Item text, keys and other people are never in it.
    private static string PromptFacts(FactSheet facts) => JsonSerializer.Serialize(new
    {
        today = Briefing.Date(facts.Today),
        role = facts.Record?.Role?.ProfileName,
        skills = facts.Skills.Select(skill => new { skill = skill.SkillName, recordedLevel = string.IsNullOrEmpty(skill.CurrentName) ? "not measured yet" : skill.CurrentName, target = skill.TargetName, atOrAboveTarget = skill.CurrentRank >= skill.TargetRank }),
        openAssessment = facts.Sitting is { } sitting ? new { areasDone = sitting.AreasDone, areas = sitting.AreaCount, opened = Briefing.Date(sitting.OpenedAt) } : null,
        latestResult = facts.Result is { } result
            ? new
            {
                sealedOn = Briefing.Date(result.SealedAt),
                areas = result.Skills.Select(skill => new { skill = skill.SkillName, measured = skill.Measured, level = skill.Measured ? skill.LevelName : null, answers = skill.QuestionsUsed > 0 ? skill.QuestionsUsed : (int?)null })
            }
            : null,
        path = facts.Path is { } path
            ? new
            {
                built = Briefing.Date(path.CreatedAt),
                steps = path.Steps.Select(step => new { step = step.Title, status = step.Status == "assigned" ? "open" : "done", due = step.DueOn is { } due ? Briefing.Date(due) : null, evidenceAdded = step.EvidenceAdded, confirmedByManager = step.Validated })
            }
            : null
    }, FactJson.Options);

    private async Task<bool> FreeQuestionsAsync(Caller caller, CancellationToken cancellationToken)
    {
        if (!_model.Connected)
            return false;
        lock (_registerGate)
        {
            if (_register is { } cached && DateTimeOffset.UtcNow - cached.At < TimeSpan.FromMinutes(5))
                return cached.Registered;
        }

        var registered = false;
        try
        {
            using var request = caller.Request(
                HttpMethod.Get,
                "employee/assistant-model?name=" + Uri.EscapeDataString(_model.ModelName) + "&purpose=" + Uri.EscapeDataString(_options.Purpose));
            using var response = await _core.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<RegisterBody>(FactJson.Options, cancellationToken).ConfigureAwait(false);
                registered = body?.Registered == true;
            }
        }
        catch (HttpRequestException)
        {
            registered = false;
        }

        if (!registered)
            _log.LogInformation("assistant.model_not_registered {Model}", _model.ModelName);
        lock (_registerGate)
            _register = (registered, DateTimeOffset.UtcNow);
        return registered;
    }

    private async Task<long> TokensUsedTodayAsync(string subject, CancellationToken cancellationToken)
    {
        await using var connection = await _progress.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            "SELECT COALESCE(sum(input_tokens + output_tokens), 0)::bigint FROM progress.assistant_usage WHERE subject_id = $1 AND used_on = $2",
            connection);
        command.Parameters.AddWithValue(subject);
        command.Parameters.AddWithValue(DateOnly.FromDateTime(DateTime.UtcNow));
        return (long)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0L);
    }

    private async Task RecordUsageAsync(string subject, ModelReply reply, CancellationToken cancellationToken)
    {
        await using var connection = await _progress.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO progress.assistant_usage (subject_id, used_on, calls, input_tokens, output_tokens)
            VALUES ($1, $2, 1, $3, $4)
            ON CONFLICT (subject_id, used_on) DO UPDATE
            SET calls = assistant_usage.calls + 1,
                input_tokens = assistant_usage.input_tokens + EXCLUDED.input_tokens,
                output_tokens = assistant_usage.output_tokens + EXCLUDED.output_tokens
            """,
            connection);
        command.Parameters.AddWithValue(subject);
        command.Parameters.AddWithValue(DateOnly.FromDateTime(DateTime.UtcNow));
        command.Parameters.AddWithValue(reply.InputTokens);
        command.Parameters.AddWithValue(reply.OutputTokens);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        _log.LogInformation("assistant.model_used {Model} {InputTokens} {OutputTokens}", _model.ModelName, reply.InputTokens, reply.OutputTokens);
    }

    private async Task<IReadOnlyList<ModelTurn>> ReadHistoryAsync(string subject, CancellationToken cancellationToken)
    {
        var recent = await ReadMessagesAsync(subject, HistoryTurns, cancellationToken).ConfigureAwait(false);
        return recent.Select(message => new ModelTurn(message.Sender == "assistant" ? "assistant" : "user", message.Text)).ToList();
    }

    private static async Task<ConversationMessage> InsertAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string subject,
        string sender,
        BriefingMessage message,
        string? facts,
        string wordedBy,
        DateTimeOffset at,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO progress.conversation_message (message_id, subject_id, sender, kind, body, card, chips, facts, worded_by, created_at)
            VALUES ($1, $2, $3, $4, $5, $6::jsonb, $7::jsonb, $8::jsonb, $9, $10)
            """,
            connection, transaction);
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(subject);
        command.Parameters.AddWithValue(sender);
        command.Parameters.AddWithValue(message.Kind);
        command.Parameters.AddWithValue(message.Text);
        command.Parameters.Add(new NpgsqlParameter { Value = message.Card is null ? DBNull.Value : JsonSerializer.Serialize(message.Card, FactJson.Options), NpgsqlDbType = NpgsqlDbType.Text });
        command.Parameters.AddWithValue(JsonSerializer.Serialize(message.Chips, FactJson.Options));
        command.Parameters.Add(new NpgsqlParameter { Value = (object?)facts ?? DBNull.Value, NpgsqlDbType = NpgsqlDbType.Text });
        command.Parameters.AddWithValue(wordedBy);
        command.Parameters.AddWithValue(at);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return new ConversationMessage(id, sender, message.Kind, message.Text, message.Card, message.Chips, wordedBy, at);
    }

    private async Task<IReadOnlyList<ConversationMessage>> ReadMessagesAsync(string subject, int count, CancellationToken cancellationToken)
    {
        await using var connection = await _progress.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT message_id, sender, kind, body, card::text, chips::text, worded_by, created_at
            FROM (
                SELECT * FROM progress.conversation_message
                WHERE subject_id = $1
                ORDER BY created_at DESC
                LIMIT $2) AS recent
            ORDER BY created_at
            """,
            connection);
        command.Parameters.AddWithValue(subject);
        command.Parameters.AddWithValue(count);
        var messages = new List<ConversationMessage>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            messages.Add(new ConversationMessage(
                reader.GetGuid(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.IsDBNull(4) ? null : JsonSerializer.Deserialize<Card>(reader.GetString(4), FactJson.Options),
                JsonSerializer.Deserialize<Chip[]>(reader.GetString(5), FactJson.Options) ?? [],
                reader.GetString(6),
                reader.GetFieldValue<DateTimeOffset>(7)));
        }

        return messages;
    }

    private sealed record RegisterBody(bool Registered);
}
