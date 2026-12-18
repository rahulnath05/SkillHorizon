using SkillHorizon.Access;
using SkillHorizon.Hosting;
using SkillHorizon.JobRoles;
using SkillHorizon.LearningPath;
using SkillHorizon.SkillAssessment;

namespace SkillHorizon.Api;

public static class RoleMappingEndpoints
{
    public static WebApplication MapRoleMapping(this WebApplication app)
    {
        app.MapGet("/manager/role-mapping/reportees", Reportees);
        app.MapPost("/manager/role-mapping/team/{employeeId}/assign", Assign);
        app.MapPost("/manager/role-mapping/team/{employeeId}/reassign", Reassign);
        app.MapPost("/manager/role-mapping/team/{employeeId}/nudge", Nudge);
        app.MapGet("/employee/role", EmployeeRolePage);
        app.MapGet("/employee/home", EmployeeHomeScreen);
        app.MapGet("/employee/role-mapping/pending", Pending);
        app.MapPost("/employee/role-mapping/assignments/{assignmentId:guid}/approve", Approve);
        app.MapPost("/employee/role-mapping/assignments/{assignmentId:guid}/reject", Reject);
        app.MapGet("/employee/notifications", EmployeeNotices);
        app.MapPost("/employee/notifications/{noticeId:guid}/read", EmployeeNoticeRead);
        return app;
    }

    private static Task<IResult> Reportees(HttpContext context, IGrantCheck grants, IRoleMappingFlow flow, CancellationToken cancellationToken) =>
        ManagerRead(context, grants, manager => flow.ListReporteesAsync(manager, cancellationToken), cancellationToken);

    private static Task<IResult> Assign(HttpContext context, IGrantCheck grants, IRoleMappingFlow flow, string employeeId, AssignBody body, CancellationToken cancellationToken) =>
        ManagerRun(context, grants, manager => flow.AssignAsync(manager, employeeId, body.Choice, body.ManagerComment, cancellationToken), cancellationToken);

    private static Task<IResult> Reassign(HttpContext context, IGrantCheck grants, IRoleMappingFlow flow, string employeeId, ReassignBody body, CancellationToken cancellationToken) =>
        ManagerRun(
            context,
            grants,
            manager => flow.ReassignAsync(manager, employeeId, body.Choice, body.ManagerComment, body.ReplacesAssignmentId, cancellationToken),
            cancellationToken);

    private static Task<IResult> Nudge(HttpContext context, IGrantCheck grants, IRoleMappingFlow flow, string employeeId, CancellationToken cancellationToken) =>
        ManagerRun(
            context,
            grants,
            async manager =>
            {
                await flow.NudgeProfileAsync(manager, employeeId, cancellationToken).ConfigureAwait(false);
                return new { nudged = true };
            },
            cancellationToken);

    private static Task<IResult> EmployeeRolePage(
        HttpContext context,
        IGrantCheck grants,
        IEmployeeRolePage rolePage,
        DateOnly? asOf,
        CancellationToken cancellationToken) =>
        EmployeeRead(
            context,
            grants,
            employee => rolePage.LoadAsync(employee, asOf ?? DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken),
            cancellationToken);

    private static Task<IResult> EmployeeHomeScreen(
        HttpContext context,
        IGrantCheck grants,
        IEmployeeHomeScreen homeScreen,
        DateOnly? asOf,
        CancellationToken cancellationToken) =>
        EmployeeRead(
            context,
            grants,
            employee => homeScreen.LoadAsync(employee, asOf ?? DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken),
            cancellationToken);

    private static Task<IResult> Pending(HttpContext context, IGrantCheck grants, IRoleMappingFlow flow, CancellationToken cancellationToken) =>
        EmployeeRead(context, grants, employee => flow.PendingAssignmentForEmployeeAsync(employee, cancellationToken), cancellationToken);

    private static Task<IResult> Approve(
        HttpContext context,
        IGrantCheck grants,
        IRoleMappingFlow flow,
        IEmployeeSkillProgress skillProgress,
        Guid assignmentId,
        DateOnly? asOf,
        CancellationToken cancellationToken) =>
        EmployeeRun(
            context,
            grants,
            async employee =>
            {
                await flow.ApproveAssignmentAsync(employee, assignmentId, cancellationToken).ConfigureAwait(false);
                await skillProgress.SyncFromCurrentRoleAsync(
                    employee,
                    asOf ?? DateOnly.FromDateTime(DateTime.UtcNow),
                    "primary",
                    cancellationToken).ConfigureAwait(false);
                return new { approved = true };
            },
            cancellationToken);

    private static Task<IResult> Reject(HttpContext context, IGrantCheck grants, IRoleMappingFlow flow, Guid assignmentId, RejectBody body, CancellationToken cancellationToken) =>
        EmployeeRun(
            context,
            grants,
            async employee =>
            {
                await flow.RejectAssignmentAsync(employee, assignmentId, body.Reason ?? "", cancellationToken).ConfigureAwait(false);
                return new { rejected = true };
            },
            cancellationToken);

