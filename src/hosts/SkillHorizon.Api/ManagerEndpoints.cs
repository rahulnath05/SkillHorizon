using SkillHorizon.Access;
using SkillHorizon.Activation;
using SkillHorizon.Hosting;
using SkillHorizon.Workforce;

namespace SkillHorizon.Api;

public static class ManagerEndpoints
{
    public static WebApplication MapManager(this WebApplication app)
    {
        app.MapGet("/workforce/team/snapshot", Snapshot);
        app.MapGet("/workforce/team/reviews", Reviews);
        app.MapGet("/workforce/team/{employeeId}/declared-skills", ReportDeclaredSkills);
        app.MapPost("/workforce/team/{employeeId}/skill-requests", CreateSkillRequest);
        app.MapPost("/workforce/team/skill-requests/{requestId:guid}/withdraw", WithdrawSkillRequest);
        app.MapGet("/workforce/team/{employeeId}/job-profiles", ListJobProfiles);
        app.MapPost("/workforce/team/{employeeId}/job-profile", ProposeJobProfile);
        app.MapPost("/workforce/team/change-requests/{requestId:guid}/decide", DecideChangeRequest);
        app.MapGet("/workforce/team/profile-activations", ProfileActivations);
        app.MapPost("/workforce/team/profile-activations/{activationId:guid}/dismiss", DismissActivation);
        app.MapGet("/workforce/team/profile-groups", ProfileGroups);
        app.MapPost("/workforce/team/profile-confirmations", ConfirmProfile);
        app.MapPost("/workforce/team/assessment-reviews", ReviewAssessment);
        app.MapPost("/workforce/team/corrections", FileCorrection);
        app.MapGet("/workforce/team/skills", Skills);
        app.MapGet("/workforce/team/commitments", Commitments);
        app.MapPost("/workforce/team/commitments", CreateCommitment);
        return app;
    }

    private static async Task<IResult> Snapshot(HttpContext context, IGrantCheck grants, ITeamWorkspace workspace, CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var snapshot = await workspace.ReadSnapshotAsync(ManagerId(context), cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { snapshot });
    }

    private static async Task<IResult> Reviews(
        HttpContext context,
        IGrantCheck grants,
        ITeamWorkspace workspace,
        IManagerProfileWorkflow profiles,
        CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var managerId = ManagerId(context);
        var core = await workspace.ReadReviewsAsync(managerId, cancellationToken).ConfigureAwait(false);
        var skillRequests = await profiles.ReadCompletedSkillRequestsAsync(managerId, cancellationToken).ConfigureAwait(false);
        var changeRequests = await profiles.ReadOpenChangeRequestsAsync(managerId, cancellationToken).ConfigureAwait(false);
        return Results.Ok(new
        {
            core.Profiles,
            core.Assessments,
            skillRequests,
            changeRequests
        });
    }

