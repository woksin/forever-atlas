using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.GuildPoints.Listing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;
using FluentValidation;

namespace ForeverAtlas.Agenda.GuildPoints.Recording;

[Command]
public record RecordGuildPoints(WorkspaceId WorkspaceId, CharacterId OwnerId, [property: NotAudited] GuildPointBalance Balance) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<GuildPointsRecorded, ValidationResult> Handle(WorkspaceContents? workspace, GuildPointsBook? book,
        [LookUpBy(nameof(OwnerId))] CharacterDetail? owner, TimeProvider clock)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
            return ValidationResult.Error("Choose an active, non-demo workspace.", [nameof(WorkspaceId)]);
        if (owner is not { RetiredAt: null, IsDemo: false } || owner.WorkspaceId != WorkspaceId)
            return ValidationResult.Error("Choose an active character from this workspace.", [nameof(OwnerId)]);
        if (book?.Entries.Length >= GuildPointsBook.MaximumEntries)
            return ValidationResult.Error("This workspace has reached its guild points history limit.", [nameof(Balance)]);

        return new GuildPointsRecorded(Balance.Normalized(), clock.GetUtcNow());
    }
}

public class RecordGuildPointsValidator : CommandValidator<RecordGuildPoints>
{
    public RecordGuildPointsValidator()
    {
        RuleFor(command => command.Balance)
            .Must((command, balance) => balance is not null && balance.IsValid() && balance.OwnerId == command.OwnerId)
            .WithMessage("Enter a guild, point type and valid balance for this character.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("guild-points-recorded")]
public record GuildPointsRecorded(GuildPointBalance Balance, DateTimeOffset TypedAt);
