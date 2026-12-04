using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.Importing;

[Command]
public record ImportAccountExport(WorkspaceId WorkspaceId, [property: NotAudited] AccountExport Export) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null && !string.IsNullOrWhiteSpace(Export?.BatchId)
        ? ImportBatchId.For(WorkspaceId, Export.BatchId)
        : EventSourceId.Unspecified;

    public IEnumerable<EventForEventSourceId> Handle(ImportBatch? existing) => existing is not null
        ? []
        : ImportTranslation.Translate(WorkspaceId, Export, isDemo: false);
}

public class ImportAccountExportValidator : CommandValidator<ImportAccountExport>
{
    public ImportAccountExportValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Export).NotNull().DependentRules(() =>
        {
            RuleFor(command => command.Export.SchemaVersion).Equal(1);
            RuleFor(command => command.Export.BatchId).NotEmpty();
            RuleFor(command => command.Export.AccountAlias).NotNull();
            RuleFor(command => command.Export.Source).NotNull();
            RuleFor(command => command.Export.Game).NotNull();
            RuleFor(command => command.Export.Characters)
                .Must(characters => characters is not null && characters.Take(201).Count() is >= 1 and <= 200)
                .WithMessage("An account export must contain 1 to 200 characters.")
                .DependentRules(() => RuleForEach(command => command.Export.Characters).NotNull().ChildRules(character =>
                {
                    character.RuleFor(value => value.SourceCharacterKey).NotNull();
                    character.RuleFor(value => value.Name).NotNull();
                    character.RuleFor(value => value.Sections).NotNull().ChildRules(sections =>
                    {
                        sections.RuleFor(value => value.Bags).Must(ValidInventory);
                        sections.RuleFor(value => value.Bank).Must(ValidInventory);
                        sections.RuleFor(value => value.Equipment).Must(ValidEquipment);
                        sections.RuleFor(value => value.Professions).Must(ValidProfessions);
                        sections.RuleFor(value => value.Currency).Must(ValidCurrency).WithState(_ => "currency-observation");
                    });
                }));
        });
    }

    static bool ValidInventory(ExportedInventory? section) => section is null ||
        (ValidObservation(section.Completeness, section.ObservedAt) && WithinSectionLimit(section.Items) &&
            (section.Items is null || section.Items.All(item => item is { Quantity: >= 0 })));

    static bool ValidEquipment(ExportedEquipment? section) => section is null ||
        (ValidObservation(section.Completeness, section.ObservedAt) && WithinSectionLimit(section.Slots) &&
            (section.Slots is null || section.Slots.All(item => item is not null)));

    static bool ValidProfessions(ExportedProfessions? section) => section is null ||
        (ValidObservation(section.Completeness, section.ObservedAt) && WithinSectionLimit(section.Skills) &&
            (section.Skills is null || section.Skills.All(skill => skill is not null)));

    static bool ValidCurrency(ExportedCurrency? section) => section is null ||
        (ValidObservation(section.Completeness, section.ObservedAt) &&
            (section.Completeness == SectionCompleteness.Complete
                ? section.Copper is { Value: >= 0 }
                : section.Copper is null or { Value: > 0 }));

    static bool ValidObservation(SectionCompleteness completeness, DateTimeOffset? observedAt) =>
        Enum.IsDefined(completeness) && (completeness != SectionCompleteness.Complete || observedAt.HasValue);

    static bool WithinSectionLimit<T>(IEnumerable<T>? values) => values is null || values.Take(5001).Count() <= 5000;
}
