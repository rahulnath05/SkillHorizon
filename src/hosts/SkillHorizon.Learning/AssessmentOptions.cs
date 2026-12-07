namespace SkillHorizon.Learning;

/// <summary>
/// Sitting rules from configuration, section SkillHorizon:Assessment.
/// Defaults follow the reference sitting and the open questions A2 and A3;
/// the policy owner changes them here, not in code.
/// </summary>
public sealed class AssessmentOptions
{
    public const string SectionName = "SkillHorizon:Assessment";

    /// <summary>Total working time for a sitting. The reference sitting is 30 minutes.</summary>
    public int SittingSeconds { get; set; } = 1800;

    /// <summary>Time limit per item for levels 1 to 5, comma separated.</summary>
    public string ItemSeconds { get; set; } = "120,120,300,480,480";

    public int MinItems { get; set; } = 3;

    public int MaxItems { get; set; } = 8;

    /// <summary>A skill may stop once the next step could move the estimate by no more than this.</summary>
    public double StopBand { get; set; } = 0.35;

    /// <summary>How many in-flight items a sitting may set aside on resume (AE-12) before a late item counts as timed out.</summary>
    public int MaxResumes { get; set; } = 2;

    /// <summary>No family or item is shown in more than this share of sittings.</summary>
    public double ExposureCeilingPercent { get; set; } = 15;

    /// <summary>The ceiling applies once the zone has this many sittings; below it every share is noise.</summary>
    public int ExposureCeilingFloor { get; set; } = 100;

    /// <summary>Raise the pool alarm once a family has used this share of its instances.</summary>
    public double PoolAlarmPercent { get; set; } = 80;

    /// <summary>How long a sitting grant read from core is reused.</summary>
    public int GrantCacheSeconds { get; set; } = 60;

    /// <summary>
    /// Serve only questions with choices (graded or keyed). Written (free-text) questions wait
    /// until marking them is proven against SMEs. Set false to serve them again.
    /// </summary>
    public bool ObjectiveOnly { get; set; } = true;

    /// <summary>
    /// Follow-up pilot: after a family question that carries follow-up material, ask a
    /// choice-only "why" (L2 on a surprise, L3 and up always) and, from L4, "which check
    /// would prove it". Follow-up answers explain a level; they never move it.
    /// </summary>
    public bool FollowUps { get; set; } = true;

    /// <summary>
    /// Pilot only: among families equally near the target level, serve one that has follow-ups
    /// first, so the pilot gathers answers. Turn off once the pilot has enough.
    /// </summary>
    public bool PreferFollowUpFamilies { get; set; } = true;

    public StairRules Rules => new(Math.Max(1, MinItems), Math.Max(MinItems, MaxItems), StopBand);

    public int SecondsFor(int difficulty)
    {
        var parts = ItemSeconds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var index = Math.Clamp(difficulty, 1, 5) - 1;
        return index < parts.Length && int.TryParse(parts[index], out var seconds) && seconds > 0 ? seconds : 300;
    }
}
