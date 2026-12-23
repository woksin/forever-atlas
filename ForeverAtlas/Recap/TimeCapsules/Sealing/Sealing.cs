using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Recap.TimeCapsules.Sealing;

[Command]
[LocalOperation(LocalAccess.Owner)]
public record SealTimeCapsuleForDate(WorkspaceId WorkspaceId, [property: NotAudited] TimeCapsuleNote Note,
    DateOnly? OpensOn, string TimeZoneId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<TimeCapsuleSealed, ValidationResult> Handle(WorkspaceContents? workspace, TimeCapsuleBook? book, TimeProvider clock)
    {
        var zone = CapsuleRules.FindZone(TimeZoneId) ?? TimeZoneInfo.Utc;
        if (OpensOn is not { } date || date <= CapsuleRules.Day(clock.GetUtcNow(), zone))
            return ValidationResult.Error("Choose a date after today.", [nameof(OpensOn)], reasonDetail: "futureDate");
        return CapsuleSealing.Seal(WorkspaceId, workspace, book, new(new(Guid.NewGuid()), Note, date, null, zone.Id));
    }
}

public class SealTimeCapsuleForDateValidator : CommandValidator<SealTimeCapsuleForDate>
{
    public SealTimeCapsuleForDateValidator() => RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
}

[Command]
[LocalOperation(LocalAccess.Owner)]
public record SealTimeCapsuleForLevel(WorkspaceId WorkspaceId, [property: NotAudited] TimeCapsuleNote Note,
    CharacterId CharacterId, TargetLevel Level) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<TimeCapsuleSealed, ValidationResult>> Handle(WorkspaceContents? workspace, TimeCapsuleBook? book,
        ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (!CapsuleRules.Active(workspace, WorkspaceId)) return CapsuleSealing.Inactive();
        if (Level is not { IsSupported: true })
            return ValidationResult.Error("Choose a level from 1 to 60.", [nameof(Level)], reasonDetail: "invalidLevel");

        var roster = new CapsuleRoster(workspace!);
        var reads = new Dictionary<CharacterId, CapsuleCharacterRead>();
        foreach (var member in roster.Members(CharacterId))
            reads.Add(member, await new ReadCapsuleCharacter(member).Read(pipeline, cancellationToken));

        var evidence = roster.Evidence(CharacterId, member => reads[member]);
        if (evidence is not { Kept.RetiredAt: null })
            return ValidationResult.Error("Choose a character in this workspace.", [nameof(CharacterId)], reasonDetail: "missingCharacter");
        if (evidence.HasReached(Level.Value))
            return ValidationResult.Error("That character has already reached this level.", [nameof(Level)], reasonDetail: "reachedLevel");
        var target = new CapsuleLevelTarget(CharacterId, evidence.Kept.Name.Value, Level.Value);
        return CapsuleSealing.Seal(WorkspaceId, workspace, book, new(new(Guid.NewGuid()), Note, null, target));
    }
}

public class SealTimeCapsuleForLevelValidator : CommandValidator<SealTimeCapsuleForLevel>
{
    public SealTimeCapsuleForLevelValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
    }
}

internal static class CapsuleSealing
{
    internal static ValidationResult Inactive() =>
        ValidationResult.Error("Choose an active, non-demo workspace.", ["WorkspaceId"], reasonDetail: "inactiveWorkspace");

    internal static Result<TimeCapsuleSealed, ValidationResult> Seal(WorkspaceId id, WorkspaceContents? workspace, TimeCapsuleBook? book,
        TimeCapsule proposed)
    {
        if (!CapsuleRules.Active(workspace, id)) return Inactive();
        if (book?.Capsules.Length >= TimeCapsuleBook.MaximumCapsules)
            return ValidationResult.Error("Discard an older capsule before sealing another.", ["WorkspaceId"], reasonDetail: "capsuleLimit");
        var trimmed = new TimeCapsuleNote(proposed.Note?.Value?.Trim() ?? "");
        if (!trimmed.IsValid())
            return ValidationResult.Error("Enter a note of 1 to 1,000 characters.", ["Note"], reasonDetail: "invalidNote");
        return new TimeCapsuleSealed(proposed with { Note = trimmed });
    }
}
