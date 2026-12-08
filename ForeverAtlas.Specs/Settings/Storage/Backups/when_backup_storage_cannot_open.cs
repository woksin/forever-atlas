// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;
using ForeverAtlas.Settings.Storage.Backups;
using ForeverAtlas.Settings.Storage.Backups.Preparing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Settings.Storage.Backups;

public class when_backup_storage_cannot_open : Specification
{
    [Theory]
    [InlineData(false, HttpStatusCode.ServiceUnavailable, "backup-storage-unavailable")]
    [InlineData(true, HttpStatusCode.Conflict, "backup-prepare-failed")]
    public async Task should_return_a_safe_failure_for_the_operation(bool prepare, HttpStatusCode status, string code)
    {
        var configuration = new ConfigurationManager { ["Storage:DataDirectory"] = "relative-directory" };
        var backups = new WorkspaceBackups(configuration, Substitute.For<IServiceScopeFactory>(), TimeProvider.System);
        var cancellationToken = TestContext.Current.CancellationToken;
        Func<Task> operation = prepare
            ? () => new PrepareWorkspaceBackups().Handle(backups, cancellationToken)
            : () => BackupOverview.GetBackupOverview(backups, cancellationToken);

        var error = await Catch.Exception(operation);
        var mapper = new BackupRequestFailureMapper();
        var mapped = error is not null && mapper.TryMap(error, out var response) ? response : null;

        mapped.ShouldNotBeNull();
        mapped!.StatusCode.ShouldEqual(status);
        mapped.ErrorCode.ShouldEqual(code);
        error!.InnerException.ShouldBeNull();
    }
}
