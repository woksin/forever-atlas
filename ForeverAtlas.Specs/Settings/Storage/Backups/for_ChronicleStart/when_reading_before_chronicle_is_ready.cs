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

    public static TheoryData<Exception> StartingErrors =>
    [
        new ConnectionTimedOut(),
        new ConnectionUnavailable("chronicle://localhost"),
        new ObjectDisposedException("GrpcChannel"),
        new RpcException(new Status(StatusCode.Unavailable, "Chronicle is not ready.")),
        new RpcException(new Status(StatusCode.Cancelled, "gRPC call disposed.")),
        new RpcException(new Status(StatusCode.DeadlineExceeded, string.Empty))
    ];

    [Theory]
    [MemberData(nameof(StartingErrors), DisableDiscoveryEnumeration = true)]
    public async Task should_read_again_until_chronicle_answers(Exception error)
    {
        var read = ChronicleStart.Read(
            _ => ++_attempts == 1 ? Task.FromException<string>(error) : Task.FromResult("workspaces"),
            _clock,
            TestContext.Current.CancellationToken);

        await AdvanceUntilDone(read);

        (await read, _attempts).ShouldEqual(("workspaces", 2));
    }

    [Fact]
    public async Task should_stop_when_chronicle_does_not_answer_in_time()
    {
        var read = ChronicleStart.Read(_ => new TaskCompletionSource<string>().Task, _clock, TestContext.Current.CancellationToken);

        _clock.Advance(ChronicleStart.AnswerLimit - TimeSpan.FromTicks(1));
        read.IsCompleted.ShouldBeFalse();
        _clock.Advance(TimeSpan.FromTicks(1));

        (await Catch.Exception(() => read)).ShouldBeOfExactType<TaskCanceledException>();
    }

    [Fact]
    public async Task should_fail_at_once_for_another_error()
    {
        var error = await Catch.Exception(() => ChronicleStart.Read(
            _ =>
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