    private static async Task<IResult> ConfirmProfile(HttpContext context, IGrantCheck grants, ITeamWorkspace workspace, ReportBody? body, CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            await workspace.ConfirmProfileAsync(ManagerId(context), body?.SubjectId ?? "", cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (UnauthorizedAccessException exception)
        {
            return Results.Problem(title: "Profile refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Profile refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> ReviewAssessment(HttpContext context, IGrantCheck grants, ITeamWorkspace workspace, ReviewBody? body, CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            await workspace.ReviewAssessmentAsync(ManagerId(context), body?.SubjectId ?? "", body?.Note ?? "", cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (UnauthorizedAccessException exception)
        {
            return Results.Problem(title: "Review refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Review refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> FileCorrection(HttpContext context, IGrantCheck grants, ITeamWorkspace workspace, CorrectionBody? body, CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            var requestId = await workspace.FileCorrectionAsync(ManagerId(context), body?.SubjectId ?? "", body?.Note ?? "", cancellationToken).ConfigureAwait(false);
            return Results.Ok(new { requestId });
        }
        catch (UnauthorizedAccessException exception)
        {
            return Results.Problem(title: "Correction refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Correction refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> Skills(HttpContext context, IGrantCheck grants, ITeamWorkspace workspace, CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var people = await workspace.ReadSkillsAsync(ManagerId(context), cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { people });
    }

    private static async Task<IResult> Commitments(HttpContext context, IGrantCheck grants, ITeamWorkspace workspace, CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var commitments = await workspace.ListCommitmentsAsync(ManagerId(context), cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { commitments });
    }

    private static async Task<IResult> CreateCommitment(HttpContext context, IGrantCheck grants, ITeamWorkspace workspace, CommitmentBody? body, CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            if (!DateOnly.TryParse(body?.DueOn, out var dueOn))
                throw new InvalidOperationException("A commitment needs a due date.");
            var commitment = await workspace.CreateCommitmentAsync(ManagerId(context), body?.SubjectId ?? "", body?.Title ?? "", dueOn, cancellationToken).ConfigureAwait(false);
            return Results.Ok(commitment);
        }
        catch (UnauthorizedAccessException exception)
        {
            return Results.Problem(title: "Commitment refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Commitment refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult?> Manager(HttpContext context, IGrantCheck grants, CancellationToken cancellationToken)
    {
        var workspace = context.Request.Headers[SkillHorizonContext.WorkspaceHeader].ToString();
        if (!string.Equals(workspace, Workspaces.PeopleManager, StringComparison.Ordinal))
        {
            return Results.Problem(
                title: "Workspace required",
                detail: "This page is read from the people manager workspace.",
                statusCode: StatusCodes.Status403Forbidden);
        }

        var subject = context.User.FindFirst("sub")?.Value ?? "";
        if (!await grants.HasGrantAsync(subject, Workspaces.PeopleManager, cancellationToken).ConfigureAwait(false))
        {
            return Results.Problem(
                title: "Grant required",
                detail: "This page is refused until the people manager grant is held.",
                statusCode: StatusCodes.Status403Forbidden);
        }

        return null;
    }

    private static async Task<IResult> ReportDeclaredSkills(
        HttpContext context,
        IGrantCheck grants,
        IManagerProfileWorkflow profiles,
        string employeeId,
        CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            var skills = await profiles.ReadReportDeclaredSkillsAsync(ManagerId(context), employeeId, cancellationToken).ConfigureAwait(false);
            return Results.Ok(new { skills });
        }
        catch (UnauthorizedAccessException exception)
        {
            return Results.Problem(title: "Team refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
        }
    }

    private static async Task<IResult> CreateSkillRequest(
        HttpContext context,
        IGrantCheck grants,
        IManagerProfileWorkflow profiles,
        string employeeId,
        NoteBody? body,
        CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            await profiles.CreateSkillRequestAsync(ManagerId(context), employeeId, body?.Note ?? "", cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (UnauthorizedAccessException exception)
        {
            return Results.Problem(title: "Request refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Request refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> WithdrawSkillRequest(
        HttpContext context,
        IGrantCheck grants,
        IManagerProfileWorkflow profiles,
        Guid requestId,
        CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            await profiles.WithdrawSkillRequestAsync(ManagerId(context), requestId, cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Request refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> ListJobProfiles(
        HttpContext context,
        IGrantCheck grants,
        IManagerProfileWorkflow profiles,
        Microsoft.Extensions.Options.IOptions<SkillHorizonOptions> options,
        string employeeId,
        CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            var jobProfiles = await profiles.ListAssignableProfilesAsync(ManagerId(context), employeeId, options.Value.ZoneId, cancellationToken).ConfigureAwait(false);
            return Results.Ok(new { profiles = jobProfiles });
        }
        catch (UnauthorizedAccessException exception)
        {
            return Results.Problem(title: "Team refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Profiles refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> ProposeJobProfile(
        HttpContext context,
        IGrantCheck grants,
        IManagerProfileWorkflow profiles,
        Microsoft.Extensions.Options.IOptions<SkillHorizonOptions> options,
        string employeeId,
        JobProfileBody? body,
        CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            var assignmentId = await profiles.ProposeJobProfileAsync(
                ManagerId(context),
                employeeId,
                body?.JobProfileId ?? Guid.Empty,
                options.Value.ZoneId,
                cancellationToken).ConfigureAwait(false);
            return Results.Ok(new { assignmentId });
        }
        catch (UnauthorizedAccessException exception)
        {
            return Results.Problem(title: "Assignment refused", detail: exception.Message, statusCode: StatusCodes.Status403Forbidden);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Assignment refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> DecideChangeRequest(
        HttpContext context,
        IGrantCheck grants,
        IManagerProfileWorkflow profiles,
        Microsoft.Extensions.Options.IOptions<SkillHorizonOptions> options,
        Guid requestId,
        ChangeDecisionBody? body,
        CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            await profiles.DecideChangeRequestAsync(
                ManagerId(context),
                requestId,
                body?.Decision ?? "",
                body?.JobProfileId,
                body?.Note,
                options.Value.ZoneId,
                cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Decision refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> ProfileActivations(
        HttpContext context,
        IGrantCheck grants,
        IManagerProfileWorkflow profiles,
        CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var notices = await profiles.ReadActivationNoticesAsync(ManagerId(context), cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { notices });
    }

    private static async Task<IResult> DismissActivation(
        HttpContext context,
        IGrantCheck grants,
        IManagerProfileWorkflow profiles,
        Guid activationId,
        CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        await profiles.DismissActivationNoticeAsync(ManagerId(context), activationId, cancellationToken).ConfigureAwait(false);
        return Results.NoContent();
    }

    private static async Task<IResult> ProfileGroups(
        HttpContext context,
        IGrantCheck grants,
        IManagerProfileWorkflow profiles,
        CancellationToken cancellationToken)
    {
        var refused = await Manager(context, grants, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var groups = await profiles.ReadTeamProfileGroupsAsync(ManagerId(context), cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { groups });
    }

    private static string ManagerId(HttpContext context)
    {
        var employeeId = context.User.FindFirst("employee_id")?.Value;
        return string.IsNullOrWhiteSpace(employeeId) ? context.User.FindFirst("sub")?.Value ?? "" : employeeId;
    }

    private static string Correlation(HttpContext context) =>
        context.Request.Headers.TryGetValue(SkillHorizonContext.CorrelationHeader, out var value) && value.Count > 0
            ? value[0]!
            : Guid.NewGuid().ToString();

    private sealed record ReportBody(string? SubjectId);

    private sealed record ReviewBody(string? SubjectId, string? Note);

    private sealed record CorrectionBody(string? SubjectId, string? Note);

    private sealed record CommitmentBody(string? SubjectId, string? Title, string? DueOn);

    private sealed record NoteBody(string? Note);

    private sealed record JobProfileBody(Guid? JobProfileId);

    private sealed record ChangeDecisionBody(string? Decision, Guid? JobProfileId, string? Note);
}
