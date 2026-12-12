using Microsoft.Extensions.DependencyInjection;

namespace SkillHorizon.Workforce;

public static class WorkforceModule
{
    public const string Schema = "workforce";

    public static IServiceCollection AddWorkforceModule(this IServiceCollection services)
    {
        services.AddSingleton<IHrFeed, FixtureHrFeed>();
        services.AddSingleton<IWorkforceSync, PostgresWorkforceSync>();
        services.AddSingleton<ITeamDirectory, PostgresTeamDirectory>();
        services.AddSingleton<ITeamWorkspace, PostgresTeamWorkspace>();
        services.AddSingleton<IDeclaredSkills, PostgresDeclaredSkills>();
        services.AddSingleton<IManagerProfileWorkflow, PostgresManagerProfileWorkflow>();
        return services;
    }
}
