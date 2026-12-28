using SkillHorizon.Access;
using SkillHorizon.Hosting;
using SkillHorizon.JobRoles;

namespace SkillHorizon.Api;

public static class RoleReadinessTimelineEndpoints
{
    public static WebApplication MapRoleReadinessTimeline(this WebApplication app)
    {
        app.MapGet("/employee/home-timeline", HomeTimeline);
        app.MapGet("/employee/learning-path", RoleLearningPathList);
        return app;
    }

    private static Task<IResult> HomeTimeline(
        HttpContext context,
        IGrantCheck grants,
        IEmployeeHomeTimeline timeline,
        DateOnly? asOf,
        CancellationToken cancellationToken) =>
        EmployeeRead(
            context,
            grants,
            employee => timeline.LoadHomeTimelineAsync(
                employee,
                asOf ?? DateOnly.FromDateTime(DateTime.UtcNow),
                ParseNow(context),
                cancellationToken),
            cancellationToken);

    private static Task<IResult> RoleLearningPathList(
        HttpContext context,
        IGrantCheck grants,
        IEmployeeRoleLearningPathList learningPath,
        DateOnly? asOf,
        CancellationToken cancellationToken) =>
        EmployeeRead(
            context,
            grants,
            employee => learningPath.LoadRoleLearningPathAsync(
                employee,
                asOf ?? DateOnly.FromDateTime(DateTime.UtcNow),
                ParseNow(context),
                cancellationToken),
            cancellationToken);

    private static async Task<IResult> EmployeeRead<T>(
        HttpContext context,
        IGrantCheck grants,
        Func<string, Task<T>> action,
        CancellationToken cancellationToken)
    {
        var workspace = context.Request.Headers[SkillHorizonContext.WorkspaceHeader].ToString();
        var subject = context.User.FindFirst("sub")?.Value ?? "";
        if (!string.Equals(workspace, Workspaces.Employee, StringComparison.Ordinal)
            || !await grants.HasGrantAsync(subject, Workspaces.Employee, cancellationToken).ConfigureAwait(false))
        {
            return Results.Problem(
                title: "Grant required",
                detail: "Employee readiness timeline is read from the employee workspace.",
                statusCode: StatusCodes.Status403Forbidden);
        }

        return Results.Json(await action(subject).ConfigureAwait(false));
    }

    private static DateTimeOffset? ParseNow(HttpContext context)
    {
        var raw = context.Request.Query["now"].ToString();
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        return DateTimeOffset.TryParse(raw, out var parsed) ? parsed.ToUniversalTime() : null;
    }
}