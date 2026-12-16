using Npgsql;
using SkillHorizon.SkillAssessment;

namespace SkillHorizon.LearningPath;

public sealed class PostgresLearningPathGapReader(NpgsqlDataSource dataSource) : ILearningPathGapReader
{
    public const string TakeAssessmentMessage =
        "Take the assessment for this skill to open learning steps on your path.";

    public async Task<LearningPathGapSnapshot> ReadForEmployeeAsync(
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT p.skill_id, s.display_name, p.target_level, p.verified_level, p.gap,
                   p.is_core, p.choice_group_label, p.status, p.missed_sub_topic_ids,
                   p.cooldown_until, p.last_session_id, p.updated_at
            FROM skill_bank.employee_skill_progress p
            JOIN skill_language.skill s ON s.public_code = p.skill_id
            WHERE p.employee_id = $1
              AND p.status IN ($2, $3)
            ORDER BY p.skill_id
            """,
            connection);
        command.Parameters.AddWithValue(employeeId);
        command.Parameters.AddWithValue(ProgressStatus.Gap);
        command.Parameters.AddWithValue(ProgressStatus.NotTested);

        var gaps = new List<LearningPathGapRow>();
        var prompts = new List<LearningPathAssessmentPrompt>();

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var status = reader.GetString(7);
            var code = reader.GetString(0);
            var name = reader.GetString(1);
            var target = reader.GetInt16(2);
            var verified = reader.GetInt16(3);
            var gap = reader.GetInt16(4);
            var isCore = reader.GetBoolean(5);
            var choiceGroup = reader.IsDBNull(6) ? null : reader.GetString(6);
            var missed = reader.GetFieldValue<string[]>(8);
            DateTimeOffset? cooldown = reader.IsDBNull(9) ? null : reader.GetFieldValue<DateTimeOffset>(9);
            long? lastSession = reader.IsDBNull(10) ? null : reader.GetInt64(10);
            var updated = reader.GetFieldValue<DateTimeOffset>(11);

            if (string.Equals(status, ProgressStatus.Gap, StringComparison.Ordinal))
            {
                gaps.Add(new LearningPathGapRow(
                    code,
                    name,
                    target,
                    verified,
                    gap,
                    isCore,
                    choiceGroup,
                    missed,
                    cooldown,
                    lastSession,
                    updated));
            }
            else if (string.Equals(status, ProgressStatus.NotTested, StringComparison.Ordinal))
            {
                prompts.Add(new LearningPathAssessmentPrompt(
                    code,
                    name,
                    target,
                    isCore,
                    TakeAssessmentMessage));
            }
        }

        return new LearningPathGapSnapshot(gaps, prompts);
    }
}