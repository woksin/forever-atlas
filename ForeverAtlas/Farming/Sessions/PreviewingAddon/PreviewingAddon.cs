using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Farming.Sessions.ImportingAddon;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Farming.Sessions.PreviewingAddon;

[Command]
public record PreviewAddonFarmSessions(WorkspaceId WorkspaceId, [property: NotAudited] string Content)
{
    [Unprotected("Preview appends nothing; import rereads workspace scope and the selected session under Chronicle protection.")]
    public async Task<Result<AddonFarmSessionPreview, ValidationResult>> Provide(IReadModels readModels, CancellationToken cancellationToken)
    {
        var workspace = await readModels.GetInstanceById<WorkspaceContents>(WorkspaceId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }

        var result = AddonSessionFile.Parse(WorkspaceId, Content);
        if (!result.TryGetResult(out var file))
        {
            return result.GetError();
        }

        var sessions = new List<AddonFarmSessionPreviewRow>();
        foreach (var report in file.Sessions)
        {
            var id = report.IdIn(WorkspaceId);
            var existing = await readModels.GetInstanceById<FarmSession>(id.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
            sessions.Add(new(id, report, report.HasCharacterIn(workspace), existing is not null));
        }

        return new AddonFarmSessionPreview(sessions, file.Warnings);
    }

    public AddonFarmSessionPreview Handle(AddonFarmSessionPreview preview) => preview;
}

public class PreviewAddonFarmSessionsValidator : CommandValidator<PreviewAddonFarmSessions>
{
    public PreviewAddonFarmSessionsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
    }
}

public sealed record AddonFarmSessionPreview(IReadOnlyList<AddonFarmSessionPreviewRow> Sessions, IReadOnlyList<string> Warnings);

public sealed record AddonFarmSessionPreviewRow(FarmSessionId SessionId, AddonFarmSessionReport Report, bool CharacterInWorkspace, bool AlreadyImported);
