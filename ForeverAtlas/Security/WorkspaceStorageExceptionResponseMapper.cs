// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Net;
using Cratis.Arc.Exceptions;
using Grpc.Core;

namespace ForeverAtlas.Security;

/// <summary>Gives callers a bounded retry hint while Chronicle provisions workspace read storage.</summary>
/// <remarks>
/// Arc uses the same mapping for commands, so a command that hits this failure also answers with the hint.
/// It does not mean the command had no effect; the page repeats reads only.
/// </remarks>
public sealed class WorkspaceStorageExceptionResponseMapper : IExceptionResponseMapper
{
    /// <inheritdoc/>
    public bool TryMap(Exception exception, [NotNullWhen(true)] out ExceptionResponse? response)
    {
        response = MapChronicleFailure(exception);
        return response is not null;
    }

    internal static ExceptionResponse? MapChronicleFailure(Exception exception) => exception is RpcException
    {
        StatusCode: StatusCode.Unknown,
        Status.Detail: "Exception was thrown by handler. InvalidOperationException: Read-model storage is not available."
    }
        ? new ExceptionResponse(HttpStatusCode.ServiceUnavailable, "workspace_read_storage_unavailable", new Dictionary<string, string> { ["Retry-After"] = "2" })
        : null;
}
