using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Entries.Voiding;
using ForeverAtlas.Ledger.Gdkp;
using ForeverAtlas.Ledger.Gdkp.History;
using ForeverAtlas.Ledger.Gdkp.Recording;
using ForeverAtlas.Ledger.Gdkp.Removing;
using ForeverAtlas.Ledger.Gdkp.Revising;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Ledger.Gdkp.History.for_GdkpCashUndo;

public class when_deciding_the_undo_of_a_gdkp_change
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly Guid stream = Guid.NewGuid();
    static readonly WorkspaceContents contents = new(workspace, false, [character.Value], []);
    static readonly CharacterDetail member = new(character, workspace, "Fixture", "Mage", "Human", 35, "Alliance",
        GameRegion.Unknown, "PvE", DateTimeOffset.UnixEpoch, false, []);

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(new EventSourceId(stream.ToString())) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    static GdkpCashHistory Recorded(CharacterId? owner) => GdkpCashHistory.Reduce(
        new GdkpCashRecorded(workspace, owner, new("Molten Core"), new("2031-06-01"), CashDirection.Income, new Copper(500)), null, At(3))!;

    static GdkpCashHistory Revised(GdkpCashHistory history, ulong sequence, string raid) => GdkpCashHistory.Reduce(
        new GdkpCashRevised(null, new(raid), new("2031-06-08"), CashDirection.Expense, new Copper(900)), history, At(sequence))!;

    static Task<CharacterDetail?> Active(Guid id) => Task.FromResult<CharacterDetail?>(member);

    static Task<(object? Compensation, UndoProblem? Problem)> Decide(
        GdkpCashHistory history, LedgerEntry? current, Func<Guid, Task<CharacterDetail?>>? read = null, WorkspaceContents? within = null) =>
        GdkpCashUndo.Decide(workspace, within ?? contents, history.Entries[^1], current, read ?? Active);

    [Fact]
    public async Task should_void_the_entry_the_change_recorded()
    {
        var history = Recorded(character);

        var (compensation, problem) = await Decide(history, history.Entry);

        problem.ShouldBeNull();
        compensation.ShouldEqual(new LedgerEntryVoided());
    }

    [Fact]
    public async Task should_write_the_earlier_entry_back_when_the_change_revised_it()
    {
        var history = Revised(Recorded(character), 4, "Blackwing Lair");

        var (compensation, problem) = await Decide(history, history.Entry);

        problem.ShouldBeNull();
        compensation.ShouldEqual(new GdkpCashRevised(character, new("Molten Core"), new("2031-06-01"), CashDirection.Income, new Copper(500)));
    }

    [Fact]
    public async Task should_restore_the_entry_the_change_voided()
    {
        var history = GdkpCashHistory.Reduce(new LedgerEntryVoided(), Recorded(character), At(4))!;

        var (compensation, problem) = await Decide(history, history.Entry);

        problem.ShouldBeNull();
        compensation.ShouldEqual(new GdkpCashUnvoided());
    }

    [Fact]
    public async Task should_refuse_with_the_state_changed_code_when_the_entry_is_not_as_the_change_left_it()
    {
        var history = Revised(Recorded(character), 4, "Blackwing Lair");
        LedgerEntry? gone = null;

        foreach (var current in new[]
        {
            history.Entry with { Amount = new Copper(1) },
            history.Entry with { WorkspaceId = WorkspaceId.New() },
            history.Entry with { Category = LedgerCategory.Other },
            gone
        })
        {
            var (compensation, problem) = await Decide(history, current);

            compensation.ShouldBeNull();
            problem.ShouldEqual(UndoProblem.StateChanged);
        }

        UndoProblem.StateChanged.Code.ShouldEqual("undoStateChanged");
    }

    [Fact]
    public async Task should_refuse_when_the_earlier_character_is_no_longer_active_in_the_workspace()
    {
        var history = Revised(Recorded(character), 4, "Blackwing Lair");
        Func<Guid, Task<CharacterDetail?>>[] reads =
        [
            _ => Task.FromResult<CharacterDetail?>(null),
            _ => Task.FromResult<CharacterDetail?>(member with { RetiredAt = DateTimeOffset.UnixEpoch }),
            _ => Task.FromResult<CharacterDetail?>(member with { WorkspaceId = WorkspaceId.New() })
        ];

        foreach (var read in reads)
            (await Decide(history, history.Entry, read)).Problem.ShouldEqual(UndoProblem.GdkpOwnerGone);
        (await Decide(history, history.Entry, within: contents with { CharacterIds = [] })).Problem.ShouldEqual(UndoProblem.GdkpOwnerGone);
    }

    [Fact]
    public async Task should_not_read_a_character_when_the_earlier_entry_had_none()
    {
        var history = Revised(Recorded(null), 4, "Blackwing Lair");

        var (compensation, problem) = await Decide(history, history.Entry, _ => throw new InvalidOperationException("No character to read."));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new GdkpCashRevised(null, new("Molten Core"), new("2031-06-01"), CashDirection.Income, new Copper(500)));
    }

    [Fact]
    public async Task should_decide_a_later_member_of_a_group_against_what_the_earlier_undo_leaves()
    {
        var history = Revised(Recorded(character), 4, "Blackwing Lair");
        var newest = history.Entries[^1];
        var older = history.Entries[^2];
        var (compensation, _) = await Decide(history, history.Entry);

        var after = history.After(compensation!, 100, DateTimeOffset.UnixEpoch).Undo(newest.Id, 101);
        var (second, problem) = await GdkpCashUndo.Decide(workspace, contents, after.Find(older.Id)!, after.Entry, Active);

        after.AvailabilityOf(after.Find(older.Id)!, DateTimeOffset.UnixEpoch).ShouldEqual(UndoAvailability.Available);
        problem.ShouldBeNull();
        second.ShouldEqual(new LedgerEntryVoided());
    }
}
