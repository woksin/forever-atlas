// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Connections;
using ForeverAtlas.Settings.Storage.Backups;
using Grpc.Core;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Settings.Storage.Backups.for_ChronicleStart;

[PerFactSpecificationLifecycle]
public class when_reading_before_chronicle_is_ready : Specification
{
    readonly FakeTimeProvider _clock = new();
    int _attempts;

    [Fact]
    public async Task should_read_again_until_chronicle_answers()
    {
        var read = ChronicleStart.Read(
            () => ++_attempts switch
            {
                1 => Task.FromException<string>(new ConnectionTimedOut()),
                2 => Task.FromException<string>(new RpcException(new Status(StatusCode.Unavailable, "Chronicle is not ready."))),
                _ => Task.FromResult("workspaces")
            },
            _clock,
            TestContext.Current.CancellationToken);

        await AdvanceUntilDone(read);

        (await read, _attempts).ShouldEqual(("workspaces", 3));
    }

    [Fact]
    public async Task should_stop_when_the_time_limit_is_reached()
    {
        using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(45), _clock);
        var read = ChronicleStart.Read(() => Task.FromException<string>(new ConnectionTimedOut()), _clock, budget.Token);

        await AdvanceUntilDone(read);

        read.IsCanceled.ShouldBeTrue();
    }

    [Fact]
    public async Task should_fail_at_once_for_another_error()
    {
        var error = await Catch.Exception(() => ChronicleStart.Read(
            () =>
            {
                _attempts++;
                return Task.FromException<string>(new InvalidDataException());
            },
            _clock,
            TestContext.Current.CancellationToken));

        error.ShouldBeOfExactType<InvalidDataException>();
        _attempts.ShouldEqual(1);
    }

    // Continuations run on the thread pool, so the next delay may be registered after an advance.
    async Task AdvanceUntilDone(Task read)
    {
        for (var attempt = 0; attempt < 400 && !read.IsCompleted; attempt++)
        {
            _clock.Advance(ChronicleStart.BetweenAttempts);
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }
    }
}
