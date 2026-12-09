using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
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
}

[Command, ProtocolOnly]
internal sealed record CheckJournalSessionLink(WorkspaceId WorkspaceId, FarmSessionId SessionId, CharacterId CharacterId)
{
    public bool Handle([LookUpBy(nameof(SessionId))] FarmSessionJournalLinkEligibility? session)
    {
        RequireReadProtection();
        return session?.Allows(WorkspaceId, CharacterId) == true;
    }

    internal async Task<bool> IsAllowed(ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        RequireReadProtection();
        var check = await pipeline.Execute(this, cancellationToken);
        if (!check.IsSuccess)
            throw new JournalSessionLinkCheckFailed(check);
        return check.ResponsePayload is bool allowed
            ? allowed
            : throw new InvalidOperationException("The journal session link check did not return a decision.");
    }

    // Add/Edit and the nested check resolve their effective protection independently.
    static void RequireReadProtection()
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }
    }
}

internal sealed class JournalSessionLinkCheckFailed(CommandResult result) : Exception("The journal session link check failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class JournalSessionLinkCheckFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = (context.Type == typeof(Adding.AddJournalNote) || context.Type == typeof(Editing.EditJournalNote)) &&
            exception is JournalSessionLinkCheckFailed failure ? failure.Result : null;
        return result is not null;
    }
}
