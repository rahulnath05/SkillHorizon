using Npgsql;
using SkillHorizon.Access;
using SkillHorizon.Attestation;
using SkillHorizon.Benchmark;
using SkillHorizon.Hosting;
using SkillHorizon.Readiness;
using SkillHorizon.Workforce;

namespace SkillHorizon.Api;

public static class PracticeEndpoints
{
    public static WebApplication MapPractice(this WebApplication app)
    {
        app.MapPost("/commands/practice-scope", GrantScope);
        app.MapPost("/commands/packs/submit", SubmitPack);
        app.MapPost("/commands/packs/{packId:guid}/reviews", MarkReviewed);
        app.MapPost("/commands/packs/{packId:guid}/decisions", DecideException);
        app.MapPost("/commands/packs/{packId:guid}/seal", SealPack);
        app.MapGet("/packs", ListPacks);
        app.MapGet("/practice/briefing", Briefing);
        app.MapGet("/practice/profile", ProfileLens);
        app.MapGet("/practice/baseline", Baseline);
        app.MapGet("/practice/progression", Progression);
        app.MapGet("/practice/market", Market);
        app.MapGet("/practice/requests", Requests);
        app.MapPost("/practice/requests", FileRequest);
        app.MapPost("/practice/requests/{requestId:guid}/accept", AcceptRequest);
        app.MapPost("/commands/cohorts/limit", SetLimit);
        app.MapPost("/commands/cohorts", CreateCohort);
        app.MapGet("/practice/readiness", ReadSnapshot);
        app.MapGet("/practice/profile-assignments", ProfileAssignments);
        return app;
    }

    private static Task<IResult> GrantScope(HttpContext context, IGrantCheck grants, IPracticeScope scope, ScopeRequest? body, CancellationToken cancellationToken) =>
        Learning(context, grants, cancellationToken, async () =>
        {
            var granted = await scope.GrantAsync(body?.SubjectId?.Trim() ?? "", body?.PracticeCode?.Trim() ?? "", cancellationToken).ConfigureAwait(false);
            if (!granted)
                throw new InvalidOperationException("That practice is not in the taxonomy.");
            return Results.NoContent();
        });

    private static Task<IResult> SubmitPack(HttpContext context, IGrantCheck grants, IAttestationPacks packs, PackRequest? body, CancellationToken cancellationToken) =>
        Learning(context, grants, cancellationToken, async () =>
        {
            var rows = (body?.Rows ?? []).Select(row => new PackRowWrite(row.JobProfileId, row.Classification?.Trim() ?? "", row.ExceptionNote)).ToArray();
            var pack = await packs.SubmitAsync(Subject(context), Correlation(context), body?.PracticeCode?.Trim() ?? "", rows, cancellationToken).ConfigureAwait(false);
            return Results.Ok(pack);
        });

    private static async Task<IResult> MarkReviewed(Guid packId, HttpContext context, IGrantCheck grants, IAttestationPacks packs, ReviewRequest? body, CancellationToken cancellationToken)
    {
        var refused = await Refuse(context, grants, Workspaces.CompetencyLead, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            var pack = await packs.MarkReviewedAsync(Subject(context), Correlation(context), packId, body?.RowIds ?? [], cancellationToken).ConfigureAwait(false);
            return Results.Ok(pack);
        }
        catch (InvalidOperationException exception)
        {
            return Problem("Review refused", exception);
        }
    }

    private static async Task<IResult> DecideException(Guid packId, HttpContext context, IGrantCheck grants, IAttestationPacks packs, DecisionRequest? body, CancellationToken cancellationToken)
    {
        var refused = await Refuse(context, grants, Workspaces.CompetencyLead, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            var pack = await packs.DecideAsync(Subject(context), Correlation(context), packId, body?.RowId ?? Guid.Empty, body?.Decision ?? "", cancellationToken).ConfigureAwait(false);
            return Results.Ok(pack);
        }
        catch (InvalidOperationException exception)
        {
            return Problem("Decision refused", exception);
        }
    }

    private static async Task<IResult> SealPack(Guid packId, HttpContext context, IGrantCheck grants, IAttestationPacks packs, CancellationToken cancellationToken)
    {
        var refused = await Refuse(context, grants, Workspaces.CompetencyLead, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            return Results.Ok(await packs.SealAsync(Subject(context), Correlation(context), packId, cancellationToken).ConfigureAwait(false));
        }
        catch (InvalidOperationException exception)
        {
            return Problem("Seal refused", exception);
        }
    }

