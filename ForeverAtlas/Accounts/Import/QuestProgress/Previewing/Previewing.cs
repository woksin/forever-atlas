using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Accounts.Import.QuestProgress.Previewing;

/// <summary>Reads only the source character labels and completion counts for confirmation.</summary>
[Command]
public record PreviewQuestProgress([property: NotAudited] string Content)
{
    public Result<QuestProgressPreview, ValidationResult> Provide()
    {
        var result = QuestProgressFile.Parse(Content);
        if (!result.TryGetResult(out var file)) return result.GetError();

        return new QuestProgressPreview(file.Source, [.. file.Characters.OrderBy(character => character.Key, StringComparer.Ordinal)
            .Select(character => new QuestProgressPreviewCharacter(character.Key, character.CompletedQuestIds.Length))]);
    }

    public QuestProgressPreview Handle(QuestProgressPreview preview) => preview;
}

public class PreviewQuestProgressValidator : CommandValidator<PreviewQuestProgress>
{
    public PreviewQuestProgressValidator() =>
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
}

public sealed record QuestProgressPreview(string Source, QuestProgressPreviewCharacter[] Characters);

public sealed record QuestProgressPreviewCharacter(string Key, int CompletedCount);
