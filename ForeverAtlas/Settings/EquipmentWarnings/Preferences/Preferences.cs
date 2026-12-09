using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Settings.EquipmentWarnings.Preferences;

/// <summary>Sets the equipment-warning policy used by group run prep. Legacy migration may only fill an unset policy.</summary>
[Command]
public record SetEquipmentWarnings(WorkspaceId WorkspaceId, RepairThresholdPercent RepairThreshold, EnchantSlot[] EnchantSlots, bool OnlyIfUnset)
{
    public Result<IEnumerable<EquipmentWarningsSet>, ValidationResult> Handle(WorkspaceContents? workspace, EquipmentWarningSettings? current)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        var slots = EnchantSlots.Select(slot => slot.Value).Distinct().Order().ToArray();
        var repairThreshold = RepairThreshold?.Value ?? 0;
        var unchanged = current is not null && (OnlyIfUnset || current.RepairThreshold == repairThreshold && current.EnchantSlots.SequenceEqual(slots));
        return Result<IEnumerable<EquipmentWarningsSet>, ValidationResult>.Success(unchanged ? [] : [new(repairThreshold, slots, OnlyIfUnset: OnlyIfUnset)]);
    }
}

public class SetEquipmentWarningsValidator : CommandValidator<SetEquipmentWarnings>
{
    public SetEquipmentWarningsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.RepairThreshold == null ? 0 : command.RepairThreshold.Value)
            .InclusiveBetween(0, 100)
            .OverridePropertyName(nameof(SetEquipmentWarnings.RepairThreshold));
        RuleFor(command => command.EnchantSlots).NotNull().Must(slots => slots is { Length: <= 31 });
        RuleForEach(command => command.EnchantSlots == null ? null : command.EnchantSlots.Select(slot => slot == null ? -1 : slot.Value))
            .InclusiveBetween(0, 30)
            .OverridePropertyName(nameof(SetEquipmentWarnings.EnchantSlots));
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("equipment-warnings-set")]
public record EquipmentWarningsSet(int RepairThreshold, int[] EnchantSlots, bool OnlyIfUnset = false);

/// <summary>The saved policy, or no row when the group-run defaults apply.</summary>
[ReadModel]
public record EquipmentWarningSettings(WorkspaceId Id, int RepairThreshold, int[] EnchantSlots)
{
    public const int DefaultRepairThreshold = 25;

    public static ISubject<IEnumerable<EquipmentWarningSettings>> EquipmentWarningsInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<EquipmentWarningSettings>(setting => setting.Id == workspaceId);

    public static EquipmentWarningSettings Reduce(EquipmentWarningsSet set, EquipmentWarningSettings? current, EventContext context) =>
        set.OnlyIfUnset && current is not null ? current : new(new(Guid.Parse(context.EventSourceId.Value)), set.RepairThreshold, set.EnchantSlots);

    public static EquipmentWarningSettings? Reduce(WorkspaceDeleted deleted, EquipmentWarningSettings? current) => null;
}
