using Npgsql;
using NpgsqlTypes;

namespace SkillHorizon.SkillAssessment;

public interface IAssessmentIntro
{
    Task<AssessmentIntroView> LoadAsync(
        string employeeId,
        string skillCode,
        Guid? learningPathStepId,
        DateOnly asOf,
        string assignmentType,
        CancellationToken cancellationToken);
}

public sealed record AssessmentIntroView(
    string DisplayName,
    string? RoleTitle,
    string Mode,
    AssessmentIntroSkill Skill,
    int StartLevel,
    int PassMarkPercent,
    int CooldownDays,
    int MaxLevelsPerSitting,
    IReadOnlyList<AssessmentIntroLevelBlueprint> LikelyLevels,
    int TotalMinutes,
    int MaxMinutesIfL5,
    AssessmentIntroBlock Block);

public sealed record AssessmentIntroSkill(
    string SkillCode,
    string Name,
    int TargetLevel,
    int? VerifiedLevel,
    string Status,
    DateTimeOffset? LastAssessedAt,
    DateTimeOffset? CooldownUntil);

public sealed record AssessmentIntroLevelBlueprint(
    int Level,
    int QuestionCount,
    int Minutes,
    bool StartsHere);

public sealed record AssessmentIntroBlock(
    string Kind,
    DateTimeOffset? CooldownUntil,
    long? OpenSessionId,
    string? Message);

