using SkillHorizon.Access;
using SkillHorizon.Hosting;
using SkillHorizon.JobRoles;

namespace SkillHorizon.Api;

public static class JobRolesEndpoints
{
    public static WebApplication MapJobRoles(this WebApplication app)
    {
        app.MapGet("/catalogue/roles", List);
        app.MapGet("/catalogue/roles/{id:guid}", Get);
        app.MapPost("/catalogue/roles", Create);
        app.MapPut("/catalogue/roles/{id:guid}", Update);
        app.MapPost("/catalogue/roles/{id:guid}/submit", Submit);
        app.MapPost("/catalogue/variants/{id:guid}/approve", Decide);
        app.MapPost("/catalogue/variants/{id:guid}/activate", Activate);
        app.MapPost("/catalogue/role-assignments", Assign);
        app.MapGet("/catalogue/people/{employeeId}/readiness", Readiness);
        return app;
    }

    private static Task<IResult> List(HttpContext context, IGrantCheck grants, IJobRoles roles, string? status, string? competency, string? q, CancellationToken cancellationToken) =>
        Read(context, grants, () => roles.ListAsync(status, competency, q, cancellationToken), cancellationToken);

    private static Task<IResult> Get(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, CancellationToken cancellationToken) =>
        Read(context, grants, () => roles.GetAsync(id, cancellationToken), cancellationToken);

    private static async Task<IResult> Create(HttpContext context, IGrantCheck grants, IJobRoles roles, RoleWrite body, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await Run(201, () => roles.CreateAsync(body, Subject(context), cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<IResult> Update(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, RoleWrite body, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        if (int.TryParse(context.Request.Headers.IfMatch.ToString().Trim('"'), out var version))
            body = body with { Version = version };
        var created = body.Version is not null;
        return await Run(created ? 200 : 200, () => roles.UpdateAsync(id, body, Subject(context), cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<IResult> Submit(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, SubmitBody body, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await Run(200, () => roles.SubmitAsync(id, body.VariantIds ?? [], body.Comment, Subject(context), cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<IResult> Decide(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, DecisionBody body, CancellationToken cancellationToken)
    {
        var refused = await Require(context, grants, Workspaces.CompetencyLead, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await Run(200, () => roles.DecideAsync(id, body.Decision ?? "", body.Comment, Subject(context), cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<IResult> Activate(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, ActivateBody body, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        if (body.EffectiveFrom is null)
            return Results.Problem(title: "Job role refused", detail: "An activation needs an effective date.", statusCode: StatusCodes.Status400BadRequest);
        return await Run(200, () => roles.ActivateAsync(id, body.EffectiveFrom.Value, Subject(context), cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<IResult> Assign(HttpContext context, IGrantCheck grants, IJobRoles roles, AssignmentWrite body, CancellationToken cancellationToken)
    {
        var workspace = await Held(context, grants, cancellationToken).ConfigureAwait(false);
        if (workspace is not (Workspaces.LearningAndDevelopment or Workspaces.PeopleManager))
            return Forbidden("Assign a job role from L&D or as the person's manager.");
        return await Run(201, () => roles.AssignAsync(body, Subject(context), workspace == Workspaces.LearningAndDevelopment, cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<IResult> Readiness(HttpContext context, IGrantCheck grants, IJobRoles roles, string employeeId, DateOnly? asOf, string? type, CancellationToken cancellationToken)
    {
        var workspace = await Held(context, grants, cancellationToken).ConfigureAwait(false);
        if (workspace is null)
            return Forbidden("A held workspace is required to read readiness.");
        return await Run(200, () => roles.ReadinessAsync(employeeId, asOf ?? DateOnly.FromDateTime(DateTime.UtcNow), type ?? "primary", Subject(context), workspace, cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<IResult> Read<T>(HttpContext context, IGrantCheck grants, Func<Task<T>> action, CancellationToken cancellationToken)
    {
        if (await Held(context, grants, cancellationToken).ConfigureAwait(false) is null)
            return Forbidden("A held workspace is required to read job roles.");
        return await Run(200, action).ConfigureAwait(false);
    }

    private static async Task<IResult> Run<T>(int status, Func<Task<T>> action)
    {
        try
        {
            var body = await action().ConfigureAwait(false);
            return status == 201 ? Results.Created("/catalogue/roles", body) : Results.Ok(body);
        }
        catch (JobRoleException exception)
        {
            return Results.Problem(title: "Job role refused", detail: exception.Message, statusCode: exception.Status);
        }
    }

    private static async Task<string?> Held(HttpContext context, IGrantCheck grants, CancellationToken cancellationToken)
    {
        var active = context.Request.Headers[SkillHorizonContext.WorkspaceHeader].ToString();
        if (active is not (Workspaces.Employee or Workspaces.PeopleManager or Workspaces.LearningAndDevelopment or Workspaces.CompetencyLead))
            return null;
        return await grants.HasGrantAsync(Subject(context), active, cancellationToken).ConfigureAwait(false) ? active : null;
    }

    private static async Task<IResult?> Learning(HttpContext context, IGrantCheck grants, CancellationToken cancellationToken)
    {
        var active = context.Request.Headers[SkillHorizonContext.WorkspaceHeader].ToString();
        if (string.Equals(active, Workspaces.LearningAndDevelopment, StringComparison.Ordinal)
            && await grants.HasGrantAsync(Subject(context), Workspaces.LearningAndDevelopment, cancellationToken).ConfigureAwait(false))
            return null;
        return Forbidden("This page is refused for the active workspace.");
    }

    private static async Task<IResult?> Require(HttpContext context, IGrantCheck grants, string workspace, CancellationToken cancellationToken)
    {
        var active = context.Request.Headers[SkillHorizonContext.WorkspaceHeader].ToString();
        if (string.Equals(active, workspace, StringComparison.Ordinal)
            && await grants.HasGrantAsync(Subject(context), workspace, cancellationToken).ConfigureAwait(false))
            return null;
        return Forbidden("This page is refused for the active workspace.");
    }

    private static IResult Forbidden(string detail) =>
        Results.Problem(title: "Grant required", detail: detail, statusCode: StatusCodes.Status403Forbidden);

    private static string Subject(HttpContext context) => context.User.FindFirst("sub")?.Value ?? "";

    private sealed record SubmitBody(IReadOnlyList<Guid>? VariantIds, string? Comment);

    private sealed record DecisionBody(string? Decision, string? Comment);

    private sealed record ActivateBody(DateOnly? EffectiveFrom);
}
