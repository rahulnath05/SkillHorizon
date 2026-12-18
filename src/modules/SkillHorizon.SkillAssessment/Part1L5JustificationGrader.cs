namespace SkillHorizon.SkillAssessment;

/// <summary>
/// Placeholder until the AI grader is wired. Rubric marks are not applied automatically.
/// </summary>
public sealed class Part1L5JustificationGrader : IL5JustificationGrader
{
    public Task<L5JustificationGradeResult> GradeAsync(L5JustificationGradeRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(new L5JustificationGradeResult(0m, GradesAgree: false, GradingRuns: null));
}