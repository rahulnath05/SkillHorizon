using SkillHorizon.Access;
using SkillHorizon.LearningPath;

namespace SkillHorizon.Api;

public static class LearningPathEndpoints
{
    public static WebApplication MapLearningPath(this WebApplication app)
    {
        app.MapGet("/learning-path/me", MyLearningPathScreen);
        app.MapGet("/learning-path/steps/{stepId:guid}", LearningPathStepDetail);
        app.MapGet("/learning-path/steps/{stepId:guid}/lesson", LessonReaderScreen);
        app.MapPut("/learning-path/{pathId:guid}/weekly-plan", SaveWeeklyPlan);
        app.MapGet("/learning-path/gap-snapshot", GapSnapshot);
        app.MapGet("/learning-path/prerequisites", Prerequisites);
        app.MapPost("/learning-path/generate", GenerateRolePath);
        app.MapPost("/learning-path/lessons/generate", GenerateLesson);
        app.MapPost("/learning-path/steps/{stepId:guid}/progress", RecordLessonProgress);
        app.MapPost("/learning-path/steps/{stepId:guid}/practice/{practiceItemId:guid}/complete", RecordLessonPracticeComplete);
        app.MapPost("/learning-path/steps/{stepId:guid}/done", MarkStepDoneByEmployee);
        app.MapPost("/learning-path/steps/{stepId:guid}/retake", RequestStepRetake);
        app.MapPost("/learning-path/results/sync", SyncAssessmentResults);
        app.MapGet("/learning-path/lessons/{lessonId:guid}/practice", ListLessonPractice);
        app.MapGet("/learning-path/{pathId:guid}/weekly-plan", GetWeeklyPlan);
        app.MapGet("/learning-path/steps/{stepId:guid}/sections/{sectionId}/extras/{extraType}", GetLessonExtra);
        app.MapPost("/learning-path/steps/{stepId:guid}/sections/{sectionId}/questions", AskLessonQuestion);
        app.MapGet("/learning-path/steps/{stepId:guid}/where-next", GetLessonWhereNext);
        app.MapGet("/learning-path/preferences", GetLearningPreferences);
        app.MapPut("/learning-path/preferences/lesson-reference-note", DismissLessonReferenceNote);
        return app;
    }

    private static async Task<IResult> MyLearningPathScreen(
        HttpContext context,
        IGrantCheck grants,
        ILearningPathScreenView screen,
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

        var view = await screen.LoadAsync(employeeId, cancellationToken).ConfigureAwait(false);
        return Results.Ok(view);
    }

