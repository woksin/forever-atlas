using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using RxSubject = System.Reactive.Subjects.Subject;

namespace ForeverAtlas.Groups.Council;

// Says only that a workspace's private profiles changed. It never carries a member or profile contents.
public sealed class CouncilProfileChanges
{
    readonly ISubject<Guid> _changed = RxSubject.Synchronize(new Subject<Guid>());

    // Observers run on another thread, so a slow or failing one cannot hold up or fail a committed write.
    internal IObservable<Unit> In(Guid workspace) =>
        _changed.Where(changed => changed == workspace).Select(_ => Unit.Default).ObserveOn(TaskPoolScheduler.Default);

    internal void Publish(Guid workspace) => _changed.OnNext(workspace);
}
