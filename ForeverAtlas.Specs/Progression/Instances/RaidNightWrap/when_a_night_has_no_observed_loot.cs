using ForeverAtlas.Progression.Instances.RaidNightWrap;
using ForeverAtlas.Specs.Progression.Instances.RaidNightWrap.given;

namespace ForeverAtlas.Specs.Progression.Instances.RaidNightWrap;

public class when_a_night_has_no_observed_loot : a_raid_night
{
    RaidNightWrapNight _result = null!;

    void Because()
    {
        var otherCharacter = _night with { CharacterId = new(Guid.NewGuid()), Loot = [new(1, 2, null, null, null)] };
        _result = RaidNightWrapSummary.From([_night, otherCharacter], []).Single().Nights
            .Single(night => night.Cost.CharacterId == _night.CharacterId);
    }

    [Fact] void should_not_have_a_cost_per_item() => _result.CostPerItem.ShouldBeNull();
}
