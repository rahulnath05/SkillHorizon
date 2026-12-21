using Npgsql;
using SkillHorizon.Access;
using SkillHorizon.Hosting;
using SkillHorizon.LearningPath;
using SkillHorizon.SkillAssessment;

namespace SkillHorizon.Api;

public static class SkillAssessmentEndpoints
{
    public static WebApplication MapSkillAssessment(this WebApplication app)
    {
        app.MapGet("/assessment/role-skill-targets", RoleSkillTargets);
        app.MapGet("/assessment/gaps", EmployeeGaps);
        app.MapGet("/assessment/my-skills", EmployeeMySkills);
        app.MapGet("/assessment/skills/{skillCode}/history", EmployeeSkillHistory);
        app.MapGet("/assessment/skills/{skillCode}/intro", AssessmentIntro);
        app.MapPost("/assessment/skill-progress/sync", SyncSkillProgress);
        app.MapPost("/assessment/sessions", StartSession);
        app.MapPost("/assessment/retakes", StartRetake);
        app.MapGet("/assessment/sessions/{sessionId:long}/result", LoadSessionResult);
        app.MapGet("/assessment/sessions/{sessionId:long}/level-test", LoadLevelTestScreen);
        app.MapPost("/assessment/sessions/{sessionId:long}/level-tests", DrawLevelTest);
        app.MapPost("/assessment/sessions/{sessionId:long}/level-tests/{attemptId:long}/submit", SubmitLevelTest);
        app.MapPatch("/assessment/sessions/{sessionId:long}/exposures/{exposureId:long}/answer", SaveLevelTestAnswer);
        app.MapPost("/assessment/sessions/{sessionId:long}/abandon", AbandonSession);
        return app;
    }

