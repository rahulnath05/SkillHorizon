namespace SkillHorizon.JobRoles;

public static class RoleReadinessWindow
{
    public static readonly int[] AllowedPresets = [60, 90, 120, 180];
    public const int DefaultDays = 60;

    public static int Normalize(int? days)
    {
        if (days is null or <= 0)
            return DefaultDays;
        if (AllowedPresets.Contains(days.Value))
            return days.Value;
        throw new JobRoleException(400, "validation", "Readiness window must be 60, 90, 120, or 180 days.");
    }

    public static int NormalizeOrDefault(int days) =>
        AllowedPresets.Contains(days) ? days : DefaultDays;
}