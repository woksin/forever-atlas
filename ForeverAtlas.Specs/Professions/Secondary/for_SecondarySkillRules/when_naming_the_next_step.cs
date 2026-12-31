// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using ForeverAtlas.Professions.Secondary;

namespace ForeverAtlas.Specs.Professions.Secondary.for_SecondarySkillRules;

public class when_naming_the_next_step
{
    // The page fills translated sentences by position, so the order of the values is part of the contract.
    [Theory]
    [InlineData(null, 150, "professions.secondary-skill-unreported", "Expert|225")]
    [InlineData(150, 150, "professions.secondary-at-cap", "Journeyman|Expert|225")]
    [InlineData(149, 150, "professions.secondary-near-cap", "1|Journeyman|Expert|225")]
    [InlineData(80, 150, "professions.secondary-next-rank", "Expert|225|70")]
    [InlineData(80, 160, "professions.secondary-cap-unmatched", "160")]
    public void should_give_the_values_in_the_order_the_translations_use(int? skill, int max, string key, string values)
    {
        var step = SecondarySkillRules.Standing(SecondarySkillRules.Classify("cooking")!, skill, max).NextStep;

        (step.Key, string.Join('|', step.Values)).ShouldEqual((key, values));
    }
}
