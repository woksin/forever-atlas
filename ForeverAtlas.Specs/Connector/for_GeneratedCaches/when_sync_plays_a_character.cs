extern alias connector;

using GeneratedCaches = connector::ForeverAtlas.Connector.GeneratedCaches;

namespace ForeverAtlas.Specs.Connector.for_GeneratedCaches;

[PerFactSpecificationLifecycle]
public class when_sync_plays_a_character : for_PlayCaches.given.a_player_with_a_running_app
{
    static readonly TimeSpan _wait = TimeSpan.FromMinutes(1);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_try_once_per_interval_whether_or_not_it_succeeds(bool succeeds)
    {
        if (!succeeds) Override = http => Respond(http, 500, string.Empty);
        var caches = new GeneratedCaches(_settings with { PlayCharacter = "Aster" }, CursorPath);

        await caches.RefreshIfDue(_app.Client, TestContext.Current.CancellationToken);
        var requests = _app.Requests.Count;
        // An accepted import refreshes the other caches at once, but not this one.
        await caches.Refresh(_app.Client, TestContext.Current.CancellationToken);
        await caches.RefreshIfDue(_app.Client, TestContext.Current.CancellationToken);

        _app.Requests.Count.ShouldEqual(requests);
        Written().Length.ShouldEqual(succeeds ? _files.Length : 0);
        // Sync wakes for the next try instead of sleeping past it.
        (caches.LimitWait(TimeSpan.FromHours(1)) <= TimeSpan.FromMinutes(_settings.CacheRefreshMinutes)).ShouldBeTrue();
    }

    [Fact]
    public async Task should_ask_the_app_for_nothing_without_a_character()
    {
        var caches = new GeneratedCaches(_settings, CursorPath);

        await caches.RefreshIfDue(_app.Client, TestContext.Current.CancellationToken);

        _app.Requests.ShouldBeEmpty();
        caches.LimitWait(_wait).ShouldEqual(_wait);
    }
}