    private static async Task<IResult> EmployeeMySkills(
        HttpContext context,
        IGrantCheck grants,
        IEmployeeMySkills mySkills,
        string? type,
        DateOnly? asOf,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        var employeeId = EmployeeId(context);
        if (employeeId.Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        var on = asOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var view = await mySkills.LoadAsync(employeeId, on, type ?? "primary", cancellationToken).ConfigureAwait(false);
        return Results.Ok(view);
    }

    private static async Task<IResult> AssessmentIntro(
        HttpContext context,
        IGrantCheck grants,
        IAssessmentIntro intro,
        string skillCode,
        string? type,
        DateOnly? asOf,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        var employeeId = EmployeeId(context);
        if (employeeId.Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        if (string.IsNullOrWhiteSpace(skillCode))
            return Results.Json(new { code = "validation", message = "skillCode is required." }, statusCode: StatusCodes.Status422UnprocessableEntity);

        Guid? stepId = Guid.TryParse(context.Request.Query["step"], out var parsed) && parsed != Guid.Empty ? parsed : null;
        var on = asOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        try
        {
            var view = await intro.LoadAsync(employeeId, skillCode.Trim(), stepId, on, type ?? "primary", cancellationToken)
                .ConfigureAwait(false);
            return Results.Ok(view);
        }
        catch (SkillAssessmentException error) when (error.Status is 404 or 409 or 422)
        {
            return AssessmentError(error);
        }
    }

    private static async Task<IResult> EmployeeSkillHistory(
        HttpContext context,
        IGrantCheck grants,
        IEmployeeMySkills mySkills,
        string skillCode,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        var employeeId = EmployeeId(context);
        if (employeeId.Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        if (string.IsNullOrWhiteSpace(skillCode))
            return Results.Json(new { code = "validation", message = "skillCode is required." }, statusCode: StatusCodes.Status422UnprocessableEntity);

        var rows = await mySkills.LoadHistoryAsync(employeeId, skillCode.Trim(), cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { history = rows });
    }

    private static async Task<IResult> EmployeeGaps(
        HttpContext context,
        IGrantCheck grants,
        IEmployeeSkillGaps gaps,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        var employeeId = EmployeeId(context);
        if (employeeId.Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        var result = await gaps.ListForEmployeeAsync(employeeId, cancellationToken).ConfigureAwait(false);
        return Results.Ok(result);
    }

    private static async Task<IResult> RoleSkillTargets(
        HttpContext context,
        IGrantCheck grants,
        IRoleSkillTargets targets,
        string? type,
        DateOnly? asOf,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        var employeeId = EmployeeId(context);
        if (employeeId.Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        var on = asOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        try
        {
            var result = await targets.ListForEmployeeAsync(employeeId, on, type ?? "primary", cancellationToken).ConfigureAwait(false);
            return Results.Ok(result);
        }
        catch (SkillAssessmentException error) when (error.Status == 404)
        {
            return Results.NotFound(new { code = error.Code, message = error.Message });
        }
    }

    private static async Task<IResult> StartSession(
        HttpContext context,
        IGrantCheck grants,
        IAssessmentSitting sittings,
        StartSessionBody? body,
        string? type,
        DateOnly? asOf,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        var employeeId = EmployeeId(context);
        if (employeeId.Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        if (body?.SkillCode is null || body.SkillCode.Trim().Length == 0)
            return Results.Json(new { code = "validation", message = "skillCode is required." }, statusCode: StatusCodes.Status422UnprocessableEntity);

        var on = asOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        try
        {
            var session = await sittings.StartInitialAsync(
                employeeId,
                body.SkillCode.Trim(),
                on,
                body.AssignmentType ?? type ?? "primary",
                cancellationToken).ConfigureAwait(false);
            return Results.Created($"/assessment/sessions/{session.SessionId}", session);
        }
        catch (SkillAssessmentException error) when (error.Status is 404 or 409 or 422)
        {
            return AssessmentError(error);
        }
    }

    private static async Task<IResult> StartRetake(
        HttpContext context,
        IGrantCheck grants,
        IAssessmentSitting sittings,
        StartRetakeBody? body,
        string? type,
        DateOnly? asOf,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        var employeeId = EmployeeId(context);
        if (employeeId.Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        if (body?.SkillCode is null || body.SkillCode.Trim().Length == 0)
            return Results.Json(new { code = "validation", message = "skillCode is required." }, statusCode: StatusCodes.Status422UnprocessableEntity);
        if (body.LevelToTest is not int levelToTest || levelToTest is < 1 or > 5)
            return Results.Json(new { code = "validation", message = "levelToTest must be between 1 and 5." }, statusCode: StatusCodes.Status422UnprocessableEntity);
        if (body.LearningPathStepId is not Guid learningPathStepId || learningPathStepId == Guid.Empty)
            return Results.Json(new { code = "validation", message = "learningPathStepId is required." }, statusCode: StatusCodes.Status422UnprocessableEntity);

        var on = asOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        try
        {
            var session = await sittings.StartRetakeAsync(
                employeeId,
                body.SkillCode.Trim(),
                learningPathStepId,
                levelToTest,
                on,
                body.AssignmentType ?? type ?? "primary",
                cancellationToken).ConfigureAwait(false);
            return Results.Created($"/assessment/sessions/{session.SessionId}", session);
        }
        catch (SkillAssessmentException error) when (error.Status is 404 or 409 or 422)
        {
            return AssessmentError(error);
        }
    }

    private sealed record StartSessionBody(string? SkillCode, string? AssignmentType);

    private sealed record StartRetakeBody(string? SkillCode, Guid? LearningPathStepId, int? LevelToTest, string? AssignmentType);

    private static async Task<IResult> LoadSessionResult(
        HttpContext context,
        IGrantCheck grants,
        IAssessmentSessionResultView results,
        ILearningPathGenerator pathGenerator,
        long sessionId,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        var employeeId = EmployeeId(context);
        if (employeeId.Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        try
        {
            await pathGenerator.SyncRolePathFromGapsAsync(employeeId, cancellationToken).ConfigureAwait(false);
            var view = await results.LoadAsync(sessionId, employeeId, cancellationToken).ConfigureAwait(false);
            return Results.Ok(view);
        }
        catch (SkillAssessmentException error) when (error.Status is 404 or 409 or 422)
        {
            return AssessmentError(error);
        }
    }

    private static async Task<IResult> LoadLevelTestScreen(
        HttpContext context,
        IGrantCheck grants,
        ILevelTestPlayer player,
        long sessionId,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        var employeeId = EmployeeId(context);
        if (employeeId.Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        try
        {
            var view = await player.LoadAsync(sessionId, employeeId, cancellationToken).ConfigureAwait(false);
            return Results.Ok(view);
        }
        catch (SkillAssessmentException error) when (error.Status is 404 or 409 or 422)
        {
            return AssessmentError(error);
        }
    }

    private static async Task<IResult> SaveLevelTestAnswer(
        HttpContext context,
        IGrantCheck grants,
        ILevelTestPlayer player,
        long sessionId,
        long exposureId,
        SaveLevelTestAnswerBody? body,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        var employeeId = EmployeeId(context);
        if (employeeId.Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        try
        {
            await player.SaveAnswerAsync(sessionId, exposureId, employeeId, body ?? new SaveLevelTestAnswerBody(null, null), cancellationToken)
                .ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (SkillAssessmentException error) when (error.Status is 404 or 409 or 422)
        {
            return AssessmentError(error);
        }
    }

    private static async Task<IResult> AbandonSession(
        HttpContext context,
        IGrantCheck grants,
        ILevelTestPlayer player,
        long sessionId,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        var employeeId = EmployeeId(context);
        if (employeeId.Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        try
        {
            await player.AbandonSessionAsync(sessionId, employeeId, cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (SkillAssessmentException error) when (error.Status is 404 or 409 or 422)
        {
            return AssessmentError(error);
        }
    }

    private static async Task<IResult> DrawLevelTest(
        HttpContext context,
        IGrantCheck grants,
        ILevelTestDraw draw,
        long sessionId,
        DrawLevelTestBody? body,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        var employeeId = EmployeeId(context);
        if (employeeId.Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        try
        {
            var level = body?.Level;
            if (level is null or < 1 or > 5)
                level = await ResolveDefaultLevelAsync(context, sessionId, employeeId, cancellationToken).ConfigureAwait(false);
            var result = await draw.DrawAsync(sessionId, employeeId, level.Value, cancellationToken).ConfigureAwait(false);
            return Results.Ok(result);
        }
        catch (SkillAssessmentException error) when (error.Status is 404 or 409 or 422 or 502 or 503)
        {
            return AssessmentError(error);
        }
    }

    private static async Task<int> ResolveDefaultLevelAsync(
        HttpContext context,
        long sessionId,
        string employeeId,
        CancellationToken cancellationToken)
    {
        await using var connection = await context.RequestServices
            .GetRequiredService<Npgsql.NpgsqlDataSource>()
            .OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand(
            """
            SELECT start_level FROM skill_bank.assessment_session
            WHERE id = $1 AND employee_id = $2 AND status = 'in_progress'
            """,
            connection);
        command.Parameters.AddWithValue(sessionId);
        command.Parameters.AddWithValue(employeeId);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (value is short start)
            return start;
        throw new SkillAssessmentException(404, "session_not_found", "That sitting was not found.");
    }

    private sealed record DrawLevelTestBody(int? Level);

    private static async Task<IResult> SubmitLevelTest(
        HttpContext context,
        IGrantCheck grants,
        ILevelTestScoring scoring,
        long sessionId,
        long attemptId,
        SubmitLevelTestBody? body,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        var employeeId = EmployeeId(context);
        if (employeeId.Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        try
        {
            var result = await scoring.SubmitAsync(sessionId, attemptId, employeeId, body?.Answers, cancellationToken)
                .ConfigureAwait(false);
            return Results.Ok(new EmployeeLevelTestSubmitView(
                result.SessionId,
                result.Level,
                result.SessionStatus,
                result.LevelTestsCount,
                result.NextLevel,
                result.NextLevelPreview,
                result.SessionVerifiedLevel));
        }
        catch (SkillAssessmentException error) when (error.Status is 404 or 409 or 422)
        {
            return AssessmentError(error);
        }
    }

    private sealed record SubmitLevelTestBody(IReadOnlyList<LevelTestAnswer>? Answers);

    private sealed record EmployeeLevelTestSubmitView(
        long SessionId,
        int SubmittedLevel,
        string SessionStatus,
        int LevelTestsCount,
        int? NextLevel,
        LevelTestNextLevelPreview? NextLevelPreview,
        int SessionVerifiedLevel);

    private static IResult AssessmentError(SkillAssessmentException error)
    {
        if (error.CooldownUntil is DateTimeOffset cooldownUntil)
        {
            return Results.Json(
                new { code = error.Code, message = error.Message, cooldownUntil },
                statusCode: error.Status);
        }

        return Results.Json(new { code = error.Code, message = error.Message }, statusCode: error.Status);
    }

    private static async Task<IResult> SyncSkillProgress(
        HttpContext context,
        IGrantCheck grants,
        IEmployeeSkillProgress progress,
        string? type,
        DateOnly? asOf,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        var employeeId = EmployeeId(context);
        if (employeeId.Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        var on = asOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        try
        {
            var rows = await progress.SyncFromCurrentRoleAsync(employeeId, on, type ?? "primary", cancellationToken)
                .ConfigureAwait(false);
            return Results.Ok(new { skills = rows });
        }
        catch (SkillAssessmentException error) when (error.Status == 404)
        {
            return Results.NotFound(new { code = error.Code, message = error.Message });
        }
    }

    private static async Task<IResult?> EmployeeWorkspaceOnly(IGrantCheck grants, string subjectId, CancellationToken cancellationToken)
    {
        if (await grants.HasGrantAsync(subjectId, "employee", cancellationToken).ConfigureAwait(false))
            return null;
        return Results.Json(new { code = "workspace", message = "This route is for the employee workspace." }, statusCode: StatusCodes.Status403Forbidden);
    }

    private static string Subject(HttpContext context) => context.User.FindFirst("sub")?.Value ?? "";

    private static string EmployeeId(HttpContext context) => context.User.FindFirst("employee_id")?.Value ?? "";
}