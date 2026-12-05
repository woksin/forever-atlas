using ForeverAtlas.Characters.Preparation;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Accounts.Import.Upload;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.Portable;

[Command]
public record PreviewPortableExport(WorkspaceId WorkspaceId, [property: NotAudited] AccountExport Export)
{
    [Unprotected("Preview is advisory and appends no events; confirmation protects the import decision.")]
    public async Task<Result<ImportPreview, ValidationResult>> Handle(IReadModels rm, CancellationToken cancellationToken, IHttpContextAccessor? requests = null)
    {
        var validation = await new ImportAccountExportValidator().ValidateAsync(new ImportAccountExport(WorkspaceId, Export), cancellationToken);
        if (!validation.IsValid)
            return ValidationResult.Error("The file is not a supported canonical account export.", [nameof(Export)]);
        return await ImportPreview.Build(WorkspaceId, BuffEvidence.CanReadPersonalLog(requests?.HttpContext) ? Export : BuffEvidence.WithoutPersonalLog(Export),
            "Portable JSON", [], rm, cancellationToken);
    }
}
