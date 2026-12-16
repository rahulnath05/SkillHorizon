using SkillHorizon.Access;
using SkillHorizon.LearningPath;

namespace SkillHorizon.Api;

public static class LearningPathEndpoints
{
    public static WebApplication MapLearningPath(this WebApplication app)
    {
        app.MapGet("/learning-path/gap-snapshot", GapSnapshot);
        app.MapGet("/learning-path/prerequisites", Prerequisites);
        app.MapPost("/learning-path/generate", GenerateRolePath);
        return app;
    }

    private static async Task<IResult> GenerateRolePath(
        HttpContext context,
        IGrantCheck grants,
        ILearningPathGenerator generator,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        var employeeId = EmployeeId(context);
        if (employeeId.Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        var result = await generator.GenerateRolePathAsync(employeeId, cancellationToken).ConfigureAwait(false);
        if (result.Steps.Count == 0)
        {
            return Results.Json(
                new { code = "no_gaps", message = "No gap skills to place on the path. Sync progress and complete assessments first." },
                statusCode: StatusCodes.Status409Conflict);
        }

        return Results.Ok(result);
    }

    private static async Task<IResult> Prerequisites(
        HttpContext context,
        IGrantCheck grants,
        ISkillPrerequisites prerequisites,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        if (EmployeeId(context).Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        var rows = await prerequisites.ListAllAsync(cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { prerequisites = rows });
    }

    private static async Task<IResult> GapSnapshot(
        HttpContext context,
        IGrantCheck grants,
        ILearningPathGapReader gaps,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        var employeeId = EmployeeId(context);
        if (employeeId.Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        var snapshot = await gaps.ReadForEmployeeAsync(employeeId, cancellationToken).ConfigureAwait(false);
        return Results.Ok(snapshot);
    }

    private static async Task<IResult?> EmployeeWorkspaceOnly(
        IGrantCheck grants,
        string subjectId,
        CancellationToken cancellationToken)
    {
        if (await grants.HasGrantAsync(subjectId, "employee", cancellationToken).ConfigureAwait(false))
            return null;
        return Results.Json(
            new { code = "workspace", message = "This route is for the employee workspace." },
            statusCode: StatusCodes.Status403Forbidden);
    }

    private static string Subject(HttpContext context) => context.User.FindFirst("sub")?.Value ?? "";

    private static string EmployeeId(HttpContext context) => context.User.FindFirst("employee_id")?.Value ?? "";
}