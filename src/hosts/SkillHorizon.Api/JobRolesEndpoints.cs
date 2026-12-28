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
        app.MapGet("/catalogue/roles/summary", Summary);
        app.MapPost("/catalogue/variant-versions/submit", SubmitVersions);
        app.MapGet("/catalogue/activation-queue", ActivationQueue);
        app.MapGet("/catalogue/activation-centre", ActivationCentre);
        app.MapGet("/catalogue/activation-audience", ActivationAudience);
        app.MapGet("/catalogue/variant-versions/{id:guid}/activation-checks", ActivationChecksEndpoint);
        app.MapPost("/catalogue/variant-versions/{id:guid}/approval-notes/acknowledge", AcknowledgeApprovalNotes);
        app.MapPost("/catalogue/activations", CommitActivations);
        app.MapPatch("/catalogue/activations/{id:guid}", RescheduleActivation);
        app.MapDelete("/catalogue/activations/{id:guid}", CancelActivation);
        app.MapPost("/catalogue/variant-versions/{id:guid}/retire", RetireVersion);
        app.MapPost("/catalogue/variant-versions/activate", ActivateVersions);
        app.MapPost("/catalogue/variant-versions/{id:guid}/activate", ActivateVersion);
        app.MapPost("/catalogue/variant-versions/{id:guid}/cancel-schedule", CancelSchedule);
        app.MapPatch("/catalogue/variants/{id:guid}/readiness-window", SetReadinessWindow);
        app.MapPost("/catalogue/variants/{id:guid}/revise", Revise);
        app.MapPost("/catalogue/benchmark-cycles", StartCycle);
        app.MapGet("/catalogue/benchmark-cycles", ListCycles);
        app.MapGet("/catalogue/benchmark-cycles/{id:guid}", GetCycle);
        app.MapGet("/catalogue/variant-versions/{id:guid}", GetVariantVersion);
        app.MapGet("/catalogue/variants/{id:guid}/status-history", StatusHistory);
        app.MapGet("/catalogue/variant-versions/{id:guid}/comments", OpenComments);
        app.MapPost("/catalogue/review-comments/{id:guid}/accept", AcceptComment);
        app.MapPost("/catalogue/review-comments/{id:guid}/resolve", ResolveComment);
        app.MapGet("/catalogue/home", Home);
        return app;
    }

    private static async Task<IResult> Home(
        HttpContext context,
        IGrantCheck grants,
        IJobRoles roles,
        Npgsql.NpgsqlDataSource dataSource,
        CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        var overview = await roles.GetHomeOverviewAsync(cancellationToken).ConfigureAwait(false);
        var requests = await new CatalogueStore(dataSource).ListRequestsAsync(cancellationToken).ConfigureAwait(false);
        return Results.Ok(MergeHome(overview, requests));
    }

    private static object MergeHome(LdHomeOverview overview, IReadOnlyList<ProfileRequestRow> requests)
    {
        static bool OpenRequest(ProfileRequestRow row) =>
            row.RequestStatus is "new" or "needs-context" or "waiting" or "in-progress";

        var newRequests = requests.Count(row => row.RequestStatus == "new");
        var waitingLead = requests.Count(row => row.RequestStatus is "waiting" or "needs-context");
        var openByCompetency = requests
            .Where(OpenRequest)
            .GroupBy(row => row.CompetencyName ?? "", StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);

        var competencies = overview.Competencies.Select(row =>
        {
            openByCompetency.TryGetValue(row.Name, out var open);
            return new
            {
                name = row.Name,
                lead = row.Lead,
                rolesLinked = row.RolesLinked,
                activeRoles = row.ActiveRoles,
                inReview = row.InReview,
                drafts = row.Drafts,
                openRequests = open,
            };
        });

        return new
        {
            attention = new
            {
                newRequests,
                waitingLead,
                changesRequested = overview.Attention.ChangesRequested,
                readyToActivate = overview.Attention.ReadyToActivateReady,
                readyToActivateReady = overview.Attention.ReadyToActivateReady,
                readyToActivateBlocked = overview.Attention.ReadyToActivateBlocked,
                scheduledThisWeek = overview.Attention.ScheduledThisWeek,
                scheduledThisWeekItems = overview.Attention.ScheduledThisWeekItems.Select(row => new
                {
                    roleName = row.RoleName,
                    competency = row.Competency,
                    goLiveDate = row.GoLiveDate.ToString("O"),
                }),
                reviewsOver7 = overview.Attention.ReviewsOver7,
            },
            competencies,
            cycle = overview.Cycle is null
                ? null
                : new
                {
                    cycleId = overview.Cycle.CycleId,
                    name = overview.Cycle.Name,
                    deadline = overview.Cycle.Deadline?.ToString("O"),
                    daysLeft = overview.Cycle.DaysLeft,
                    done = overview.Cycle.Done,
                    total = overview.Cycle.Total,
                    competencies = overview.Cycle.Competencies.Select(row => new
                    {
                        name = row.Name,
                        confirmed = row.Confirmed,
                        revised = row.Revised,
                        pending = row.Pending,
                    }),
                },
            activity = overview.Activity.Select(row => new
            {
                at = row.At,
                kind = row.Kind,
                text = row.Text,
            }),
        };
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

    private static Task<IResult> Summary(HttpContext context, IGrantCheck grants, IJobRoles roles, string? competency, CancellationToken cancellationToken) =>
        Read(context, grants, () => roles.ListSummaryAsync(competency, cancellationToken), cancellationToken);

    private static async Task<IResult> SubmitVersions(HttpContext context, IGrantCheck grants, IJobRoles roles, SubmitVersionsBody body, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await Run(200, () => roles.SubmitVersionsAsync(body.VariantVersionIds ?? [], body.Comment, Subject(context), cancellationToken)).ConfigureAwait(false);
    }

    private static Task<IResult> ActivationQueue(HttpContext context, IGrantCheck grants, IJobRoles roles, CancellationToken cancellationToken) =>
        LearningRead(context, grants, () => roles.GetActivationQueueAsync(cancellationToken), cancellationToken);

    private static Task<IResult> ActivationCentre(HttpContext context, IGrantCheck grants, IJobRoles roles, CancellationToken cancellationToken) =>
        LearningRead(context, grants, () => roles.GetActivationCentreAsync(cancellationToken), cancellationToken);

    private static Task<IResult> ActivationAudience(HttpContext context, IGrantCheck grants, IJobRoles roles, CancellationToken cancellationToken) =>
        LearningRead(context, grants, () => roles.GetActivationAudienceAsync(cancellationToken), cancellationToken);

    private static Task<IResult> ActivationChecksEndpoint(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, CancellationToken cancellationToken) =>
        LearningRead(context, grants, () => roles.GetActivationChecksAsync(id, cancellationToken), cancellationToken);

    private static async Task<IResult> AcknowledgeApprovalNotes(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await Run(200, async () =>
        {
            await roles.AcknowledgeApprovalNotesAsync(id, Subject(context), cancellationToken).ConfigureAwait(false);
            return new { acknowledged = true };
        }).ConfigureAwait(false);
    }

    private static async Task<IResult> CommitActivations(HttpContext context, IGrantCheck grants, IJobRoles roles, ActivationCommitBody body, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await Run(200, () => roles.CommitActivationsAsync(
            new ActivationCommitRequest(
                body.VariantVersionIds ?? [],
                body.Mode ?? "now",
                body.GoLiveAt,
                body.NotifyScope ?? "competency_managers",
                body.Note,
                body.ReadinessWindowDays),
            Subject(context),
            cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<IResult> SetReadinessWindow(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, ReadinessWindowBody body, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        if (body.ReadinessWindowDays is null)
            return Results.Problem(title: "Job role refused", detail: "Readiness window days is required.", statusCode: StatusCodes.Status400BadRequest);
        return await Run(200, async () =>
        {
            var days = await roles.SetVariantReadinessWindowAsync(id, body.ReadinessWindowDays.Value, Subject(context), cancellationToken).ConfigureAwait(false);
            return new { readinessWindowDays = days };
        }).ConfigureAwait(false);
    }

    private static async Task<IResult> RescheduleActivation(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, RescheduleActivationBody body, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        if (body.GoLiveAt is null)
            return Results.Problem(title: "Job role refused", detail: "A reschedule needs a go-live date and time.", statusCode: StatusCodes.Status400BadRequest);
        return await Run(200, async () =>
        {
            await roles.RescheduleActivationAsync(id, body.GoLiveAt.Value, Subject(context), cancellationToken).ConfigureAwait(false);
            return new { rescheduled = true };
        }).ConfigureAwait(false);
    }

    private static async Task<IResult> CancelActivation(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await Run(200, async () =>
        {
            await roles.CancelActivationAsync(id, Subject(context), cancellationToken).ConfigureAwait(false);
            return new { cancelled = true };
        }).ConfigureAwait(false);
    }

    private static async Task<IResult> RetireVersion(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await Run(200, async () =>
        {
            await roles.RetireVariantVersionAsync(id, Subject(context), cancellationToken).ConfigureAwait(false);
            return new { retired = true };
        }).ConfigureAwait(false);
    }

    private static async Task<IResult> ActivateVersions(HttpContext context, IGrantCheck grants, IJobRoles roles, BulkActivateBody body, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        if (body.EffectiveFrom is null)
            return Results.Problem(title: "Job role refused", detail: "An activation needs an effective date.", statusCode: StatusCodes.Status400BadRequest);
        return await Run(200, () => roles.ActivateVersionsAsync(body.VariantVersionIds ?? [], body.EffectiveFrom.Value, Subject(context), cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<IResult> ActivateVersion(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, ActivateBody body, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        if (body.EffectiveFrom is null)
            return Results.Problem(title: "Job role refused", detail: "An activation needs an effective date.", statusCode: StatusCodes.Status400BadRequest);
        return await Run(200, () => roles.ActivateVersionAsync(id, body.EffectiveFrom.Value, Subject(context), cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<IResult> CancelSchedule(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await Run(200, async () =>
        {
            await roles.CancelScheduledAsync(id, Subject(context), cancellationToken).ConfigureAwait(false);
            return new { cancelled = true };
        }).ConfigureAwait(false);
    }

    private static async Task<IResult> Revise(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await Run(200, () => roles.ReviseVariantAsync(id, Subject(context), cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<IResult> StartCycle(HttpContext context, IGrantCheck grants, IJobRoles roles, StartCycleBody body, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        if (body.Name is null || body.StartDate is null)
            return Results.Problem(title: "Job role refused", detail: "A cycle needs a name and start date.", statusCode: StatusCodes.Status400BadRequest);
        return await Run(201, () => roles.StartBenchmarkCycleAsync(body.Name, body.StartDate.Value, body.Competencies ?? [], Subject(context), cancellationToken)).ConfigureAwait(false);
    }

    private static Task<IResult> ListCycles(HttpContext context, IGrantCheck grants, IJobRoles roles, CancellationToken cancellationToken) =>
        Read(context, grants, () => roles.ListBenchmarkCyclesAsync(cancellationToken), cancellationToken);

    private static Task<IResult> GetCycle(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, CancellationToken cancellationToken) =>
        Read(context, grants, () => roles.GetBenchmarkCycleAsync(id, cancellationToken), cancellationToken);

    private static Task<IResult> GetVariantVersion(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, CancellationToken cancellationToken) =>
        Read(context, grants, () => roles.GetVariantVersionAsync(id, cancellationToken), cancellationToken);

    private static Task<IResult> StatusHistory(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, CancellationToken cancellationToken) =>
        Read(context, grants, () => roles.GetStatusHistoryAsync(id, cancellationToken), cancellationToken);

    private static Task<IResult> OpenComments(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, CancellationToken cancellationToken) =>
        Read(context, grants, () => roles.GetOpenCommentsAsync(id, cancellationToken), cancellationToken);

    private static async Task<IResult> AcceptComment(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await Run(200, async () =>
        {
            await roles.AcceptCommentAsync(id, Subject(context), cancellationToken).ConfigureAwait(false);
            return new { accepted = true };
        }).ConfigureAwait(false);
    }

    private static async Task<IResult> ResolveComment(HttpContext context, IGrantCheck grants, IJobRoles roles, Guid id, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await Run(200, async () =>
        {
            await roles.ResolveCommentAsync(id, Subject(context), cancellationToken).ConfigureAwait(false);
            return new { resolved = true };
        }).ConfigureAwait(false);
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

    private static async Task<IResult> LearningRead<T>(HttpContext context, IGrantCheck grants, Func<Task<T>> action, CancellationToken cancellationToken)
    {
        var refused = await Learning(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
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

    private sealed record SubmitVersionsBody(IReadOnlyList<Guid>? VariantVersionIds, string? Comment);

    private sealed record BulkActivateBody(IReadOnlyList<Guid>? VariantVersionIds, DateOnly? EffectiveFrom);

    private sealed record ActivationCommitBody(
        IReadOnlyList<Guid>? VariantVersionIds,
        string? Mode,
        DateTimeOffset? GoLiveAt,
        string? NotifyScope,
        string? Note,
        int? ReadinessWindowDays);

    private sealed record ReadinessWindowBody(int? ReadinessWindowDays);

    private sealed record RescheduleActivationBody(DateTimeOffset? GoLiveAt);

    private sealed record StartCycleBody(string? Name, DateOnly? StartDate, IReadOnlyList<string>? Competencies);
}
