using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.UpgradeScales.Assigning;
using ForeverAtlas.Progression.Gear.UpgradeScales.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Gear.UpgradeScales;

public record UpgradeScaleBookId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static UpgradeScaleBookId For(WorkspaceId workspaceId) => new(ObservationIdentifier.For("upgrade-scale-book", workspaceId));
}

public record UpgradeScaleId(Guid Value) : ConceptAs<Guid>(Value);

public record UpgradeStatWeight(string Token, decimal Weight);

public record UpgradeScale(UpgradeScaleId Id, string Name, UpgradeStatWeight[] Weights);

public record UpgradeScaleAssignment(CharacterId CharacterId, UpgradeScaleId ScaleId);

[ReadModel]
public record UpgradeScaleBook(UpgradeScaleBookId Id, WorkspaceId WorkspaceId, UpgradeScale[] Scales, UpgradeScaleAssignment[] Assignments)
{
    internal const int MaximumScales = 32;

    public static ISubject<IEnumerable<UpgradeScaleBook>> UpgradeScalesInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<UpgradeScaleBook>(book => book.WorkspaceId == workspaceId);

    internal UpgradeScale? ForCharacter(CharacterId characterId) =>
        Scales.FirstOrDefault(scale => scale.Id == Assignments.FirstOrDefault(assignment => assignment.CharacterId == characterId)?.ScaleId);

    public static UpgradeScaleBook Reduce(UpgradeScaleSaved saved, UpgradeScaleBook? current)
    {
        current ??= new(UpgradeScaleBookId.For(saved.WorkspaceId), saved.WorkspaceId, [], []);
        return current with { Scales = [.. current.Scales.Where(scale => scale.Id != saved.Scale.Id), saved.Scale] };
    }

    public static UpgradeScaleBook? Reduce(UpgradeScaleAssigned assigned, UpgradeScaleBook? current)
    {
        if (current is null) return null;
        var remaining = current.Assignments.Where(assignment => assignment.CharacterId != assigned.CharacterId);
        return current with { Assignments = assigned.ScaleId is null ? [.. remaining] : [.. remaining, new(assigned.CharacterId, assigned.ScaleId)] };
    }

    public static UpgradeScaleBook? Reduce(WorkspaceItemRemoved removed, UpgradeScaleBook? current) => null;
    public static UpgradeScaleBook? Reduce(UpgradeScaleBookRemovedWithWorkspace removed, UpgradeScaleBook? current) => null;
}
