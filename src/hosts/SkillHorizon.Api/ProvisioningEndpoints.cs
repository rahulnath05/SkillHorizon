using SkillHorizon.Access;
using SkillHorizon.Hosting;

namespace SkillHorizon.Api;

public static class ProvisioningEndpoints
{
    public static WebApplication MapProvisioning(this WebApplication app)
    {
        app.MapGet("/admin/competencies", ListCompetencies);
        app.MapGet("/admin/designations", ListDesignations);
        app.MapGet("/admin/job-roles", ListJobRoles);
        app.MapGet("/admin/people", ListPeople);
        app.MapPost("/commands/competencies", CreateCompetency);
        app.MapPatch("/commands/competencies/{competencyId:guid}", UpdateCompetency);
        app.MapPost("/commands/people", CreatePerson);
        app.MapPatch("/commands/people/{employeeId}", UpdatePerson);
        app.MapPost("/commands/people/competencies", AssignCompetency);
        app.MapPost("/commands/job-profiles", CreateJobProfile);
        return app;
    }

    private static async Task<IResult> ListCompetencies(
        HttpContext context,
        IGrantCheck grants,
        PlatformProvisioningStore store,
        CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.PlatformAdmin, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var competencies = await store.ListCompetenciesAsync(cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { competencies });
    }

    private static async Task<IResult> ListDesignations(
        HttpContext context,
        IGrantCheck grants,
        PlatformProvisioningStore store,
        CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.PlatformAdmin, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var designations = await store.ListDesignationsAsync(cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { designations });
    }

    private static async Task<IResult> ListJobRoles(
        HttpContext context,
        IGrantCheck grants,
        PlatformProvisioningStore store,
        string? competencyCode,
        CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.PlatformAdmin, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var roles = await store.ListJobRolesAsync(competencyCode, cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { jobRoles = roles });
    }

    private static async Task<IResult> ListPeople(
        HttpContext context,
        IGrantCheck grants,
        PlatformProvisioningStore store,
        Guid? competencyId,
        string? workspace,
        string? q,
        string? designationCode,
        CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.PlatformAdmin, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var people = await store.ListPeopleAsync(competencyId, workspace, q, designationCode, cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { people });
    }

    private static async Task<IResult> UpdateCompetency(
        HttpContext context,
        IGrantCheck grants,
        PlatformProvisioningStore store,
        Guid competencyId,
        CompetencyBody? body,
        CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.PlatformAdmin, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            var updated = await store.UpdateCompetencyAsync(
                competencyId,
                body?.Name ?? "",
                body?.Code,
                body?.LeadEmail ?? "",
                cancellationToken).ConfigureAwait(false);
            return Results.Ok(updated);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Competency refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> UpdatePerson(
        HttpContext context,
        IGrantCheck grants,
        PlatformProvisioningStore store,
        string employeeId,
        UpdatePersonBody? body,
        CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.PlatformAdmin, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            await store.UpdatePersonAsync(
                employeeId,
                body?.DisplayName ?? "",
                body?.ManagerEmail,
                body?.DesignationCode,
                cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Person refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> CreateCompetency(
        HttpContext context,
        IGrantCheck grants,
        PlatformProvisioningStore store,
        CompetencyBody? body,
        CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.PlatformAdmin, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            var created = await store.CreateCompetencyAsync(
                body?.Name ?? "",
                body?.Code,
                body?.LeadEmail ?? "",
                cancellationToken).ConfigureAwait(false);
            return Results.Ok(created);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Competency refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> CreatePerson(
        HttpContext context,
        IGrantCheck grants,
        PlatformProvisioningStore store,
        PersonBody? body,
        CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.PlatformAdmin, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            var created = await store.CreatePersonAsync(
                body?.Email ?? "",
                body?.DisplayName ?? "",
                body?.ManagerEmail,
                body?.CompetencyId ?? Guid.Empty,
                body?.DesignationCode ?? "",
                cancellationToken).ConfigureAwait(false);
            return Results.Ok(created);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Person refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> AssignCompetency(
        HttpContext context,
        IGrantCheck grants,
        PlatformProvisioningStore store,
        AssignCompetencyBody? body,
        CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.PlatformAdmin, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            await store.AssignCompetencyAsync(body?.Email ?? "", body?.CompetencyId ?? Guid.Empty, cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Assignment refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> CreateJobProfile(
        HttpContext context,
        IGrantCheck grants,
        Npgsql.NpgsqlDataSource dataSource,
        JobProfileBody? body,
        CancellationToken cancellationToken)
    {
        var active = context.Request.Headers[SkillHorizonContext.WorkspaceHeader].ToString();
        if (active is not (Workspaces.PlatformAdmin or Workspaces.LearningAndDevelopment))
            return Forbidden("This command needs the platform admin or L&D workspace.");
        var subject = context.User.FindFirst("sub")?.Value ?? "";
        if (!await grants.HasGrantAsync(subject, active, cancellationToken).ConfigureAwait(false))
            return Forbidden("This command is refused for the active workspace.");

        try
        {
            var competencyCode = body?.CompetencyCode?.Trim() ?? "";
            if (competencyCode.Length == 0)
                throw new InvalidOperationException("Choose the competency this profile belongs to.");

            var framework = string.IsNullOrWhiteSpace(body?.FrameworkCode) ? "data" : body.FrameworkCode.Trim();
            var level = string.IsNullOrWhiteSpace(body?.LevelCode) ? "ic3" : body.LevelCode.Trim();
            var profile = await new CatalogueStore(dataSource).CreateProfileAsync(
                framework,
                level,
                body?.ProfileName ?? "",
                body?.Purpose ?? "",
                body?.Band ?? "",
                body?.Family ?? "",
                competencyCode,
                cancellationToken).ConfigureAwait(false);
            return Results.Ok(new { profile, published = false });
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Profile refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult?> RefuseUnless(HttpContext context, IGrantCheck grants, string workspace, CancellationToken cancellationToken)
    {
        var subject = context.User.FindFirst("sub")?.Value ?? "";
        var active = context.Request.Headers[SkillHorizonContext.WorkspaceHeader].ToString();
        if (string.Equals(active, workspace, StringComparison.Ordinal)
            && await grants.HasGrantAsync(subject, workspace, cancellationToken).ConfigureAwait(false))
            return null;
        return Forbidden("This command needs the platform admin workspace.");
    }

    private static IResult Forbidden(string detail) =>
        Results.Problem(title: "Grant required", detail: detail, statusCode: StatusCodes.Status403Forbidden);

    private sealed record CompetencyBody(string? Name, string? Code, string? LeadEmail);

    private sealed record PersonBody(string? Email, string? DisplayName, string? ManagerEmail, Guid CompetencyId, string? DesignationCode);

    private sealed record UpdatePersonBody(string? DisplayName, string? ManagerEmail, string? DesignationCode);

    private sealed record AssignCompetencyBody(string? Email, Guid CompetencyId);

    private sealed record JobProfileBody(
        string? ProfileName,
        string? FrameworkCode,
        string? LevelCode,
        string? Purpose,
        string? Band,
        string? Family,
        string? CompetencyCode);
}