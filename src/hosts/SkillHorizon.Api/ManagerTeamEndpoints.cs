using SkillHorizon.Access;
using SkillHorizon.Hosting;
using SkillHorizon.JobRoles;

namespace SkillHorizon.Api;

public static class ManagerTeamEndpoints
{
    public static WebApplication MapManagerTeam(this WebApplication app)
    {
        app.MapGet("/manager/overview", Overview);
        app.MapGet("/manager/team", Team);
        app.MapGet("/manager/team/{employeeId}", Detail);
        app.MapGet("/manager/team/{employeeId}/preview", Preview);
        app.MapGet("/manager/roles", Roles);
        app.MapGet("/manager/roles/{variantId:guid}", Role);
        app.MapGet("/manager/roles/{variantId:guid}/change", Change);
        app.MapGet("/manager/skill-gaps", Gaps);
        app.MapGet("/manager/notifications", Notices);
        app.MapPost("/manager/team/{employeeId}/assign", Assign);
        app.MapPost("/manager/team/{employeeId}/preselect", Preselect);
        app.MapPost("/manager/team/{employeeId}/change", ChangeAssignment);
        app.MapPost("/manager/team/{employeeId}/remove", Remove);
        app.MapPost("/manager/team/{employeeId}/remind", Remind);
        app.MapPost("/manager/team/{employeeId}/skills/{skillId:guid}/confirm", Confirm);
        app.MapPost("/manager/team/{employeeId}/skills/{skillId:guid}/adjust", Adjust);
        app.MapPost("/manager/flags", Flag);
        app.MapPost("/manager/notifications/{noticeId:guid}/read", MarkRead);
        app.MapPost("/manager/roles/{variantId:guid}/seen", Seen);
        return app;
    }

    private static Task<IResult> Overview(HttpContext context, IGrantCheck grants, IManagerTeam team, CancellationToken cancellationToken) =>
        Read(context, grants, manager => team.OverviewAsync(manager, cancellationToken), cancellationToken);

    private static Task<IResult> Team(HttpContext context, IGrantCheck grants, IManagerTeam team, bool? mapped, CancellationToken cancellationToken) =>
        Read(context, grants, manager => team.TeamAsync(manager, mapped ?? false, cancellationToken), cancellationToken);

    private static Task<IResult> Detail(HttpContext context, IGrantCheck grants, IManagerTeam team, string employeeId, CancellationToken cancellationToken) =>
        Read(context, grants, manager => team.DetailAsync(manager, employeeId, cancellationToken), cancellationToken);

    private static Task<IResult> Preview(HttpContext context, IGrantCheck grants, IManagerTeam team, string employeeId, Guid variantId, string? level, string? track, CancellationToken cancellationToken) =>
        Read(context, grants, manager => team.PreviewAsync(manager, employeeId, new ManagerAssignment(variantId, level, track, null, null, null), cancellationToken), cancellationToken);

    private static Task<IResult> Roles(HttpContext context, IGrantCheck grants, IManagerTeam team, CancellationToken cancellationToken) =>
        Read(context, grants, manager => team.RolesAsync(manager, cancellationToken), cancellationToken);

    private static Task<IResult> Role(HttpContext context, IGrantCheck grants, IManagerTeam team, Guid variantId, CancellationToken cancellationToken) =>
        Read(context, grants, manager => team.RoleAsync(manager, variantId, cancellationToken), cancellationToken);

    private static Task<IResult> Change(HttpContext context, IGrantCheck grants, IManagerTeam team, Guid variantId, CancellationToken cancellationToken) =>
        Read(context, grants, manager => team.ChangeAsync(manager, variantId, cancellationToken), cancellationToken);

    private static Task<IResult> Gaps(HttpContext context, IGrantCheck grants, IManagerTeam team, Guid? role, CancellationToken cancellationToken) =>
        Read(context, grants, manager => team.GapsAsync(manager, role, cancellationToken), cancellationToken);

    private static Task<IResult> Notices(HttpContext context, IGrantCheck grants, IManagerTeam team, CancellationToken cancellationToken) =>
        Read(context, grants, manager => team.NoticesAsync(manager, cancellationToken), cancellationToken);

    private static Task<IResult> Assign(HttpContext context, IGrantCheck grants, IManagerTeam team, string employeeId, ManagerAssignment body, CancellationToken cancellationToken) =>
        Run(context, grants, manager => team.AssignAsync(manager, employeeId, body, false, cancellationToken), cancellationToken);

    private static Task<IResult> Preselect(HttpContext context, IGrantCheck grants, IManagerTeam team, string employeeId, ManagerAssignment body, CancellationToken cancellationToken) =>
        Run(context, grants, manager => team.AssignAsync(manager, employeeId, body, true, cancellationToken), cancellationToken);

