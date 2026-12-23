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

    /// <summary>Reads until Chronicle answers. The token is the only time limit; any other error is thrown at once.</summary>
    internal static async Task<T> Read<T>(Func<Task<T>> read, TimeProvider clock, CancellationToken token)
    {
        while (true)
        {
            try { return await read(); }
            catch (Exception error) when (IsStarting(error)) { await Task.Delay(BetweenAttempts, clock, token); }
        }
    }

    static bool IsStarting(Exception error) => error is ConnectionTimedOut or RpcException { StatusCode: StatusCode.Unavailable };
}
