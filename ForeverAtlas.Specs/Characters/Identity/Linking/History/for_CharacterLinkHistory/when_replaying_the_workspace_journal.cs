using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Identity.Linking.History;
using ForeverAtlas.Specs.Characters.Identity.Linking.History.given;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Characters.Identity.Linking.History.for_CharacterLinkHistory;

/// <summary>
/// The Recent changes list is built twice from the same stream: from the frozen workspace journal alone, and with the
/// links' source replacing its kinds. Apart from the key the source adds, the rows must be the same.
/// </summary>
public class when_replaying_the_workspace_journal : a_replayed_link_journal
{
    // How many events of the script are replayed, and how many changes of another slice follow them.
    public static TheoryData<string, int, int> Streams => new()
    {
        { "links made, removed, made again and undone, all inside the cap", Script.Length, 0 },
        { "an undo whose marker is the newest event", 8, 0 },
        { "a link removed by hand as the newest event", 4, 0 },
        { "later changes of another slice push the oldest link changes out of the shared cap", Script.Length, 45 },
        { "later changes of another slice push every link change out", Script.Length, RecentChanges.MaximumEntries }
    };

    static RecentChangeRow[] Rows(RecentChanges legacy, CharacterLinkHistory? own)
    {
        var contents = new WorkspaceContents(Workspace, false, [], []);
        if (own is null) return [.. LegacyRecentChangeWindow.Rows(Workspace, legacy, [], [], LegacyRecentChangeWindow.NoKinds, contents, Now)];

        var source = new CharacterLinkChangeSource();
        return [.. LegacyRecentChangeWindow.Rows(
            Workspace, legacy, [], own.ToChanges().Select(change => RecentChangeWindow.InLane(source, change)), source.ReplacesLegacyKinds, contents, Now)];
    }

    // The first member names the case in the runner's output.
    [Theory]
    [MemberData(nameof(Streams))]
    public void should_list_the_rows_the_workspace_journal_listed(string reason, int events, int wantedItemsAfter)
    {
        var (legacy, own, _) = Replay(events, wantedItemsAfter);

        var before = Rows(legacy, null);
        var after = Rows(legacy, own);

        reason.ShouldNotBeNull();
        after.Select(row => row with { Change = null }).SequenceEqual(before).ShouldBeTrue();
        after.Select(row => row.Id).Distinct().Count().ShouldEqual(after.Length);
    }

    [Fact]
    public void should_key_every_link_row_and_no_other()
    {
        var (legacy, own, _) = Replay(Script.Length);
        var replaced = new CharacterLinkChangeSource().ReplacesLegacyKinds;

        Rows(legacy, own).All(row => (row.Change is not null) == replaced.Contains(row.Kind)).ShouldBeTrue();
    }

    [Fact]
    public void should_name_the_alias_as_the_owner_and_the_kept_character_as_the_other()
    {
        var (legacy, own, _) = Replay(1);

        var row = Rows(legacy, own).Single();

        (row.Kind, row.OwnerId, row.OtherCharacterId, row.Change)
            .ShouldEqual((RecentChangeKind.CharacterLinked, (CharacterId?)FirstAlias, (CharacterId?)FirstKept, (string?)"character-linked"));
    }

    [Fact]
    public void should_tag_the_unlinking_two_before_the_marker_as_the_undo()
    {
        var (_, own, _) = Replay(Script.Length);

        (own!.Find(UndoneLink)!.Undone, own.Find(UndoResult)!.UndoOf).ShouldEqual((true, (long?)UndoneLink));
    }

    [Fact]
    public void should_tag_the_undo_when_the_undone_link_is_no_longer_kept()
    {
        var (_, own, _) = Replay(7);
        var trimmed = own! with { Entries = [.. own.Entries.Where(entry => entry.Id != UndoneLink)] };

        trimmed.Undo(UndoneLink, UndoMarker).Find(UndoResult)!.UndoOf.ShouldEqual((long?)UndoneLink);
    }

    [Fact]
    public void should_leave_the_entries_alone_when_the_marker_names_another_slices_change()
    {
        var (_, own, _) = Replay(Script.Length - 1);

        own!.Undo(OtherSlicesChange, OtherSlicesMarker).Entries.SequenceEqual(own.Entries).ShouldBeTrue();
    }

    // The sequence of each link change of the script once all of it is replayed, with what undo can do with it.
    [Theory]
    [InlineData(1, UndoAvailability.Superseded)]
    [InlineData(2, UndoAvailability.Available)]
    [InlineData(4, UndoAvailability.NotSupported)]
    [InlineData(6, UndoAvailability.Available)]
    [InlineData(UndoneLink, UndoAvailability.Undone)]
    [InlineData(UndoResult, UndoAvailability.NotSupported)]
    public void should_offer_undo_only_for_a_link_nothing_later_touched(int change, UndoAvailability expected)
    {
        var (_, own, _) = Replay(Script.Length);

        own!.AvailabilityOf(own.Find(change)!, Now).ShouldEqual(expected);
    }

    [Fact]
    public void should_not_offer_undo_for_a_link_older_than_the_undo_window()
    {
        var (_, own, _) = Replay(2);

        own!.AvailabilityOf(own.Find(2)!, Now.AddDays(8)).ShouldEqual(UndoAvailability.Expired);
    }

    [Fact]
    public void should_show_a_later_member_of_a_group_what_the_earlier_undo_leaves()
    {
        var (_, own, _) = Replay(2);

        var after = own!.After(new CharacterIdentitiesUnlinked(SecondKept, SecondAlias), At(100)).Undo(2, 102);

        (after.AvailabilityOf(after.Find(2)!, Now), after.AvailabilityOf(after.Find(100)!, Now), after.AvailabilityOf(after.Find(1)!, Now))
            .ShouldEqual((UndoAvailability.Undone, UndoAvailability.NotSupported, UndoAvailability.Available));
    }
}
