// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Connections;
using Grpc.Core;

namespace ForeverAtlas.Settings.Storage.Backups;

/// <summary>
/// Repeats the first read of the event store while Chronicle is still starting. Atlas can start before Chronicle
/// answers, and a restore point that gives up then is missed on every update.
/// </summary>
internal static class ChronicleStart
{
    internal static readonly TimeSpan BetweenAttempts = TimeSpan.FromMilliseconds(500);

    /// <summary>A start without Chronicle is not delayed longer than this.</summary>
    internal static readonly TimeSpan AnswerLimit = TimeSpan.FromSeconds(45);

    /// <summary>The whole startup capture, including the wait. The first reads after a start are slow.</summary>
    internal static readonly TimeSpan CaptureLimit = TimeSpan.FromMinutes(3);

    /// <summary>Reads until Chronicle answers or <see cref="AnswerLimit"/> is reached. Any other error is thrown at once.</summary>
    internal static async Task<T> Read<T>(Func<CancellationToken, Task<T>> read, TimeProvider clock, CancellationToken token)
    {
        using var limit = new CancellationTokenSource(AnswerLimit, clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(limit.Token, token);
        while (true)
        {
            try { return await read(either.Token).WaitAsync(either.Token); }
            catch (Exception error) when (IsStarting(error)) { await Task.Delay(BetweenAttempts, clock, either.Token); }
        }
    }

    // The client disposes its channel and its open calls when it reconnects, so those errors also mean "not yet".
    static bool IsStarting(Exception error) => error is ConnectionTimedOut or ConnectionUnavailable or ObjectDisposedException or
        RpcException { StatusCode: StatusCode.Unavailable or StatusCode.Cancelled or StatusCode.DeadlineExceeded };
}