    private static async Task<IResult> LearningPathStepDetail(
        Guid stepId,
        HttpContext context,
        IGrantCheck grants,
        ILearningPathStepDetailView detail,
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
            var screen = await detail.LoadAsync(employeeId, stepId, cancellationToken).ConfigureAwait(false);
            return Results.Ok(screen);
        }
        catch (InvalidOperationException ex)
        {
            return Results.Json(
                new { code = "step_not_found", message = ex.Message },
                statusCode: StatusCodes.Status404NotFound);
        }
        catch (Exception ex)
        {
            return Results.Json(
                new
                {
                    code = "step_detail_failed",
                    message = "We could not prepare this step right now. Try again in a moment.",
                    detail = ex.Message,
                },
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    private static async Task<IResult> LessonReaderScreen(
        Guid stepId,
        HttpContext context,
        IGrantCheck grants,
        ILessonReaderView reader,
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
            var screen = await reader.LoadAsync(employeeId, stepId, cancellationToken).ConfigureAwait(false);
            return Results.Ok(new
            {
                status = screen.Status,
                stepId = screen.StepId,
                displayName = screen.DisplayName,
                skillCode = screen.SkillCode,
                skillName = screen.SkillName,
                tagLabel = screen.TagLabel,
                fromLevel = screen.FromLevel,
                toLevel = screen.ToLevel,
                verifiedLevel = screen.VerifiedLevel,
                stepStatus = screen.StepStatus,
                lessonId = screen.LessonId,
                lesson = screen.Lesson,
                estimatedMinutes = screen.EstimatedMinutes,
                percentRead = screen.PercentRead,
                remainingMinutes = screen.RemainingMinutes,
                resumeSectionId = screen.ResumeSectionId,
                sections = screen.Sections,
                sectionsDone = screen.SectionsDone,
                exercisesDone = screen.ExercisesDone,
                retake = screen.Retake,
                practice = screen.Practice is null
                    ? null
                    : new
                    {
                        total = screen.Practice.Total,
                        done = screen.Practice.Done,
                        items = screen.Practice.Items,
                    },
            });
        }
        catch (InvalidOperationException ex)
        {
            return Results.Json(
                new { code = "lesson_not_found", message = ex.Message },
                statusCode: StatusCodes.Status404NotFound);
        }
    }

    private static async Task<IResult> SaveWeeklyPlan(
        Guid pathId,
        HttpContext context,
        IGrantCheck grants,
        ILearningPathScreenView screen,
        IWeeklyPlanWriter weeklyPlans,
        SaveWeeklyPlanRequest body,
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

        var current = await screen.LoadAsync(employeeId, cancellationToken).ConfigureAwait(false);
        if (current.RolePathId != pathId)
        {
            return Results.Json(
                new { code = "path_not_found", message = "That learning path was not found." },
                statusCode: StatusCodes.Status404NotFound);
        }

        var remainingMinutes = (int)Math.Round(current.ReadingHoursLeft * 60m, MidpointRounding.AwayFromZero);
        var saved = await weeklyPlans.SaveAsync(
            employeeId,
            pathId,
            body.HoursPerWeek,
            remainingMinutes,
            cancellationToken).ConfigureAwait(false);

        if (saved is null)
            return Results.Ok(new { plan = (object?)null });

        return Results.Ok(new
        {
            plan = new
            {
                hoursPerWeek = saved.HoursPerWeek,
                expectedFinishDate = saved.ExpectedFinishDate,
            },
        });
    }

    private sealed record SaveWeeklyPlanRequest(decimal? HoursPerWeek);

    private static async Task<IResult> ListLessonPractice(
        Guid lessonId,
        HttpContext context,
        IGrantCheck grants,
        ILearningPathPracticeReader practice,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        if (EmployeeId(context).Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        var items = await practice.ListForLessonAsync(lessonId, cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { lessonId, items });
    }

    private static async Task<IResult> GetWeeklyPlan(
        Guid pathId,
        HttpContext context,
        IGrantCheck grants,
        IWeeklyPlanReader weeklyPlans,
        DateOnly? weekStart,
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

        var week = weekStart ?? StartOfWeekUtc(DateOnly.FromDateTime(DateTime.UtcNow));
        var plan = await weeklyPlans.GetForWeekAsync(employeeId, pathId, week, cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { learningPathId = pathId, weekStart = week, plan });
    }

    private static DateOnly StartOfWeekUtc(DateOnly today)
    {
        var day = today.DayOfWeek switch
        {
            DayOfWeek.Sunday => 0,
            DayOfWeek.Monday => 1,
            DayOfWeek.Tuesday => 2,
            DayOfWeek.Wednesday => 3,
            DayOfWeek.Thursday => 4,
            DayOfWeek.Friday => 5,
            _ => 6,
        };
        return today.AddDays(-day);
    }

    private static async Task<IResult> SyncAssessmentResults(
        HttpContext context,
        IGrantCheck grants,
        IAssessmentResultNoticeApplier applier,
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

        var applied = await applier.ApplyPendingForEmployeeAsync(employeeId, cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { applied });
    }

    private static async Task<IResult> RequestStepRetake(
        Guid stepId,
        HttpContext context,
        IGrantCheck grants,
        ILearningPathStepActions stepActions,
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
            var result = await stepActions.RequestRetakeAsync(employeeId, stepId, cancellationToken)
                .ConfigureAwait(false);
            return Results.Ok(new
            {
                outcome = result.Outcome,
                learningPathStepId = result.LearningPathStepId,
                status = result.Status,
                sessionId = result.SessionId,
                cooldownUntil = result.CooldownUntil,
                blockCode = result.BlockCode,
            });
        }
        catch (InvalidOperationException ex)
        {
            return Results.Json(
                new { code = "retake_request_failed", message = ex.Message },
                statusCode: StatusCodes.Status422UnprocessableEntity);
        }
        catch (SkillHorizon.SkillAssessment.SkillAssessmentException ex) when (ex.Status is 404 or 409 or 422)
        {
            return Results.Json(
                new { code = ex.Code, message = ex.Message, cooldownUntil = ex.CooldownUntil },
                statusCode: ex.Status);
        }
    }

    private static async Task<IResult> MarkStepDoneByEmployee(
        Guid stepId,
        HttpContext context,
        IGrantCheck grants,
        ILearningPathStepActions stepActions,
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
            var result = await stepActions.MarkDoneByEmployeeAsync(employeeId, stepId, cancellationToken)
                .ConfigureAwait(false);
            return Results.Ok(new
            {
                learningPathStepId = result.LearningPathStepId,
                status = result.Status,
                warning = result.Warning,
            });
        }
        catch (InvalidOperationException ex)
        {
            return Results.Json(
                new { code = "step_done_failed", message = ex.Message },
                statusCode: StatusCodes.Status422UnprocessableEntity);
        }
    }

