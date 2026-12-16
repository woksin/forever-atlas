using System.Runtime.CompilerServices;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.Journal.InGame;

internal sealed class QuickNoteReceiptHistory(IEventLog log, IEventTypes eventTypes)
{
    const int PageSize = 128;

    internal IAsyncEnumerable<QuickNoteSourceKey> Restored(WorkspaceId workspace, CancellationToken token) =>
        Read(new(workspace, EventTypes: [Type<QuickNoteReceiptsRestored>()]), token);

    internal IAsyncEnumerable<QuickNoteSourceKey> All(WorkspaceId workspace, CancellationToken token) =>
        Read(new(workspace, EventTypes: [Type<QuickNoteNotedInGame>(), Type<QuickNoteReceiptsRestored>()]), token);

    internal async IAsyncEnumerable<QuickNoteSourceKey> Recorded(WorkspaceId workspace, IEnumerable<QuickNoteSourceKey> keys,
        [EnumeratorCancellation] CancellationToken token)
    {
        foreach (var group in keys.Chunk(PageSize))
        {
            var filter = new EventSequenceFilter(workspace, EventTypes: [Type<QuickNoteNotedInGame>()], Tags: group.Select(key => key.Tag));
            await foreach (var key in Read(filter, token)) yield return key;
        }
    }

    async IAsyncEnumerable<QuickNoteSourceKey> Read(EventSequenceFilter filter, [EnumeratorCancellation] CancellationToken token)
    {
        EventSequenceNumber? next = null;
        do
        {
            var page = await log.GetPage(EventSequencePageRequest.Backward(next, PageSize, filter), token);
            foreach (var key in page.Events.SelectMany(entry => Keys(entry.Content))) yield return key;
            next = page.Next;
        }
        while (next is not null);
    }

    static IEnumerable<QuickNoteSourceKey> Keys(object content) => content switch
    {
        QuickNoteNotedInGame note => [note.SourceKey],
        QuickNoteReceiptsRestored restored => restored.SourceKeys,
        _ => []
    };

    EventType Type<T>() => eventTypes.GetEventTypeFor(typeof(T));
}
