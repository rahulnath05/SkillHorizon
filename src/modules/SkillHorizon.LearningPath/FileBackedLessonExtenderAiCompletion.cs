using System.Text.Json;
using Microsoft.Extensions.Options;

namespace SkillHorizon.LearningPath;

public sealed class FileBackedLessonExtenderAiCompletion(
    IOptions<LearningPathOptions> options,
    LessonExtenderInvocationCounter invocations) : ILessonExtenderAiCompletion
{
    public Task<JsonDocument> RunAsync(
        LessonExtenderRequest request,
        LessonExtenderRewriteContext? rewrite,
        CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        invocations.Count++;
        LearningPathSkillPack.EnsureExtenderPresent(options);

        return request.Job switch
        {
            "extra" => Task.FromResult(StructuredLessonExtenderWriter.WriteExtra(
                request.Material,
                request.ExtraType!,
                request.Section!.SectionId,
                rewrite)),
            "question" => Task.FromResult(StructuredLessonExtenderWriter.WriteQuestion(
                request.Material,
                request.Section!.SectionId,
                request.Question!)),
            "where_next" => Task.FromResult(StructuredLessonExtenderWriter.WriteWhereNext(request.Material)),
            _ => throw new InvalidOperationException($"Unknown extender job '{request.Job}'."),
        };
    }
}