    private static async Task<IResult> Briefing(
        HttpContext context,
        IGrantCheck grants,
        IAttestationPacks packs,
        IPracticeScope scope,
        IPracticeProjection projection,
        NpgsqlDataSource dataSource,
        CancellationToken cancellationToken)
    {
        var refused = await Refuse(context, grants, Workspaces.CompetencyLead, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var practice = context.Request.Query["practice"].ToString();
        if (!await scope.HoldsAsync(Subject(context), practice, cancellationToken).ConfigureAwait(false))
            return Results.Problem(title: "Scope required", detail: "That practice is outside this lead's scope.", statusCode: StatusCodes.Status403Forbidden);
        var listed = await packs.ListAsync(practice, cancellationToken).ConfigureAwait(false);
        var open = listed.FirstOrDefault(pack => pack.Status == "submitted") ?? listed.FirstOrDefault();
        var requests = await new PracticeReviewStore(dataSource).ListAsync(practice, cancellationToken).ConfigureAwait(false);
        var snapshot = await projection.ReadAsync(practice, cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { practiceCode = practice, pack = open, requests, snapshot });
    }

    private static async Task<IResult> ProfileLens(
        HttpContext context,
        IGrantCheck grants,
        IPracticeScope scope,
        NpgsqlDataSource dataSource,
        CancellationToken cancellationToken)
    {
        var refused = await Refuse(context, grants, Workspaces.CompetencyLead, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var practice = context.Request.Query["practice"].ToString();
        if (!await scope.HoldsAsync(Subject(context), practice, cancellationToken).ConfigureAwait(false))
            return Results.Problem(title: "Scope required", detail: "That practice is outside this lead's scope.", statusCode: StatusCodes.Status403Forbidden);
        if (!Guid.TryParse(context.Request.Query["profile"], out var profileId))
            return Results.Problem(title: "Profile required", detail: "Name the profile to open.", statusCode: StatusCodes.Status400BadRequest);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using (var allowed = new NpgsqlCommand(
            """
            SELECT 1
            FROM attestation.pack_row AS row
            JOIN attestation.pack AS pack ON pack.pack_id = row.pack_id
            WHERE row.job_profile_id = $1 AND pack.practice_code = $2
            """,
            connection))
        {
            allowed.Parameters.AddWithValue(profileId);
            allowed.Parameters.AddWithValue(practice);
            if (await allowed.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is null)
                return Results.Problem(title: "Profile missing", detail: "That profile is not in this practice pack.", statusCode: StatusCodes.Status404NotFound);
        }

        string name = "";
        string purpose = "";
        string band = "";
        string family = "";
        string level = "";
        await using (var profile = new NpgsqlCommand(
            """
            SELECT profile.display_name, profile.purpose, profile.band, profile.family_name, level.display_name
            FROM job_architecture.job_profile AS profile
            JOIN job_architecture.level AS level ON level.level_id = profile.level_id
            WHERE profile.profile_id = $1
            """,
            connection))
        {
            profile.Parameters.AddWithValue(profileId);
            await using var reader = await profile.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                return Results.Problem(title: "Profile missing", detail: "That job profile does not exist.", statusCode: StatusCodes.Status404NotFound);
            name = reader.GetString(0);
            purpose = reader.GetString(1);
            band = reader.GetString(2);
            family = reader.GetString(3);
            level = reader.GetString(4);
        }

        var prior = new Dictionary<string, (string Name, string Level)>(StringComparer.Ordinal);
        var proposed = new Dictionary<string, (string Name, string Level)>(StringComparer.Ordinal);
        await using (var targets = new NpgsqlCommand(
            """
            SELECT target.skill_code, target.skill_name, target.proficiency_name, version.status
            FROM benchmark.version AS version
            JOIN benchmark.target AS target ON target.benchmark_version_id = version.benchmark_version_id
            WHERE version.job_profile_id = $1 AND version.status IN ('published', 'draft')
            ORDER BY target.skill_name
            """,
            connection))
        {
            targets.Parameters.AddWithValue(profileId);
            await using var reader = await targets.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var item = (reader.GetString(1), reader.GetString(2));
                if (reader.GetString(3) == "draft")
                    proposed[reader.GetString(0)] = item;
                else
                    prior[reader.GetString(0)] = item;
            }
        }

        var codes = prior.Keys.Union(proposed.Keys).OrderBy(code => (proposed.TryGetValue(code, out var next) ? next.Name : prior[code].Name));
        var rows = codes.Select(code =>
        {
            var hasPrior = prior.TryGetValue(code, out var was);
            var hasProposed = proposed.TryGetValue(code, out var now);
            return new
            {
                skillName = hasProposed ? now.Name : was.Name,
                prior = hasPrior ? was.Level : now.Level,
                proposed = hasProposed ? now.Level : was.Level
            };
        }).ToArray();

        return Results.Ok(new
        {
            profileName = name,
            purpose,
            band,
            familyName = family,
            levelName = level,
            targets = rows
        });
    }

    private static async Task<IResult> Requests(HttpContext context, IGrantCheck grants, IPracticeScope scope, NpgsqlDataSource dataSource, CancellationToken cancellationToken)
    {
        var refused = await Refuse(context, grants, Workspaces.CompetencyLead, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var practice = context.Request.Query["practice"].ToString();
        if (!await scope.HoldsAsync(Subject(context), practice, cancellationToken).ConfigureAwait(false))
            return Results.Problem(title: "Scope required", detail: "That practice is outside this lead's scope.", statusCode: StatusCodes.Status403Forbidden);
        var requests = await new PracticeReviewStore(dataSource).ListAsync(practice, cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { requests });
    }

    private static async Task<IResult> FileRequest(
        HttpContext context,
        IGrantCheck grants,
        IPracticeScope scope,
        NpgsqlDataSource dataSource,
        FileRequestBody? body,
        CancellationToken cancellationToken)
    {
        var refused = await Refuse(context, grants, Workspaces.CompetencyLead, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var practice = body?.PracticeCode?.Trim() ?? "";
        if (!await scope.HoldsAsync(Subject(context), practice, cancellationToken).ConfigureAwait(false))
            return Results.Problem(title: "Scope required", detail: "That practice is outside this lead's scope.", statusCode: StatusCodes.Status403Forbidden);
        try
        {
            var anchors = (body?.Anchors ?? []).Select(anchor => (anchor.Name?.Trim() ?? "", anchor.Rank?.Trim() ?? "")).ToArray();
            var request = await new PracticeReviewStore(dataSource).FileAsync(
                Subject(context),
                practice,
                body?.ProfileName ?? "",
                body?.Purpose ?? "",
                body?.Path ?? "",
                body?.CompetencyCode,
                anchors,
                cancellationToken).ConfigureAwait(false);
            return Results.Ok(request);
        }
        catch (InvalidOperationException exception)
        {
            return Problem("Request refused", exception);
        }
    }

    private static async Task<IResult> AcceptRequest(
        Guid requestId,
        HttpContext context,
        IGrantCheck grants,
        IPracticeScope scope,
        NpgsqlDataSource dataSource,
        AcceptRequestBody? body,
        CancellationToken cancellationToken)
    {
        var refused = await Refuse(context, grants, Workspaces.CompetencyLead, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var practice = body?.PracticeCode?.Trim() ?? "";
        if (!await scope.HoldsAsync(Subject(context), practice, cancellationToken).ConfigureAwait(false))
            return Results.Problem(title: "Scope required", detail: "That practice is outside this lead's scope.", statusCode: StatusCodes.Status403Forbidden);
        try
        {
            var request = await new PracticeReviewStore(dataSource).AcceptAsync(Subject(context), practice, requestId, cancellationToken).ConfigureAwait(false);
            return Results.Ok(request);
        }
        catch (InvalidOperationException exception)
        {
            return Problem("Request refused", exception);
        }
    }

    private static async Task<IResult> ListPacks(HttpContext context, IGrantCheck grants, IAttestationPacks packs, IPracticeScope scope, CancellationToken cancellationToken)
    {
        var active = context.Request.Headers[SkillHorizonContext.WorkspaceHeader].ToString();
        if (active == Workspaces.LearningAndDevelopment
            && await grants.HasGrantAsync(Subject(context), active, cancellationToken).ConfigureAwait(false))
            return Results.Ok(new { packs = await packs.ListAsync(null, cancellationToken).ConfigureAwait(false) });

        if (active == Workspaces.CompetencyLead
            && await grants.HasGrantAsync(Subject(context), active, cancellationToken).ConfigureAwait(false))
        {
            var practice = context.Request.Query["practice"].ToString();
            if (!await scope.HoldsAsync(Subject(context), practice, cancellationToken).ConfigureAwait(false))
                return Results.Problem(title: "Scope required", detail: "That practice is outside this lead's scope.", statusCode: StatusCodes.Status403Forbidden);
            return Results.Ok(new { packs = await packs.ListAsync(practice, cancellationToken).ConfigureAwait(false) });
        }

        return Results.Problem(title: "Grant required", detail: "This command is refused for the active workspace.", statusCode: StatusCodes.Status403Forbidden);
    }

    private static Task<IResult> SetLimit(HttpContext context, IGrantCheck grants, ICohorts cohorts, Microsoft.Extensions.Options.IOptions<SkillHorizonOptions> options, LimitRequest? body, CancellationToken cancellationToken) =>
        Learning(context, grants, cancellationToken, async () =>
        {
            await cohorts.SetMaximumAsync(options.Value.ZoneId, body?.Maximum ?? 0, cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        });

    private static async Task<IResult> CreateCohort(HttpContext context, IGrantCheck grants, ICohorts cohorts, Microsoft.Extensions.Options.IOptions<SkillHorizonOptions> options, CohortRequest? body, CancellationToken cancellationToken)
    {
        var refused = await Refuse(context, grants, Workspaces.CompetencyLead, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            var cohort = await cohorts.CreateAsync(
                options.Value.ZoneId,
                Subject(context),
                Correlation(context),
                body?.PracticeCode?.Trim() ?? "",
                body?.CountryCode,
                body?.OrgUnit,
                body?.JobProfileId ?? Guid.Empty,
                body?.MemberIds ?? [],
                cancellationToken).ConfigureAwait(false);
            return Results.Ok(cohort);
        }
        catch (InvalidOperationException exception)
        {
            return Problem("Cohort refused", exception);
        }
    }

    private static IResult Problem(string title, InvalidOperationException exception)
    {
        var status = exception.Message.Contains("scope", StringComparison.Ordinal)
            ? StatusCodes.Status403Forbidden
            : StatusCodes.Status400BadRequest;
        return Results.Problem(title: title, detail: exception.Message, statusCode: status);
    }

    private static async Task<IResult> ReadSnapshot(HttpContext context, IGrantCheck grants, IPracticeScope scope, IPracticeProjection projection, NpgsqlDataSource dataSource, CancellationToken cancellationToken)
    {
        var refused = await Refuse(context, grants, Workspaces.CompetencyLead, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var practice = context.Request.Query["practice"].ToString();
        if (!await scope.HoldsAsync(Subject(context), practice, cancellationToken).ConfigureAwait(false))
            return Results.Problem(title: "Scope required", detail: "That practice is outside this lead's scope.", statusCode: StatusCodes.Status403Forbidden);
        var snapshot = await projection.ReadAsync(practice, cancellationToken).ConfigureAwait(false);
        var store = new PracticePictureStore(dataSource);
        var countries = await store.ReadCutsAsync(practice, "country", cancellationToken).ConfigureAwait(false);
        var talentGroups = await store.ReadCutsAsync(practice, "talent_group", cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { snapshot, countries, talentGroups });
    }

    private static async Task<IResult> Baseline(HttpContext context, IGrantCheck grants, IPracticeScope scope, NpgsqlDataSource dataSource, CancellationToken cancellationToken)
    {
        var practice = await ScopedPractice(context, grants, scope, cancellationToken).ConfigureAwait(false);
        if (practice.Refused is not null)
            return practice.Refused;
        return Results.Ok(await new PracticePictureStore(dataSource).ReadHeatmapAsync(practice.Code, cancellationToken).ConfigureAwait(false));
    }

    private static async Task<IResult> Progression(HttpContext context, IGrantCheck grants, IPracticeScope scope, NpgsqlDataSource dataSource, CancellationToken cancellationToken)
    {
        var practice = await ScopedPractice(context, grants, scope, cancellationToken).ConfigureAwait(false);
        if (practice.Refused is not null)
            return practice.Refused;
        return Results.Ok(await new PracticePictureStore(dataSource).ReadProgressionAsync(practice.Code, cancellationToken).ConfigureAwait(false));
    }

    private static async Task<IResult> Market(HttpContext context, IGrantCheck grants, IPracticeScope scope, IMarketDemand market, CancellationToken cancellationToken)
    {
        var practice = await ScopedPractice(context, grants, scope, cancellationToken).ConfigureAwait(false);
        if (practice.Refused is not null)
            return practice.Refused;
        return Results.Ok(new { demand = await market.ReadPublishedAsync(practice.Code, cancellationToken).ConfigureAwait(false) });
    }

    private static async Task<(IResult? Refused, string Code)> ScopedPractice(HttpContext context, IGrantCheck grants, IPracticeScope scope, CancellationToken cancellationToken)
    {
        var refused = await Refuse(context, grants, Workspaces.CompetencyLead, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return (refused, "");
        var practice = context.Request.Query["practice"].ToString();
        if (!await scope.HoldsAsync(Subject(context), practice, cancellationToken).ConfigureAwait(false))
            return (Results.Problem(title: "Scope required", detail: "That practice is outside this lead's scope.", statusCode: StatusCodes.Status403Forbidden), "");
        return (null, practice);
    }

    private static async Task<IResult> Learning(HttpContext context, IGrantCheck grants, CancellationToken cancellationToken, Func<Task<IResult>> action)
    {
        var refused = await Refuse(context, grants, Workspaces.LearningAndDevelopment, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Pack refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult?> Refuse(HttpContext context, IGrantCheck grants, string workspace, CancellationToken cancellationToken)
    {
        var active = context.Request.Headers[SkillHorizonContext.WorkspaceHeader].ToString();
        if (string.Equals(active, workspace, StringComparison.Ordinal)
            && await grants.HasGrantAsync(Subject(context), workspace, cancellationToken).ConfigureAwait(false))
            return null;
        return Results.Problem(title: "Grant required", detail: "This command is refused for the active workspace.", statusCode: StatusCodes.Status403Forbidden);
    }

    private static async Task<IResult> ProfileAssignments(
        HttpContext context,
        IGrantCheck grants,
        IPracticeScope scope,
        IManagerProfileWorkflow workflow,
        CancellationToken cancellationToken)
    {
        var refused = await Refuse(context, grants, Workspaces.CompetencyLead, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var practice = context.Request.Query["practice"].ToString();
        if (string.IsNullOrWhiteSpace(practice))
            return Results.Problem(title: "Practice required", detail: "Name the practice to read.", statusCode: StatusCodes.Status400BadRequest);
        if (!await scope.HoldsAsync(Subject(context), practice, cancellationToken).ConfigureAwait(false))
            return Results.Problem(title: "Scope required", detail: "That practice is outside this lead's scope.", statusCode: StatusCodes.Status403Forbidden);
        var profiles = await workflow.ReadPracticeProfilePopulationAsync(practice, cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { profiles });
    }

    private static string Subject(HttpContext context) => context.User.FindFirst("sub")?.Value ?? "";

    private static string Correlation(HttpContext context) =>
        context.Items[SkillHorizonContext.CorrelationItem]?.ToString() is { Length: > 0 } value ? value : "practice";

    private sealed record ScopeRequest(string? SubjectId, string? PracticeCode);

    private sealed record PackRowRequest(Guid JobProfileId, string? Classification, string? ExceptionNote);

    private sealed record PackRequest(string? PracticeCode, PackRowRequest[]? Rows);

    private sealed record LimitRequest(int Maximum);

    private sealed record CohortRequest(string? PracticeCode, string? CountryCode, string? OrgUnit, Guid JobProfileId, string[]? MemberIds);

    private sealed record ReviewRequest(Guid[]? RowIds);

    private sealed record DecisionRequest(Guid RowId, string? Decision);

    private sealed record AcceptRequestBody(string? PracticeCode);

    private sealed record AnchorBody(string? Name, string? Rank);

    private sealed record FileRequestBody(string? PracticeCode, string? ProfileName, string? Purpose, string? Path, string? CompetencyCode, AnchorBody[]? Anchors);
}
