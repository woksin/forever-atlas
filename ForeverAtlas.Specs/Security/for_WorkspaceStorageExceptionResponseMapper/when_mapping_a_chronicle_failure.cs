// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;
using ForeverAtlas.Security;
using Grpc.Core;

namespace ForeverAtlas.Specs.Security.for_WorkspaceStorageExceptionResponseMapper;

[PerFactSpecificationLifecycle]
public class when_mapping_a_chronicle_failure : Specification
{
    const string StorageUnavailable = "Exception was thrown by handler. InvalidOperationException: Read-model storage is not available.";

    [Fact]
    public void should_offer_retry_for_workspace_storage_provisioning()
    {
        var exception = new RpcException(new Status(StatusCode.Unknown, StorageUnavailable));

        var mapped = new WorkspaceStorageExceptionResponseMapper().TryMap(exception, out var response);

        (mapped, response?.StatusCode, response?.ErrorCode, response?.Headers.GetValueOrDefault("Retry-After"))
            .ShouldEqual((true, (HttpStatusCode?)HttpStatusCode.ServiceUnavailable, "workspace_read_storage_unavailable", "2"));
    }

    [Theory]
    [InlineData(StatusCode.Unknown, "Exception was thrown by handler. InvalidOperationException: Something else failed.")]
    [InlineData(StatusCode.Unknown, StorageUnavailable + " Additional details.")]
    [InlineData(StatusCode.Unavailable, StorageUnavailable)]
    public void should_leave_other_rpc_failures_unmapped(StatusCode status, string detail)
    {
        var mapped = new WorkspaceStorageExceptionResponseMapper().TryMap(new RpcException(new Status(status, detail)), out var response);

        (mapped, response).ShouldEqual((false, null));
    }
}
