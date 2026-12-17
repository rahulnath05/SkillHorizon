using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SkillHorizon.LearningPath;

public static class LearningPathModule
{
    public static IServiceCollection AddLearningPathModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<LearningPathOptions>(configuration.GetSection(LearningPathOptions.SectionName));
        services.AddSingleton<ILearningPathGapReader, PostgresLearningPathGapReader>();
        services.AddSingleton<ISkillPrerequisites, PostgresSkillPrerequisites>();
        services.AddSingleton<ILearningPathGenerator, PostgresLearningPathGenerator>();
        services.AddSingleton<PostgresLessonMaterialLoader>();
        services.AddSingleton<PostgresLessonCache>();
        services.AddSingleton<LessonWriterInvocationCounter>();
        services.AddSingleton<LessonExtenderInvocationCounter>();
        services.AddSingleton<LessonCheckTestOverrides>();
        services.AddSingleton<ILearningPathAiCompletion, FileBackedLearningPathAiCompletion>();
        services.AddSingleton<ILessonChecker, DeterministicLessonChecker>();
        services.AddSingleton<ILessonGenerator, PostgresLessonGenerator>();
        services.AddSingleton<ILessonProgress, PostgresLessonProgress>();
        services.AddSingleton<ILearningPathStepActions, PostgresLearningPathStepActions>();
        services.AddSingleton<IAssessmentResultNoticeApplier, PostgresAssessmentResultNoticeApplier>();
        services.AddSingleton<ILearningPathEventLog, PostgresLearningPathEventLog>();
        services.AddSingleton<ILearningPathPracticeReader, PostgresLearningPathPracticeReader>();
        services.AddSingleton<IWeeklyPlanReader, PostgresWeeklyPlanReader>();
        services.AddSingleton<IWeeklyPlanWriter, PostgresWeeklyPlanWriter>();
        services.AddSingleton<ILearningPathScreenView, PostgresLearningPathScreenView>();
        services.AddSingleton<ILearningPathStepDetailView, PostgresLearningPathStepDetailView>();
        services.AddSingleton<ILessonReaderView, PostgresLessonReaderView>();
        services.AddSingleton<PostgresLessonExtenderStepResolver>();
        services.AddSingleton<ILessonExtenderStepResolver>(sp => sp.GetRequiredService<PostgresLessonExtenderStepResolver>());
        services.AddSingleton<ILessonExtenderAiCompletion, FileBackedLessonExtenderAiCompletion>();
        services.AddSingleton<ILessonExtraService, PostgresLessonExtraService>();
        services.AddSingleton<ILessonQuestionService, PostgresLessonQuestionService>();
        services.AddSingleton<ILessonWhereNextService, PostgresLessonWhereNextService>();
        services.AddSingleton<IEmployeeLearningPreferenceStore, PostgresEmployeeLearningPreferenceStore>();
        return services;
    }
}