using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.Journal;

public record JournalNoteId(Guid Value) : ConceptAs<Guid>(Value);

public record JournalNoteText(string Value) : ConceptAs<string>(Value);

public record JournalTag(string Value) : ConceptAs<string>(Value);

public record JournalActivity(string Value) : ConceptAs<string>(Value);

/// <summary>Private text and optional context authored by the player, never observed game data.</summary>
public record JournalNoteDetails(JournalNoteText Text, JournalTag[] Tags, FarmSessionId? SessionId, JournalActivity? Activity)
{
    public const int MaxTextLength = 4000;
    public const int MaxTags = 10;
    public const int MaxTagLength = 32;
    public const int MaxActivityLength = 120;

    internal static bool IsValid(JournalNoteDetails? details) => details is { Text.Value.Length: <= MaxTextLength, Tags.Length: <= MaxTags } &&
        !string.IsNullOrWhiteSpace(details.Text.Value) && !details.Text.Value.Any(value => char.IsControl(value) && value is not ('\r' or '\n' or '\t')) &&
        details.Tags.All(tag => tag is { Value.Length: <= MaxTagLength } && !string.IsNullOrWhiteSpace(tag.Value) && !tag.Value.Contains(',') && !tag.Value.Any(char.IsControl)) &&
        (details.SessionId is null || details.SessionId.Value != Guid.Empty) &&
        (details.Activity is null || details.Activity is { Value.Length: <= MaxActivityLength } && !details.Activity.Value.Any(char.IsControl));

    internal JournalNoteDetails Normalized() => this with
    {
        Text = new(Text.Value.ReplaceLineEndings("\n").Trim()),
        Tags = [.. Tags.Select(tag => new JournalTag(tag.Value.Trim())).DistinctBy(tag => tag.Value, StringComparer.OrdinalIgnoreCase)],
        Activity = Activity is { Value: var activity } && !string.IsNullOrWhiteSpace(activity) ? new(activity.Trim()) : null
    };

    internal bool Matches(JournalNoteDetails other) =>
        Text == other.Text && Activity == other.Activity && SessionId == other.SessionId && Tags.SequenceEqual(other.Tags);

    internal async Task<bool> CanAttachToSession(WorkspaceId workspaceId, CharacterId characterId, IDecisionReads reads) =>
        SessionId is null || (await reads.Get<FarmSession>(SessionId.Value)).Instance is { IsSample: false } session &&
            session.WorkspaceId == workspaceId && session.CharacterId == characterId;
}