    private static Task<IResult> EmployeeNotices(HttpContext context, IGrantCheck grants, IRoleMappingFlow flow, CancellationToken cancellationToken) =>
        EmployeeRead(context, grants, employee => flow.ListNotificationsAsync(employee, cancellationToken), cancellationToken);

    private static Task<IResult> EmployeeNoticeRead(HttpContext context, IGrantCheck grants, IRoleMappingFlow flow, Guid noticeId, CancellationToken cancellationToken) =>
        EmployeeRun(
            context,
            grants,
            async employee =>
            {
                await flow.MarkNotificationReadAsync(employee, noticeId, cancellationToken).ConfigureAwait(false);
                return new { read = true };
            },
            cancellationToken);

    private static async Task<IResult> ManagerRead<T>(HttpContext context, IGrantCheck grants, Func<string, Task<T>> action, CancellationToken cancellationToken)
    {
        var manager = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (manager.Problem is not null)
            return manager.Problem;
        return await Run(action, manager.Id!).ConfigureAwait(false);
    }

    private static async Task<IResult> ManagerRun<T>(HttpContext context, IGrantCheck grants, Func<string, Task<T>> action, CancellationToken cancellationToken)
    {
        var manager = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (manager.Problem is not null)
            return manager.Problem;
        return await Run(action, manager.Id!).ConfigureAwait(false);
    }

    private static async Task<IResult> EmployeeRead<T>(HttpContext context, IGrantCheck grants, Func<string, Task<T>> action, CancellationToken cancellationToken)
    {
        var employee = await Employee(context, grants, cancellationToken).ConfigureAwait(false);
        if (employee.Problem is not null)
            return employee.Problem;
        return await Run(action, employee.Id!).ConfigureAwait(false);
    }

    private static async Task<IResult> EmployeeRun<T>(HttpContext context, IGrantCheck grants, Func<string, Task<T>> action, CancellationToken cancellationToken)
    {
        var employee = await Employee(context, grants, cancellationToken).ConfigureAwait(false);
        if (employee.Problem is not null)
            return employee.Problem;
        return await Run(action, employee.Id!).ConfigureAwait(false);
    }

    private static async Task<IResult> Run<T>(Func<string, Task<T>> action, string subjectId)
    {
        try
        {
            // Results.Ok(null) yields an empty body; the web client always parses JSON.
            return Results.Json(await action(subjectId).ConfigureAwait(false));
        }
        catch (JobRoleException exception)
        {
            return Results.Problem(title: "Role mapping refused", detail: exception.Message, statusCode: exception.Status);
        }
    }

    private static async Task<(string? Id, IResult? Problem)> Manager(HttpContext context, IGrantCheck grants, CancellationToken cancellationToken)
    {
        var workspace = context.Request.Headers[SkillHorizonContext.WorkspaceHeader].ToString();
        var subject = context.User.FindFirst("sub")?.Value ?? "";
        if (!string.Equals(workspace, Workspaces.PeopleManager, StringComparison.Ordinal)
            || !await grants.HasGrantAsync(subject, Workspaces.PeopleManager, cancellationToken).ConfigureAwait(false))
        {
            return (null, Results.Problem(
                title: "Grant required",
                detail: "Role mapping for managers is read from the people manager workspace.",
                statusCode: StatusCodes.Status403Forbidden));
        }

        return (subject, null);
    }

    private static async Task<(string? Id, IResult? Problem)> Employee(HttpContext context, IGrantCheck grants, CancellationToken cancellationToken)
    {
        var workspace = context.Request.Headers[SkillHorizonContext.WorkspaceHeader].ToString();
        var subject = context.User.FindFirst("sub")?.Value ?? "";
        if (!string.Equals(workspace, Workspaces.Employee, StringComparison.Ordinal)
            || !await grants.HasGrantAsync(subject, Workspaces.Employee, cancellationToken).ConfigureAwait(false))
        {
            return (null, Results.Problem(
                title: "Grant required",
                detail: "Role mapping for employees is read from the employee workspace.",
                statusCode: StatusCodes.Status403Forbidden));
        }

        return (subject, null);
    }

    private sealed record AssignBody(Guid VariantId, string? Level, string? Track, string? ManagerComment)
    {
        public ManagerAssignment Choice => new(VariantId, Level, Track, null, null, null);
    }

    private sealed record ReassignBody(Guid VariantId, string? Level, string? Track, string? ManagerComment, Guid ReplacesAssignmentId)
    {
        public ManagerAssignment Choice => new(VariantId, Level, Track, null, null, null);
    }

    private sealed record RejectBody(string? Reason);
}