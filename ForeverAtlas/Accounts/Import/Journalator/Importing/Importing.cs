using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.AdapterDrift.Reporting;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.Journalator.Importing;

/// <summary>Records only the confirmed source characters' new Journalator rows.</summary>
[Command]
public record ImportJournalatorLog(
    WorkspaceId WorkspaceId,
    [property: NotAudited] string Content,
    JournalatorCharacterChoice[] Choices) : ICanProvideEventSourceId
{
    const int RowsPerEvent = 200;

    public EventSourceId GetEventSourceId() => WorkspaceId is not null ? WorkspaceId : EventSourceId.Unspecified;

    public Result<JournalatorAuctionLogImported[], ValidationResult> Provide(
        WorkspaceContents? workspace, JournalatorLogBook? book, TimeProvider clock)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }

        if (Choices.Any(choice => !workspace.CharacterIds.Contains(choice.CharacterId.Value)))
        {
            return ValidationResult.Error("Choose characters in this workspace.", [nameof(Choices)]);
        }

        var result = JournalatorFile.Parse(Content, WorkspaceId, clock.GetUtcNow());
        if (!result.TryGetResult(out var file)) return result.GetError();

        var sourceCharacters = file.Characters.ToDictionary(character => character.Key, StringComparer.Ordinal);
        if (Choices.Any(choice => !sourceCharacters.ContainsKey(choice.SourceKey)))
        {
            return ValidationResult.Error("A confirmed character is not in this Journalator file. Preview the file again.", [nameof(Choices)]);
        }

        var known = book?.Logs ?? [];
        if (Choices.Any(choice => known.Any(log => (log.SourceCharacterKey == choice.SourceKey) != (log.CharacterId == choice.CharacterId))))
        {
            return ValidationResult.Error("Keep the existing Journalator character mapping for this workspace.", [nameof(Choices)]);
        }

        var knownKeys = known.SelectMany(log => log.Rows).Select(row => row.Key).ToHashSet();
        var events = Choices.SelectMany(choice => sourceCharacters[choice.SourceKey].Rows
            .Where(row => !knownKeys.Contains(row.Key)).Chunk(RowsPerEvent)
            .Select(rows => new JournalatorAuctionLogImported(JournalatorFile.Source, choice.SourceKey, choice.CharacterId, rows))).ToArray();
        return knownKeys.Count + events.Sum(imported => imported.Rows.Length) > JournalatorFile.MaxRows
            ? ValidationResult.Error($"The workspace can hold at most {JournalatorFile.MaxRows:N0} Journalator rows.", [nameof(Content)])
            : events;
    }

    public IEnumerable<EventForEventSourceId> Handle(JournalatorAuctionLogImported[] imports) => imports.Length == 0 ? [] :
        imports.Select(imported => new EventForEventSourceId(WorkspaceId, imported))
            .Append(new(WorkspaceId, new PinnedAdapterImportAccepted("journalator")));
}

public sealed record JournalatorCharacterChoice(string SourceKey, CharacterId CharacterId);

public class ImportJournalatorLogValidator : CommandValidator<ImportJournalatorLog>
{
    public ImportJournalatorLogValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(JournalatorFile.MaxInputBytes);
        RuleFor(command => command.Choices).NotNull().Must(choices => choices is { Length: >= 1 and <= JournalatorFile.MaxCharacters })
            .WithMessage("Confirm 1 to 200 characters.")
            .DependentRules(() =>
            {
                RuleForEach(command => command.Choices).NotNull().ChildRules(choice =>
                {
                    choice.RuleFor(value => value.SourceKey).NotEmpty().Length(32);
                    choice.RuleFor(value => value.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
                });
                RuleFor(command => command.Choices).Must(UniqueChoices).WithMessage("Choose each source and workspace character only once.");
            });
    }

    static bool UniqueChoices(JournalatorCharacterChoice[] choices) =>
        choices.All(choice => choice is not null) && choices.DistinctBy(choice => choice.SourceKey).Count() == choices.Length &&
        choices.DistinctBy(choice => choice.CharacterId).Count() == choices.Length;
}
