using Npgsql;

namespace SkillHorizon.SkillAssessment;

public interface IAssessmentSessionResultWriter
{
    Task WriteCompletedSessionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long sessionId,
        string employeeId,
        CancellationToken cancellationToken);
}