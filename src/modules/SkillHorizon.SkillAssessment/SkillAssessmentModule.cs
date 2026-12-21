using Microsoft.Extensions.DependencyInjection;
using SkillHorizon.JobRoles;

namespace SkillHorizon.SkillAssessment;

public static class SkillAssessmentModule
{
    public static IServiceCollection AddSkillAssessmentModule(this IServiceCollection services)
    {
        services.AddSingleton<IRoleSkillTargets, PostgresRoleSkillTargets>();
        services.AddSingleton<IEmployeeSkillProgress, PostgresEmployeeSkillProgress>();
        services.AddSingleton<IAssessmentSitting, PostgresAssessmentSitting>();
        services.AddSingleton<IAssessmentQuestionLlmGenerator, UnavailableAssessmentQuestionLlmGenerator>();
        services.AddSingleton<IAssessmentQuestionBankEnsurer, PostgresAssessmentQuestionBankEnsurer>();
        services.AddSingleton<ILevelTestDraw, PostgresLevelTestDraw>();
        services.AddSingleton<IL5JustificationGrader, Part1L5JustificationGrader>();
        services.AddSingleton<ILevelTestScoring, PostgresLevelTestScoring>();
        services.AddSingleton<IAssessmentSessionResultWriter, PostgresAssessmentSessionResultWriter>();
        services.AddSingleton<IEmployeeSkillGaps, PostgresEmployeeSkillGaps>();
        services.AddSingleton<IEmployeeMySkills, PostgresEmployeeMySkills>();
        services.AddSingleton<IEmployeeRolePage, PostgresEmployeeRolePage>();
        services.AddSingleton<IAssessmentIntro, PostgresAssessmentIntro>();
        services.AddSingleton<ILevelTestPlayer, PostgresLevelTestPlayer>();
        services.AddSingleton<IAssessmentSessionResultView, PostgresAssessmentSessionResultView>();
        return services;
    }
}