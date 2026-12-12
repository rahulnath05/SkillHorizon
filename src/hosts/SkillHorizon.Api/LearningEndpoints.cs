using SkillHorizon.Access;
using SkillHorizon.Activation;
using SkillHorizon.Audit;
using SkillHorizon.Hosting;
using SkillHorizon.Readiness;
using SkillHorizon.Workforce;

namespace SkillHorizon.Api;

public static class LearningEndpoints
{
    public static WebApplication MapLearning(this WebApplication app)
    {
        app.MapPost("/commands/activation/budget", SetBudget);
        app.MapGet("/activation/centre", Centre);
        app.MapGet("/studio/author", Author);
        app.MapPost("/studio/declarations", Declare);
        app.MapGet("/studio/declared", Declared);
        app.MapGet("/studio/rolling", Intake);
        app.MapGet("/studio/overview", Intake);
        app.MapPost("/commands/waves/admit", Admit);
        app.MapPost("/commands/waves/open", OpenWave);
        app.MapPost("/commands/waves/rolling", Rolling);
        app.MapPost("/commands/sittings/authorize", Authorize);
        app.MapGet("/assessment", Summary);
        app.MapGet("/internal/sittings/authorizations", InternalGrant);
        app.MapPost("/internal/results", ApplyResult);
        app.MapGet("/employee/subject", EmployeeSubject);
        app.MapGet("/employee/skills", Skills);
        app.MapGet("/employee/skill-catalog", SkillCatalog);
        app.MapPost("/employee/declared-skills", SaveDeclaredSkill);
        app.MapDelete("/employee/declared-skills/{skillCode}", RemoveDeclaredSkill);
        app.MapGet("/employee/skill-request", EmployeeSkillRequest);
        app.MapPost("/employee/skill-request/{requestId:guid}/complete", CompleteSkillRequest);
        app.MapGet("/employee/profile-assignment", EmployeeProfileAssignment);
        app.MapPost("/employee/profile-assignment/{assignmentId:guid}/accept", AcceptProfileAssignment);
        app.MapPost("/employee/profile-assignment/{assignmentId:guid}/reject", RejectProfileAssignment);
        app.MapPost("/employee/profile-assignment/{assignmentId:guid}/change-request", EmployeeChangeRequest);
        app.MapGet("/employee/assistant-model", AssistantModel);
        app.MapGet("/employee/record", EmployeeRecordView);
        app.MapPost("/commands/paths/open", OpenPath);
        app.MapPost("/commands/validations/authorize", AuthorizeValidation);
        return app;
    }

    private static Task<IResult> SetBudget(HttpContext context, IGrantCheck grants, IWaveAdmission waves, Microsoft.Extensions.Options.IOptions<SkillHorizon.Hosting.SkillHorizonOptions> options, BudgetRequest? body, CancellationToken cancellationToken) =>
        LearningCommand(context, grants, cancellationToken, async () =>
        {
            await waves.SetBudgetAsync(options.Value.ZoneId, body?.SittingBudget ?? 0, cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        });

    private static async Task<IResult> Author(HttpContext context, IGrantCheck grants, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.LearningAndDevelopment, cancellationToken).ConfigureAwait(false);
        return refused ?? Results.NoContent();
    }

