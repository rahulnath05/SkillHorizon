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
        services.AddSingleton<ILearningPathAiCompletion, FileBackedLearningPathAiCompletion>();
        services.AddSingleton<ILessonGenerator, PostgresLessonGenerator>();
        return services;
    }
}