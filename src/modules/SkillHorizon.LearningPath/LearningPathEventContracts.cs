using Npgsql;

namespace SkillHorizon.LearningPath;

public static class LearningPathEventTypes
{
    public const string Created = "created";
    public const string StepsSynced = "steps_synced";
    public const string LessonGenerated = "lesson_generated";
    public const string LessonCheckFailed = "lesson_check_failed";
    public const string FallbackUsed = "fallback_used";
    public const string StepDone = "step_done";
    public const string WarningShown = "warning_shown";
    public const string RetakeRequested = "retake_requested";
    public const string RetakeBlocked = "retake_blocked";
    public const string RetakePassed = "retake_passed";
    public const string RetakeFailed = "retake_failed";
    public const string Regenerated = "regenerated";
    public const string BenchmarkChanged = "benchmark_changed";
}

public interface ILearningPathEventLog
{
    Task AppendAsync(LearningPathEventWrite write, CancellationToken cancellationToken);

    Task AppendInTransactionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        LearningPathEventWrite write,
        CancellationToken cancellationToken);
}

public sealed record LearningPathEventWrite(
    string? EmployeeId,
    Guid? LearningPathId,
    Guid? LearningPathStepId,
    string EventType,
    IReadOnlyDictionary<string, object?>? Details = null);