    private static Task<IResult> ChangeAssignment(HttpContext context, IGrantCheck grants, IManagerTeam team, string employeeId, ChangeBody body, CancellationToken cancellationToken) =>
        Run(context, grants, manager => team.ChangeAssignmentAsync(manager, employeeId, body.Choice, body.Reason ?? "", cancellationToken), cancellationToken);

    private static Task<IResult> Remove(HttpContext context, IGrantCheck grants, IManagerTeam team, string employeeId, CancellationToken cancellationToken) =>
        Run(context, grants, async manager =>
        {
            await team.RemoveAssignmentAsync(manager, employeeId, cancellationToken).ConfigureAwait(false);
            return new { removed = true };
        }, cancellationToken);

    private static Task<IResult> Remind(HttpContext context, IGrantCheck grants, IManagerTeam team, string employeeId, CancellationToken cancellationToken) =>
        Run(context, grants, async manager =>
        {
            await team.RemindAsync(manager, employeeId, cancellationToken).ConfigureAwait(false);
            return new { reminded = true };
        }, cancellationToken);

    private static Task<IResult> Confirm(HttpContext context, IGrantCheck grants, IManagerTeam team, string employeeId, Guid skillId, CancellationToken cancellationToken) =>
        Run(context, grants, async manager =>
        {
            await team.ConfirmSkillAsync(manager, employeeId, skillId, cancellationToken).ConfigureAwait(false);
            return new { confirmed = true };
        }, cancellationToken);

    private static Task<IResult> Adjust(HttpContext context, IGrantCheck grants, IManagerTeam team, string employeeId, Guid skillId, AdjustBody body, CancellationToken cancellationToken) =>
        Run(context, grants, async manager =>
        {
            await team.AdjustSkillAsync(manager, employeeId, skillId, body.Level, body.Reason ?? "", cancellationToken).ConfigureAwait(false);
            return new { adjusted = true };
        }, cancellationToken);

    private static Task<IResult> Flag(HttpContext context, IGrantCheck grants, IManagerTeam team, FlagBody body, CancellationToken cancellationToken) =>
        Run(context, grants, async manager => new { flagId = await team.FlagMissingRoleAsync(manager, body.EmployeeId, body.Note ?? "", cancellationToken).ConfigureAwait(false) }, cancellationToken);

    private static Task<IResult> MarkRead(HttpContext context, IGrantCheck grants, IManagerTeam team, Guid noticeId, CancellationToken cancellationToken) =>
        Run(context, grants, async manager =>
        {
            await team.MarkNoticeReadAsync(manager, noticeId, cancellationToken).ConfigureAwait(false);
            return new { read = true };
        }, cancellationToken);

    private static Task<IResult> Seen(HttpContext context, IGrantCheck grants, IManagerTeam team, Guid variantId, CancellationToken cancellationToken) =>
        Run(context, grants, async manager =>
        {
            await team.MarkVersionSeenAsync(manager, variantId, cancellationToken).ConfigureAwait(false);
            return new { seen = true };
        }, cancellationToken);

    private static async Task<IResult> Read<T>(HttpContext context, IGrantCheck grants, Func<string, Task<T>> action, CancellationToken cancellationToken)
    {
        var manager = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (manager.Problem is not null)
            return manager.Problem;
        return await Run(action, manager.Id!).ConfigureAwait(false);
    }

    private static async Task<IResult> Run<T>(HttpContext context, IGrantCheck grants, Func<string, Task<T>> action, CancellationToken cancellationToken)
    {
        var manager = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (manager.Problem is not null)
            return manager.Problem;
        return await Run(action, manager.Id!).ConfigureAwait(false);
    }

    private static async Task<IResult> Run<T>(Func<string, Task<T>> action, string managerId)
    {
        try
        {
            return Results.Ok(await action(managerId).ConfigureAwait(false));
        }
        catch (JobRoleException exception)
        {
            return Results.Problem(title: "Team refused", detail: exception.Message, statusCode: exception.Status);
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
                detail: "This page is read from the people manager workspace.",
                statusCode: StatusCodes.Status403Forbidden));
        }

        return (subject, null);
    }

    private sealed record ChangeBody(Guid VariantId, string? Level, string? Track, Guid? GrowthVariantId, string? GrowthLevel, string? GrowthTrack, string? Reason)
    {
        public ManagerAssignment Choice => new(VariantId, Level, Track, GrowthVariantId, GrowthLevel, GrowthTrack);
    }

    private sealed record AdjustBody(int Level, string? Reason);

    private sealed record FlagBody(string? EmployeeId, string? Note);
}
