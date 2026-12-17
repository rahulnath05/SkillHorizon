using Microsoft.Extensions.DependencyInjection;

namespace SkillHorizon.JobRoles;

public static class JobRolesModule
{
    public static IServiceCollection AddJobRolesModule(this IServiceCollection services)
    {
        services.AddSingleton<IJobRoles, PostgresJobRoles>();
        services.AddSingleton<IManagerTeam, PostgresManagerTeam>();
        services.AddSingleton<ISkillProfileBuild, PostgresSkillProfileBuild>();
        services.AddSingleton<IJobRoleNotifications, PostgresJobRoleNotifications>();
        services.AddSingleton<IEmployeeRoleAssignment, PostgresEmployeeRoleAssignment>();
        return services;
    }
}
