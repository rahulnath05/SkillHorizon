using SkillHorizon.Access;
using SkillHorizon.Hosting;
using SkillHorizon.SkillAssessment;

namespace SkillHorizon.Api;

public static class SkillAssessmentEndpoints
{
    public static WebApplication MapSkillAssessment(this WebApplication app)
    {
        app.MapGet("/assessment/role-skill-targets", RoleSkillTargets);
        app.MapPost("/assessment/skill-progress/sync", SyncSkillProgress);
        return app;
    }

    private static async Task<IResult> RoleSkillTargets(
        HttpContext context,
        IGrantCheck grants,
        IRoleSkillTargets targets,
        string? type,
        DateOnly? asOf,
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

        var on = asOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        try
        {
            var result = await targets.ListForEmployeeAsync(employeeId, on, type ?? "primary", cancellationToken).ConfigureAwait(false);
            return Results.Ok(result);
        }
        catch (SkillAssessmentException error) when (error.Status == 404)
        {
            return Results.NotFound(new { code = error.Code, message = error.Message });
        }
    }

    private static async Task<IResult> SyncSkillProgress(
        HttpContext context,
        IGrantCheck grants,
        IEmployeeSkillProgress progress,
        string? type,
        DateOnly? asOf,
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

        var on = asOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        try
        {
            var rows = await progress.SyncFromCurrentRoleAsync(employeeId, on, type ?? "primary", cancellationToken)
                .ConfigureAwait(false);
            return Results.Ok(new { skills = rows });
        }
        catch (SkillAssessmentException error) when (error.Status == 404)
        {
            return Results.NotFound(new { code = error.Code, message = error.Message });
        }
    }

    private static async Task<IResult?> EmployeeWorkspaceOnly(IGrantCheck grants, string subjectId, CancellationToken cancellationToken)
    {
        if (await grants.HasGrantAsync(subjectId, "employee", cancellationToken).ConfigureAwait(false))
            return null;
        return Results.Json(new { code = "workspace", message = "This route is for the employee workspace." }, statusCode: StatusCodes.Status403Forbidden);
    }

    private static string Subject(HttpContext context) => context.User.FindFirst("sub")?.Value ?? "";

    private static string EmployeeId(HttpContext context) => context.User.FindFirst("employee_id")?.Value ?? "";
}