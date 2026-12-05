using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.AdapterDrift.Reporting;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.Logging;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Farming.Sessions.ImportingAddon;

[Command]
public record ImportAddonFarmSession(WorkspaceId WorkspaceId, FarmSessionId SessionId, [property: NotAudited] string Content)
    : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => SessionId is not null ? SessionId : EventSourceId.Unspecified;

    public Result<AddonFarmSessionReport, ValidationResult> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }

        var result = AddonSessionFile.Parse(WorkspaceId, Content);
        if (!result.TryGetResult(out var file))
        {
            return result.GetError();
        }

        var selected = file.Sessions.SingleOrDefault(report => report.IdIn(WorkspaceId) == SessionId);
        if (selected is null)
        {
            return ValidationResult.Error("Select a completed session from the preview of this file in this workspace.", [nameof(SessionId)]);
        }
        // A session of a linked alias belongs to the character the player kept (ADR 0160).
        if (selected.CharacterId is { } derived)
        {
            selected = selected with { CharacterId = IdentityRoutes.Resolver(workspace.IdentityRoutes)(derived) };
        }
        if (selected.CharacterId is not null && !selected.HasCharacterIn(workspace))
        {
            return ValidationResult.Error("Import this character's account observations into the workspace first.", [nameof(SessionId)]);
        }

        return selected;
    }

    public IEnumerable<EventForEventSourceId> Handle(FarmSession? existing, AddonFarmSessionReport report) => existing is not null
        ? []
        : LoggedSessionTranslation.Translate(SessionId, WorkspaceId, report.ToLoggedSession(), report.Source, report.SourceSessionKey, lootCapture: report.LootCapture)
            .Concat(report.CoinMovement is { } movement
                ? [new(SessionId, new FarmSessionCoinMovementObserved(movement)) { Occurred = report.EndedAt }]
                : Array.Empty<EventForEventSourceId>())
            .Append(new(WorkspaceId, new PinnedAdapterImportAccepted(report.Source == FarmSessionSource.LootAppraiserReloaded
                ? "lootappraiser-reloaded" : "forever-atlas-addon")));
}

public class ImportAddonFarmSessionValidator : CommandValidator<ImportAddonFarmSession>
{
    public ImportAddonFarmSessionValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.SessionId).NotNull().NotEqual(FarmSessionId.NotSet);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
    }
}
