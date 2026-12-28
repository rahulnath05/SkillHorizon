using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using SkillHorizon.Hosting;

namespace SkillHorizon.Web;

public static class ShellEndpoints
{
    public static WebApplication MapSkillHorizonShell(this WebApplication app)
    {
        app.MapGet("/api/shell", async (HttpContext http) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            return Results.Ok(await Describe(http).ConfigureAwait(false));
        });
        app.MapPost("/api/signin", (Delegate)SignIn);
        app.MapPost("/api/signout", (Delegate)SignOut);
        app.MapPost("/api/workspace", (Delegate)Choose);
        app.MapGet("/api/team", (Delegate)Team);
        app.MapGet("/api/team/snapshot", (Delegate)TeamSnapshot);
        app.MapGet("/api/team/reviews", (Delegate)TeamReviews);
        app.MapGet("/api/team/evidence", (Delegate)TeamEvidence);
        app.MapPost("/api/team/profile-confirmations", (Delegate)ConfirmProfile);
        app.MapPost("/api/team/assessment-reviews", (Delegate)ReviewAssessment);
        app.MapPost("/api/team/corrections", (Delegate)FileCorrection);
        app.MapGet("/api/team/skills", (Delegate)TeamSkills);
        app.MapGet("/api/team/{employeeId}/declared-skills", (Delegate)TeamDeclaredSkills);
        app.MapPost("/api/team/{employeeId}/skill-requests", (Delegate)TeamSkillRequest);
        app.MapPost("/api/team/skill-requests/{requestId:guid}/withdraw", (Delegate)WithdrawSkillRequest);
        app.MapGet("/api/team/{employeeId}/job-profiles", (Delegate)TeamJobProfiles);
        app.MapPost("/api/team/{employeeId}/job-profile", (Delegate)TeamAssignProfile);
        app.MapPost("/api/team/change-requests/{requestId:guid}/decide", (Delegate)DecideChangeRequest);
        app.MapGet("/api/team/profile-activations", (Delegate)TeamProfileActivations);
        app.MapPost("/api/team/profile-activations/{activationId:guid}/dismiss", (Delegate)DismissProfileActivation);
        app.MapGet("/api/team/profile-groups", (Delegate)TeamProfileGroups);
        app.MapGet("/api/team/commitments", (Delegate)TeamCommitments);
        app.MapGet("/api/manager/overview", (Delegate)ManagerOverview);
        app.MapGet("/api/manager/team", (Delegate)ManagerTeamList);
        app.MapGet("/api/manager/team/{employeeId}", (Delegate)ManagerPerson);
        app.MapGet("/api/manager/team/{employeeId}/preview", (Delegate)ManagerPreview);
        app.MapGet("/api/manager/roles", (Delegate)ManagerRoles);
        app.MapGet("/api/manager/roles/{variantId:guid}", (Delegate)ManagerRole);
        app.MapGet("/api/manager/roles/{variantId:guid}/change", (Delegate)ManagerRoleChange);
        app.MapGet("/api/manager/skill-gaps", (Delegate)ManagerGaps);
        app.MapGet("/api/manager/notifications", (Delegate)ManagerNotices);
        app.MapPost("/api/manager/team/{employeeId}/assign", (Delegate)ManagerAssign);
        app.MapPost("/api/manager/team/{employeeId}/preselect", (Delegate)ManagerPreselect);
        app.MapPost("/api/manager/team/{employeeId}/change", (Delegate)ManagerChangeAssignment);
        app.MapPost("/api/manager/team/{employeeId}/remove", (Delegate)ManagerRemove);
        app.MapGet("/api/manager/role-mapping/reportees", (Delegate)ManagerRoleMappingReportees);
        app.MapPost("/api/manager/role-mapping/team/{employeeId}/nudge", (Delegate)ManagerRoleMappingNudge);
        app.MapPost("/api/manager/role-mapping/team/{employeeId}/assign", (Delegate)ManagerRoleMappingAssign);
        app.MapPost("/api/manager/team/{employeeId}/skills/{skillId:guid}/confirm", (Delegate)ManagerConfirmSkill);
        app.MapPost("/api/manager/team/{employeeId}/skills/{skillId:guid}/adjust", (Delegate)ManagerAdjustSkill);
        app.MapPost("/api/manager/flags", (Delegate)ManagerFlag);
        app.MapPost("/api/manager/notifications/{noticeId:guid}/read", (Delegate)ManagerNoticeRead);
        app.MapPost("/api/manager/roles/{variantId:guid}/seen", (Delegate)ManagerSeen);
        app.MapPost("/api/team/commitments", (Delegate)CreateCommitment);
        app.MapGet("/api/standards", (Delegate)Standards);
        app.MapGet("/api/assessment", (Delegate)Assessment);
        app.MapGet("/api/home", (Delegate)Home);
        app.MapGet("/api/assistant", (Delegate)Assistant);
        app.MapPost("/api/assistant/messages", (Delegate)AskAssistant);
        app.MapGet("/api/skills", (Delegate)Skills);
        app.MapGet("/api/my-skills", (Delegate)MySkills);
        app.MapGet("/api/my-skills/{skillCode}/history", (Delegate)MySkillHistory);
        app.MapPost("/api/assessment/sessions", (Delegate)StartAssessmentSession);
        app.MapGet("/api/assessment/skills/{skillCode}/intro", (Delegate)AssessmentIntro);
        app.MapPost("/api/assessment/retakes", (Delegate)StartAssessmentRetake);
        app.MapGet("/api/assessment/sessions/{sessionId:long}/result", (Delegate)SessionResult);
        app.MapGet("/api/assessment/sessions/{sessionId:long}/level-test", (Delegate)LevelTestScreen);
        app.MapPost("/api/assessment/sessions/{sessionId:long}/level-tests", (Delegate)DrawLevelTest);
        app.MapPost("/api/assessment/sessions/{sessionId:long}/level-tests/{attemptId:long}/submit", (Delegate)SubmitLevelTest);
        app.MapPatch("/api/assessment/sessions/{sessionId:long}/exposures/{exposureId:long}/answer", (Delegate)SaveLevelTestAnswer);
        app.MapPost("/api/assessment/sessions/{sessionId:long}/abandon", (Delegate)AbandonLevelTestSession);
        app.MapGet("/api/learning-path/me", (Delegate)LearningPathMe);
        app.MapGet("/api/learning-path/steps/{stepId:guid}", (Delegate)LearningPathStepDetail);
        app.MapGet("/api/learning-path/steps/{stepId:guid}/lesson", (Delegate)LearningPathLessonScreen);
        app.MapPut("/api/learning-path/{pathId:guid}/weekly-plan", (Delegate)LearningPathWeeklyPlan);
        app.MapPost("/api/learning-path/steps/{stepId:guid}/done", (Delegate)LearningPathStepDone);
        app.MapPost("/api/learning-path/steps/{stepId:guid}/retake", (Delegate)LearningPathStepRetake);
        app.MapPost("/api/learning-path/steps/{stepId:guid}/progress", (Delegate)LearningPathLessonProgress);
        app.MapPost("/api/learning-path/steps/{stepId:guid}/practice/{practiceItemId:guid}/complete", (Delegate)LearningPathPracticeComplete);
        app.MapGet("/api/learning-path/lessons/{lessonId:guid}/practice", (Delegate)LearningPathLessonPractice);
        app.MapGet("/api/learning-path/steps/{stepId:guid}/sections/{sectionId}/extras/{extraType}", (Delegate)LearningPathLessonExtra);
        app.MapPost("/api/learning-path/steps/{stepId:guid}/sections/{sectionId}/questions", (Delegate)LearningPathLessonQuestion);
        app.MapGet("/api/learning-path/steps/{stepId:guid}/where-next", (Delegate)LearningPathWhereNext);
        app.MapGet("/api/learning-path/preferences", (Delegate)LearningPathPreferences);
        app.MapPut("/api/learning-path/preferences/lesson-reference-note", (Delegate)LearningPathDismissReferenceNote);
        app.MapGet("/api/skill-catalog", (Delegate)SkillCatalog);
        app.MapPost("/api/declared-skills", (Delegate)SaveDeclaredSkill);
        app.MapDelete("/api/declared-skills/{skillCode}", (Delegate)RemoveDeclaredSkill);
        app.MapGet("/api/skill-request", (Delegate)EmployeeSkillRequest);
        app.MapPost("/api/skill-request/{requestId:guid}/complete", (Delegate)CompleteSkillRequest);
        app.MapGet("/api/profile-assignment", (Delegate)EmployeeProfileAssignment);
        app.MapPost("/api/profile-assignment/{assignmentId:guid}/accept", (Delegate)AcceptProfileAssignment);
        app.MapPost("/api/profile-assignment/{assignmentId:guid}/reject", (Delegate)RejectProfileAssignment);
        app.MapPost("/api/profile-assignment/{assignmentId:guid}/change-request", (Delegate)EmployeeChangeRequest);
        app.MapGet("/api/employee/role", (Delegate)EmployeeRolePage);
        app.MapGet("/api/employee/home", (Delegate)EmployeeHomeScreen);
        app.MapGet("/api/employee/home-timeline", (Delegate)EmployeeHomeTimeline);
        app.MapGet("/api/employee/learning-path", (Delegate)EmployeeRoleLearningPathList);
        app.MapGet("/api/employee/role-mapping/pending", (Delegate)EmployeeRoleMappingPending);
        app.MapPost("/api/employee/role-mapping/assignments/{assignmentId:guid}/approve", (Delegate)EmployeeRoleMappingApprove);
        app.MapPost("/api/employee/role-mapping/assignments/{assignmentId:guid}/reject", (Delegate)EmployeeRoleMappingReject);
        app.MapGet("/api/employee/notifications", (Delegate)EmployeeRoleMappingNotifications);
        app.MapPost("/api/employee/notifications/{noticeId:guid}/read", (Delegate)EmployeeRoleMappingNoticeRead);
        app.MapGet("/api/documents", (Delegate)Documents);
        app.MapGet("/api/assessment/result", (Delegate)LatestResult);
        app.MapGet("/api/documents/{evidenceId:guid}", (Delegate)DocumentFile);
        app.MapPost("/api/sittings/start", (Delegate)StartSitting).RequireRateLimiting(SittingLimits.Policy);
        app.MapPost("/api/sittings/answer", (Delegate)AnswerSitting).RequireRateLimiting(SittingLimits.Policy);
        app.MapPost("/api/sittings/seal", (Delegate)SealSitting).RequireRateLimiting(SittingLimits.Policy);
        app.MapPost("/api/sittings/panel", (Delegate)OpenSittingPanel).RequireRateLimiting(SittingLimits.Policy);
        app.MapPost("/api/sittings/followup", (Delegate)AnswerSittingFollowUp).RequireRateLimiting(SittingLimits.Policy);
        app.MapGet("/api/studio/tables", (Delegate)StudioTables);
        app.MapPost("/api/studio/tables", (Delegate)StudioTableEdit);
        app.MapGet("/api/studio/families", (Delegate)StudioFamilies);
        app.MapPost("/api/studio/families/{familyId}/preview", (Delegate)StudioFamilyPreview);
        app.MapPost("/api/studio/families/{familyId}/retire", (Delegate)StudioFamilyRetire);
        app.MapGet("/api/studio/family-statistics", (Delegate)StudioFamilyStatistics);
        app.MapPost("/api/studio/family-statistics", (Delegate)StudioFamilySnapshot);
        app.MapGet("/api/studio/validator/{sittingId:guid}", (Delegate)StudioValidator);
        app.MapPost("/api/studio/content", (Delegate)StudioContent);
        app.MapGet("/api/studio/bank", (Delegate)StudioBank);
        app.MapPost("/api/studio/items", (Delegate)StudioItem);
        app.MapGet("/api/studio/marks", (Delegate)StudioMarks);
        app.MapGet("/api/studio/panel", (Delegate)StudioPanel);
        app.MapPost("/api/studio/panel", (Delegate)StudioExpert);
        app.MapGet("/api/studio/declared", (Delegate)StudioDeclared);
        app.MapPost("/api/studio/declarations", (Delegate)StudioDeclare);
        app.MapGet("/api/studio/rolling", (Delegate)StudioRolling);
        app.MapGet("/api/studio/overview", (Delegate)StudioOverview);
        app.MapPost("/api/studio/snapshots", (Delegate)StudioSnapshots);
        app.MapGet("/api/studio/operations", (Delegate)StudioOperations);
        app.MapGet("/api/studio/scorecard", (Delegate)StudioScorecard);
        app.MapPost("/api/studio/pilot", (Delegate)StudioPilot);
        app.MapGet("/api/studio/pilot", (Delegate)StudioPilotRead);
        app.MapPost("/api/progress/steps", (Delegate)AssignStep);
        app.MapPost("/api/paths", (Delegate)OpenPath);
        app.MapGet("/api/path", (Delegate)ReadPath);
        app.MapPost("/api/paths/evidence", (Delegate)AddEvidence);
        app.MapGet("/api/tasks", (Delegate)Tasks);
        app.MapGet("/api/tasks/{stepId:guid}", (Delegate)ReadTask);
        app.MapPost("/api/tasks/{stepId:guid}/close", (Delegate)CloseTask);
        app.MapGet("/api/team/paths", (Delegate)TeamPaths);
        app.MapPost("/api/validations", (Delegate)ValidateStep);
        app.MapPost("/api/benchmarks/draft", (Delegate)SaveBenchmark);
        app.MapPost("/api/benchmarks/publish", (Delegate)PublishBenchmark);
        app.MapGet("/api/catalogue/roles", (Delegate)JobRolesList);
        app.MapGet("/api/catalogue/roles/{id:guid}", (Delegate)JobRolesGet);
        app.MapPost("/api/catalogue/roles", (Delegate)JobRolesCreate);
        app.MapPut("/api/catalogue/roles/{id:guid}", (Delegate)JobRolesUpdate);
        app.MapPost("/api/catalogue/roles/{id:guid}/submit", (Delegate)JobRolesSubmit);
        app.MapPost("/api/catalogue/variants/{id:guid}/approve", (Delegate)JobRolesDecide);
        app.MapPost("/api/catalogue/variants/{id:guid}/activate", (Delegate)JobRolesActivate);
        app.MapPost("/api/catalogue/role-assignments", (Delegate)JobRolesAssign);
        app.MapGet("/api/catalogue/people/{employeeId}/readiness", (Delegate)JobRolesReadiness);
        app.MapGet("/api/catalogue/roles/summary", (Delegate)JobRolesSummary);
        app.MapPost("/api/catalogue/variant-versions/submit", (Delegate)JobRolesSubmitVersions);
        app.MapGet("/api/catalogue/home", (Delegate)JobRolesHome);
        app.MapGet("/api/catalogue/activation-queue", (Delegate)JobRolesActivationQueue);
        app.MapGet("/api/catalogue/activation-centre", (Delegate)JobRolesActivationCentre);
        app.MapGet("/api/catalogue/activation-audience", (Delegate)JobRolesActivationAudience);
        app.MapGet("/api/catalogue/variant-versions/{id:guid}/activation-checks", (Delegate)JobRolesActivationChecks);
        app.MapPost("/api/catalogue/variant-versions/{id:guid}/approval-notes/acknowledge", (Delegate)JobRolesAcknowledgeApprovalNotes);
        app.MapPost("/api/catalogue/activations", (Delegate)JobRolesCommitActivations);
        app.MapPatch("/api/catalogue/activations/{id:guid}", (Delegate)JobRolesRescheduleActivation);
        app.MapDelete("/api/catalogue/activations/{id:guid}", (Delegate)JobRolesCancelActivation);
        app.MapPost("/api/catalogue/variant-versions/{id:guid}/retire", (Delegate)JobRolesRetireVersion);
        app.MapPost("/api/catalogue/variant-versions/activate", (Delegate)JobRolesActivateVersions);
        app.MapPost("/api/catalogue/variant-versions/{id:guid}/activate", (Delegate)JobRolesActivateVersion);
        app.MapPost("/api/catalogue/variant-versions/{id:guid}/cancel-schedule", (Delegate)JobRolesCancelSchedule);
        app.MapPatch("/api/catalogue/variants/{id:guid}/readiness-window", (Delegate)JobRolesSetReadinessWindow);
        app.MapPost("/api/catalogue/variants/{id:guid}/revise", (Delegate)JobRolesRevise);
        app.MapPost("/api/catalogue/benchmark-cycles", (Delegate)JobRolesStartCycle);
        app.MapGet("/api/catalogue/benchmark-cycles", (Delegate)JobRolesListCycles);
        app.MapGet("/api/catalogue/benchmark-cycles/{id:guid}", (Delegate)JobRolesGetCycle);
        app.MapGet("/api/catalogue/variant-versions/{id:guid}", (Delegate)JobRolesGetVariantVersion);
        app.MapGet("/api/catalogue/variants/{id:guid}/status-history", (Delegate)JobRolesStatusHistory);
        app.MapGet("/api/catalogue/variant-versions/{id:guid}/comments", (Delegate)JobRolesOpenComments);
        app.MapPost("/api/catalogue/review-comments/{id:guid}/accept", (Delegate)JobRolesAcceptComment);
        app.MapPost("/api/catalogue/review-comments/{id:guid}/resolve", (Delegate)JobRolesResolveComment);
        app.MapGet("/api/catalogue/skill-language", (Delegate)SkillLanguageRead);
        app.MapPost("/api/catalogue/skill-language/areas", (Delegate)SkillLanguageCreateArea);
        app.MapPost("/api/catalogue/skill-language/groups", (Delegate)SkillLanguageCreateGroup);
        app.MapPost("/api/catalogue/skill-language/skills", (Delegate)SkillLanguageCreateSkill);
        app.MapPost("/api/catalogue/skill-language/import", (Delegate)SkillLanguageImport);
        app.MapGet("/api/catalogue/taxonomy", (Delegate)CatalogueTaxonomy);
        app.MapPost("/api/catalogue/taxonomy/draft", (Delegate)SaveTaxonomy);
        app.MapPost("/api/catalogue/taxonomy/publish", (Delegate)PublishTaxonomy);
        app.MapGet("/api/catalogue/benchmark", (Delegate)CatalogueBenchmark);
        app.MapGet("/api/catalogue/requests", (Delegate)CatalogueRequests);
        app.MapPost("/api/catalogue/requests/{requestId:guid}/open", (Delegate)OpenProfileRequest);
        app.MapGet("/api/catalogue/approvals", (Delegate)CatalogueApprovals);
        app.MapPost("/api/catalogue/submissions", (Delegate)SendDraft);
        app.MapGet("/api/catalogue/review", (Delegate)CatalogueReview);
        app.MapGet("/api/catalogue/overview", (Delegate)CatalogueOverview);
        app.MapGet("/api/catalogue/boards", (Delegate)CatalogueBoards);
        app.MapPost("/api/catalogue/profiles", (Delegate)CreateCatalogueProfile);
        app.MapPost("/api/catalogue/taxonomy/activate", (Delegate)ActivateTaxonomySkill);
        app.MapGet("/api/studio/skill-averages", (Delegate)StudioSkillAverages);
        app.MapGet("/api/studio/measures", (Delegate)StudioMeasures);
        app.MapGet("/api/catalogue/market", (Delegate)CatalogueMarket);
        app.MapPost("/api/market/draft", (Delegate)SaveMarket);
        app.MapPost("/api/market/publish", (Delegate)PublishMarket);
        app.MapGet("/api/activation/centre", (Delegate)ActivationCentre);
        app.MapPost("/api/activation/budget", (Delegate)ActivationBudget);
        app.MapPost("/api/waves/admit", (Delegate)AdmitWave);
        app.MapPost("/api/waves/open", (Delegate)OpenWave);
        app.MapPost("/api/waves/rolling", (Delegate)RollingIntake);
        app.MapGet("/api/catalogue/profile-activations", (Delegate)CatalogueProfileActivations);
        app.MapPost("/api/catalogue/profiles/{profileId:guid}/activate-for-assignment", (Delegate)ActivateProfileForAssignment);
        app.MapGet("/api/practice/profile-assignments", (Delegate)PracticeProfileAssignments);
        app.MapPost("/api/packs", (Delegate)SubmitPack);
        app.MapGet("/api/packs", (Delegate)ListPacks);
        app.MapPost("/api/packs/{packId:guid}/reviews", (Delegate)MarkReviewed);
        app.MapPost("/api/packs/{packId:guid}/decisions", (Delegate)DecideException);
        app.MapPost("/api/packs/{packId:guid}/seal", (Delegate)SealPack);
        app.MapGet("/api/practice/briefing", (Delegate)PracticeBriefing);
        app.MapGet("/api/practice/profile", (Delegate)PracticeProfile);
        app.MapGet("/api/practice/baseline", (Delegate)PracticeBaseline);
        app.MapGet("/api/practice/progression", (Delegate)PracticeProgression);
        app.MapGet("/api/practice/market", (Delegate)PracticeMarket);
        app.MapGet("/api/practice/requests", (Delegate)PracticeRequests);
        app.MapPost("/api/practice/requests", (Delegate)FilePracticeRequest);
        app.MapPost("/api/practice/requests/{requestId:guid}/accept", (Delegate)AcceptPracticeRequest);
        app.MapPost("/api/cohorts", (Delegate)CreateCohort);
        app.MapGet("/api/practice/readiness", (Delegate)PracticeReadiness);
        app.MapGet("/api/practice/lead/context", (Delegate)PracticeLeadContext);
        app.MapGet("/api/practice/lead/nav-counts", (Delegate)PracticeLeadNavCounts);
        app.MapGet("/api/practice/lead/home", (Delegate)PracticeLeadHome);
        app.MapGet("/api/practice/lead/approval-queue", (Delegate)PracticeLeadApprovalQueue);
        app.MapPost("/api/practice/lead/approval-queue/decide", (Delegate)PracticeLeadDecide);
        app.MapGet("/api/practice/lead/requests", (Delegate)PracticeLeadRequests);
        app.MapPost("/api/practice/lead/requests", (Delegate)PracticeLeadCreateRequest);
        app.MapPatch("/api/practice/lead/requests/{requestId:guid}", (Delegate)PracticeLeadUpdateRequest);
        app.MapGet("/api/practice/lead/roles", (Delegate)PracticeLeadRoles);
        app.MapGet("/api/practice/lead/people", (Delegate)PracticeLeadPeople);
        app.MapGet("/api/practice/lead/people/{employeeId}", (Delegate)PracticeLeadPerson);
        app.MapGet("/api/practice/lead/readiness", (Delegate)PracticeLeadReadiness);
        app.MapGet("/api/practice/lead/readiness/roles/{variantId:guid}", (Delegate)PracticeLeadReadinessRole);
        app.MapGet("/api/practice/lead/technology", (Delegate)PracticeLeadTechnology);
        app.MapGet("/api/practice/lead/role-families/{familyId:guid}", (Delegate)PracticeLeadFamily);
        app.MapGet("/api/admin/grants", (Delegate)AdminGrants);
        app.MapPost("/api/admin/grants", (Delegate)AdminGrant);
        app.MapPost("/api/admin/grants/revoke", (Delegate)AdminRevoke);
        app.MapGet("/api/admin/security", (Delegate)AdminSecurity);
        app.MapGet("/api/admin/models", (Delegate)AdminModels);
        app.MapGet("/api/admin/audit", (Delegate)AdminAudit);
        app.MapGet("/api/admin/malpractice", (Delegate)AdminCases);
        app.MapPost("/api/admin/malpractice", (Delegate)AdminCase);
        app.MapGet("/api/admin/integrations", (Delegate)AdminIntegrations);
        app.MapGet("/api/admin/exports", (Delegate)AdminExports);
        app.MapPost("/api/admin/exports/personal", (Delegate)AdminExport);
        app.MapGet("/api/admin/competencies", (Delegate)AdminCompetencies);
        app.MapGet("/api/admin/designations", (Delegate)AdminDesignations);
        app.MapGet("/api/admin/job-roles", (Delegate)AdminJobRoles);
        app.MapGet("/api/admin/people", (Delegate)AdminPeople);
        app.MapPost("/api/admin/competencies", (Delegate)AdminCreateCompetency);
        app.MapPatch("/api/admin/competencies/{competencyId:guid}", (Delegate)AdminUpdateCompetency);
        app.MapPost("/api/admin/people", (Delegate)AdminCreatePerson);
        app.MapPatch("/api/admin/people/{employeeId}", (Delegate)AdminUpdatePerson);
        app.MapPost("/api/admin/people/competencies", (Delegate)AdminAssignCompetency);
        app.MapPost("/api/admin/job-profiles", (Delegate)AdminCreateJobProfile);
        app.MapGet("/signin/oidc", (Delegate)Oidc);
        app.MapFallback(ServeClient);
        return app;
    }

    private static async Task ServeClient(HttpContext http, IWebHostEnvironment environment)
    {
        if (!HttpMethods.IsGet(http.Request.Method) && !HttpMethods.IsHead(http.Request.Method))
        {
            http.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var path = http.Request.Path.Value ?? "";
        if (path.StartsWith("/api", StringComparison.OrdinalIgnoreCase) || Path.HasExtension(path))
        {
            http.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var root = environment.WebRootPath;
        var index = string.IsNullOrEmpty(root) ? "" : Path.Combine(root, "index.html");
        if (index.Length == 0 || !File.Exists(index))
        {
            http.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            http.Response.ContentType = "text/plain; charset=utf-8";
            await http.Response.WriteAsync("The web client has not been built.").ConfigureAwait(false);
            return;
        }

        http.Response.ContentType = "text/html; charset=utf-8";
        http.Response.Headers.CacheControl = "no-cache";
        await http.Response.SendFileAsync(index, http.RequestAborted).ConfigureAwait(false);
    }

    private static IResult Oidc(HttpContext http)
    {
        var identity = http.RequestServices.GetRequiredService<IIdentityProvider>();
        if (identity.IsLocalDevelopment || http.User.Identity?.IsAuthenticated == true)
            return Results.Redirect(http.User.Identity?.IsAuthenticated == true ? "/" : "/signin");

        return Results.Challenge(
            new AuthenticationProperties { RedirectUri = "/" },
            [OpenIdConnectDefaults.AuthenticationScheme]);
    }

    private static async Task<IResult> SignIn(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });

        var identity = http.RequestServices.GetRequiredService<IIdentityProvider>();
        if (!identity.IsLocalDevelopment)
            return Results.BadRequest(new { error = "Sign in with the organisation identity provider." });

        SignInRequest? body;
        try
        {
            body = await http.Request.ReadFromJsonAsync<SignInRequest>(http.RequestAborted).ConfigureAwait(false);
        }
        catch (JsonException)
        {
            return Results.BadRequest(new { error = WrongSignIn });
        }

        const string expectedPassword = "password";
        var email = (body?.Email ?? body?.SubjectId ?? "").Trim().ToLowerInvariant();
        if (SignInLocked(email))
            return Results.Json(new { error = "Too many wrong attempts. Wait a minute and try again." }, statusCode: StatusCodes.Status429TooManyRequests);

        WorkforceSignInPerson? person = null;
        if (email.Length > 0)
        {
            var store = http.RequestServices.GetRequiredService<WorkforceSignInStore>();
            person = await store.FindActiveByEmailAsync(email, http.RequestAborted).ConfigureAwait(false);
        }

        DevelopmentIdentity? devFallback = null;
        if (person is null && identity.IsLocalDevelopment)
        {
            var environment = http.RequestServices.GetRequiredService<IWebHostEnvironment>();
            if (string.Equals(environment.EnvironmentName, "Test", StringComparison.OrdinalIgnoreCase))
                devFallback = identity.FindDevelopmentIdentity(email);
        }

        if (!string.Equals(body?.Password ?? "", expectedPassword, StringComparison.Ordinal)
            || (person is null && devFallback is null))
        {
            NoteFailedSignIn(email);
            await Task.Delay(400, http.RequestAborted).ConfigureAwait(false);
            return Results.BadRequest(new { error = WrongSignIn });
        }

        FailedSignIns.TryRemove(email, out _);

        var subjectId = person?.EmployeeId ?? devFallback!.SubjectId;
        var displayName = person?.DisplayName ?? devFallback!.DisplayName;
        var legalEntity = person?.LegalEntityId ?? devFallback!.LegalEntityId;
        var claims = new List<Claim>
        {
            new("sub", subjectId),
            new("employee_id", subjectId),
            new("legal_entity", legalEntity),
            new("display_name", displayName),
            new(ClaimTypes.Name, displayName)
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal).ConfigureAwait(false);
        return Results.NoContent();
    }

    private static async Task<IResult> SignOut(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });

        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme).ConfigureAwait(false);
        return Results.NoContent();
    }

    private static async Task<IResult> Choose(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        if (http.User.Identity?.IsAuthenticated != true)
            return Results.Unauthorized();

        WorkspaceRequest? body;
        try
        {
            body = await http.Request.ReadFromJsonAsync<WorkspaceRequest>(http.RequestAborted).ConfigureAwait(false);
        }
        catch (JsonException)
        {
            return Results.BadRequest(new { error = "That workspace is not held." });
        }

        var workspace = body?.Workspace?.Trim() ?? "";
        var lookup = await Lookup(http).ConfigureAwait(false);
        if (lookup.Status != WorkspaceLookupStatus.Ok || !lookup.Workspaces.Contains(workspace, StringComparer.Ordinal))
            return Results.BadRequest(new { error = "That workspace is not held." });

        await RememberWorkspace(http, workspace).ConfigureAwait(false);
        return Results.NoContent();
    }

    private static async Task<IResult> Team(HttpContext http)
    {
        http.Response.Headers.CacheControl = "no-store";
        if (http.User.Identity?.IsAuthenticated != true)
            return Results.Unauthorized();

        var active = http.User.FindFirst("active_workspace")?.Value;
        if (!string.Equals(active, "people_manager", StringComparison.Ordinal))
            return Results.Json(new { error = "Direct reports are read from the people manager workspace." }, statusCode: StatusCodes.Status403Forbidden);

        var assertion = Assertion(http.User);
        if (assertion is null)
            return Results.Unauthorized();

        var bearer = await Bearer(http, assertion).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(bearer))
            return Results.Unauthorized();

        var api = http.RequestServices.GetRequiredService<CoreApiClient>();
        var team = await api.GetTeamAsync(bearer, Correlation(http) ?? "", http.RequestAborted).ConfigureAwait(false);
        return team.Status switch
        {
            TeamLookupStatus.Ok => Results.Ok(new { people = team.People }),
            TeamLookupStatus.Unauthenticated => Results.Unauthorized(),
            TeamLookupStatus.Unavailable => Results.Json(new { error = "The team list could not be loaded." }, statusCode: StatusCodes.Status503ServiceUnavailable),
            _ => Results.Json(new { error = "Direct reports are read from the people manager workspace." }, statusCode: StatusCodes.Status403Forbidden)
        };
    }

    private static Task<IResult> Standards(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "standards", null);

    private static Task<IResult> JobRolesList(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "catalogue/roles" + http.Request.QueryString, null);

    private static Task<IResult> JobRolesGet(HttpContext http, Guid id) =>
        Proxy(http, HttpMethod.Get, "catalogue/roles/" + id, null);

    private static async Task<IResult> JobRolesCreate(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, "catalogue/roles", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> JobRolesUpdate(HttpContext http, Guid id)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Put, "catalogue/roles/" + id, await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> JobRolesSubmit(HttpContext http, Guid id)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, "catalogue/roles/" + id + "/submit", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> JobRolesDecide(HttpContext http, Guid id)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, "catalogue/variants/" + id + "/approve", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> JobRolesActivate(HttpContext http, Guid id)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, "catalogue/variants/" + id + "/activate", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> JobRolesAssign(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, "catalogue/role-assignments", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static Task<IResult> JobRolesReadiness(HttpContext http, string employeeId) =>
        Proxy(http, HttpMethod.Get, "catalogue/people/" + Uri.EscapeDataString(employeeId) + "/readiness" + http.Request.QueryString, null);

    private static Task<IResult> JobRolesSummary(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "catalogue/roles/summary" + http.Request.QueryString, null);

    private static async Task<IResult> JobRolesSubmitVersions(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, "catalogue/variant-versions/submit", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static Task<IResult> JobRolesHome(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "catalogue/home", null);

    private static Task<IResult> JobRolesActivationQueue(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "catalogue/activation-queue", null);

    private static Task<IResult> JobRolesActivationCentre(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "catalogue/activation-centre", null);

    private static Task<IResult> JobRolesActivationAudience(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "catalogue/activation-audience", null);

    private static Task<IResult> JobRolesActivationChecks(HttpContext http, Guid id) =>
        Proxy(http, HttpMethod.Get, "catalogue/variant-versions/" + id + "/activation-checks", null);

    private static async Task<IResult> JobRolesAcknowledgeApprovalNotes(HttpContext http, Guid id)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, "catalogue/variant-versions/" + id + "/approval-notes/acknowledge", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> JobRolesCommitActivations(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, "catalogue/activations", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> JobRolesRescheduleActivation(HttpContext http, Guid id)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Patch, "catalogue/activations/" + id, await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> JobRolesCancelActivation(HttpContext http, Guid id)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Delete, "catalogue/activations/" + id, await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> JobRolesRetireVersion(HttpContext http, Guid id)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, "catalogue/variant-versions/" + id + "/retire", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> JobRolesActivateVersions(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, "catalogue/variant-versions/activate", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> JobRolesActivateVersion(HttpContext http, Guid id)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, "catalogue/variant-versions/" + id + "/activate", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> JobRolesCancelSchedule(HttpContext http, Guid id)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, "catalogue/variant-versions/" + id + "/cancel-schedule", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> JobRolesSetReadinessWindow(HttpContext http, Guid id)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Patch, "catalogue/variants/" + id + "/readiness-window", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> JobRolesRevise(HttpContext http, Guid id)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, "catalogue/variants/" + id + "/revise", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> JobRolesStartCycle(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, "catalogue/benchmark-cycles", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static Task<IResult> JobRolesListCycles(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "catalogue/benchmark-cycles", null);

    private static Task<IResult> JobRolesGetCycle(HttpContext http, Guid id) =>
        Proxy(http, HttpMethod.Get, "catalogue/benchmark-cycles/" + id, null);

    private static Task<IResult> JobRolesGetVariantVersion(HttpContext http, Guid id) =>
        Proxy(http, HttpMethod.Get, "catalogue/variant-versions/" + id, null);

    private static Task<IResult> JobRolesStatusHistory(HttpContext http, Guid id) =>
        Proxy(http, HttpMethod.Get, "catalogue/variants/" + id + "/status-history", null);

    private static Task<IResult> JobRolesOpenComments(HttpContext http, Guid id) =>
        Proxy(http, HttpMethod.Get, "catalogue/variant-versions/" + id + "/comments", null);

    private static async Task<IResult> JobRolesAcceptComment(HttpContext http, Guid id)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, "catalogue/review-comments/" + id + "/accept", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> JobRolesResolveComment(HttpContext http, Guid id)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, "catalogue/review-comments/" + id + "/resolve", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static Task<IResult> SkillLanguageRead(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "catalogue/skill-language", null);

    private static async Task<IResult> SkillLanguageCreateArea(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "catalogue/skill-language/areas", body).ConfigureAwait(false);
    }

    private static async Task<IResult> SkillLanguageCreateGroup(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "catalogue/skill-language/groups", body).ConfigureAwait(false);
    }

    private static async Task<IResult> SkillLanguageCreateSkill(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "catalogue/skill-language/skills", body).ConfigureAwait(false);
    }

    private static async Task<IResult> SkillLanguageImport(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "catalogue/skill-language/import", body).ConfigureAwait(false);
    }

    private static Task<IResult> CatalogueTaxonomy(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "catalogue/taxonomy", null);

    private static async Task<IResult> SaveTaxonomy(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "commands/taxonomy/draft", body).ConfigureAwait(false);
    }

    private static async Task<IResult> PublishTaxonomy(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "commands/taxonomy/publish", body).ConfigureAwait(false);
    }

    private static Task<IResult> CatalogueBenchmark(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "catalogue/benchmark" + http.Request.QueryString.Value, null);

    private static Task<IResult> CatalogueRequests(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "catalogue/requests", null);

    private static async Task<IResult> OpenProfileRequest(HttpContext http, Guid requestId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, $"catalogue/requests/{requestId}/open", body).ConfigureAwait(false);
    }

    private static Task<IResult> CatalogueApprovals(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "catalogue/approvals", null);

    private static async Task<IResult> SendDraft(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "catalogue/submissions", body).ConfigureAwait(false);
    }

    private static Task<IResult> CatalogueReview(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "catalogue/review", null);

    private static Task<IResult> CatalogueOverview(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "catalogue/overview", null);

    private static Task<IResult> CatalogueBoards(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "catalogue/boards", null);

    private static async Task<IResult> CreateCatalogueProfile(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "catalogue/profiles", body).ConfigureAwait(false);
    }

    private static async Task<IResult> ActivateTaxonomySkill(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "catalogue/taxonomy/activate", body).ConfigureAwait(false);
    }

    private static Task<IResult> StudioSkillAverages(HttpContext http) =>
        StudioCore(http, HttpMethod.Get, "studio/skill-averages", null);

    private static Task<IResult> StudioMeasures(HttpContext http) =>
        Studio(http, HttpMethod.Get, "studio/measures", null);

    private static async Task<IResult> SaveBenchmark(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "commands/benchmarks/draft", body).ConfigureAwait(false);
    }

    private static Task<IResult> Assessment(HttpContext http) =>
        EmployeeProxy(http, HttpMethod.Get, "assessment", null);

    private static async Task<IResult> StartSitting(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        var body = await ReadBody(http).ConfigureAwait(false);
        var reply = await Core(http, HttpMethod.Post, "commands/sittings/authorize", body).ConfigureAwait(false);
        if (reply.Status != StatusCodes.Status200OK)
            return Results.Text(reply.Body, "application/json", statusCode: reply.Status);

        string? token;
        try
        {
            using var authorized = JsonDocument.Parse(reply.Body);
            token = authorized.RootElement.GetProperty("token").GetString();
        }
        catch (JsonException)
        {
            return Results.Problem(title: "Sitting refused", detail: "The sitting could not be opened.", statusCode: StatusCodes.Status502BadGateway);
        }

        var opened = await Learning(http, HttpMethod.Post, "sittings", token, null).ConfigureAwait(false);
        if (opened.Status != StatusCodes.Status200OK)
            return Results.Text(opened.Body, "application/json", statusCode: opened.Status);

        try
        {
            var node = System.Text.Json.Nodes.JsonNode.Parse(opened.Body)?.AsObject()
                ?? throw new JsonException();
            node["token"] = token;
            return Results.Text(node.ToJsonString(), "application/json");
        }
        catch (JsonException)
        {
            return Results.Problem(title: "Sitting refused", detail: "The sitting could not be opened.", statusCode: StatusCodes.Status502BadGateway);
        }
    }

    private static Task<IResult> StudioBank(HttpContext http) =>
        Studio(http, HttpMethod.Get, "studio/bank", null);

    private static async Task<IResult> StudioItem(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Studio(http, HttpMethod.Post, "studio/items", body).ConfigureAwait(false);
    }

    private static Task<IResult> StudioMarks(HttpContext http) =>
        Studio(http, HttpMethod.Get, "studio/marks", null);

    private static Task<IResult> StudioPanel(HttpContext http) =>
        Studio(http, HttpMethod.Get, "studio/panel", null);

    private static async Task<IResult> StudioExpert(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Studio(http, HttpMethod.Post, "studio/panel", body).ConfigureAwait(false);
    }

    private static Task<IResult> StudioDeclared(HttpContext http) =>
        StudioCore(http, HttpMethod.Get, "studio/declared", null);

    private static async Task<IResult> StudioDeclare(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await StudioCore(http, HttpMethod.Post, "studio/declarations", body).ConfigureAwait(false);
    }

    private static Task<IResult> StudioRolling(HttpContext http) =>
        StudioCore(http, HttpMethod.Get, "studio/rolling", null);

    private static Task<IResult> StudioOverview(HttpContext http) =>
        StudioCore(http, HttpMethod.Get, "studio/overview", null);

    private static async Task<IResult> StudioSnapshots(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Studio(http, HttpMethod.Post, "studio/snapshots", "{}").ConfigureAwait(false);
    }

    private static Task<IResult> StudioOperations(HttpContext http) =>
        Studio(http, HttpMethod.Get, "studio/operations", null);

    private static Task<IResult> StudioScorecard(HttpContext http) =>
        Studio(http, HttpMethod.Get, "studio/scorecard", null);

    private static async Task<IResult> StudioPilot(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Studio(http, HttpMethod.Post, "studio/pilot", body).ConfigureAwait(false);
    }

    private static Task<IResult> StudioPilotRead(HttpContext http)
    {
        var wave = http.Request.Query["wave"].ToString();
        return Studio(http, HttpMethod.Get, "studio/pilot?wave=" + Uri.EscapeDataString(wave), null);
    }

    private static async Task<IResult> StudioCore(HttpContext http, HttpMethod method, string path, string? json)
    {
        http.Response.Headers.CacheControl = "no-store";
        if (http.User.Identity?.IsAuthenticated != true)
            return Results.Unauthorized();
        if (!string.Equals(http.User.FindFirst("active_workspace")?.Value, "learning_and_development", StringComparison.Ordinal))
            return Results.Json(new { error = "Choose the learning and development workspace first." }, statusCode: StatusCodes.Status403Forbidden);
        var session = await Session(http).ConfigureAwait(false);
        if (session is null)
            return Results.Unauthorized();
        var api = http.RequestServices.GetRequiredService<CoreApiClient>();
        var reply = await api.SendAsync(method, path, "learning_and_development", session.Value.Bearer, Correlation(http) ?? "", json, http.RequestAborted).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(reply.Body))
            return Results.StatusCode(reply.Status);
        return Results.Text(reply.Body, "application/json", statusCode: reply.Status);
    }

    private static async Task<IResult> Studio(HttpContext http, HttpMethod method, string path, string? json)
    {
        http.Response.Headers.CacheControl = "no-store";
        if (http.User.Identity?.IsAuthenticated != true)
            return Results.Unauthorized();
        if (!string.Equals(http.User.FindFirst("active_workspace")?.Value, "learning_and_development", StringComparison.Ordinal))
            return Results.Json(new { error = "Choose the learning and development workspace first." }, statusCode: StatusCodes.Status403Forbidden);
        var session = await Session(http).ConfigureAwait(false);
        if (session is null)
            return Results.Unauthorized();
        return await LearningUser(http, method, path, session.Value.Bearer, "learning_and_development", json).ConfigureAwait(false);
    }

    private static async Task<IResult> AnswerSitting(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await ForwardSitting(http, "responses").ConfigureAwait(false);
    }

    private static async Task<IResult> OpenSittingPanel(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var body = await ReadBody(http).ConfigureAwait(false) ?? "{}";
        string token;
        Guid sittingId;
        string panelId;
        try
        {
            using var document = JsonDocument.Parse(body);
            token = document.RootElement.GetProperty("token").GetString() ?? "";
            sittingId = document.RootElement.GetProperty("sittingId").GetGuid();
            panelId = document.RootElement.GetProperty("panelId").GetString() ?? "";
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or FormatException or InvalidOperationException)
        {
            return Results.BadRequest(new { error = "That panel could not be opened." });
        }

        var reply = await Learning(http, HttpMethod.Post, $"sittings/{sittingId}/panels/{Uri.EscapeDataString(panelId)}", token, null).ConfigureAwait(false);
        return Results.Text(reply.Body, "application/json", statusCode: reply.Status);
    }

    // Follow-up pilot: the answer to a choice-only follow-up, passed to the learning service.
    private static async Task<IResult> AnswerSittingFollowUp(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var body = await ReadBody(http).ConfigureAwait(false) ?? "{}";
        string token;
        Guid sittingId;
        Guid stepId;
        Guid optionId;
        try
        {
            using var document = JsonDocument.Parse(body);
            token = document.RootElement.GetProperty("token").GetString() ?? "";
            sittingId = document.RootElement.GetProperty("sittingId").GetGuid();
            stepId = document.RootElement.GetProperty("stepId").GetGuid();
            optionId = document.RootElement.GetProperty("optionId").GetGuid();
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or FormatException or InvalidOperationException)
        {
            return Results.BadRequest(new { error = "That answer could not be read." });
        }

        var reply = await Learning(http, HttpMethod.Post, $"sittings/{sittingId}/followups/{stepId}", token, JsonSerializer.Serialize(new { optionId })).ConfigureAwait(false);
        return Results.Text(reply.Body, "application/json", statusCode: reply.Status);
    }

    private static Task<IResult> StudioTables(HttpContext http) =>
        Studio(http, HttpMethod.Get, "studio/tables", null);

    private static async Task<IResult> StudioTableEdit(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Studio(http, HttpMethod.Post, "studio/tables", body).ConfigureAwait(false);
    }

    private static Task<IResult> StudioFamilies(HttpContext http) =>
        Studio(http, HttpMethod.Get, "studio/families", null);

    private static async Task<IResult> StudioFamilyPreview(HttpContext http, string familyId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Studio(http, HttpMethod.Post, $"studio/families/{Uri.EscapeDataString(familyId)}/preview", "{}").ConfigureAwait(false);
    }

    private static async Task<IResult> StudioFamilyRetire(HttpContext http, string familyId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Studio(http, HttpMethod.Post, $"studio/families/{Uri.EscapeDataString(familyId)}/retire", "{}").ConfigureAwait(false);
    }

    private static Task<IResult> StudioFamilyStatistics(HttpContext http) =>
        Studio(http, HttpMethod.Get, "studio/family-statistics", null);

    private static async Task<IResult> StudioFamilySnapshot(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Studio(http, HttpMethod.Post, "studio/family-statistics", "{}").ConfigureAwait(false);
    }

    private static Task<IResult> StudioValidator(HttpContext http, Guid sittingId) =>
        Studio(http, HttpMethod.Get, $"studio/validator/{sittingId}", null);

    /// <summary>ADR-018: a content bundle goes straight through to the learning service, which checks its signature and every hash.</summary>
    private static async Task<IResult> StudioContent(HttpContext http)
    {
        http.Response.Headers.CacheControl = "no-store";
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        if (http.User.Identity?.IsAuthenticated != true)
            return Results.Unauthorized();
        if (!string.Equals(http.User.FindFirst("active_workspace")?.Value, "learning_and_development", StringComparison.Ordinal))
            return Results.Json(new { error = "Choose the learning and development workspace first." }, statusCode: StatusCodes.Status403Forbidden);
        var session = await Session(http).ConfigureAwait(false);
        if (session is null)
            return Results.Unauthorized();
        var limit = http.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
        if (limit is { IsReadOnly: false })
            limit.MaxRequestBodySize = 512L * 1024 * 1024;
        var map = http.Request.Query["map"].ToString();
        var learning = http.RequestServices.GetRequiredService<LearningApiClient>();
        var reply = await learning.UploadAsync(
            "studio/content" + (map.Length > 0 ? "?map=" + Uri.EscapeDataString(map) : ""),
            http.Request.Body,
            "application/zip",
            session.Value.Bearer,
            "learning_and_development",
            Correlation(http),
            http.RequestAborted).ConfigureAwait(false);
        return Results.Text(reply.Body, "application/json", statusCode: reply.Status);
    }

    private static async Task<IResult> SealSitting(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        return await ForwardSitting(http, "seal").ConfigureAwait(false);
    }

    private static async Task<IResult> Home(HttpContext http)
    {
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(http);
        if (other is not null)
            return other;

        var skills = await Core(http, HttpMethod.Get, "employee/skills", null).ConfigureAwait(false);
        if (skills.Status != StatusCodes.Status200OK)
            return Results.Text(skills.Body, "application/json", statusCode: skills.Status);
        var session = await Session(http).ConfigureAwait(false);
        var learning = http.RequestServices.GetRequiredService<LearningApiClient>();
        var activity = await learning.SendAsync(
            HttpMethod.Get,
            "employee/activity",
            null,
            session!.Value.Bearer,
            "employee",
            Correlation(http),
            null,
            http.RequestAborted).ConfigureAwait(false);
        if (activity.Status != StatusCodes.Status200OK)
            return Results.Text(activity.Body, "application/json", statusCode: activity.Status);

        using var skillDocument = JsonDocument.Parse(skills.Body);
        using var activityDocument = JsonDocument.Parse(activity.Body);
        var atTarget = 0;
        var belowTarget = 0;
        foreach (var skill in skillDocument.RootElement.GetProperty("skills").EnumerateArray())
        {
            var measured = skill.GetProperty("currentRank").GetInt32() > 0
                && skill.GetProperty("currentName").GetString() is { Length: > 0 };
            if (!measured)
                continue;
            if (skill.GetProperty("currentRank").GetInt32() >= skill.GetProperty("targetRank").GetInt32())
                atTarget++;
            else
                belowTarget++;
        }

        return Results.Ok(new
        {
            atTarget,
            belowTarget,
            openSteps = activityDocument.RootElement.GetProperty("openSteps").GetInt32(),
            sittingOpen = activityDocument.RootElement.GetProperty("sittingOpen").GetBoolean()
        });
    }

    private static async Task<IResult> Assistant(HttpContext http)
    {
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var session = await Session(http).ConfigureAwait(false);
        return await LearningUser(http, HttpMethod.Get, "assistant/conversation", session!.Value.Bearer, "employee", null).ConfigureAwait(false);
    }

    private static async Task<IResult> AskAssistant(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var session = await Session(http).ConfigureAwait(false);
        var body = await ReadBody(http).ConfigureAwait(false);
        return await LearningUser(http, HttpMethod.Post, "assistant/messages", session!.Value.Bearer, "employee", body).ConfigureAwait(false);
    }

    private static async Task<IResult> Skills(HttpContext http)
    {
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(http);
        if (other is not null)
            return other;
        return await EmployeeProxy(http, HttpMethod.Get, "employee/skills", null).ConfigureAwait(false);
    }

    private static Task<IResult> MySkills(HttpContext http) =>
        EmployeeProxy(http, HttpMethod.Get, "assessment/my-skills" + http.Request.QueryString.Value, null);

    private static Task<IResult> MySkillHistory(HttpContext http, string skillCode) =>
        EmployeeProxy(http, HttpMethod.Get, "assessment/skills/" + Uri.EscapeDataString(skillCode) + "/history", null);

    private static async Task<IResult> StartAssessmentSession(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await EmployeeProxy(http, HttpMethod.Post, "assessment/sessions" + http.Request.QueryString.Value, body).ConfigureAwait(false);
    }

    private static Task<IResult> AssessmentIntro(HttpContext http, string skillCode) =>
        EmployeeProxy(http, HttpMethod.Get, "assessment/skills/" + Uri.EscapeDataString(skillCode) + "/intro" + http.Request.QueryString.Value, null);

    private static async Task<IResult> StartAssessmentRetake(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await EmployeeProxy(http, HttpMethod.Post, "assessment/retakes" + http.Request.QueryString.Value, body).ConfigureAwait(false);
    }

    private static Task<IResult> SessionResult(HttpContext http, long sessionId) =>
        EmployeeProxy(http, HttpMethod.Get, $"assessment/sessions/{sessionId}/result", null);

    private static Task<IResult> LevelTestScreen(HttpContext http, long sessionId) =>
        EmployeeProxy(http, HttpMethod.Get, $"assessment/sessions/{sessionId}/level-test", null);

    private static async Task<IResult> DrawLevelTest(HttpContext http, long sessionId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await EmployeeProxy(http, HttpMethod.Post, $"assessment/sessions/{sessionId}/level-tests" + http.Request.QueryString.Value, body).ConfigureAwait(false);
    }

    private static async Task<IResult> SubmitLevelTest(HttpContext http, long sessionId, long attemptId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await EmployeeProxy(http, HttpMethod.Post, $"assessment/sessions/{sessionId}/level-tests/{attemptId}/submit", body).ConfigureAwait(false);
    }

    private static async Task<IResult> SaveLevelTestAnswer(HttpContext http, long sessionId, long exposureId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await EmployeeProxy(http, HttpMethod.Patch, $"assessment/sessions/{sessionId}/exposures/{exposureId}/answer", body).ConfigureAwait(false);
    }

    private static async Task<IResult> AbandonLevelTestSession(HttpContext http, long sessionId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await EmployeeProxy(http, HttpMethod.Post, $"assessment/sessions/{sessionId}/abandon", null).ConfigureAwait(false);
    }

    private static Task<IResult> LearningPathMe(HttpContext http) =>
        EmployeeProxy(http, HttpMethod.Get, "learning-path/me", null);

    private static async Task<IResult> LearningPathWeeklyPlan(HttpContext http, Guid pathId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await EmployeeProxy(http, HttpMethod.Put, $"learning-path/{pathId}/weekly-plan", body).ConfigureAwait(false);
    }

    private static Task<IResult> LearningPathStepDetail(HttpContext http, Guid stepId) =>
        EmployeeProxy(http, HttpMethod.Get, $"learning-path/steps/{stepId}", null);

    private static Task<IResult> LearningPathLessonScreen(HttpContext http, Guid stepId) =>
        EmployeeProxy(http, HttpMethod.Get, $"learning-path/steps/{stepId}/lesson", null);

    private static async Task<IResult> LearningPathLessonProgress(HttpContext http, Guid stepId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await EmployeeProxy(http, HttpMethod.Post, $"learning-path/steps/{stepId}/progress", body).ConfigureAwait(false);
    }

    private static async Task<IResult> LearningPathPracticeComplete(HttpContext http, Guid stepId, Guid practiceItemId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await EmployeeProxy(http, HttpMethod.Post, $"learning-path/steps/{stepId}/practice/{practiceItemId}/complete", null).ConfigureAwait(false);
    }

    private static Task<IResult> LearningPathLessonPractice(HttpContext http, Guid lessonId) =>
        EmployeeProxy(http, HttpMethod.Get, $"learning-path/lessons/{lessonId}/practice", null);

    private static async Task<IResult> LearningPathStepDone(HttpContext http, Guid stepId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await EmployeeProxy(http, HttpMethod.Post, $"learning-path/steps/{stepId}/done", null).ConfigureAwait(false);
    }

    private static async Task<IResult> LearningPathStepRetake(HttpContext http, Guid stepId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await EmployeeProxy(http, HttpMethod.Post, $"learning-path/steps/{stepId}/retake", null).ConfigureAwait(false);
    }

    private static Task<IResult> LearningPathLessonExtra(HttpContext http, Guid stepId, string sectionId, string extraType) =>
        EmployeeProxy(http, HttpMethod.Get, $"learning-path/steps/{stepId}/sections/{Uri.EscapeDataString(sectionId)}/extras/{Uri.EscapeDataString(extraType)}", null);

    private static async Task<IResult> LearningPathLessonQuestion(HttpContext http, Guid stepId, string sectionId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await EmployeeProxy(http, HttpMethod.Post, $"learning-path/steps/{stepId}/sections/{Uri.EscapeDataString(sectionId)}/questions", body).ConfigureAwait(false);
    }

    private static Task<IResult> LearningPathWhereNext(HttpContext http, Guid stepId) =>
        EmployeeProxy(http, HttpMethod.Get, $"learning-path/steps/{stepId}/where-next", null);

    private static Task<IResult> LearningPathPreferences(HttpContext http) =>
        EmployeeProxy(http, HttpMethod.Get, "learning-path/preferences", null);

    private static async Task<IResult> LearningPathDismissReferenceNote(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await EmployeeProxy(http, HttpMethod.Put, "learning-path/preferences/lesson-reference-note", body).ConfigureAwait(false);
    }

    private static Task<IResult> SkillCatalog(HttpContext http) =>
        EmployeeProxy(http, HttpMethod.Get, "employee/skill-catalog", null);

    private static async Task<IResult> SaveDeclaredSkill(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await EmployeeProxy(http, HttpMethod.Post, "employee/declared-skills", body).ConfigureAwait(false);
    }

    private static async Task<IResult> RemoveDeclaredSkill(HttpContext http, string skillCode)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await EmployeeProxy(http, HttpMethod.Delete, "employee/declared-skills/" + Uri.EscapeDataString(skillCode), null).ConfigureAwait(false);
    }

    private static async Task<IResult> LatestResult(HttpContext http)
    {
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var session = await Session(http).ConfigureAwait(false);
        return await LearningUser(http, HttpMethod.Get, "employee/result", session!.Value.Bearer, "employee", null).ConfigureAwait(false);
    }

    private static async Task<IResult> Documents(HttpContext http)
    {
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(http);
        if (other is not null)
            return other;
        var session = await Session(http).ConfigureAwait(false);
        return await LearningUser(http, HttpMethod.Get, "documents", session!.Value.Bearer, "employee", null).ConfigureAwait(false);
    }

    private static async Task DocumentFile(HttpContext http, Guid evidenceId)
    {
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
        {
            await refused.ExecuteAsync(http).ConfigureAwait(false);
            return;
        }

        var other = OtherPerson(http);
        if (other is not null)
        {
            await other.ExecuteAsync(http).ConfigureAwait(false);
            return;
        }

        var session = await Session(http).ConfigureAwait(false);
        var learning = http.RequestServices.GetRequiredService<LearningApiClient>();
        await learning.CopyAsync(
            http,
            HttpMethod.Get,
            "documents/" + evidenceId,
            session!.Value.Bearer,
            "employee",
            Correlation(http),
            http.RequestAborted).ConfigureAwait(false);
    }

    private static IResult? OtherPerson(HttpContext http)
    {
        var requested = http.Request.Query["subject"].ToString();
        var subject = http.User.FindFirst("sub")?.Value ?? "";
        if (string.IsNullOrWhiteSpace(requested) || string.Equals(requested, subject, StringComparison.Ordinal))
            return null;
        return Results.Json(
            new { error = "Another person's record is not available in this workspace." },
            statusCode: StatusCodes.Status403Forbidden);
    }

    private static async Task<IResult> OpenPath(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var session = await Session(http).ConfigureAwait(false);
        return await LearningUser(http, HttpMethod.Post, "paths", session!.Value.Bearer, "employee", "{}").ConfigureAwait(false);
    }

    private static async Task<IResult> ReadPath(HttpContext http)
    {
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var session = await Session(http).ConfigureAwait(false);
        return await LearningUser(http, HttpMethod.Get, "paths/current", session!.Value.Bearer, "employee", null).ConfigureAwait(false);
    }

    private static async Task<IResult> Tasks(HttpContext http)
    {
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(http);
        if (other is not null)
            return other;
        var session = await Session(http).ConfigureAwait(false);
        return await LearningUser(http, HttpMethod.Get, "tasks", session!.Value.Bearer, "employee", null).ConfigureAwait(false);
    }

    private static async Task<IResult> ReadTask(HttpContext http, Guid stepId)
    {
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(http);
        if (other is not null)
            return other;
        var session = await Session(http).ConfigureAwait(false);
        return await LearningUser(http, HttpMethod.Get, "tasks/" + stepId, session!.Value.Bearer, "employee", null).ConfigureAwait(false);
    }

    private static async Task<IResult> CloseTask(HttpContext http, Guid stepId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var other = OtherPerson(http);
        if (other is not null)
            return other;
        var session = await Session(http).ConfigureAwait(false);
        var body = await ReadBody(http).ConfigureAwait(false);
        return await LearningUser(http, HttpMethod.Post, "tasks/" + stepId + "/close", session!.Value.Bearer, "employee", body).ConfigureAwait(false);
    }

    private static async Task<IResult> AddEvidence(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var session = await Session(http).ConfigureAwait(false);
        var body = await ReadBody(http).ConfigureAwait(false);
        return await LearningUser(http, HttpMethod.Post, "paths/evidence", session!.Value.Bearer, "employee", body).ConfigureAwait(false);
    }

    private static Task<IResult> ManagerOverview(HttpContext http) => ManagerRead(http, "manager/overview");

    private static Task<IResult> ManagerTeamList(HttpContext http) => ManagerRead(http, "manager/team" + http.Request.QueryString.Value);

    private static Task<IResult> ManagerPerson(HttpContext http, string employeeId) =>
        ManagerRead(http, "manager/team/" + Uri.EscapeDataString(employeeId));

    private static Task<IResult> ManagerPreview(HttpContext http, string employeeId) =>
        ManagerRead(http, "manager/team/" + Uri.EscapeDataString(employeeId) + "/preview" + http.Request.QueryString.Value);

    private static Task<IResult> ManagerRoles(HttpContext http) => ManagerRead(http, "manager/roles");

    private static Task<IResult> ManagerRole(HttpContext http, Guid variantId) =>
        ManagerRead(http, "manager/roles/" + variantId);

    private static Task<IResult> ManagerRoleChange(HttpContext http, Guid variantId) =>
        ManagerRead(http, "manager/roles/" + variantId + "/change");

    private static Task<IResult> ManagerGaps(HttpContext http) => ManagerRead(http, "manager/skill-gaps" + http.Request.QueryString.Value);

    private static Task<IResult> ManagerNotices(HttpContext http) => ManagerRead(http, "manager/notifications");

    private static Task<IResult> ManagerAssign(HttpContext http, string employeeId) =>
        ManagerPostPath(http, "manager/team/" + Uri.EscapeDataString(employeeId) + "/assign");

    private static Task<IResult> ManagerPreselect(HttpContext http, string employeeId) =>
        ManagerPostPath(http, "manager/team/" + Uri.EscapeDataString(employeeId) + "/preselect");

    private static Task<IResult> ManagerChangeAssignment(HttpContext http, string employeeId) =>
        ManagerPostPath(http, "manager/team/" + Uri.EscapeDataString(employeeId) + "/change");

    private static Task<IResult> ManagerRemove(HttpContext http, string employeeId) =>
        ManagerPostPath(http, "manager/team/" + Uri.EscapeDataString(employeeId) + "/remove");

    private static Task<IResult> ManagerRoleMappingReportees(HttpContext http) =>
        ManagerRead(http, "manager/role-mapping/reportees");

    private static Task<IResult> ManagerRoleMappingNudge(HttpContext http, string employeeId) =>
        ManagerPostPath(http, "manager/role-mapping/team/" + Uri.EscapeDataString(employeeId) + "/nudge");

    private static Task<IResult> ManagerRoleMappingAssign(HttpContext http, string employeeId) =>
        ManagerPostPath(http, "manager/role-mapping/team/" + Uri.EscapeDataString(employeeId) + "/assign");

    private static Task<IResult> ManagerConfirmSkill(HttpContext http, string employeeId, Guid skillId) =>
        ManagerPostPath(http, "manager/team/" + Uri.EscapeDataString(employeeId) + "/skills/" + skillId + "/confirm");

    private static Task<IResult> ManagerAdjustSkill(HttpContext http, string employeeId, Guid skillId) =>
        ManagerPostPath(http, "manager/team/" + Uri.EscapeDataString(employeeId) + "/skills/" + skillId + "/adjust");

    private static Task<IResult> ManagerFlag(HttpContext http) => ManagerPostPath(http, "manager/flags");

    private static Task<IResult> ManagerNoticeRead(HttpContext http, Guid noticeId) =>
        ManagerPostPath(http, "manager/notifications/" + noticeId + "/read");

    private static Task<IResult> ManagerSeen(HttpContext http, Guid variantId) =>
        ManagerPostPath(http, "manager/roles/" + variantId + "/seen");

    private static Task<IResult> TeamSnapshot(HttpContext http) => ManagerRead(http, "workforce/team/snapshot");

    private static Task<IResult> TeamReviews(HttpContext http) => ManagerRead(http, "workforce/team/reviews");

    private static Task<IResult> TeamSkills(HttpContext http) => ManagerRead(http, "workforce/team/skills");

    private static Task<IResult> TeamDeclaredSkills(HttpContext http, string employeeId) =>
        ManagerRead(http, $"workforce/team/{Uri.EscapeDataString(employeeId)}/declared-skills");

    private static Task<IResult> TeamSkillRequest(HttpContext http, string employeeId) =>
        ManagerPostPath(http, $"workforce/team/{Uri.EscapeDataString(employeeId)}/skill-requests");

    private static Task<IResult> WithdrawSkillRequest(HttpContext http, Guid requestId) =>
        ManagerPostPath(http, $"workforce/team/skill-requests/{requestId}/withdraw");

    private static Task<IResult> TeamJobProfiles(HttpContext http, string employeeId) =>
        ManagerRead(http, $"workforce/team/{Uri.EscapeDataString(employeeId)}/job-profiles");

    private static Task<IResult> TeamAssignProfile(HttpContext http, string employeeId) =>
        ManagerPostPath(http, $"workforce/team/{Uri.EscapeDataString(employeeId)}/job-profile");

    private static Task<IResult> DecideChangeRequest(HttpContext http, Guid requestId) =>
        ManagerPostPath(http, $"workforce/team/change-requests/{requestId}/decide");

    private static Task<IResult> TeamProfileActivations(HttpContext http) => ManagerRead(http, "workforce/team/profile-activations");

    private static Task<IResult> DismissProfileActivation(HttpContext http, Guid activationId) =>
        ManagerPostPath(http, $"workforce/team/profile-activations/{activationId}/dismiss");

    private static Task<IResult> TeamProfileGroups(HttpContext http) => ManagerRead(http, "workforce/team/profile-groups");

    private static Task<IResult> EmployeeSkillRequest(HttpContext http) =>
        EmployeeProxy(http, HttpMethod.Get, "employee/skill-request", null);

    private static async Task<IResult> CompleteSkillRequest(HttpContext http, Guid requestId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await EmployeeProxy(http, HttpMethod.Post, $"employee/skill-request/{requestId}/complete", body).ConfigureAwait(false);
    }

    private static Task<IResult> EmployeeProfileAssignment(HttpContext http) =>
        EmployeeProxy(http, HttpMethod.Get, "employee/profile-assignment", null);

    private static async Task<IResult> AcceptProfileAssignment(HttpContext http, Guid assignmentId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await EmployeeProxy(http, HttpMethod.Post, $"employee/profile-assignment/{assignmentId}/accept", body).ConfigureAwait(false);
    }

    private static async Task<IResult> RejectProfileAssignment(HttpContext http, Guid assignmentId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await EmployeeProxy(http, HttpMethod.Post, $"employee/profile-assignment/{assignmentId}/reject", body).ConfigureAwait(false);
    }

    private static async Task<IResult> EmployeeChangeRequest(HttpContext http, Guid assignmentId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await EmployeeProxy(http, HttpMethod.Post, $"employee/profile-assignment/{assignmentId}/change-request", body).ConfigureAwait(false);
    }

    private static Task<IResult> EmployeeRolePage(HttpContext http) =>
        EmployeeProxy(http, HttpMethod.Get, "employee/role", null);

    private static Task<IResult> EmployeeHomeScreen(HttpContext http) =>
        EmployeeProxy(http, HttpMethod.Get, "employee/home", null);

    private static Task<IResult> EmployeeHomeTimeline(HttpContext http) =>
        EmployeeProxy(http, HttpMethod.Get, "employee/home-timeline" + http.Request.QueryString.Value, null);

    private static Task<IResult> EmployeeRoleLearningPathList(HttpContext http) =>
        EmployeeProxy(http, HttpMethod.Get, "employee/learning-path" + http.Request.QueryString.Value, null);

    private static Task<IResult> EmployeeRoleMappingPending(HttpContext http) =>
        EmployeeProxy(http, HttpMethod.Get, "employee/role-mapping/pending", null);

    private static async Task<IResult> EmployeeRoleMappingApprove(HttpContext http, Guid assignmentId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await EmployeeProxy(http, HttpMethod.Post, $"employee/role-mapping/assignments/{assignmentId}/approve", null).ConfigureAwait(false);
    }

    private static async Task<IResult> EmployeeRoleMappingReject(HttpContext http, Guid assignmentId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await EmployeeProxy(http, HttpMethod.Post, $"employee/role-mapping/assignments/{assignmentId}/reject", body).ConfigureAwait(false);
    }

    private static Task<IResult> EmployeeRoleMappingNotifications(HttpContext http) =>
        EmployeeProxy(http, HttpMethod.Get, "employee/notifications", null);

    private static async Task<IResult> EmployeeRoleMappingNoticeRead(HttpContext http, Guid noticeId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await EmployeeProxy(http, HttpMethod.Post, $"employee/notifications/{noticeId}/read", null).ConfigureAwait(false);
    }

    private static async Task<IResult> OpenWave(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "commands/waves/open", body).ConfigureAwait(false);
    }

    private static Task<IResult> CatalogueProfileActivations(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "catalogue/profile-activations", null);

    private static async Task<IResult> ActivateProfileForAssignment(HttpContext http, Guid profileId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, $"catalogue/profiles/{profileId}/activate-for-assignment", body).ConfigureAwait(false);
    }

    private static Task<IResult> PracticeProfileAssignments(HttpContext http) =>
        Proxy(http, HttpMethod.Get, $"practice/profile-assignments{http.Request.QueryString}", null);

    private static Task<IResult> TeamCommitments(HttpContext http) => ManagerRead(http, "workforce/team/commitments");

    private static async Task<IResult> TeamEvidence(HttpContext http)
    {
        var refused = await ManagerContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var session = await Session(http).ConfigureAwait(false);
        return await LearningUser(http, HttpMethod.Get, "team/evidence", session!.Value.Bearer, "people_manager", null).ConfigureAwait(false);
    }

    private static Task<IResult> ConfirmProfile(HttpContext http) => ManagerPost(http, "workforce/team/profile-confirmations");

    private static Task<IResult> ReviewAssessment(HttpContext http) => ManagerPost(http, "workforce/team/assessment-reviews");

    private static Task<IResult> FileCorrection(HttpContext http) => ManagerPost(http, "workforce/team/corrections");

    private static Task<IResult> CreateCommitment(HttpContext http) => ManagerPost(http, "workforce/team/commitments");

    private static async Task<IResult> ManagerRead(HttpContext http, string path)
    {
        var refused = await ManagerContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var session = await Session(http).ConfigureAwait(false);
        var api = http.RequestServices.GetRequiredService<CoreApiClient>();
        var reply = await api.SendAsync(HttpMethod.Get, path, "people_manager", session!.Value.Bearer, Correlation(http) ?? "", null, http.RequestAborted).ConfigureAwait(false);
        return Results.Text(reply.Body, "application/json", statusCode: reply.Status);
    }

    private static Task<IResult> ManagerPost(HttpContext http, string path) => ManagerPostPath(http, path);

    private static async Task<IResult> ManagerPostPath(HttpContext http, string path)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var refused = await ManagerContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var session = await Session(http).ConfigureAwait(false);
        var body = await ReadBody(http).ConfigureAwait(false);
        var api = http.RequestServices.GetRequiredService<CoreApiClient>();
        var reply = await api.SendAsync(HttpMethod.Post, path, "people_manager", session!.Value.Bearer, Correlation(http) ?? "", body, http.RequestAborted).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(reply.Body))
            return Results.StatusCode(reply.Status);
        return Results.Text(reply.Body, "application/json", statusCode: reply.Status);
    }

    private static async Task<IResult?> ManagerContext(HttpContext http)
    {
        http.Response.Headers.CacheControl = "no-store";
        if (http.User.Identity?.IsAuthenticated != true)
            return Results.Unauthorized();
        if (!string.Equals(http.User.FindFirst("active_workspace")?.Value, "people_manager", StringComparison.Ordinal))
            return Results.Json(new { error = "Choose the people manager workspace first." }, statusCode: StatusCodes.Status403Forbidden);
        return await Session(http).ConfigureAwait(false) is null ? Results.Unauthorized() : null;
    }

    private static async Task<IResult> TeamPaths(HttpContext http)
    {
        http.Response.Headers.CacheControl = "no-store";
        if (http.User.Identity?.IsAuthenticated != true)
            return Results.Unauthorized();
        if (!string.Equals(http.User.FindFirst("active_workspace")?.Value, "people_manager", StringComparison.Ordinal))
            return Results.Json(new { error = "Choose the people manager workspace first." }, statusCode: StatusCodes.Status403Forbidden);
        var session = await Session(http).ConfigureAwait(false);
        if (session is null)
            return Results.Unauthorized();
        return await LearningUser(http, HttpMethod.Get, "team/paths", session.Value.Bearer, "people_manager", null).ConfigureAwait(false);
    }

    private static async Task<IResult> ValidateStep(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        if (http.User.Identity?.IsAuthenticated != true)
            return Results.Unauthorized();
        if (!string.Equals(http.User.FindFirst("active_workspace")?.Value, "people_manager", StringComparison.Ordinal))
            return Results.Json(new { error = "Choose the people manager workspace first." }, statusCode: StatusCodes.Status403Forbidden);
        var session = await Session(http).ConfigureAwait(false);
        if (session is null)
            return Results.Unauthorized();
        var body = await ReadBody(http).ConfigureAwait(false);
        return await LearningUser(http, HttpMethod.Post, "validations", session.Value.Bearer, "people_manager", body).ConfigureAwait(false);
    }

    private static async Task<IResult> LearningUser(HttpContext http, HttpMethod method, string path, string bearer, string workspace, string? json)
    {
        var learning = http.RequestServices.GetRequiredService<LearningApiClient>();
        var reply = await learning.SendAsync(method, path, null, bearer, workspace, Correlation(http), json, http.RequestAborted).ConfigureAwait(false);
        return Results.Text(reply.Body, "application/json", statusCode: reply.Status);
    }

    private static async Task<IResult> AssignStep(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;

        var body = await ReadBody(http).ConfigureAwait(false);
        var session = await Session(http).ConfigureAwait(false);
        if (session is null)
            return Results.Unauthorized();
        var learning = http.RequestServices.GetRequiredService<LearningApiClient>();
        var reply = await learning.SendAsync(
            HttpMethod.Post,
            "progress/steps",
            null,
            session.Value.Bearer,
            "employee",
            Correlation(http),
            body,
            http.RequestAborted).ConfigureAwait(false);
        return Results.Text(reply.Body, "application/json", statusCode: reply.Status);
    }

    private static async Task<IResult> ForwardSitting(HttpContext http, string action)
    {
        var body = await ReadBody(http).ConfigureAwait(false) ?? "{}";
        string token;
        Guid sittingId;
        try
        {
            using var document = JsonDocument.Parse(body);
            token = document.RootElement.GetProperty("token").GetString() ?? "";
            sittingId = document.RootElement.GetProperty("sittingId").GetGuid();
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or FormatException)
        {
            return Results.BadRequest(new { error = "The sitting could not be continued." });
        }

        var reply = await Learning(http, HttpMethod.Post, $"sittings/{sittingId}/{action}", token, action == "seal" ? null : body).ConfigureAwait(false);
        return Results.Text(reply.Body, "application/json", statusCode: reply.Status);
    }

    private static async Task<IResult> EmployeeProxy(HttpContext http, HttpMethod method, string path, string? json)
    {
        var refused = await EmployeeContext(http).ConfigureAwait(false);
        if (refused is not null)
            return refused;
        var reply = await Core(http, method, path, json).ConfigureAwait(false);
        return Results.Text(reply.Body, "application/json", statusCode: reply.Status);
    }

    private static async Task<IResult?> EmployeeContext(HttpContext http)
    {
        http.Response.Headers.CacheControl = "no-store";
        if (http.User.Identity?.IsAuthenticated != true)
            return Results.Unauthorized();
        var active = http.User.FindFirst("active_workspace")?.Value;
        if (!string.Equals(active, "employee", StringComparison.Ordinal))
            return Results.Json(new { error = "Choose the employee workspace first." }, statusCode: StatusCodes.Status403Forbidden);
        return await Session(http).ConfigureAwait(false) is null ? Results.Unauthorized() : null;
    }

    private static async Task<ApiReply> Core(HttpContext http, HttpMethod method, string path, string? json)
    {
        var session = await Session(http).ConfigureAwait(false);
        var api = http.RequestServices.GetRequiredService<CoreApiClient>();
        return await api.SendAsync(method, path, "employee", session!.Value.Bearer, Correlation(http) ?? "", json, http.RequestAborted).ConfigureAwait(false);
    }

    private static async Task<ApiReply> Learning(HttpContext http, HttpMethod method, string path, string? token, string? json)
    {
        var learning = http.RequestServices.GetRequiredService<LearningApiClient>();
        return await learning.SendAsync(method, path, token, null, null, Correlation(http), json, http.RequestAborted).ConfigureAwait(false);
    }

    private static async Task<(string Bearer, IdentityAssertion Assertion)?> Session(HttpContext http)
    {
        var assertion = Assertion(http.User);
        if (assertion is null)
            return null;
        var bearer = await Bearer(http, assertion).ConfigureAwait(false);
        return string.IsNullOrWhiteSpace(bearer) ? null : (bearer, assertion);
    }

    private static Task<IResult> AdminGrants(HttpContext http) =>
        Admin(http, HttpMethod.Get, "admin/grants", null);

    private static async Task<IResult> AdminGrant(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Admin(http, HttpMethod.Post, "commands/admin/grants", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> AdminRevoke(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Admin(http, HttpMethod.Post, "commands/admin/grants/revoke", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static Task<IResult> AdminSecurity(HttpContext http) =>
        Admin(http, HttpMethod.Get, "admin/security", null);

    private static Task<IResult> AdminModels(HttpContext http) =>
        Admin(http, HttpMethod.Get, "admin/models", null);

    private static Task<IResult> AdminAudit(HttpContext http) =>
        Admin(http, HttpMethod.Get, "admin/audit", null);

    private static Task<IResult> AdminCases(HttpContext http) =>
        Admin(http, HttpMethod.Get, "admin/malpractice", null);

    private static async Task<IResult> AdminCase(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Admin(http, HttpMethod.Post, "commands/admin/malpractice", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static Task<IResult> AdminIntegrations(HttpContext http) =>
        Admin(http, HttpMethod.Get, "admin/integrations", null);

    private static Task<IResult> AdminExports(HttpContext http) =>
        Admin(http, HttpMethod.Get, "admin/exports", null);

    private static async Task<IResult> AdminExport(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Admin(http, HttpMethod.Post, "commands/admin/exports/personal", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static Task<IResult> AdminCompetencies(HttpContext http) =>
        Admin(http, HttpMethod.Get, "admin/competencies", null);

    private static Task<IResult> AdminDesignations(HttpContext http) =>
        Admin(http, HttpMethod.Get, "admin/designations", null);

    private static async Task<IResult> AdminJobRoles(HttpContext http)
    {
        if (http.User.Identity?.IsAuthenticated != true)
            return Results.Unauthorized();
        if (!string.Equals(http.User.FindFirst("active_workspace")?.Value, "platform_admin", StringComparison.Ordinal))
            return Results.Json(new { error = "Choose the platform admin workspace first." }, statusCode: StatusCodes.Status403Forbidden);

        var session = await Session(http).ConfigureAwait(false);
        if (session is null)
            return Results.Unauthorized();

        var query = http.Request.QueryString.HasValue ? http.Request.QueryString.Value : "";
        var api = http.RequestServices.GetRequiredService<CoreApiClient>();
        var reply = await api.SendAsync(HttpMethod.Get, "admin/job-roles" + query, "platform_admin", session.Value.Bearer, Correlation(http) ?? "", null, http.RequestAborted).ConfigureAwait(false);
        return Results.Text(reply.Body, "application/json", statusCode: reply.Status);
    }

    private static async Task<IResult> AdminPeople(HttpContext http)
    {
        if (http.User.Identity?.IsAuthenticated != true)
            return Results.Unauthorized();
        if (!string.Equals(http.User.FindFirst("active_workspace")?.Value, "platform_admin", StringComparison.Ordinal))
            return Results.Json(new { error = "Choose the platform admin workspace first." }, statusCode: StatusCodes.Status403Forbidden);

        var session = await Session(http).ConfigureAwait(false);
        if (session is null)
            return Results.Unauthorized();

        var query = http.Request.QueryString.HasValue ? http.Request.QueryString.Value : "";
        var api = http.RequestServices.GetRequiredService<CoreApiClient>();
        var reply = await api.SendAsync(HttpMethod.Get, "admin/people" + query, "platform_admin", session.Value.Bearer, Correlation(http) ?? "", null, http.RequestAborted).ConfigureAwait(false);
        return Results.Text(reply.Body, "application/json", statusCode: reply.Status);
    }

    private static async Task<IResult> AdminCreateCompetency(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Admin(http, HttpMethod.Post, "commands/competencies", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> AdminUpdateCompetency(HttpContext http, Guid competencyId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Admin(http, HttpMethod.Patch, $"commands/competencies/{competencyId}", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> AdminCreatePerson(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Admin(http, HttpMethod.Post, "commands/people", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> AdminUpdatePerson(HttpContext http, string employeeId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Admin(http, HttpMethod.Patch, $"commands/people/{Uri.EscapeDataString(employeeId)}", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> AdminAssignCompetency(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Admin(http, HttpMethod.Post, "commands/people/competencies", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> AdminCreateJobProfile(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Admin(http, HttpMethod.Post, "commands/job-profiles", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);
    }

    private static async Task<IResult> Admin(HttpContext http, HttpMethod method, string path, string? json)
    {
        http.Response.Headers.CacheControl = "no-store";
        if (http.User.Identity?.IsAuthenticated != true)
            return Results.Unauthorized();
        if (!string.Equals(http.User.FindFirst("active_workspace")?.Value, "platform_admin", StringComparison.Ordinal))
            return Results.Json(new { error = "Choose the platform admin workspace first." }, statusCode: StatusCodes.Status403Forbidden);

        var session = await Session(http).ConfigureAwait(false);
        if (session is null)
            return Results.Unauthorized();

        var api = http.RequestServices.GetRequiredService<CoreApiClient>();
        var reply = await api.SendAsync(method, path, "platform_admin", session.Value.Bearer, Correlation(http) ?? "", json, http.RequestAborted).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(reply.Body))
            return Results.StatusCode(reply.Status);
        return Results.Text(reply.Body, "application/json", statusCode: reply.Status);
    }

    private static async Task<IResult> SubmitPack(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "commands/packs/submit", body).ConfigureAwait(false);
    }

    private static async Task<IResult> ListPacks(HttpContext http)
    {
        var practice = http.Request.Query["practice"].ToString();
        var path = string.IsNullOrWhiteSpace(practice) ? "packs" : "packs?practice=" + Uri.EscapeDataString(practice);
        return await Proxy(http, HttpMethod.Get, path, null).ConfigureAwait(false);
    }

    private static async Task<IResult> MarkReviewed(HttpContext http, Guid packId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, $"commands/packs/{packId}/reviews", body).ConfigureAwait(false);
    }

    private static async Task<IResult> DecideException(HttpContext http, Guid packId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, $"commands/packs/{packId}/decisions", body).ConfigureAwait(false);
    }

    private static async Task<IResult> SealPack(HttpContext http, Guid packId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        return await Proxy(http, HttpMethod.Post, $"commands/packs/{packId}/seal", "{}").ConfigureAwait(false);
    }

    private static async Task<IResult> CreateCohort(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "commands/cohorts", body).ConfigureAwait(false);
    }

    private static Task<IResult> ActivationCentre(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "activation/centre", null);

    private static async Task<IResult> ActivationBudget(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "commands/activation/budget", body).ConfigureAwait(false);
    }

    private static async Task<IResult> AdmitWave(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "commands/waves/admit", body).ConfigureAwait(false);
    }

    private static async Task<IResult> RollingIntake(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "commands/waves/rolling", body).ConfigureAwait(false);
    }

    private static Task<IResult> CatalogueMarket(HttpContext http)
    {
        var practice = Uri.EscapeDataString(http.Request.Query["practice"].ToString());
        return Proxy(http, HttpMethod.Get, "catalogue/market?practice=" + practice, null);
    }

    private static async Task<IResult> SaveMarket(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "commands/market/draft", body).ConfigureAwait(false);
    }

    private static async Task<IResult> PublishMarket(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "commands/market/publish", body).ConfigureAwait(false);
    }

    private static Task<IResult> PracticeProfile(HttpContext http)
    {
        var practice = Uri.EscapeDataString(http.Request.Query["practice"].ToString());
        var profile = Uri.EscapeDataString(http.Request.Query["profile"].ToString());
        return Proxy(http, HttpMethod.Get, "practice/profile?practice=" + practice + "&profile=" + profile, null);
    }

    private static Task<IResult> PracticeBaseline(HttpContext http)
    {
        var practice = Uri.EscapeDataString(http.Request.Query["practice"].ToString());
        return Proxy(http, HttpMethod.Get, "practice/baseline?practice=" + practice, null);
    }

    private static Task<IResult> PracticeProgression(HttpContext http)
    {
        var practice = Uri.EscapeDataString(http.Request.Query["practice"].ToString());
        return Proxy(http, HttpMethod.Get, "practice/progression?practice=" + practice, null);
    }

    private static Task<IResult> PracticeMarket(HttpContext http)
    {
        var practice = Uri.EscapeDataString(http.Request.Query["practice"].ToString());
        return Proxy(http, HttpMethod.Get, "practice/market?practice=" + practice, null);
    }

    private static Task<IResult> PracticeLeadContext(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "practice/lead/context" + QuerySuffix(http), null);

    private static Task<IResult> PracticeLeadNavCounts(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "practice/lead/nav-counts", null);

    private static Task<IResult> PracticeLeadHome(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "practice/lead/home", null);

    private static Task<IResult> PracticeLeadApprovalQueue(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "practice/lead/approval-queue" + QuerySuffix(http), null);

    private static async Task<IResult> PracticeLeadDecide(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "practice/lead/approval-queue/decide", body).ConfigureAwait(false);
    }

    private static Task<IResult> PracticeLeadRequests(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "practice/lead/requests" + QuerySuffix(http), null);

    private static async Task<IResult> PracticeLeadCreateRequest(HttpContext http) =>
        await Proxy(http, HttpMethod.Post, "practice/lead/requests", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);

    private static async Task<IResult> PracticeLeadUpdateRequest(HttpContext http, Guid requestId) =>
        await Proxy(http, HttpMethod.Patch, $"practice/lead/requests/{requestId}", await ReadBody(http).ConfigureAwait(false)).ConfigureAwait(false);

    private static Task<IResult> PracticeLeadRoles(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "practice/lead/roles" + QuerySuffix(http), null);

    private static Task<IResult> PracticeLeadPeople(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "practice/lead/people" + QuerySuffix(http), null);

    private static Task<IResult> PracticeLeadPerson(HttpContext http, string employeeId) =>
        Proxy(http, HttpMethod.Get, $"practice/lead/people/{Uri.EscapeDataString(employeeId)}", null);

    private static Task<IResult> PracticeLeadReadiness(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "practice/lead/readiness" + QuerySuffix(http), null);

    private static Task<IResult> PracticeLeadReadinessRole(HttpContext http, Guid variantId) =>
        Proxy(http, HttpMethod.Get, $"practice/lead/readiness/roles/{variantId}", null);

    private static Task<IResult> PracticeLeadTechnology(HttpContext http) =>
        Proxy(http, HttpMethod.Get, "practice/lead/technology" + QuerySuffix(http), null);

    private static Task<IResult> PracticeLeadFamily(HttpContext http, Guid familyId) =>
        Proxy(http, HttpMethod.Get, $"practice/lead/role-families/{familyId}", null);

    private static string QuerySuffix(HttpContext http)
    {
        var query = http.Request.QueryString.Value;
        return string.IsNullOrEmpty(query) ? "" : query!;
    }

    private static Task<IResult> PracticeBriefing(HttpContext http)
    {
        var practice = Uri.EscapeDataString(http.Request.Query["practice"].ToString());
        return Proxy(http, HttpMethod.Get, "practice/briefing?practice=" + practice, null);
    }

    private static Task<IResult> PracticeRequests(HttpContext http)
    {
        var practice = Uri.EscapeDataString(http.Request.Query["practice"].ToString());
        return Proxy(http, HttpMethod.Get, "practice/requests?practice=" + practice, null);
    }

    private static async Task<IResult> FilePracticeRequest(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "practice/requests", body).ConfigureAwait(false);
    }

    private static async Task<IResult> AcceptPracticeRequest(HttpContext http, Guid requestId)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, $"practice/requests/{requestId}/accept", body).ConfigureAwait(false);
    }

    private static Task<IResult> PracticeReadiness(HttpContext http)
    {
        var practice = Uri.EscapeDataString(http.Request.Query["practice"].ToString());
        return Proxy(http, HttpMethod.Get, "practice/readiness?practice=" + practice, null);
    }

    private static async Task<IResult> PublishBenchmark(HttpContext http)
    {
        if (!await IsValidForm(http).ConfigureAwait(false))
            return Results.BadRequest(new { error = "The form expired. Reload the page and try again." });
        var body = await ReadBody(http).ConfigureAwait(false);
        return await Proxy(http, HttpMethod.Post, "commands/benchmarks/publish", body).ConfigureAwait(false);
    }

    private static async Task<string?> ReadBody(HttpContext http)
    {
        using var reader = new StreamReader(http.Request.Body);
        var body = await reader.ReadToEndAsync(http.RequestAborted).ConfigureAwait(false);
        return body.Length == 0 ? "{}" : body;
    }

    private static async Task<IResult> Proxy(HttpContext http, HttpMethod method, string path, string? json)
    {
        http.Response.Headers.CacheControl = "no-store";
        if (http.User.Identity?.IsAuthenticated != true)
            return Results.Unauthorized();

        var active = http.User.FindFirst("active_workspace")?.Value;
        if (string.IsNullOrWhiteSpace(active))
            return Results.Json(new { error = "Choose a workspace first." }, statusCode: StatusCodes.Status403Forbidden);

        var assertion = Assertion(http.User);
        if (assertion is null)
            return Results.Unauthorized();
        var bearer = await Bearer(http, assertion).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(bearer))
            return Results.Unauthorized();

        var api = http.RequestServices.GetRequiredService<CoreApiClient>();
        var reply = await api.SendAsync(method, path, active, bearer, Correlation(http) ?? "", json, http.RequestAborted).ConfigureAwait(false);
        return Results.Text(reply.Body, "application/json", statusCode: reply.Status);
    }

    private static async Task<ShellState> Describe(HttpContext http)
    {
        var identityProvider = http.RequestServices.GetRequiredService<IIdentityProvider>();
        var correlationId = Correlation(http);
        var requestToken = Token(http);
        var authenticated = http.User.Identity?.IsAuthenticated == true;
        if (!authenticated)
        {
            // Sign-in takes a user ID and password, so the accounts are not listed to a signed-out caller.
            return new ShellState(false, identityProvider.IsLocalDevelopment, null, null, null, "unauthenticated", null, [], null, [], correlationId, requestToken);
        }

        var subject = http.User.FindFirst("sub")?.Value;
        var displayName = http.User.FindFirst("display_name")?.Value
            ?? http.User.FindFirst(ClaimTypes.Name)?.Value
            ?? subject;
        var legalEntity = http.User.FindFirst("legal_entity")?.Value;
        var lookup = await Lookup(http).ConfigureAwait(false);
        if (lookup.Status == WorkspaceLookupStatus.Unauthenticated)
            return new ShellState(true, identityProvider.IsLocalDevelopment, subject, displayName, legalEntity, "unauthenticated", null, [], null, [], correlationId, requestToken);
        if (lookup.Status == WorkspaceLookupStatus.Unavailable)
            return new ShellState(true, identityProvider.IsLocalDevelopment, subject, displayName, legalEntity, "unavailable", null, [], null, [], correlationId, requestToken);
        if (lookup.Status == WorkspaceLookupStatus.Refused)
            return new ShellState(true, identityProvider.IsLocalDevelopment, subject, displayName, legalEntity, "refused", "unmapped", [], null, [], correlationId, requestToken);
        if (lookup.Workspaces.Count == 0)
            return new ShellState(true, identityProvider.IsLocalDevelopment, subject, displayName, legalEntity, "ok", "grant", [], null, [], correlationId, requestToken);

        var active = await AlignWorkspace(http, lookup.Workspaces, http.User.FindFirst("active_workspace")?.Value).ConfigureAwait(false);
        return new ShellState(true, identityProvider.IsLocalDevelopment, subject, displayName, legalEntity, "ok", null, lookup.Workspaces, active, [], correlationId, requestToken);
    }

    private static async Task<string?> AlignWorkspace(HttpContext http, IReadOnlyList<string> workspaces, string? active)
    {
        var next = workspaces.Count == 1
            ? workspaces[0]
            : workspaces.Contains(active ?? "", StringComparer.Ordinal) ? active : null;
        if (!string.Equals(next, string.IsNullOrWhiteSpace(active) ? null : active, StringComparison.Ordinal))
            await RememberWorkspace(http, next).ConfigureAwait(false);
        return next;
    }

    private static async Task<WorkspaceLookup> Lookup(HttpContext http)
    {
        var assertion = Assertion(http.User);
        if (assertion is null)
            return WorkspaceLookup.Unauthenticated();

        var bearer = await Bearer(http, assertion).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(bearer))
            return WorkspaceLookup.Unauthenticated();

        var api = http.RequestServices.GetRequiredService<CoreApiClient>();
        return await api.GetWorkspacesAsync(bearer, Correlation(http) ?? "", http.RequestAborted).ConfigureAwait(false);
    }

    private static IdentityAssertion? Assertion(ClaimsPrincipal user)
    {
        var subject = user.FindFirst("sub")?.Value;
        if (string.IsNullOrWhiteSpace(subject))
            return null;

        var employee = user.FindFirst("employee_id")?.Value;
        var legalEntity = user.FindFirst("legal_entity")?.Value ?? "";
        return new IdentityAssertion(subject, string.IsNullOrWhiteSpace(employee) ? subject : employee, legalEntity);
    }

    private static async Task<string?> Bearer(HttpContext http, IdentityAssertion assertion)
    {
        var identity = http.RequestServices.GetRequiredService<IIdentityProvider>();
        if (identity.IsLocalDevelopment)
            return await identity.IssueTokenAsync(assertion, http.RequestAborted).ConfigureAwait(false);

        return await http.GetTokenAsync("access_token").ConfigureAwait(false);
    }

    private static async Task RememberWorkspace(HttpContext http, string? workspace)
    {
        var identity = (ClaimsIdentity)http.User.Identity!;
        var clone = identity.Clone();
        foreach (var claim in clone.FindAll("active_workspace").ToList())
            clone.RemoveClaim(claim);
        if (!string.IsNullOrWhiteSpace(workspace))
            clone.AddClaim(new Claim("active_workspace", workspace));
        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(clone))
            .ConfigureAwait(false);
    }

    private static string Token(HttpContext http)
    {
        var tokens = http.RequestServices.GetRequiredService<IAntiforgery>().GetAndStoreTokens(http);
        return tokens.RequestToken ?? "";
    }

    private static async Task<bool> IsValidForm(HttpContext http)
    {
        try
        {
            await http.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(http).ConfigureAwait(false);
            return true;
        }
        catch (AntiforgeryValidationException)
        {
            return false;
        }
    }

    private static string? Correlation(HttpContext http) =>
        http.Items[SkillHorizonContext.CorrelationItem]?.ToString();

    private sealed record SignInRequest(string? Email, string? SubjectId, string? Password);

    // The same message for an unknown email and a wrong password, so neither can be probed.
    private const string WrongSignIn = "That email and password do not match.";
    private const int MaxFailedSignIns = 5;
    private static readonly TimeSpan SignInLockout = TimeSpan.FromMinutes(1);
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (int Failures, DateTimeOffset LockedUntil)> FailedSignIns = new(StringComparer.Ordinal);

    private static bool SignInLocked(string userId) =>
        FailedSignIns.TryGetValue(userId, out var state) && state.LockedUntil > DateTimeOffset.UtcNow;

    private static void NoteFailedSignIn(string userId) =>
        FailedSignIns.AddOrUpdate(
            userId,
            _ => (1, DateTimeOffset.MinValue),
            (_, state) =>
            {
                var failures = state.LockedUntil > DateTimeOffset.MinValue && state.LockedUntil <= DateTimeOffset.UtcNow ? 1 : state.Failures + 1;
                return failures >= MaxFailedSignIns ? (failures, DateTimeOffset.UtcNow + SignInLockout) : (failures, DateTimeOffset.MinValue);
            });

    private sealed record WorkspaceRequest(string? Workspace);

    private sealed record ShellIdentity(string SubjectId, string LegalEntityId, string DisplayName);

    private sealed record ShellState(
        bool Authenticated,
        bool LocalDevelopment,
        string? SubjectId,
        string? DisplayName,
        string? LegalEntityId,
        string Status,
        string? Reason,
        IReadOnlyList<string> Workspaces,
        string? ActiveWorkspace,
        IReadOnlyList<ShellIdentity> Identities,
        string? CorrelationId,
        string RequestToken);
}
