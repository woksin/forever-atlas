namespace ForeverAtlas.Recap.Gains;

static class GainsHistory
{
    const int MaximumSnapshots = 64;

    internal static T[] Retain<T>(T[] snapshots, T incoming, Func<T, DateTimeOffset> at, Func<T, T, T> reconcile) where T : class
    {
        var observedAt = at(incoming);
        var existing = snapshots.FirstOrDefault(snapshot => at(snapshot) == observedAt);
        var next = existing is null ? incoming : reconcile(existing, incoming);
        return ReferenceEquals(existing, next) ? snapshots :
            [.. snapshots.Where(snapshot => at(snapshot) != observedAt).Append(next).OrderBy(at).TakeLast(MaximumSnapshots)];
    }
}
