using SkillHorizon.Access;
using SkillHorizon.Hosting;
using SkillHorizon.JobRoles;

namespace SkillHorizon.Api;

public static class CompetencyLeadEndpoints
{
    public static WebApplication MapCompetencyLead(this WebApplication app)
    {
        app.MapGet("/practice/lead/context", Context);
        app.MapGet("/practice/lead/nav-counts", NavCounts);
        app.MapGet("/practice/lead/home", Home);
        app.MapGet("/practice/lead/approval-queue", ApprovalQueue);
        app.MapPost("/practice/lead/approval-queue/decide", Decide);
        app.MapGet("/practice/lead/requests", Requests);
        app.MapPost("/practice/lead/requests", CreateRequest);
        app.MapPatch("/practice/lead/requests/{requestId:guid}", UpdateRequest);
        app.MapGet("/practice/lead/roles", Roles);
        app.MapGet("/practice/lead/people", People);
        app.MapGet("/practice/lead/people/{employeeId}", Person);
        app.MapGet("/practice/lead/readiness", Readiness);
        app.MapGet("/practice/lead/readiness/roles/{variantId:guid}", ReadinessRole);
        app.MapGet("/practice/lead/technology", Technology);
        app.MapGet("/practice/lead/role-families/{familyId:guid}", Family);
        return app;
    }

    private static Task<IResult> Context(HttpContext context, IGrantCheck grants, ICompetencyLead lead, CancellationToken cancellationToken) =>
        LeadRead(context, grants, lead, leadId => lead.GetContextAsync(leadId, cancellationToken), cancellationToken);

    private static Task<IResult> NavCounts(HttpContext context, IGrantCheck grants, ICompetencyLead lead, CancellationToken cancellationToken) =>
        LeadRead(context, grants, lead, leadId => lead.GetNavCountsAsync(leadId, cancellationToken), cancellationToken);

    private static Task<IResult> Home(HttpContext context, IGrantCheck grants, ICompetencyLead lead, CancellationToken cancellationToken) =>
        LeadRead(context, grants, lead, leadId => lead.GetHomeAsync(leadId, cancellationToken), cancellationToken);

    private static Task<IResult> ApprovalQueue(
        HttpContext context,
        IGrantCheck grants,
        ICompetencyLead lead,
        CancellationToken cancellationToken)
    {
        var level = context.Request.Query["level"].ToString();
        var family = context.Request.Query["family"].ToString();
        var q = context.Request.Query["q"].ToString();
        return LeadRead(context, grants, lead, leadId => lead.GetApprovalQueueAsync(leadId, level, family, q, cancellationToken), cancellationToken);
    }

