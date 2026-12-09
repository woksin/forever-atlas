// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Net;
using Cratis.Arc.Exceptions;

namespace ForeverAtlas.Settings.Storage.Backups;

internal sealed class BackupRequestFailure(HttpStatusCode status, string code) : Exception(code)
{
    internal ExceptionResponse Response { get; } = new(status, code);

    internal static async Task<T> Sanitize<T>(Func<Task<T>> action, CancellationToken canceled)
    {
        try { return await action(); }
        catch (OperationCanceledException) when (canceled.IsCancellationRequested) { throw new OperationCanceledException(canceled); }
        catch { throw new BackupRequestFailure(HttpStatusCode.ServiceUnavailable, "backup-storage-unavailable"); }
    }
}

internal sealed class BackupRequestFailureMapper : IExceptionResponseMapper
{
    public bool TryMap(Exception exception, [NotNullWhen(true)] out ExceptionResponse? response)
    {
        response = (exception as BackupRequestFailure)?.Response;
        return response is not null;
    }
}
