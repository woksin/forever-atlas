using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.AdapterDrift.Reporting;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Farming.GatherMate.Density;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.GatherMate.Importing;

[Command]
public record ImportGatherMateNodes(WorkspaceId WorkspaceId, [property: NotAudited] string Content) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null ? WorkspaceId : EventSourceId.Unspecified;

    public Result<GatherMateNodeSnapshot, ValidationResult> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }

        return GatherMateFile.Parse(Content);
    }

    public IEnumerable<EventForEventSourceId> Handle(GatherMateNodeSnapshot snapshot, GatherMateDensity? current) =>
        current?.Snapshot.Fingerprint == snapshot.Fingerprint ? [] :
        [
            new(WorkspaceId, new GatherMateNodesImported(snapshot.Fingerprint, snapshot.Nodes)),
            new(WorkspaceId, new PinnedAdapterImportAccepted("gathermate2"))
        ];
}

public class ImportGatherMateNodesValidator : CommandValidator<ImportGatherMateNodes>
{
    public ImportGatherMateNodesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("gathermate-nodes-imported")]
public record GatherMateNodesImported(string Fingerprint, GatherMateNode[] Nodes);

public record GatherMateNodeSnapshot(string Fingerprint, GatherMateNode[] Nodes);
