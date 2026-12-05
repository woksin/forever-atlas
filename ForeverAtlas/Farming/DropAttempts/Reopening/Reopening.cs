using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Farming.DropAttempts.Tracking;
using ForeverAtlas.Farming.LootLog.Listing;
using ForeverAtlas.Inventory.Holdings;

namespace ForeverAtlas.Farming.DropAttempts.Reopening;

/// <summary>
/// Resumes the hunt. A loot window shows visible loot, not a pickup, so the windows that marked the target
/// obtained are set aside by identity; a later window showing the item marks it again.
/// </summary>
[Command]
public record ReopenDropTarget(DropTargetId TargetId)
{
    public async Task<Result<Dismissal, ValidationResult>> Provide(DropTarget? target, IReadModels rm)
    {
        if (target is null) return ValidationResult.Error("The drop target does not exist.", [nameof(TargetId)]);
        var windows = await rm.Current<LootWindow>(window => window.WorkspaceId == target.WorkspaceId);
        return new Dismissal([.. DropAttemptRules.WindowsShowing(target, windows).Select(window => window.Id.Value)]);
    }

    public DropTargetReopened Handle(Dismissal dismissal) => new(dismissal.LootWindowIds);

    public sealed record Dismissal(Guid[] LootWindowIds);
}

[EventType("drop-target-reopened")]
public record DropTargetReopened(Guid[] DismissedLootWindowIds);
