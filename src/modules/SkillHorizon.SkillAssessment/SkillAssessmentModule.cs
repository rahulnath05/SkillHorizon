using Microsoft.Extensions.DependencyInjection;

namespace SkillHorizon.SkillAssessment;

public static class SkillAssessmentModule
{
    public static IServiceCollection AddSkillAssessmentModule(this IServiceCollection services)
    {
        services.AddSingleton<IRoleSkillTargets, PostgresRoleSkillTargets>();
        services.AddSingleton<IEmployeeSkillProgress, PostgresEmployeeSkillProgress>();
        return services;
    }
}