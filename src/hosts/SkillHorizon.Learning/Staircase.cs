namespace SkillHorizon.Learning;

/// <summary>
/// ADR-016. The per-skill estimate, ported from the reference sitting (ET-01).
///
/// Each answer moves the estimate and the steps shrink, so the first answers
/// move it a whole level and later ones refine it. The next item is the one
/// nearest the rounded estimate. Answers that point in different directions
/// (right two or more levels above a wrong one) are not a low score and not a
/// high one: that skill is not measured.
/// </summary>
public static class Staircase
{
    public static readonly double[] Steps = [1.0, 0.7, 0.5, 0.35];

    /// <summary>A partial free-text answer moves the estimate down by this share of a step.</summary>
    public const double PartialShare = 0.35;

    public static double StepFor(int answersSoFar) => Steps[Math.Min(Math.Max(answersSoFar, 0), Steps.Length - 1)];

    /// <summary>How far the next answer could still move the estimate.</summary>
    public static double Band(int itemsUsed) => StepFor(itemsUsed);

    public static Estimate Apply(Estimate current, Outcome outcome, int difficulty, int? gradedRank = null)
    {
        var step = StepFor(current.ItemsUsed);
        var theta = current.Theta;
        var maxRight = current.MaxRight;
        var minWrong = current.MinWrong;
        switch (outcome)
        {
            case Outcome.Right:
                theta += step;
                maxRight = maxRight is null ? difficulty : Math.Max(maxRight.Value, difficulty);
                break;
            case Outcome.Part:
                theta -= step * PartialShare;
                break;
            case Outcome.Wrong:
            case Outcome.TimedOut:
                theta -= step;
                minWrong = minWrong is null ? difficulty : Math.Min(minWrong.Value, difficulty);
                break;
            case Outcome.Graded:
                var pull = Math.Clamp((gradedRank ?? difficulty) - theta, -1.0, 1.0);
                theta += step * pull;
                break;
            case Outcome.Voided:
                return current;
        }

        theta = Math.Clamp(theta, 1.0, current.TopRank);
        return current with { Theta = theta, ItemsUsed = current.ItemsUsed + 1, MaxRight = maxRight, MinWrong = minWrong };
    }

    /// <summary>The difficulty the next item should have.</summary>
    public static int Target(Estimate estimate) =>
        Math.Clamp((int)Math.Round(estimate.Theta, MidpointRounding.AwayFromZero), 1, Math.Min(5, estimate.TopRank));

    public static bool ShouldStop(Estimate estimate, StairRules rules) =>
        estimate.ItemsUsed >= rules.MaxItems
        || (estimate.ItemsUsed >= rules.MinItems && Band(estimate.ItemsUsed) <= rules.StopBand);

    public static bool Contradicts(Estimate estimate) =>
        estimate.MaxRight is int right && estimate.MinWrong is int wrong && right - wrong >= 2;

    /// <summary>
    /// A skill is measured when it reached the minimum number of answers and
    /// the answers agree. Running out of time or items short of the minimum
    /// is not a measurement either.
    /// </summary>
    public static bool Measured(Estimate estimate, StairRules rules) =>
        estimate.ItemsUsed >= rules.MinItems && !Contradicts(estimate);

    public static int SealedRank(Estimate estimate) =>
        Math.Clamp((int)Math.Round(estimate.Theta, MidpointRounding.AwayFromZero), 1, estimate.TopRank);

    public static decimal Rounded(double value) => Math.Round((decimal)value, 1, MidpointRounding.AwayFromZero);
}

public enum Outcome
{
    Right,
    Part,
    Wrong,
    TimedOut,
    Graded,
    Voided
}

public sealed record Estimate(double Theta, int TopRank, int ItemsUsed, int? MaxRight, int? MinWrong);

public sealed record StairRules(int MinItems, int MaxItems, double StopBand);

public static class OutcomeNames
{
    public static string Name(Outcome outcome) => outcome switch
    {
        Outcome.Right => "right",
        Outcome.Part => "part",
        Outcome.Wrong => "wrong",
        Outcome.TimedOut => "timed_out",
        Outcome.Graded => "graded",
        _ => "voided"
    };
}