    private static async Task<IResult> Decide(
        HttpContext context,
        IGrantCheck grants,
        IJobRoles roles,
        LeadDecideBody? body,
        CancellationToken cancellationToken)
    {
        var refused = await Require(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            var result = await roles.DecideBulkAsync(
                body?.VariantIds ?? [],
                body?.Decision ?? "approve",
                body?.Comment,
                Subject(context),
                cancellationToken).ConfigureAwait(false);
            return Results.Ok(result);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Approval refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static Task<IResult> Requests(
        HttpContext context,
        IGrantCheck grants,
        ICompetencyLead lead,
        CancellationToken cancellationToken)
    {
        var kind = context.Request.Query["kind"].ToString();
        var status = context.Request.Query["status"].ToString();
        var q = context.Request.Query["q"].ToString();
        return LeadRead(context, grants, lead, leadId => lead.GetRequestsAsync(leadId, kind, status, q, cancellationToken), cancellationToken);
    }

    private static Task<IResult> Roles(
        HttpContext context,
        IGrantCheck grants,
        ICompetencyLead lead,
        CancellationToken cancellationToken)
    {
        var level = context.Request.Query["level"].ToString();
        var role = context.Request.Query["role"].ToString();
        var q = context.Request.Query["q"].ToString();
        return LeadRead(context, grants, lead, leadId => lead.GetRolesAsync(leadId, level, role, q, cancellationToken), cancellationToken);
    }

    private static Task<IResult> People(
        HttpContext context,
        IGrantCheck grants,
        ICompetencyLead lead,
        CancellationToken cancellationToken)
    {
        var family = context.Request.Query["family"].ToString();
        var status = context.Request.Query["status"].ToString();
        var q = context.Request.Query["q"].ToString();
        _ = int.TryParse(context.Request.Query["page"].ToString(), out var page);
        _ = int.TryParse(context.Request.Query["pageSize"].ToString(), out var pageSize);
        return LeadRead(context, grants, lead, leadId => lead.GetPeopleAsync(leadId, family, status, q, page, pageSize, cancellationToken), cancellationToken);
    }

    private static Task<IResult> Person(
        HttpContext context,
        IGrantCheck grants,
        ICompetencyLead lead,
        string employeeId,
        CancellationToken cancellationToken) =>
        LeadRead(context, grants, lead, leadId => lead.GetPersonAsync(leadId, employeeId, cancellationToken), cancellationToken);

    private static Task<IResult> Readiness(
        HttpContext context,
        IGrantCheck grants,
        ICompetencyLead lead,
        CancellationToken cancellationToken)
    {
        var level = context.Request.Query["level"].ToString();
        var q = context.Request.Query["q"].ToString();
        return LeadRead(context, grants, lead, leadId => lead.GetReadinessAsync(leadId, level, q, cancellationToken), cancellationToken);
    }

    private static Task<IResult> ReadinessRole(
        HttpContext context,
        IGrantCheck grants,
        ICompetencyLead lead,
        Guid variantId,
        CancellationToken cancellationToken) =>
        LeadRead(context, grants, lead, leadId => lead.GetReadinessRoleDetailAsync(leadId, variantId, cancellationToken), cancellationToken);

    private static Task<IResult> Technology(
        HttpContext context,
        IGrantCheck grants,
        ICompetencyLead lead,
        CancellationToken cancellationToken)
    {
        var group = context.Request.Query["group"].ToString();
        var coverage = context.Request.Query["coverage"].ToString();
        var q = context.Request.Query["q"].ToString();
        return LeadRead(context, grants, lead, leadId => lead.GetTechnologyAsync(leadId, group, coverage, q, cancellationToken), cancellationToken);
    }

    private static Task<IResult> Family(
        HttpContext context,
        IGrantCheck grants,
        ICompetencyLead lead,
        Guid familyId,
        CancellationToken cancellationToken) =>
        LeadRead(context, grants, lead, async leadId =>
        {
            var ctx = await lead.GetContextAsync(leadId, cancellationToken).ConfigureAwait(false);
            return await lead.GetRoleFamilyDetailAsync(leadId, familyId, ctx.CompetencyName, cancellationToken).ConfigureAwait(false);
        }, cancellationToken);

    private static async Task<IResult> CreateRequest(
        HttpContext context,
        IGrantCheck grants,
        ICompetencyLead lead,
        LeadCatalogRequestBody? body,
        CancellationToken cancellationToken)
    {
        var refused = await Require(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            var skills = body?.Skills?
                .Select(row => new LeadSkillBenchmark(row.Name ?? "", row.TargetLevel))
                .Where(row => row.Name.Length > 0)
                .ToList();
            var write = new LeadCatalogRequestWrite(
                body?.Flow ?? "",
                body?.Title ?? "",
                body?.Family,
                body?.Level,
                body?.Track,
                body?.Group,
                body?.Brief,
                body?.Note,
                body?.Roles,
                skills,
                body?.Draft ?? false,
                body?.RequestId,
                body?.RoleDefinition);
            var id = await lead.CreateCatalogRequestAsync(Subject(context), write, cancellationToken).ConfigureAwait(false);
            return Results.Ok(new { requestId = id });
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Request refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> UpdateRequest(
        HttpContext context,
        IGrantCheck grants,
        ICompetencyLead lead,
        Guid requestId,
        LeadRequestStatusBody? body,
        CancellationToken cancellationToken)
    {
        var refused = await Require(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            await lead.UpdateCatalogRequestStatusAsync(Subject(context), requestId, body?.Status ?? "", cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Request refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> LeadRead<T>(
        HttpContext context,
        IGrantCheck grants,
        ICompetencyLead lead,
        Func<string, Task<T>> action,
        CancellationToken cancellationToken)
    {
        var refused = await Require(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            return Results.Ok(await action(Subject(context)).ConfigureAwait(false));
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Competency lead refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult?> Require(HttpContext context, IGrantCheck grants, CancellationToken cancellationToken)
    {
        var active = context.Request.Headers[SkillHorizonContext.WorkspaceHeader].ToString();
        if (!string.Equals(active, Workspaces.CompetencyLead, StringComparison.Ordinal)
            || !await grants.HasGrantAsync(Subject(context), Workspaces.CompetencyLead, cancellationToken).ConfigureAwait(false))
            return Results.Problem(title: "Grant required", detail: "This command is refused for the active workspace.", statusCode: StatusCodes.Status403Forbidden);
        return null;
    }

    private static string Subject(HttpContext context) => context.User.FindFirst("sub")?.Value ?? "";

    private sealed record LeadDecideBody(IReadOnlyList<Guid>? VariantIds, string? Decision, string? Comment);

    private sealed record LeadCatalogRequestBody(
        string? Flow,
        string? Title,
        string? Family,
        string? Level,
        string? Track,
        string? Group,
        string? Brief,
        string? Note,
        string? Roles,
        bool Draft,
        IReadOnlyList<LeadCatalogSkillBody>? Skills,
        Guid? RequestId,
        string? RoleDefinition);

    private sealed record LeadCatalogSkillBody(string? Name, int TargetLevel);

    private sealed record LeadRequestStatusBody(string? Status);
}