using System.Text.Json;
using System.Text.RegularExpressions;
using Npgsql;

namespace SkillHorizon.Learning;

/// <summary>A follow-up as the browser sees it: the question, the answer it follows, and opaque options.</summary>
public sealed record SittingFollowUp(Guid StepId, string Stage, string SkillName, string Question, string? YouChose, IReadOnlyList<SittingChoice> Options);

/// <summary>What the follow-ups in one area showed. It explains the level; it never moves it.</summary>
public sealed record FollowUpSummary(string SkillCode, string SkillName, int Asked, int Sound, int ProofAsked, int ProofSound, string Note);

/// <summary>
/// Follow-ups (plan 23). After a family question whose family has follow-ups switched
/// on, the sitting may ask "which fact decided your answer?" and, where the level's
/// rule says so, "which check would prove it?". Every follow-up is a choice.
///
/// Everything comes from tables L&D edit in Studio:
///   - assessment.followup_rule: per level, when to ask (none, on a surprise, always),
///     the surprise margin, how many reasons to show, whether to ask for proof, wording.
///   - assessment.followup_family: which families ask, their proof question and weak check.
///   - assessment.family_branch and family_option: the reason behind each option and the
///     check that proves each branch.
///
/// It adapts to the person: the reasons shown depend on the answer chosen (the chosen
/// answer's reason, the key's reason when they differ, others from the screen, then
/// "not sure"), and the "prove it" step comes only after a sound "why".
/// The pairing of answer and reason names what happened (sound, lucky, misread the
/// case, saw the right fact but chose the wrong fix, guessed). It explains; it never
/// moves the estimate.
/// </summary>
public sealed partial class AssessmentSession
{
    public async Task<OpenSitting> AnswerFollowUpAsync(Guid sittingId, string token, Guid stepId, Guid optionId, CancellationToken cancellationToken)
    {
        var grant = await Grant(token, fresh: false, cancellationToken).ConfigureAwait(false);
        await RequireOpen(sittingId, grant, cancellationToken).ConfigureAwait(false);

        await using var connection = await _assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await LockSitting(connection, transaction, sittingId, cancellationToken).ConfigureAwait(false);

        string stage;
        Guid servedId;
        bool right;
        string? tag;
        await using (var read = new NpgsqlCommand(
            """
            SELECT step.stage, step.served_id, step.answer_right, option.tag
            FROM assessment.followup_step AS step
            LEFT JOIN assessment.followup_step_option AS option ON option.step_id = step.step_id AND option.option_id = $3
            WHERE step.step_id = $1 AND step.sitting_id = $2 AND step.answered_at IS NULL
            FOR UPDATE OF step
            """,
            connection,
            transaction))
        {
            read.Parameters.AddWithValue(stepId);
            read.Parameters.AddWithValue(sittingId);
            read.Parameters.AddWithValue(optionId);
            await using var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("That follow-up is not the one this sitting is waiting on.");
            stage = reader.GetString(0);
            servedId = reader.GetGuid(1);
            right = reader.GetBoolean(2);
            tag = reader.IsDBNull(3) ? null : reader.GetString(3);
        }

        if (tag is null)
            throw new InvalidOperationException("That option is not on this follow-up.");
        var signal = stage == "why"
            ? WhySignal(right, tag)
            : tag switch { "sound" => "proof_sound", "weak" => "proof_weak", _ => "proof_other" };

        await using (var update = new NpgsqlCommand(
            "UPDATE assessment.followup_step SET chosen = $2, signal = $3, answered_at = now() WHERE step_id = $1",
            connection,
            transaction))
        {
            update.Parameters.AddWithValue(stepId);
            update.Parameters.AddWithValue(optionId);
            update.Parameters.AddWithValue(signal);
            await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        // Only a sound "why" earns the "prove it" step, and only where the level's rule asks for it.
        if (stage == "why" && signal == "sound")
            await AddProofStep(connection, transaction, sittingId, servedId, cancellationToken).ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return await Current(sittingId, resume: false, "Answer saved.", cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Called inside the answer transaction, after the family question is closed.</summary>
    private async Task MaybeAddWhyStep(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid sittingId,
        Guid servedId,
        string skillCode,
        Guid instanceId,
        Guid choiceId,
        Outcome outcome,
        double thetaBefore,
        CancellationToken cancellationToken)
    {
        if (!_rules.FollowUps)
            return;
        var rule = await Rule(connection, transaction, instanceId, cancellationToken).ConfigureAwait(false);
        if (rule is null || rule.Ask == "none")
            return;
        var right = outcome == Outcome.Right;
        // "surprise": only a right answer above where the estimate stood is worth checking for luck.
        if (rule.Ask == "surprise" && !(right && rule.Level > thetaBefore + rule.SurpriseMargin))
            return;

        var reasons = await Reasons(connection, transaction, instanceId, cancellationToken).ConfigureAwait(false);
        if (!reasons.TryGetValue(choiceId, out var chosen) || !reasons.TryGetValue(rule.CorrectChoice, out var key))
            return;
        if (string.IsNullOrWhiteSpace(chosen.Reason) || string.IsNullOrWhiteSpace(key.Reason))
            return;

        var picked = new List<(string Text, string Tag)> { (chosen.Reason, right ? "key" : "chosen") };
        if (!right && key.Reason != chosen.Reason)
            picked.Add((key.Reason, "key"));
        foreach (var other in reasons.Values.Select(reason => reason.Reason).OfType<string>()
                     .Where(text => text.Length > 0 && picked.All(seen => seen.Text != text))
                     .Distinct()
                     .OrderBy(_ => Random.Shared.Next()))
        {
            if (picked.Count >= rule.ReasonsShown)
                break;
            picked.Add((other, "other"));
        }

        var options = picked.OrderBy(_ => Random.Shared.Next()).Append((rule.UnsureText, "unsure")).ToList();
        await InsertStep(connection, transaction, sittingId, servedId, skillCode, "why", rule.WhyQuestion, chosen.Label, options, right, cancellationToken).ConfigureAwait(false);
    }

    private async Task AddProofStep(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid sittingId, Guid servedId, CancellationToken cancellationToken)
    {
        Guid instanceId;
        string skillCode;
        await using (var read = new NpgsqlCommand("SELECT instance_id, skill_code FROM assessment.served WHERE served_id = $1", connection, transaction))
        {
            read.Parameters.AddWithValue(servedId);
            await using var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false) || reader.IsDBNull(0))
                return;
            instanceId = reader.GetGuid(0);
            skillCode = reader.GetString(1);
        }

        var rule = await Rule(connection, transaction, instanceId, cancellationToken).ConfigureAwait(false);
        if (rule is null || !rule.AskProof || string.IsNullOrWhiteSpace(rule.WeakCheck))
            return;

        var checks = new List<(string Branch, string Text)>();
        await using (var read = new NpgsqlCommand(
            """
            SELECT branch.branch, branch.check_text
            FROM assessment.instance AS instance
            JOIN assessment.family_branch AS branch ON branch.family_id = instance.family_id
            WHERE instance.instance_id = $1 AND COALESCE(branch.check_text, '') <> ''
            """,
            connection,
            transaction))
        {
            read.Parameters.AddWithValue(instanceId);
            await using var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                checks.Add((reader.GetString(0), Sentence(reader.GetString(1))));
        }

        var sound = checks.FirstOrDefault(check => check.Branch == rule.Branch).Text;
        var others = checks.Where(check => check.Branch != rule.Branch && check.Text != sound).Select(check => check.Text).Distinct().OrderBy(_ => Random.Shared.Next()).Take(2).ToList();
        if (sound is null || others.Count == 0)
            return;
        var options = new List<(string Text, string Tag)> { (sound, "sound"), (Sentence(rule.WeakCheck), "weak") };
        options.AddRange(others.Select(text => (text, "other")));
        await InsertStep(connection, transaction, sittingId, servedId, skillCode, "proof", rule.ProofQuestion, null,
            options.OrderBy(_ => Random.Shared.Next()).ToList(), right: true, cancellationToken).ConfigureAwait(false);
    }

    private static async Task InsertStep(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid sittingId,
        Guid servedId,
        string skillCode,
        string stage,
        string question,
        string? youChose,
        IReadOnlyList<(string Text, string Tag)> options,
        bool right,
        CancellationToken cancellationToken)
    {
        var stepId = Guid.NewGuid();
        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO assessment.followup_step (step_id, sitting_id, served_id, skill_code, stage, question, you_chose, answer_right, created_at)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, now())
            ON CONFLICT (served_id, stage) DO NOTHING
            """,
            connection,
            transaction))
        {
            insert.Parameters.AddWithValue(stepId);
            insert.Parameters.AddWithValue(sittingId);
            insert.Parameters.AddWithValue(servedId);
            insert.Parameters.AddWithValue(skillCode);
            insert.Parameters.AddWithValue(stage);
            insert.Parameters.AddWithValue(question);
            insert.Parameters.AddWithValue((object?)youChose ?? DBNull.Value);
            insert.Parameters.AddWithValue(right);
            if (await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0)
                return;
        }

        var position = 0;
        foreach (var (text, tag) in options)
        {
            await using var option = new NpgsqlCommand(
                "INSERT INTO assessment.followup_step_option (step_id, option_id, position, label, tag) VALUES ($1, $2, $3, $4, $5)",
                connection,
                transaction);
            option.Parameters.AddWithValue(stepId);
            option.Parameters.AddWithValue(Guid.NewGuid());
            option.Parameters.AddWithValue(position++);
            option.Parameters.AddWithValue(text);
            option.Parameters.AddWithValue(tag);
            await option.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>The follow-up waiting for an answer, if any. It comes before the next question.</summary>
    private static async Task<SittingFollowUp?> OpenFollowUp(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid sittingId, CancellationToken cancellationToken)
    {
        Guid stepId;
        string stage, skillName, question;
        string? youChose;
        await using (var read = new NpgsqlCommand(
            """
            SELECT step.step_id, step.stage, COALESCE(estimate.skill_name, step.skill_code), step.question, step.you_chose
            FROM assessment.followup_step AS step
            LEFT JOIN assessment.skill_estimate AS estimate ON estimate.sitting_id = step.sitting_id AND estimate.skill_code = step.skill_code
            WHERE step.sitting_id = $1 AND step.answered_at IS NULL
            ORDER BY step.created_at
            LIMIT 1
            """,
            connection,
            transaction))
        {
            read.Parameters.AddWithValue(sittingId);
            await using var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                return null;
            stepId = reader.GetGuid(0);
            stage = reader.GetString(1);
            skillName = reader.GetString(2);
            question = reader.GetString(3);
            youChose = reader.IsDBNull(4) ? null : reader.GetString(4);
        }

        var options = new List<SittingChoice>();
        await using (var read = new NpgsqlCommand(
            "SELECT option_id, label FROM assessment.followup_step_option WHERE step_id = $1 ORDER BY position",
            connection,
            transaction))
        {
            read.Parameters.AddWithValue(stepId);
            await using var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                options.Add(new SittingChoice(reader.GetGuid(0), reader.GetString(1)));
        }

        return new SittingFollowUp(stepId, stage, skillName, question, youChose, options);
    }

    private static async Task<double> Theta(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid sittingId, string skillCode, CancellationToken cancellationToken)
    {
        await using var read = new NpgsqlCommand("SELECT theta FROM assessment.skill_estimate WHERE sitting_id = $1 AND skill_code = $2", connection, transaction);
        read.Parameters.AddWithValue(sittingId);
        read.Parameters.AddWithValue(skillCode);
        return await read.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is decimal theta ? (double)theta : 1.0;
    }

    private sealed record FollowUpRule(
        int Level, string Ask, double SurpriseMargin, int ReasonsShown, bool AskProof,
        string WhyQuestion, string UnsureText, string ProofQuestion, string? WeakCheck, string Branch, Guid CorrectChoice);

    /// <summary>The level's rule joined with the family's switch, for one rendered version. Null when the family does not ask.</summary>
    private static async Task<FollowUpRule?> Rule(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid instanceId, CancellationToken cancellationToken)
    {
        await using var read = new NpgsqlCommand(
            """
            SELECT family.level, rule.ask, rule.surprise_margin, rule.reasons_shown, rule.ask_proof,
                   rule.why_question, rule.unsure_text, COALESCE(NULLIF(switch.proof_question, ''), rule.proof_question),
                   switch.weak_check, instance.branch, instance.correct_choice
            FROM assessment.instance AS instance
            JOIN assessment.family AS family ON family.family_id = instance.family_id
            JOIN assessment.followup_family AS switch ON switch.family_id = instance.family_id AND switch.enabled
            JOIN assessment.followup_rule AS rule ON rule.level = family.level
            WHERE instance.instance_id = $1
            """,
            connection,
            transaction);
        read.Parameters.AddWithValue(instanceId);
        await using var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new FollowUpRule(
            reader.GetInt32(0), reader.GetString(1), (double)reader.GetDecimal(2), Math.Max(2, reader.GetInt32(3)), reader.GetBoolean(4),
            reader.GetString(5), reader.GetString(6), reader.GetString(7), reader.IsDBNull(8) ? null : reader.GetString(8),
            reader.GetString(9), reader.GetGuid(10));
    }

    /// <summary>
    /// The reason behind each choice on screen. A reason set on the option wins; otherwise an
    /// option that is right in some branch takes that branch's label (the fact that makes it right).
    /// </summary>
    private static async Task<Dictionary<Guid, (string Label, string? Reason)>> Reasons(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid instanceId, CancellationToken cancellationToken)
    {
        var labels = new Dictionary<Guid, string>();
        await using (var read = new NpgsqlCommand("SELECT choices::text FROM assessment.instance WHERE instance_id = $1", connection, transaction))
        {
            read.Parameters.AddWithValue(instanceId);
            if (await read.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is string raw)
                foreach (var choice in JsonSerializer.Deserialize<List<SittingChoice>>(raw, Json) ?? [])
                    labels[choice.ChoiceId] = choice.Label;
        }

        var reasons = new Dictionary<Guid, (string Label, string? Reason)>();
        await using (var read = new NpgsqlCommand(
            """
            SELECT map.choice_id,
                   COALESCE(NULLIF(option.reason, ''),
                            (SELECT branch.label FROM assessment.family_branch AS branch
                             WHERE branch.family_id = instance.family_id AND branch.correct_option = map.option_key
                             ORDER BY branch.branch DESC LIMIT 1))
            FROM assessment.instance_option AS map
            JOIN assessment.instance AS instance ON instance.instance_id = map.instance_id
            LEFT JOIN assessment.family_option AS option ON option.family_id = instance.family_id AND option.option_key = map.option_key
            WHERE map.instance_id = $1
            """,
            connection,
            transaction))
        {
            read.Parameters.AddWithValue(instanceId);
            await using var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var choiceId = reader.GetGuid(0);
                if (labels.TryGetValue(choiceId, out var label))
                    reasons[choiceId] = (label, reader.IsDBNull(1) ? null : Sentence(StripNote(reader.GetString(1))));
            }
        }

        return reasons;
    }

    // A branch label may end with a note for reviewers in brackets; the person never sees it.
    private static string StripNote(string text) => Regex.Replace(text, @"\s*\([^)]*\)\s*$", "").Trim();

    private static string Sentence(string text)
    {
        var trimmed = text.Trim().TrimEnd('.');
        return trimmed.Length == 0 ? "" : char.ToUpperInvariant(trimmed[0]) + trimmed[1..] + ".";
    }

    private static string WhySignal(bool right, string tag) => (right, tag) switch
    {
        (_, "unsure") => "guess",
        (true, "key") => "sound",
        (true, _) => "lucky",
        (false, "chosen") => "misread",
        (false, "key") => "mismatch",
        _ => "inconsistent"
    };

    /// <summary>Per area: how many reasons were sound. Plain words; the level is not touched.</summary>
    private Task<IReadOnlyList<FollowUpSummary>> FollowUpSummaries(Guid resultId, CancellationToken cancellationToken) =>
        FollowUpSummariesAsync(_assessment, resultId, cancellationToken);

    internal static async Task<IReadOnlyList<FollowUpSummary>> FollowUpSummariesAsync(NpgsqlDataSource assessment, Guid resultId, CancellationToken cancellationToken)
    {
        await using var connection = await assessment.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var read = new NpgsqlCommand(
            """
            SELECT step.skill_code, COALESCE(min(estimate.skill_name), step.skill_code),
                   count(*) FILTER (WHERE step.stage = 'why' AND step.signal IS NOT NULL)::int,
                   count(*) FILTER (WHERE step.signal = 'sound')::int,
                   count(*) FILTER (WHERE step.signal = 'lucky')::int,
                   count(*) FILTER (WHERE step.signal = 'misread')::int,
                   count(*) FILTER (WHERE step.signal = 'mismatch')::int,
                   count(*) FILTER (WHERE step.signal = 'guess')::int,
                   count(*) FILTER (WHERE step.stage = 'proof' AND step.signal IS NOT NULL)::int,
                   count(*) FILTER (WHERE step.signal = 'proof_sound')::int
            FROM assessment.sealed_result AS result
            JOIN assessment.followup_step AS step ON step.sitting_id = result.sitting_id
            LEFT JOIN assessment.skill_estimate AS estimate ON estimate.sitting_id = step.sitting_id AND estimate.skill_code = step.skill_code
            WHERE result.result_id = $1
            GROUP BY step.skill_code
            ORDER BY 2
            """,
            connection);
        read.Parameters.AddWithValue(resultId);
        var rows = new List<FollowUpSummary>();
        await using var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var asked = reader.GetInt32(2);
            var sound = reader.GetInt32(3);
            var lucky = reader.GetInt32(4);
            var misread = reader.GetInt32(5);
            var mismatch = reader.GetInt32(6);
            var guess = reader.GetInt32(7);
            var proofAsked = reader.GetInt32(8);
            var proofSound = reader.GetInt32(9);
            if (asked == 0)
                continue;
            var parts = new List<string> { $"{sound} of {asked} reasons matched the case" };
            if (lucky > 0)
                parts.Add($"{lucky} right {(lucky == 1 ? "answer" : "answers")} with another reason");
            if (misread > 0)
                parts.Add($"{misread} read the case another way");
            if (mismatch > 0)
                parts.Add($"{mismatch} saw the right fact but chose another fix");
            if (guess > 0)
                parts.Add($"{guess} marked as not sure");
            if (proofAsked > 0)
                parts.Add($"{proofSound} of {proofAsked} checks would prove it");
            rows.Add(new FollowUpSummary(reader.GetString(0), reader.GetString(1), asked, sound, proofAsked, proofSound, string.Join("; ", parts) + "."));
        }

        return rows;
    }
}
