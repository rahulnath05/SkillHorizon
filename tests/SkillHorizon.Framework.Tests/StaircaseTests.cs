extern alias LearningHost;

using LearningHost::SkillHorizon.Learning;
using Xunit;

namespace SkillHorizon.Framework.Tests;

/// <summary>
/// ADR-016. The staircase is pure arithmetic, so it is proved without a
/// database. The numbers are the reference sitting's (ET-01).
/// </summary>
public sealed class StaircaseTests
{
    private static readonly StairRules Rules = new(MinItems: 3, MaxItems: 8, StopBand: 0.35);

    private static Estimate Start(int rank = 2) => new(rank, 5, 0, null, null);

    [Fact]
    public void Steps_shrink_from_one_to_a_third()
    {
        var estimate = Start();
        estimate = Staircase.Apply(estimate, Outcome.Right, 2);
        Assert.Equal(3.0, estimate.Theta, 3);
        estimate = Staircase.Apply(estimate, Outcome.Wrong, 3);
        Assert.Equal(2.3, estimate.Theta, 3);
        estimate = Staircase.Apply(estimate, Outcome.Right, 2);
        Assert.Equal(2.8, estimate.Theta, 3);
        Assert.Equal(3, estimate.ItemsUsed);
    }

    [Fact]
    public void A_partial_answer_moves_down_a_third_of_a_step()
    {
        var estimate = Staircase.Apply(Start(3), Outcome.Part, 3);
        Assert.Equal(3 - 0.35, estimate.Theta, 3);
    }

    [Fact]
    public void Stops_after_three_answers_like_the_reference()
    {
        var estimate = Start();
        estimate = Staircase.Apply(estimate, Outcome.Right, 2);
        estimate = Staircase.Apply(estimate, Outcome.Right, 3);
        Assert.False(Staircase.ShouldStop(estimate, Rules));
        estimate = Staircase.Apply(estimate, Outcome.Wrong, 4);
        Assert.True(Staircase.ShouldStop(estimate, Rules));
        Assert.True(Staircase.Measured(estimate, Rules));
    }

    [Fact]
    public void A_right_answer_two_levels_above_a_wrong_one_is_not_measured()
    {
        var estimate = new Estimate(3, 5, 3, MaxRight: 4, MinWrong: 2);
        Assert.True(Staircase.Contradicts(estimate));
        Assert.False(Staircase.Measured(estimate, Rules));
    }

    [Fact]
    public void Fewer_than_three_answers_is_not_measured()
    {
        var estimate = Staircase.Apply(Start(), Outcome.Right, 2);
        estimate = Staircase.Apply(estimate, Outcome.Right, 3);
        Assert.False(Staircase.Measured(estimate, Rules));
    }

    [Fact]
    public void A_voided_item_does_not_move_the_estimate()
    {
        var estimate = Staircase.Apply(Start(), Outcome.Voided, 2);
        Assert.Equal(Start(), estimate);
    }

    [Fact]
    public void The_estimate_stays_between_one_and_the_top_rank()
    {
        var estimate = new Estimate(1.2, 4, 0, null, null);
        estimate = Staircase.Apply(estimate, Outcome.Wrong, 1);
        Assert.Equal(1.0, estimate.Theta, 3);
        estimate = new Estimate(3.8, 4, 0, null, null);
        estimate = Staircase.Apply(estimate, Outcome.Right, 4);
        Assert.Equal(4.0, estimate.Theta, 3);
    }
}
