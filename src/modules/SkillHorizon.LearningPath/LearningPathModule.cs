using Microsoft.Extensions.DependencyInjection;

namespace SkillHorizon.LearningPath;

public static class LearningPathModule
{
    public static IServiceCollection AddLearningPathModule(this IServiceCollection services)
    {
        services.AddSingleton<ILearningPathGapReader, PostgresLearningPathGapReader>();
        return services;
    }
}