using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SkillHorizon.Hosting;
using SkillHorizon.JobRoles;
using SkillHorizon.SkillAssessment;

namespace SkillHorizon.LearningPath;

public static class LearningPathModule
{
    public static IServiceCollection AddLearningPathModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<LearningPathOptions>(configuration.GetSection(LearningPathOptions.SectionName));
        services.Configure<GeminiLearningPathOptions>(configuration.GetSection(GeminiLearningPathOptions.SectionName));
        services.AddSingleton<ILearningPathGapReader, PostgresLearningPathGapReader>();
        services.AddSingleton<ISkillPrerequisites, PostgresSkillPrerequisites>();
        services.AddSingleton<ILearningPathGenerator, PostgresLearningPathGenerator>();
        services.AddSingleton<PostgresLessonMaterialLoader>();
        services.AddSingleton<PostgresLessonCache>();
        services.AddSingleton<LessonWriterInvocationCounter>();
        services.AddSingleton<LessonExtenderInvocationCounter>();
        services.AddSingleton<LessonCheckTestOverrides>();
        services.AddHttpClient<GeminiGenerateContentClient>(client =>
            client.Timeout = TimeSpan.FromMinutes(10));
        services.AddSingleton<GeminiApiKeyResolver>();
        services.AddSingleton<GeminiAssessmentQuestionLlmGenerator>();
        services.AddSingleton<DeterministicAssessmentQuestionLlmGenerator>();
        services.AddSingleton<IAssessmentQuestionLlmGenerator, AdaptiveAssessmentQuestionLlmGenerator>();
        services.AddSingleton<LearningPathSkillPackPrompts>();
        services.AddSingleton<FileBackedLearningPathAiCompletion>();
        services.AddSingleton<GeminiLearningPathAiCompletion>();
        services.AddSingleton<ILearningPathAiCompletion, AdaptiveLearningPathAiCompletion>();
        services.AddSingleton<DeterministicLessonChecker>();
        services.AddSingleton<GeminiLessonChecker>();
        services.AddSingleton<ILessonChecker, AdaptiveLessonChecker>();
        services.AddSingleton<ILessonGenerator, PostgresLessonGenerator>();
        services.AddSingleton<ILessonProgress, PostgresLessonProgress>();
        services.AddSingleton<ILearningPathStepActions, PostgresLearningPathStepActions>();
        services.AddSingleton<IAssessmentResultNoticeApplier, PostgresAssessmentResultNoticeApplier>();
        services.AddSingleton<ILearningPathEventLog, PostgresLearningPathEventLog>();
        services.AddSingleton<ILearningPathPracticeReader, PostgresLearningPathPracticeReader>();
        services.AddSingleton<IWeeklyPlanReader, PostgresWeeklyPlanReader>();
        services.AddSingleton<IWeeklyPlanWriter, PostgresWeeklyPlanWriter>();
        services.AddSingleton<ILearningPathScreenView, PostgresLearningPathScreenView>();
        services.AddSingleton<IEmployeeHomeScreen, PostgresEmployeeHomeScreen>();
        services.AddSingleton<PostgresEmployeeReadinessTimeline>();
        services.AddSingleton<IEmployeeHomeTimeline>(sp => sp.GetRequiredService<PostgresEmployeeReadinessTimeline>());
        services.AddSingleton<IEmployeeRoleLearningPathList>(sp => sp.GetRequiredService<PostgresEmployeeReadinessTimeline>());
        services.AddSingleton<ILearningPathStepDetailView, PostgresLearningPathStepDetailView>();
        services.AddSingleton<ILessonReaderView, PostgresLessonReaderView>();
        services.AddSingleton<PostgresLessonExtenderStepResolver>();
        services.AddSingleton<ILessonExtenderStepResolver>(sp => sp.GetRequiredService<PostgresLessonExtenderStepResolver>());
        services.AddSingleton<FileBackedLessonExtenderAiCompletion>();
        services.AddSingleton<GeminiLessonExtenderAiCompletion>();
        services.AddSingleton<ILessonExtenderAiCompletion, AdaptiveLessonExtenderAiCompletion>();
        services.AddSingleton<ILessonExtraService, PostgresLessonExtraService>();
        services.AddSingleton<ILessonQuestionService, PostgresLessonQuestionService>();
        services.AddSingleton<ILessonWhereNextService, PostgresLessonWhereNextService>();
        services.AddSingleton<IEmployeeLearningPreferenceStore, PostgresEmployeeLearningPreferenceStore>();
        return services;
    }
}