    private static async Task<IResult> Declare(HttpContext context, IGrantCheck grants, IDeclaredLevel levels, DeclarationRequest? body, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.LearningAndDevelopment, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            var row = await levels.DeclareAsync(
                body?.SubjectId ?? "",
                body?.SkillCode ?? "",
                body?.DeclaredRank ?? 0,
                body?.DeclaredName ?? "",
                Subject(context),
                Correlation(context),
                cancellationToken).ConfigureAwait(false);
            return Results.Ok(row);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Declaration refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> Declared(HttpContext context, IGrantCheck grants, IDeclaredLevel levels, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.LearningAndDevelopment, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return Results.Ok(new { rows = await levels.ReadAsync(cancellationToken).ConfigureAwait(false) });
    }

    private static async Task<IResult> Intake(HttpContext context, IGrantCheck grants, IWaveAdmission waves, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.LearningAndDevelopment, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return Results.Ok(await waves.ReadIntakeAsync(cancellationToken).ConfigureAwait(false));
    }

    private static async Task<IResult> Centre(HttpContext context, IGrantCheck grants, IWaveAdmission waves, Microsoft.Extensions.Options.IOptions<SkillHorizonOptions> options, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.LearningAndDevelopment, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return Results.Ok(await waves.ReadCentreAsync(options.Value.ZoneId, cancellationToken).ConfigureAwait(false));
    }

    private static Task<IResult> Admit(HttpContext context, IGrantCheck grants, IWaveAdmission waves, Microsoft.Extensions.Options.IOptions<SkillHorizonOptions> options, AdmitRequest? body, CancellationToken cancellationToken) =>
        LearningCommand(context, grants, cancellationToken, async () =>
        {
            if (body is null)
                throw new InvalidOperationException("A wave needs a benchmark version and a population.");
            var wave = await waves.AdmitAsync(options.Value.ZoneId, body.BenchmarkVersionId, body.SubjectIds ?? [], Subject(context), Correlation(context), cancellationToken).ConfigureAwait(false);
            return Results.Ok(wave);
        });

    private static Task<IResult> OpenWave(HttpContext context, IGrantCheck grants, IWaveAdmission waves, Microsoft.Extensions.Options.IOptions<SkillHorizonOptions> options, OpenWaveRequest? body, CancellationToken cancellationToken) =>
        LearningCommand(context, grants, cancellationToken, async () =>
        {
            if (body is null || body.BenchmarkVersionId == Guid.Empty)
                throw new InvalidOperationException("A wave needs a published benchmark version.");
            var wave = await waves.OpenWaveAsync(options.Value.ZoneId, body.BenchmarkVersionId, Subject(context), Correlation(context), cancellationToken).ConfigureAwait(false);
            return Results.Ok(wave);
        });

    private static async Task<IResult> Rolling(
        HttpContext context,
        IGrantCheck grants,
        IWaveAdmission waves,
        Microsoft.Extensions.Options.IOptions<SkillHorizonOptions> options,
        RollingRequest? body,
        CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.LearningAndDevelopment, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        var subjectId = body?.SubjectId?.Trim() ?? "";
        if (subjectId.Length == 0 || body is null || body.WaveId == Guid.Empty)
            return Results.Problem(title: "Wave refused", detail: "Rolling intake admits one person into an open wave.", statusCode: StatusCodes.Status400BadRequest);

        if (await waves.FindPersonAsync(subjectId, cancellationToken).ConfigureAwait(false) is null)
            return Results.Problem(title: "Wave refused", detail: "That person is not in the workforce.", statusCode: StatusCodes.Status400BadRequest);

        try
        {
            var wave = await waves.AdmitRollingAsync(options.Value.ZoneId, body.WaveId, subjectId, Subject(context), Correlation(context), cancellationToken).ConfigureAwait(false);
            return Results.Ok(wave);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Wave refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> Authorize(HttpContext context, IGrantCheck grants, IWaveAdmission waves, AuthorizeRequest? body, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.Employee, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            var issued = await waves.AuthorizeAsync(body?.WaveId ?? Guid.Empty, Subject(context), cancellationToken).ConfigureAwait(false);
            return Results.Ok(new
            {
                issued.Token,
                issued.Grant.AuthorizationId,
                issued.Grant.WaveId,
                issued.Grant.BenchmarkVersionId,
                issued.Grant.Skills,
                issued.Grant.Scale
            });
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Not admitted", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> Summary(HttpContext context, IGrantCheck grants, IWaveAdmission waves, IPersonGap gap, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.Employee, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var subject = Subject(context);
        var wave = await waves.CurrentWaveAsync(subject, cancellationToken).ConfigureAwait(false);
        var gaps = await gap.ReadAsync(subject, cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { wave, gap = gaps });
    }

    private static async Task<IResult> InternalGrant(HttpContext context, IWaveAdmission waves, CancellationToken cancellationToken)
    {
        if (context.Items[LearningServiceGate.Item] is not true)
            return Results.Unauthorized();
        var token = context.Request.Headers["X-Sitting-Token"].ToString();
        var grant = await waves.ReadGrantAsync(token, cancellationToken).ConfigureAwait(false);
        return grant is null
            ? Results.Problem(title: "Sitting refused", detail: "That sitting token is not active.", statusCode: StatusCodes.Status403Forbidden)
            : Results.Ok(grant);
    }

    private static async Task<IResult> ApplyResult(HttpContext context, IPersonGap gap, ApplyResultRequest? body, CancellationToken cancellationToken)
    {
        if (context.Items[LearningServiceGate.Item] is not true)
            return Results.Unauthorized();
        try
        {
            if (body is null)
                throw new InvalidOperationException("A sealed result needs an authorization and measured skills.");
            var gaps = await gap.ApplyAsync(body.AuthorizationId, body.ResultId, body.Proficiencies ?? [], Correlation(context), cancellationToken).ConfigureAwait(false);
            return Results.Ok(new { gap = gaps });
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Result refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> OpenPath(HttpContext context, IGrantCheck grants, IPersonGap gap, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.Employee, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            var plan = await gap.PlanAsync(Subject(context), cancellationToken).ConfigureAwait(false);
            return Results.Ok(plan);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Path refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> AuthorizeValidation(HttpContext context, IGrantCheck grants, ITeamDirectory team, ValidationRequest? body, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.PeopleManager, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var link = await team.FindCurrentLinkAsync(Subject(context), body?.SubjectId ?? "", cancellationToken).ConfigureAwait(false);
        return link is null
            ? Results.Problem(title: "Validation refused", detail: "That person is not an active direct report.", statusCode: StatusCodes.Status403Forbidden)
            : Results.Ok(link);
    }

    private static async Task<IResult> EmployeeSubject(HttpContext context, IGrantCheck grants, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.Employee, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return Results.Ok(new { subjectId = Subject(context) });
    }

    private static async Task<IResult> Skills(HttpContext context, IGrantCheck grants, IPersonGap gap, IDeclaredSkills declared, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.Employee, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(context);
        if (other is not null)
            return other;
        var subject = Subject(context);
        var view = await gap.ReadSkillsViewAsync(subject, cancellationToken).ConfigureAwait(false);
        var mine = await declared.ListAsync(subject, cancellationToken).ConfigureAwait(false);
        return Results.Ok(new
        {
            profile = view.Profile,
            skills = view.Skills,
            declared = mine
        });
    }

    private static async Task<IResult> SkillCatalog(HttpContext context, IGrantCheck grants, IDeclaredSkills declared, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.Employee, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(context);
        if (other is not null)
            return other;
        return Results.Ok(await declared.ReadCatalogAsync(Subject(context), cancellationToken).ConfigureAwait(false));
    }

    private static async Task<IResult> SaveDeclaredSkill(HttpContext context, IGrantCheck grants, IDeclaredSkills declared, DeclaredSkillRequest? body, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.Employee, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(context);
        if (other is not null)
            return other;
        try
        {
            var row = await declared.SaveAsync(Subject(context), body?.SkillCode ?? "", body?.ProficiencyRank ?? 0, body?.Note, cancellationToken).ConfigureAwait(false);
            return Results.Ok(row);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Skill refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> EmployeeSkillRequest(HttpContext context, IGrantCheck grants, IManagerProfileWorkflow profiles, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.Employee, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(context);
        if (other is not null)
            return other;
        var request = await profiles.ReadOpenSkillRequestAsync(Subject(context), cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { request });
    }

    private static async Task<IResult> CompleteSkillRequest(
        HttpContext context,
        IGrantCheck grants,
        IManagerProfileWorkflow profiles,
        Guid requestId,
        NoteRequest? body,
        CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.Employee, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(context);
        if (other is not null)
            return other;
        try
        {
            await profiles.CompleteSkillRequestAsync(Subject(context), requestId, body?.Note, cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Request refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> EmployeeProfileAssignment(HttpContext context, IGrantCheck grants, IManagerProfileWorkflow profiles, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.Employee, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(context);
        if (other is not null)
            return other;
        var assignment = await profiles.ReadEmployeeAssignmentAsync(Subject(context), cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { assignment });
    }

    private static async Task<IResult> AcceptProfileAssignment(
        HttpContext context,
        IGrantCheck grants,
        IManagerProfileWorkflow profiles,
        IWaveAdmission waves,
        Microsoft.Extensions.Options.IOptions<SkillHorizonOptions> options,
        Guid assignmentId,
        NoteRequest? body,
        CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.Employee, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(context);
        if (other is not null)
            return other;
        try
        {
            var subject = Subject(context);
            await profiles.AcceptAssignmentAsync(subject, assignmentId, body?.Note, options.Value.ZoneId, subject, Correlation(context), cancellationToken).ConfigureAwait(false);
            var admitted = await waves.AdmitOnProfileAcceptedAsync(options.Value.ZoneId, subject, subject, Correlation(context), cancellationToken).ConfigureAwait(false);
            return Results.Ok(new { admitted });
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Assignment refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> RejectProfileAssignment(
        HttpContext context,
        IGrantCheck grants,
        IManagerProfileWorkflow profiles,
        Guid assignmentId,
        NoteRequest? body,
        CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.Employee, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(context);
        if (other is not null)
            return other;
        try
        {
            await profiles.RejectAssignmentAsync(Subject(context), assignmentId, body?.Note, cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Assignment refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> EmployeeChangeRequest(
        HttpContext context,
        IGrantCheck grants,
        IManagerProfileWorkflow profiles,
        Guid assignmentId,
        ChangeRequestBody? body,
        CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.Employee, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(context);
        if (other is not null)
            return other;
        try
        {
            await profiles.CreateChangeRequestAsync(
                Subject(context),
                assignmentId,
                body?.RecommendedProfileId ?? Guid.Empty,
                body?.Rationale ?? "",
                cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Request refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> RemoveDeclaredSkill(HttpContext context, IGrantCheck grants, IDeclaredSkills declared, string skillCode, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.Employee, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(context);
        if (other is not null)
            return other;
        try
        {
            await declared.RemoveAsync(Subject(context), skillCode, cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Skill refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    // Plan 07. What the HR feed and the role profile hold for the signed-in person only,
    // so the assistant can say where it read each fact.
    private static async Task<IResult> EmployeeRecordView(HttpContext context, IGrantCheck grants, IWaveAdmission waves, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.Employee, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(context);
        if (other is not null)
            return other;
        return Results.Ok(await waves.ReadRecordAsync(Subject(context), cancellationToken).ConfigureAwait(false));
    }

    // ADR-021. The learning service asks whether a model is registered and connected
    // for the employee assistant before it sends a person's record to it.
    private static async Task<IResult> AssistantModel(HttpContext context, IGrantCheck grants, IPlatformRegister register, CancellationToken cancellationToken)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.Employee, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var name = context.Request.Query["name"].ToString();
        var purpose = context.Request.Query["purpose"].ToString();
        var models = await register.ListModelsAsync(cancellationToken).ConfigureAwait(false);
        var registered = models.Any(model =>
            model.Connected
            && string.Equals(model.ModelName, name, StringComparison.Ordinal)
            && string.Equals(model.Purpose, purpose, StringComparison.Ordinal));
        return Results.Ok(new { registered });
    }

    private static IResult? OtherPerson(HttpContext context)
    {
        var requested = context.Request.Query["subject"].ToString();
        if (string.IsNullOrWhiteSpace(requested) || string.Equals(requested, Subject(context), StringComparison.Ordinal))
            return null;
        return Results.Problem(
            title: "Record refused",
            detail: "Another person's record is not available in this workspace.",
            statusCode: StatusCodes.Status403Forbidden);
    }

    private static async Task<IResult> LearningCommand(HttpContext context, IGrantCheck grants, CancellationToken cancellationToken, Func<Task<IResult>> action)
    {
        var refused = await RefuseUnless(context, grants, Workspaces.LearningAndDevelopment, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(title: "Wave refused", detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult?> RefuseUnless(HttpContext context, IGrantCheck grants, string workspace, CancellationToken cancellationToken)
    {
        var active = context.Request.Headers[SkillHorizonContext.WorkspaceHeader].ToString();
        if (string.Equals(active, workspace, StringComparison.Ordinal)
            && await grants.HasGrantAsync(Subject(context), workspace, cancellationToken).ConfigureAwait(false))
            return null;
        return Results.Problem(title: "Grant required", detail: "This command is refused for the active workspace.", statusCode: StatusCodes.Status403Forbidden);
    }

    private static string Subject(HttpContext context) => context.User.FindFirst("sub")?.Value ?? "";

    private static string Correlation(HttpContext context) =>
        context.Items[SkillHorizonContext.CorrelationItem]?.ToString() is { Length: > 0 } value ? value : "learning";

    private sealed record BudgetRequest(int SittingBudget);

    private sealed record DeclarationRequest(string? SubjectId, string? SkillCode, int DeclaredRank, string? DeclaredName);

    private sealed record AdmitRequest(Guid BenchmarkVersionId, string[]? SubjectIds);

    private sealed record OpenWaveRequest(Guid BenchmarkVersionId);

    private sealed record NoteRequest(string? Note);

    private sealed record ChangeRequestBody(Guid? RecommendedProfileId, string? Rationale);

    private sealed record RollingRequest(Guid WaveId, string? SubjectId);

    private sealed record AuthorizeRequest(Guid WaveId);

    private sealed record ApplyResultRequest(Guid AuthorizationId, Guid ResultId, MeasuredSkill[]? Proficiencies);

    private sealed record ValidationRequest(string? SubjectId);

    private sealed record DeclaredSkillRequest(string? SkillCode, int ProficiencyRank, string? Note);
}