    private static async Task<IResult> RecordLessonProgress(
        Guid stepId,
        HttpContext context,
        IGrantCheck grants,
        ILessonProgress progress,
        RecordLessonProgressRequest body,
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

        var sectionId = (body.SectionId ?? body.SubTopicId)?.Trim();
        if (string.IsNullOrWhiteSpace(sectionId))
            return Results.BadRequest(new { code = "invalid_request", message = "sectionId is required." });

        try
        {
            var markRead = body.MarkSectionRead ?? true;
            var result = await progress.RecordSectionAsync(
                employeeId,
                stepId,
                sectionId,
                markRead,
                body.ExerciseCompleted,
                cancellationToken).ConfigureAwait(false);
            return Results.Ok(new
            {
                status = result.Snapshot.Status,
                sectionsDone = result.Snapshot.SectionsDone,
                exercisesDone = result.Snapshot.ExercisesDone,
                practiceDone = result.PracticeDone,
                percentRead = result.PercentRead,
                remainingMinutes = result.RemainingMinutes,
            });
        }
        catch (InvalidOperationException ex)
        {
            return Results.Json(new { code = "progress_failed", message = ex.Message }, statusCode: StatusCodes.Status422UnprocessableEntity);
        }
    }

    private sealed record RecordLessonProgressRequest(
        string? SectionId,
        string? SubTopicId,
        bool ExerciseCompleted,
        bool? MarkSectionRead);