public sealed class PostgresAssessmentIntro(
    NpgsqlDataSource dataSource,
    IEmployeeSkillProgress employeeSkillProgress,
    IRoleSkillTargets roleSkillTargets) : IAssessmentIntro
{
    public const int MaxLevelsPerSitting = 3;

    public async Task<AssessmentIntroView> LoadAsync(
        string employeeId,
        string skillCode,
        Guid? learningPathStepId,
        DateOnly asOf,
        string assignmentType,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(skillCode))
            throw new SkillAssessmentException(422, "validation", "skillCode is required.");

        if (await RoleApprovalPendingGate.HasPendingAsync(dataSource, employeeId, cancellationToken).ConfigureAwait(false))
            RoleApprovalPendingGate.Refuse();

        var normalizedSkill = skillCode.Trim();
        var displayName = await LoadDisplayNameAsync(employeeId, cancellationToken).ConfigureAwait(false);
        string? roleTitle = null;
        EmployeeSkillProgressRow? progress = null;

        try
        {
            var rows = await employeeSkillProgress.SyncFromCurrentRoleAsync(employeeId, asOf, assignmentType, cancellationToken)
                .ConfigureAwait(false);
            progress = rows.FirstOrDefault(row =>
                string.Equals(row.SkillCode, normalizedSkill, StringComparison.Ordinal));
            var assignment = await roleSkillTargets.ListForEmployeeAsync(employeeId, asOf, assignmentType, cancellationToken)
                .ConfigureAwait(false);
            roleTitle = $"{assignment.RoleName} ({assignment.LevelCode})";
        }
        catch (SkillAssessmentException error) when (error.Status == 404)
        {
            progress = await LoadProgressDirectAsync(employeeId, normalizedSkill, cancellationToken).ConfigureAwait(false);
        }

        if (progress is null)
            throw new SkillAssessmentException(404, "skill_not_found", "That skill is not on your record.");

        var mode = "assessment";
        int? retakeLevel = null;
        if (learningPathStepId is Guid stepId && stepId != Guid.Empty)
        {
            retakeLevel = await LoadRetakeLevelAsync(employeeId, stepId, normalizedSkill, cancellationToken)
                .ConfigureAwait(false);
            mode = "retake";
        }

        var startLevel = mode == "retake"
            ? retakeLevel!.Value
            : progress.VerifiedLevel > 0 ? progress.VerifiedLevel : progress.TargetLevel;
        startLevel = Math.Clamp(startLevel, 1, 5);

        var verified = progress.Status == ProgressStatus.NotTested && progress.VerifiedLevel == 0
            ? (int?)null
            : progress.VerifiedLevel;

        var likelyLevelNumbers = mode == "retake"
            ? [startLevel]
            : Enumerable.Range(0, MaxLevelsPerSitting)
                .Select(offset => startLevel + offset)
                .Where(level => level <= 5)
                .ToList();

        var blueprints = await LoadBlueprintsAsync(normalizedSkill, likelyLevelNumbers, cancellationToken)
            .ConfigureAwait(false);
        var byLevel = blueprints.ToDictionary(row => row.Level);

        var likely = likelyLevelNumbers
            .Select(level =>
            {
                if (!byLevel.TryGetValue(level, out var bp))
                    throw new SkillAssessmentException(409, "no_blueprint", $"No active blueprint for level L{level}.");
                return new AssessmentIntroLevelBlueprint(
                    level,
                    bp.QuestionCount,
                    bp.Minutes,
                    StartsHere: mode != "retake" && level == startLevel);
            })
            .ToList();

        var passMark = byLevel.TryGetValue(startLevel, out var startBlueprint)
            ? startBlueprint.PassMarkPercent
            : blueprints[0].PassMarkPercent;

        var totalMinutes = likely.Sum(row => row.Minutes);
        var maxMinutesIfL5 = totalMinutes;
        if (mode == "assessment" && likelyLevelNumbers.Max() < 5)
        {
            var l5 = await LoadBlueprintForLevelAsync(normalizedSkill, 5, cancellationToken).ConfigureAwait(false);
            if (l5 is not null)
                maxMinutesIfL5 = totalMinutes - likely[^1].Minutes + l5.Minutes;
        }

        var block = await BuildBlockAsync(
            employeeId,
            normalizedSkill,
            progress,
            cancellationToken).ConfigureAwait(false);

        return new AssessmentIntroView(
            displayName,
            roleTitle,
            mode,
            new AssessmentIntroSkill(
                progress.SkillCode,
                progress.Name,
                progress.TargetLevel,
                verified,
                progress.Status,
                progress.LastAssessedAt,
                progress.CooldownUntil),
            startLevel,
            passMark,
            PostgresAssessmentSessionResultWriter.CooldownDaysAfterFailAtTarget,
            MaxLevelsPerSitting,
            likely,
            totalMinutes,
            maxMinutesIfL5,
            block);
    }

    private async Task<AssessmentIntroBlock> BuildBlockAsync(
        string employeeId,
        string skillCode,
        EmployeeSkillProgressRow progress,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        if (progress.CooldownUntil is DateTimeOffset cooldown && cooldown > now)
        {
            return new AssessmentIntroBlock(
                "cooldown",
                cooldown,
                null,
                "You can retake this on " + cooldown.ToString("yyyy-MM-dd") + ".");
        }

        if (string.Equals(progress.Status, ProgressStatus.NotAssessable, StringComparison.Ordinal))
        {
            return new AssessmentIntroBlock(
                "not_assessable",
                null,
                null,
                "This skill cannot be assessed yet.");
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT id, started_at
            FROM skill_bank.assessment_session
            WHERE employee_id = $1 AND skill_id = $2 AND status = 'in_progress'
            ORDER BY started_at DESC
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(skillCode);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var sessionId = reader.GetInt64(0);
            var startedAt = reader.GetFieldValue<DateTimeOffset>(1);
            if (AssessmentOpenSessionPolicy.IsWithinResumeWindow(startedAt, now))
            {
                return new AssessmentIntroBlock(
                    "open_session",
                    null,
                    sessionId,
                    "A sitting is already open for this skill.");
            }
        }

        return new AssessmentIntroBlock("none", null, null, null);
    }

    private async Task<int> LoadRetakeLevelAsync(
        string employeeId,
        Guid stepId,
        string skillCode,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT s.to_level, s.skill_id
            FROM skill_bank.learning_path_step s
            INNER JOIN skill_bank.learning_path p ON p.id = s.learning_path_id
            WHERE s.id = $1 AND p.employee_id = $2
            """,
            connection);
        command.Parameters.AddWithValue(stepId);
        command.Parameters.AddWithValue(employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            throw new SkillAssessmentException(404, "step_not_found", "That learning path step was not found.");
        var level = reader.GetInt16(0);
        var stepSkill = reader.GetString(1);
        if (!string.Equals(stepSkill, skillCode, StringComparison.Ordinal))
            throw new SkillAssessmentException(422, "skill_mismatch", "That step is for a different skill.");
        return level;
    }

    private async Task<EmployeeSkillProgressRow?> LoadProgressDirectAsync(
        string employeeId,
        string skillCode,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT p.skill_id, s.display_name, p.target_level, p.verified_level, p.gap,
                   p.is_core, p.choice_group_label, p.status, p.cooldown_until, p.last_assessed_at, p.last_session_id
            FROM skill_bank.employee_skill_progress p
            JOIN skill_language.skill s ON s.public_code = p.skill_id
            WHERE p.employee_id = $1 AND p.skill_id = $2
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(skillCode);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        return new EmployeeSkillProgressRow(
            reader.GetString(0),
            reader.GetString(1),
            reader.GetInt16(2),
            reader.GetInt16(3),
            reader.GetInt16(4),
            reader.GetBoolean(5),
            reader.IsDBNull(6) ? null : reader.GetString(6),
            reader.GetString(7),
            reader.IsDBNull(8) ? null : reader.GetFieldValue<DateTimeOffset>(8),
            reader.IsDBNull(9) ? null : reader.GetFieldValue<DateTimeOffset>(9),
            reader.IsDBNull(10) ? null : reader.GetInt64(10));
    }

    private async Task<string> LoadDisplayNameAsync(string employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            "SELECT display_name FROM workforce.person WHERE employee_id = $1",
            connection);
        command.Parameters.AddWithValue(employeeId);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value as string ?? employeeId;
    }

    private sealed record BlueprintRow(int Level, int QuestionCount, int Minutes, int PassMarkPercent);

    private async Task<List<BlueprintRow>> LoadBlueprintsAsync(
        string skillCode,
        IReadOnlyList<int> levels,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT level, question_count, time_limit_seconds, pass_mark_percent
            FROM skill_bank.test_blueprint
            WHERE skill_id = $1 AND is_active AND level = ANY($2)
            ORDER BY level
            """,
            connection);
        command.Parameters.AddWithValue(skillCode);
        command.Parameters.Add(new NpgsqlParameter
        {
            NpgsqlDbType = NpgsqlDbType.Array | NpgsqlDbType.Smallint,
            Value = levels.Select(level => (short)level).ToArray()
        });
        var byLevel = new Dictionary<int, BlueprintRow>();
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var seconds = reader.GetInt32(2);
                byLevel[reader.GetInt16(0)] = new BlueprintRow(
                    reader.GetInt16(0),
                    reader.GetInt16(1),
                    (int)Math.Ceiling(seconds / 60.0),
                    reader.GetInt16(3));
            }
        }

        var list = new List<BlueprintRow>(levels.Count);
        foreach (var level in levels.OrderBy(row => row))
        {
            if (byLevel.TryGetValue(level, out var fromDb))
            {
                list.Add(fromDb);
                continue;
            }

            if (await SkillBankAssessability.LevelHasDescriptorAndSubTopicsAsync(
                    connection, null, skillCode, level, cancellationToken).ConfigureAwait(false))
            {
                var defaults = SkillBankBlueprintDefaults.ForLevel(level);
                list.Add(new BlueprintRow(
                    level,
                    defaults.QuestionCount,
                    SkillBankBlueprintDefaults.MinutesForLevel(level),
                    defaults.PassMarkPercent));
                continue;
            }

            throw new SkillAssessmentException(409, "no_blueprint", "Blueprint coverage is incomplete for this sitting.");
        }

        return list;
    }

    private async Task<AssessmentIntroLevelBlueprint?> LoadBlueprintForLevelAsync(
        string skillCode,
        int level,
        CancellationToken cancellationToken)
    {
        try
        {
            var rows = await LoadBlueprintsAsync(skillCode, [level], cancellationToken).ConfigureAwait(false);
            var row = rows[0];
            return new AssessmentIntroLevelBlueprint(level, row.QuestionCount, row.Minutes, false);
        }
        catch (SkillAssessmentException)
        {
            return null;
        }
    }
}