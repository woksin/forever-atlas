using Cratis.Chronicle.Events;
using ForeverAtlas.Recap.TimeCapsules;
using ForeverAtlas.Recap.TimeCapsules.Discarding;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Recap.TimeCapsules.for_TimeCapsuleBook;

public class when_removing_capsules
{
    readonly CapsuleWorkspace _workspace = new();

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void should_remove_the_discarded_capsule_without_removing_its_neighbour(int offset)
    {
        var discard = Capsule(offset);
        var keep = Capsule(1);
        var context = EventContext.EmptyWithEventSourceId(_workspace.Id);
        var book = TimeCapsuleBook.Reduce(new TimeCapsuleSealed(keep), TimeCapsuleBook.Reduce(new TimeCapsuleSealed(discard), null, context), context);

        var discarded = new DiscardTimeCapsule(_workspace.Id, discard.Id).Handle(_workspace.Contents, book).AsT0;

        Assert.Equal(keep, Assert.Single(TimeCapsuleBook.Reduce(discarded, book)!.Capsules));
    }

    [Fact]
    public void should_clear_the_book_when_its_workspace_is_deleted()
    {
        var book = TimeCapsuleBook.Reduce(new TimeCapsuleSealed(Capsule(1)), null, EventContext.EmptyWithEventSourceId(_workspace.Id));

        Assert.Null(TimeCapsuleBook.Reduce(new WorkspaceDeleted(), book));
    }

    static TimeCapsule Capsule(int days) => new(new(Guid.NewGuid()), new("A note"), CapsuleWorkspace.Today.AddDays(days), null);
}