    private static async Task<IResult> RecordLessonPracticeComplete(
        Guid stepId,
        Guid practiceItemId,
        HttpContext context,
        IGrantCheck grants,
        ILessonProgress progress,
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
            var result = await progress.RecordPracticeItemAsync(
                employeeId,
                stepId,
                practiceItemId,
                cancellationToken).ConfigureAwait(false);
            return Results.Ok(new
            {
                practiceDone = result.PracticeDone,
                percentRead = result.PercentRead,
                remainingMinutes = result.RemainingMinutes,
            });
        }
        catch (InvalidOperationException ex)
        {
            return Results.Json(new { code = "practice_failed", message = ex.Message }, statusCode: StatusCodes.Status422UnprocessableEntity);
        }
    }

    private static async Task<IResult> GenerateLesson(
        HttpContext context,
        IGrantCheck grants,
        ILessonGenerator generator,
        GenerateLessonRequest body,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        if (EmployeeId(context).Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        if (string.IsNullOrWhiteSpace(body.SkillCode) || body.Level is < 1 or > 5)
            return Results.BadRequest(new { code = "invalid_request", message = "skillCode and level (1–5) are required." });

        try
        {
            var generated = await generator.GenerateDraftAsync(
                body.SkillCode.Trim(),
                body.Level,
                body.EmphasisSubTopicIds,
                cancellationToken).ConfigureAwait(false);
            return Results.Ok(new
            {
                generated.LessonId,
                generated.SkillCode,
                generated.Level,
                generated.DescriptorId,
                generated.Status,
                generated.CheckResult,
                generated.GenerationAttempts,
                generated.UsedFallback,
                generated.FromCache,
                generated.AiSkillVersionId,
            });
        }
        catch (InvalidOperationException ex)
        {
            return Results.Json(new { code = "generation_failed", message = ex.Message }, statusCode: StatusCodes.Status422UnprocessableEntity);
        }
    }

    private sealed record GenerateLessonRequest(string SkillCode, short Level, IReadOnlyList<string>? EmphasisSubTopicIds);

    private static async Task<IResult> GenerateRolePath(
        HttpContext context,
        IGrantCheck grants,
        ILearningPathGenerator generator,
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

        var result = await generator.GenerateRolePathAsync(employeeId, cancellationToken).ConfigureAwait(false);
        if (result.Steps.Count == 0)
        {
            return Results.Json(
                new { code = "no_gaps", message = "No gap skills to place on the path. Sync progress and complete assessments first." },
                statusCode: StatusCodes.Status409Conflict);
        }

        return Results.Ok(result);
    }

    private static async Task<IResult> Prerequisites(
        HttpContext context,
        IGrantCheck grants,
        ISkillPrerequisites prerequisites,
        CancellationToken cancellationToken)
    {
        var subject = Subject(context);
        if (subject.Length == 0)
            return Results.Unauthorized();
        if (EmployeeId(context).Length == 0)
            return Results.Unauthorized();

        var refused = await EmployeeWorkspaceOnly(grants, subject, cancellationToken).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        var rows = await prerequisites.ListAllAsync(cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { prerequisites = rows });
    }

    private static async Task<IResult> GapSnapshot(
        HttpContext context,
        IGrantCheck grants,
        ILearningPathGapReader gaps,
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

        var snapshot = await gaps.ReadForEmployeeAsync(employeeId, cancellationToken).ConfigureAwait(false);
        return Results.Ok(snapshot);
    }

    private static async Task<IResult> GetLessonExtra(
        Guid stepId,
        string sectionId,
        string extraType,
        HttpContext context,
        IGrantCheck grants,
        ILessonExtraService extras,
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
            using var result = await extras.GetOrGenerateAsync(employeeId, stepId, sectionId, extraType, cancellationToken)
                .ConfigureAwait(false);
            if (!result.Available)
                return Results.Ok(new { available = false, message = result.Message });

            return Results.Ok(new
            {
                available = true,
                extra = System.Text.Json.JsonSerializer.Deserialize<object>(result.Extra!.RootElement.GetRawText()),
            });
        }
        catch (InvalidOperationException ex)
        {
            return Results.Json(
                new { code = "extra_failed", message = ex.Message },
                statusCode: StatusCodes.Status422UnprocessableEntity);
        }
    }

    private static async Task<IResult> AskLessonQuestion(
        Guid stepId,
        string sectionId,
        HttpContext context,
        IGrantCheck grants,
        ILessonQuestionService questions,
        AskLessonQuestionRequest body,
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
            using var result = await questions.AskAsync(employeeId, stepId, sectionId, body.Question ?? "", cancellationToken)
                .ConfigureAwait(false);
            if (result.LimitReached)
                return Results.Json(new { answered = false, limitReached = true, message = result.Message }, statusCode: StatusCodes.Status429TooManyRequests);
            if (!result.Answered)
                return Results.Ok(new { answered = false, message = result.Message });

            return Results.Ok(new
            {
                answered = true,
                answer = System.Text.Json.JsonSerializer.Deserialize<object>(result.Answer!.RootElement.GetRawText()),
            });
        }
        catch (InvalidOperationException ex)
        {
            return Results.Json(
                new { code = "question_failed", message = ex.Message },
                statusCode: StatusCodes.Status422UnprocessableEntity);
        }
    }

    private sealed record AskLessonQuestionRequest(string? Question);

    private static async Task<IResult> GetLessonWhereNext(
        Guid stepId,
        HttpContext context,
        IGrantCheck grants,
        ILessonWhereNextService whereNext,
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

        using var result = await whereNext.GetAsync(employeeId, stepId, cancellationToken).ConfigureAwait(false);
        if (!result.Available)
            return Results.Ok(new { available = false });

        return Results.Ok(new
        {
            available = true,
            whereNext = System.Text.Json.JsonSerializer.Deserialize<object>(result.WhereNext!.RootElement.GetRawText()),
        });
    }

    private static async Task<IResult> GetLearningPreferences(
        HttpContext context,
        IGrantCheck grants,
        IEmployeeLearningPreferenceStore preferences,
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

        var prefs = await preferences.GetAsync(employeeId, cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { lessonReferenceNoteDismissed = prefs.LessonReferenceNoteDismissed });
    }

    private static async Task<IResult> DismissLessonReferenceNote(
        HttpContext context,
        IGrantCheck grants,
        IEmployeeLearningPreferenceStore preferences,
        LessonReferenceNotePreferenceRequest body,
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

        await preferences.SetLessonReferenceNoteDismissedAsync(employeeId, body.Dismissed, cancellationToken).ConfigureAwait(false);
        return Results.Ok(new { lessonReferenceNoteDismissed = body.Dismissed });
    }

    private sealed record LessonReferenceNotePreferenceRequest(bool Dismissed);

    private static async Task<IResult?> EmployeeWorkspaceOnly(
        IGrantCheck grants,
        string subjectId,
        CancellationToken cancellationToken)
    {
        if (await grants.HasGrantAsync(subjectId, "employee", cancellationToken).ConfigureAwait(false))
            return null;
        return Results.Json(
            new { code = "workspace", message = "This route is for the employee workspace." },
            statusCode: StatusCodes.Status403Forbidden);
    }

    private static string Subject(HttpContext context) => context.User.FindFirst("sub")?.Value ?? "";

    private static string EmployeeId(HttpContext context) => context.User.FindFirst("employee_id")?.Value ?? "";
}