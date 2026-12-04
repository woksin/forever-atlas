using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Accounts.Import.Upload;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.Portable;

[Command]
public record PreviewPortableExport(WorkspaceId WorkspaceId, [property: NotAudited] AccountExport Export)
{
    public async Task<Result<ImportPreview, ValidationResult>> Handle(ForeverAtlasDbContext db, CancellationToken cancellationToken)
    {
        var validation = await new ImportAccountExportValidator().ValidateAsync(new(WorkspaceId, Export), cancellationToken);
        if (!validation.IsValid)
            return ValidationResult.Error("The file is not a supported canonical account export.", [nameof(Export)]);
        return await ImportPreview.Build(WorkspaceId, Export, "Portable JSON", [], db, cancellationToken);
    }
}
