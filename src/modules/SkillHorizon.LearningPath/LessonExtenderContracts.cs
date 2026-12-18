using System.Text.Json;

namespace SkillHorizon.LearningPath;

public static class LessonExtenderConstants
{
    public const string ExtenderAiSkillVersion = "lesson-extender@1.0.0";
    public const string ExtraUnavailableMessage = "Couldn't load extra content right now, try again later.";
    public const string QuestionUnavailableMessage = "Couldn't answer right now, try again later.";
    public const string DailyQuestionLimitMessage = "You've reached today's question limit for lessons. You can ask again tomorrow.";

    public static readonly HashSet<string> ExtraTypes = new(StringComparer.Ordinal)
    {
        "more_examples",
        "explain_simpler",
        "go_deeper",
        "extra_exercise",
    };
}

public interface ILessonExtenderAiCompletion
{
    Task<JsonDocument> RunAsync(LessonExtenderRequest request, LessonExtenderRewriteContext? rewrite, CancellationToken cancellationToken);
}

public sealed record LessonExtenderRewriteContext(int Attempt, IReadOnlyList<string> FixInstructions);

public sealed record LessonExtenderRequest(
    string Job,
    LessonWriterMaterial Material,
    string? ExtraType,
    LessonExtenderSectionContext? Section,
    JsonElement? SectionContent,
    string? Question,
    JsonElement? LessonContent);

public sealed record LessonExtenderSectionContext(string SectionId, string Title, string? Description);

public interface ILessonExtraService
{
    Task<LessonExtraResponse> GetOrGenerateAsync(
        string employeeId,
        Guid stepId,
        string sectionId,
        string extraType,
        CancellationToken cancellationToken);
}

public sealed record LessonExtraResponse(bool Available, JsonDocument? Extra, string? Message) : IDisposable
{
    public void Dispose() => Extra?.Dispose();
}

public interface ILessonQuestionService
{
    Task<LessonQuestionResponse> AskAsync(
        string employeeId,
        Guid stepId,
        string sectionId,
        string questionText,
        CancellationToken cancellationToken);
}

public sealed record LessonQuestionResponse(
    bool Answered,
    JsonDocument? Answer,
    string? Message,
    bool LimitReached) : IDisposable
{
    public void Dispose() => Answer?.Dispose();
}

public interface ILessonWhereNextService
{
    Task<LessonWhereNextResponse> GetAsync(string employeeId, Guid stepId, CancellationToken cancellationToken);
}

public sealed record LessonWhereNextResponse(bool Available, JsonDocument? WhereNext) : IDisposable
{
    public void Dispose() => WhereNext?.Dispose();
}

public interface IEmployeeLearningPreferenceStore
{
    Task<EmployeeLearningPreferences> GetAsync(string employeeId, CancellationToken cancellationToken);
    Task SetLessonReferenceNoteDismissedAsync(string employeeId, bool dismissed, CancellationToken cancellationToken);
}

public sealed record EmployeeLearningPreferences(bool LessonReferenceNoteDismissed);

public interface ILessonExtenderStepResolver
{
    Task<LessonExtenderStepContext> ResolveAsync(string employeeId, Guid stepId, CancellationToken cancellationToken);
}

public sealed record LessonExtenderStepContext(
    Guid StepId,
    string SkillCode,
    short Level,
    Guid LessonId,
    JsonDocument LessonContent) : IDisposable
{
    public void Dispose() => LessonContent.Dispose();
}

public sealed class LessonExtenderInvocationCounter
{
    public int Count;
}