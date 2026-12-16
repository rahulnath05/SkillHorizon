using Microsoft.Extensions.DependencyInjection;

namespace SkillHorizon.JobRoles;

public static class JobRolesModule
{
    public static IServiceCollection AddJobRolesModule(this IServiceCollection services)
    {
        services.AddSingleton<IJobRoles, PostgresJobRoles>();
        services.AddSingleton<IManagerTeam, PostgresManagerTeam>();
        return services;
    }
}
