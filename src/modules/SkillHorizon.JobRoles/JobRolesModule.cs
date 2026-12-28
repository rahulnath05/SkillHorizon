using Microsoft.Extensions.DependencyInjection;

namespace SkillHorizon.JobRoles;

public static class JobRolesModule
{
    public static IServiceCollection AddJobRolesModule(this IServiceCollection services)
    {
        services.AddSingleton<IJobRoles, PostgresJobRoles>();
        services.AddSingleton<ICompetencyLead, PostgresCompetencyLead>();
        services.AddSingleton<IManagerTeam, PostgresManagerTeam>();
        services.AddSingleton<IRoleMappingFlow, PostgresRoleMappingFlow>();
        services.AddSingleton<IRoleAssignmentSkillProgress, PostgresRoleAssignmentSkillProgress>();
        return services;
    }
}
