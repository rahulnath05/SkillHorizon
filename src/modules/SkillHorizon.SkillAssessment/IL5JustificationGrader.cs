namespace SkillHorizon.SkillAssessment;

/// <summary>
/// Hook for Part 2+ AI grading of L5 written justifications. Not implemented in Part 1.
/// </summary>
public interface IL5JustificationGrader
{
    Task<L5JustificationGradeResult> GradeAsync(L5JustificationGradeRequest request, CancellationToken cancellationToken);
}

public sealed record L5JustificationGradeRequest(
    long ExposureId,
    string QuestionId,
    string EmployeeId,
    IReadOnlyList<string> SelectedOptionIds,
    string? JustificationText);

public sealed record L5JustificationGradeResult(
    decimal Score,
    bool GradesAgree,
    object? GradingRuns);