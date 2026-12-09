using System.Text.Json;
using ForeverAtlas.Security;
using ForeverAtlas.Security.Pairing;

namespace ForeverAtlas.Settings.Blizzard.Probing;

[Command]
public sealed record RunBlizzardProbe
{
    public Task<BlizzardProbeRun> Handle(BlizzardProbe probe, IHttpContextAccessor requests, CancellationToken token) =>
        PairingProtocol.CanManage(requests.HttpContext, write: true) && LocalSession.HasRequestHeader(requests.HttpContext!.Request)
            ? probe.Run(token) : Task.FromResult(new BlizzardProbeRun(false));
}

public sealed record BlizzardProbeRun(bool Completed);

// Installation diagnostics, not workspace state. Only fixed paths, namespace hypotheses and coarse status are saved.
public sealed class BlizzardProbe(BlizzardConfiguration configuration, BlizzardClient client, TimeProvider clock) : IDisposable
{
    readonly SemaphoreSlim _singleRun = new(1, 1);
    DateTimeOffset _nextRun;

    internal async Task<BlizzardProbeRun> Run(CancellationToken token)
    {
        if (!configuration.Enabled || !_singleRun.Wait(0)) return new(false);
        try
        {
            if (clock.GetUtcNow() < _nextRun) return new(false);
            _nextRun = clock.GetUtcNow().AddSeconds(30);
            var rows = await Check(token);
            token.ThrowIfCancellationRequested();
            BlizzardFiles.Write(PathForRegion(create: true), JsonSerializer.SerializeToUtf8Bytes(rows));
            return new(true);
        }
        catch (Exception error) when (BlizzardFiles.IsStorageFailure(error)) { return new(false); }
        finally { _singleRun.Release(); }
    }

    internal ProbeObservation[] Read()
    {
        try
        {
            return configuration.Enabled && BlizzardFiles.Read(PathForRegion(create: false)) is { } bytes
                ? JsonSerializer.Deserialize<ProbeObservation[]>(bytes) ?? [] : [];
        }
        catch (Exception error) when (BlizzardFiles.IsStorageFailure(error)) { return []; }
    }

    public void Dispose() => _singleRun.Dispose();

    async Task<ProbeObservation[]> Check(CancellationToken token)
    {
        var grant = await client.ClientCredentials(token);
        var rows = new List<ProbeObservation> { new("oauth.battle.net/token", null, grant.StatusClass, grant.Value is not null, clock.GetUtcNow()) };
        foreach (var (path, space) in Candidates())
        {
            var endpoint = $"{configuration.ApiHost}{path}";
            if (grant.Value is not { } access)
            {
                rows.Add(new(endpoint, space, null, null, null));
                continue;
            }

            var reply = await client.CheckCatalog(path, space, access, token);
            rows.Add(new(endpoint, space, reply.StatusClass, reply.Value is not null, clock.GetUtcNow()));
        }
        return [.. rows];
    }

    (string Path, string Namespace)[] Candidates() =>
    [
        ("/data/wow/item-class/index", $"static-forever-{configuration.Region}"),
        ("/data/wow/profession/index", $"static-forever-{configuration.Region}"),
        ("/data/wow/connected-realm/index", $"dynamic-forever-{configuration.Region}")
    ];

    string PathForRegion(bool create) => BlizzardFiles.PathFor("blizzard-capabilities", $"{configuration.Region}.json", create);
}

internal sealed record ProbeObservation(string Endpoint, string? Namespace, int? StatusClass, bool? Answered, DateTimeOffset? CheckedAt);
