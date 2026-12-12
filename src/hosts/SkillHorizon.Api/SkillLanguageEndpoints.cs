using SkillHorizon.Access;
using SkillHorizon.Hosting;
using SkillHorizon.Taxonomy;

namespace SkillHorizon.Api;

public static class SkillLanguageEndpoints
{
    public static WebApplication MapSkillLanguage(this WebApplication app)
    {
        app.MapGet("/catalogue/skill-language", Read);
        app.MapPost("/catalogue/skill-language/areas", CreateArea);
        app.MapPost("/catalogue/skill-language/groups", CreateGroup);
        app.MapPost("/catalogue/skill-language/skills", CreateSkill);
        app.MapPost("/catalogue/skill-language/import", Import);
        return app;
    }

    private static async Task<IResult> Read(
        HttpContext context,
        IGrantCheck grants,
        ISkillLanguage language,
        CancellationToken cancellationToken)
    {
        if (await Held(context, grants, cancellationToken).ConfigureAwait(false) is null)
            return Forbidden("A held workspace is required to read the skill language.");
        return Results.Ok(await language.ReadAsync(cancellationToken).ConfigureAwait(false));
    }

    private static async Task<IResult> CreateArea(
        HttpContext context,
        IGrantCheck grants,
        ISkillLanguage language,
        AreaBody body,
        CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await Save(() => language.CreateAreaAsync(body.Name ?? "", body.Description ?? "", cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<IResult> CreateGroup(
        HttpContext context,
        IGrantCheck grants,
        ISkillLanguage language,
        GroupBody body,
        CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await Save(() => language.CreateGroupAsync(body.AreaId, body.Name ?? "", body.Description ?? "", cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<IResult> CreateSkill(
        HttpContext context,
        IGrantCheck grants,
        ISkillLanguage language,
        SkillBody body,
        CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await Save(() => language.CreateSkillAsync(
            new SkillLanguageSkillWrite(
                body.AreaId,
                body.GroupId,
                body.NewGroupName,
                body.Name ?? "",
                body.Type ?? "",
                body.Definition ?? "",
                body.Aliases ?? []),
            cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<IResult> Import(
        HttpContext context,
        IGrantCheck grants,
        ISkillLanguage language,
        ImportBody body,
        CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await Save(() => language.ImportAsync(body.Format ?? "json", body.Text ?? "", cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<IResult> Save<T>(Func<Task<T>> action)
    {
        try
        {
            return Results.Ok(await action().ConfigureAwait(false));
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Skill language refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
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

    private static IResult Forbidden(string detail) =>
        Results.Problem(title: "Grant required", detail: detail, statusCode: StatusCodes.Status403Forbidden);

    private static string Subject(HttpContext context) => context.User.FindFirst("sub")?.Value ?? "";

    private sealed record AreaBody(string? Name, string? Description);

    private sealed record GroupBody(Guid AreaId, string? Name, string? Description);

    private sealed record SkillBody(Guid AreaId, Guid? GroupId, string? NewGroupName, string? Name, string? Type, string? Definition, IReadOnlyList<string>? Aliases);

    private sealed record ImportBody(string? Format, string? Text);
}
