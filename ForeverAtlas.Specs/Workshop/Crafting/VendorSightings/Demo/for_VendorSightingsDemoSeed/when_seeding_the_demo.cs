using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using ForeverAtlas.Workshop.Crafting.VendorSightings;
using ForeverAtlas.Workshop.Crafting.VendorSightings.Demo;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Specs.Workshop.Crafting.VendorSightings.Demo.for_VendorSightingsDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new VendorSightingsDemoSeed().Seed(context)];

    [Fact] public void should_sit_after_the_inventory_seeds() =>
        new VendorSightingsDemoSeed().Position.ShouldEqual(140);

    [Fact] public void should_record_one_sighting_on_the_tailor_in_the_demo_import() =>
        _events.Select(entry => $"{entry.EventSourceId}|{Sighting(entry).WorkspaceId}|{Sighting(entry).ImportBatchId}").ShouldEqual(new[]
        {
            $"{context.Character(DemoAccountFixture.Aster)}|{workspace}|{context.Batch}"
        });

    [Fact] public void should_observe_the_sample_vendor_two_hours_before_the_anchor() =>
        Sighting(_events[0]).Evidence.ObservedAt.ShouldEqual(anchor.AddHours(-2));

    [Fact] public void should_list_the_three_sample_merchants_in_order() =>
        Sighting(_events[0]).Evidence.Merchants!.Select(merchant => merchant.Vendor).ShouldEqual(new[]
        {
            "Sample cloth merchant", "Sample sewing merchant", "Sample supply merchant"
        });

    [Fact] public void should_offer_silk_cloth_in_bundles_of_five_for_eighty() =>
        Sighting(_events[0]).Evidence.Merchants![0].Items.Select(item => $"{item.ItemId}|{item.PriceCopper}|{item.BundleQuantity}")
            .ShouldEqual(new[] { $"{SilkCloth}|80|5" });

    static RecipeVendorSightingsObserved Sighting(EventForEventSourceId entry) => (RecipeVendorSightingsObserved)entry.Event;
}
