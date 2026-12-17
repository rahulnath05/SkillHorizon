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
        return services;
    }
}