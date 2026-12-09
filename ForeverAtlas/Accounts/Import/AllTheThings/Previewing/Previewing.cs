using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.AllTheThings.Importing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.AllTheThings.Previewing;

[Command]
public record PreviewAllTheThings(WorkspaceId WorkspaceId, AccountAlias Account, [property: NotAudited] string Content)
{
    [Unprotected("Preview does not write; import rereads workspace and the file receipt under Chronicle protection.")]
    public async Task<Result<AttPreview, ValidationResult>> Provide(IReadModels readModels, CancellationToken cancellationToken)
    {
        var workspace = await readModels.GetInstanceById<WorkspaceContents>(WorkspaceId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }

        var parsed = AllTheThingsFile.Parse(Content);
        if (!parsed.TryGetResult(out var file)) return parsed.GetError();

        var id = AllTheThingsFile.BatchId(WorkspaceId, Account.Value, Content);
        var receipt = await readModels.GetInstanceById<AttFileReceipt>(id.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        return new AttPreview(Account.Value.Trim(), Counts(file.Account), [.. file.Characters.Select(character => new AttCharacterPreview(
            character.CharacterKey, character.Name, character.Realm, Counts(character.Categories)))], receipt is not null);
    }

    public AttPreview Handle(AttPreview preview) => preview;

    static AttCategoryCount[] Counts(AttCollectionCategory[] categories) =>
        [.. categories.Select(category => new AttCategoryCount(category.Category, category.CollectedIds.Length))];
}

public class PreviewAllTheThingsValidator : CommandValidator<PreviewAllTheThings>
{
    public PreviewAllTheThingsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Account == null ? null : command.Account.Value)
            .Must(AllTheThingsFile.ValidAlias)
            .WithMessage("Enter an account alias of 1 to 80 characters without control characters.")
            .OverridePropertyName(nameof(PreviewAllTheThings.Account));
        RuleFor(command => command.Content).NotEmpty().MaximumLength(AllTheThingsFile.MaxBytes);
    }
}

public sealed record AttPreview(string Account, AttCategoryCount[] AccountCategories, AttCharacterPreview[] Characters, bool AlreadyImported);

public sealed record AttCategoryCount(string Category, int CollectedCount);

public sealed record AttCharacterPreview(string CharacterKey, string? Name, string? Realm, AttCategoryCount[] Categories);
