using System.Text.Json;

namespace SkillHorizon.Framework.Tests;

/// <summary>ADR-016: sitting answers name a choice id, never a proficiency rank.</summary>
internal static class SittingTestHelpers
{
    internal static Guid ChoiceId(JsonElement item, string label) =>
        item.GetProperty("choices").EnumerateArray()
            .Single(choice => choice.GetProperty("label").GetString() == label)
            .GetProperty("choiceId").GetGuid();

    internal static Guid ChoiceIdForRank(JsonElement item, int rank, string rankOneLabel) =>
        ChoiceId(item, rank switch
        {
            1 => rankOneLabel,
            2 => "Later",
            _ => throw new ArgumentOutOfRangeException(nameof(rank))
        });

    internal static Guid ChoiceIdForGradedRank(JsonElement item, int rank) =>
        ChoiceId(item, rank switch
        {
            1 => "Held",
            2 => "Reached",
            _ => throw new ArgumentOutOfRangeException(nameof(rank))
        });
}