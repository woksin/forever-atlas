using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Progression.RaidPrep.PlanChecking;

namespace ForeverAtlas.Specs.Progression.RaidPrep.PlanChecking.for_PlanChecker.given;

public class an_assigned_plan : Specification
{
    private protected PlanCheckCharacter character = null!;
    private protected Dictionary<int, ItemInfoObservation> catalog = null!;
    private protected Dictionary<int, PlanStock> holdings = null!;

    void Establish()
    {
        character = new(new(Guid.NewGuid()), "Mage");
        catalog = new();
        holdings = new();
    }

    private protected void Observe(int id, string name, long fresh, bool complete)
    {
        catalog[id] = new(id, DateTimeOffset.UnixEpoch.AddDays(1), name);
        holdings[id] = new(fresh, complete);
    }
}
