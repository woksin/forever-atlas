using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.PlannedAlts;
using ForeverAtlas.Characters.PlannedAlts.Linking;
using ForeverAtlas.Characters.PlannedAlts.Planning;
using ForeverAtlas.Characters.PlannedAlts.Removing;
using ForeverAtlas.Characters.PlannedAlts.Revising;
using ForeverAtlas.Characters.PlannedAlts.Shelf;
using ForeverAtlas.Characters.PlannedAlts.Unlinking;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Characters.PlannedAlts;

public class when_replaying_the_planned_alts_shelf
{
    [Fact]
    public void should_keep_revisions_and_links_independent_and_forget_removed_plans()
    {
        var workspace = WorkspaceId.New();
        var plan = new PlannedAltId(Guid.NewGuid());
        var character = CharacterId.New();
        var intent = Intent();
        var revisedIntent = intent with { Purpose = PlannedAltPurpose.Farmer };

        var planned = PlannedAltBook.Reduce(new AltPlanned(workspace, plan, intent), null);
        var linked = PlannedAltBook.Reduce(new PlannedAltLinkedToCharacter(workspace, plan, character), planned);
        var revised = PlannedAltBook.Reduce(new PlannedAltRevised(workspace, plan, revisedIntent), linked);
        var unlinked = PlannedAltBook.Reduce(new PlannedAltUnlinked(workspace, plan), revised);
        var removed = PlannedAltBook.Reduce(new PlannedAltRemoved(workspace, plan), unlinked);

        planned.Entries.Single().ShouldEqual(new(plan, intent));
        revised!.Entries.Single().ShouldEqual(new(plan, revisedIntent, character));
        unlinked!.Entries.Single().ShouldEqual(new(plan, revisedIntent));
        removed!.Entries.ShouldBeEmpty();
        PlannedAltBook.Reduce(new WorkspaceDeleted(), revised).ShouldBeNull();
    }

    [Fact]
    public void should_suggest_only_matching_unclaimed_characters_without_linking_them()
    {
        var workspace = WorkspaceId.New();
        var claimed = CharacterId.New();
        var match = CharacterId.New();
        var intent = Intent();
        var linked = new PlannedAltEntry(new(Guid.NewGuid()), intent, claimed);
        var unlinked = new PlannedAltEntry(new(Guid.NewGuid()), intent);
        CharacterDetail Character(CharacterId id, string @class, string? faction, string? realm = null) => new(id, workspace, new("Name"), @class, "Human",
            10, faction, GameRegion.Unknown, GameRuleset.Unknown, DateTimeOffset.UnixEpoch, false, [],
            ClientBuild: new(default, null, null, null, null, null, realm, null));

        CharacterDetail[] roster = [Character(claimed, "Mage", "Alliance"), Character(match, "MAGE", null),
            Character(CharacterId.New(), "Warrior", "Alliance"), Character(CharacterId.New(), "Mage", "Horde"),
            Character(CharacterId.New(), "Mage", "Alliance", "Tel'Abim")];
        var shelf = PlannedAltMatches.Compose([linked, unlinked], roster, new(workspace, false, [.. roster.Select(character => character.Id.Value)], [])).ToArray();

        shelf[0].CharacterId.ShouldEqual(claimed);
        shelf[0].IsLinkStale.ShouldBeFalse();
        shelf[0].SuggestedMatches.ShouldBeEmpty();
        shelf[1].CharacterId.ShouldBeNull();
        shelf[1].IsLinkStale.ShouldBeFalse();
        shelf[1].SuggestedMatches.Single().Id.ShouldEqual(match);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_keep_a_stale_link_to_a_character_that_was_archived_or_merged(bool merged)
    {
        var workspace = WorkspaceId.New();
        var character = CharacterId.New();
        var plan = new PlannedAltEntry(new(Guid.NewGuid()), Intent(), character);
        var roster = new WorkspaceContents(workspace, false, [character.Value], []);
        var active = new CharacterDetail(character, workspace, new("Quill"), "Mage", "Human", 10, "Alliance", GameRegion.Unknown,
            GameRuleset.Unknown, DateTimeOffset.UnixEpoch, false, []);
        var context = EventContext.EmptyWithEventSourceId(character) with { Occurred = DateTimeOffset.UnixEpoch };
        var retired = merged
            ? CharacterDetail.Reduce(new CharacterIdentityAbsorbed(workspace, CharacterId.New()), active, context)
            : CharacterDetail.Reduce(new CharacterArchived(workspace), active, context);

        var shelf = PlannedAltMatches.Compose([plan], [retired!], roster).Single();

        shelf.IsLinkStale.ShouldBeTrue();
        shelf.CharacterId.ShouldEqual(character);
    }

    static PlannedAltIntent Intent() => new(new("Mage"), new("Human"), new("Alliance"), new("Nordanaar"),
        PlannedAltPurpose.Crafter, new("alchemy"), null, null, null);
}
