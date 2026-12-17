using SkillHorizon.Access;
using SkillHorizon.Activation;
using SkillHorizon.Hosting;
using SkillHorizon.JobRoles;
using Microsoft.Extensions.Options;

namespace SkillHorizon.Api;

public static class EmployeeRoleAssignmentEndpoints
{
    public static WebApplication MapEmployeeRoleAssignment(this WebApplication app)
    {
        app.MapGet("/employee/role-assignment", Pending);
        app.MapPost("/employee/role-assignment/{assignmentId:guid}/approve", Approve);
        app.MapPost("/employee/role-assignment/{assignmentId:guid}/reject", Reject);
        return app;
    }

    private static async Task<IResult> Pending(HttpContext context, IGrantCheck grants, IEmployeeRoleAssignment assignments, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var pending = await assignments.GetPendingAsync(Subject(context), cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { assignment = pending });
    }

    private static async Task<IResult> Approve(
        HttpContext context,
        IGrantCheck grants,
        IEmployeeRoleAssignment assignments,
        IWaveAdmission waves,
        IOptions<SkillHorizonOptions> options,
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            var subject = Subject(context);
            await assignments.ApproveAsync(subject, assignmentId, cancellationToken).ConfigureAwait(false);
            var admitted = await waves.AdmitOnProfileAcceptedAsync(
                options.Value.ZoneId,
                subject,
                subject,
                Correlation(context),
                cancellationToken).ConfigureAwait(false);
            return Results.Ok(new { admitted });
        }
        catch (JobRoleException exception)
        {
            return Results.Problem(title: "Assignment refused", detail: exception.Message, statusCode: exception.Status);
        }
    }

    private static async Task<IResult> Reject(
        HttpContext context,
        IGrantCheck grants,
        IEmployeeRoleAssignment assignments,
        Guid assignmentId,
        RejectBody? body,
        CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            await assignments.RejectAsync(Subject(context), assignmentId, body?.Reason ?? "", cancellationToken).ConfigureAwait(false);
            return Results.Ok(new { rejected = true });
        }
        catch (JobRoleException exception)
        {
            return Results.Problem(title: "Assignment refused", detail: exception.Message, statusCode: exception.Status);
        }
    }

    private static async Task<IResult?> RefuseUnless(HttpContext context, IGrantCheck grants, CancellationToken cancellationToken)
    {
        var workspace = context.Request.Headers[SkillHorizonContext.WorkspaceHeader].ToString();
        var subject = Subject(context);
        if (!string.Equals(workspace, Workspaces.Employee, StringComparison.Ordinal)
            || !await grants.HasGrantAsync(subject, Workspaces.Employee, cancellationToken).ConfigureAwait(false))
        {
            return Results.Problem(
                title: "Grant required",
                detail: "This page is read from the employee workspace.",
                statusCode: StatusCodes.Status403Forbidden);
        }

        return null;
    }

    private static string Subject(HttpContext context) => context.User.FindFirst("sub")?.Value ?? "";

    private static string Correlation(HttpContext context) =>
        context.Request.Headers[SkillHorizonContext.CorrelationHeader].ToString().Trim().Length > 0
            ? context.Request.Headers[SkillHorizonContext.CorrelationHeader].ToString()
            : Guid.NewGuid().ToString();

    private sealed record RejectBody(string? Reason);
}