using Npgsql;

namespace SkillHorizon.JobRoles;

public interface IRoleAssignmentSkillProgress
{
    Task SyncForAssignmentAsync(
        string employeeId,
        Guid assignmentId,
        IReadOnlyList<ResolvedRoleSkillTarget> skills,
        int windowDays,
        CancellationToken cancellationToken);

    Task MarkAssessmentStartedAsync(
        string employeeId,
        Guid assignmentId,
        string skillPublicCode,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken);

    Task ApplyAssessmentOutcomeAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string employeeId,
        Guid? assignmentId,
        string skillPublicCode,
        int targetLevel,
        int verifiedLevel,
        string[] missedSubTopics,
        bool failedAttempt,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken);
}