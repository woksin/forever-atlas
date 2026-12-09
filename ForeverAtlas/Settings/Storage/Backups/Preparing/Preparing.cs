// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;
using Cratis.Arc.Chronicle.ReadModels;
using ForeverAtlas.Exporting;
using ForeverAtlas.Security;

namespace ForeverAtlas.Settings.Storage.Backups.Preparing;

[Command]
[LocalOperation(LocalAccess.Owner)]
[NotAnExport("Writes local restore points without returning any contents.")]
public sealed record PrepareWorkspaceBackups
{
    [Unprotected("Local backup preparation needs durable creation, retirement and session history; it writes restore files, not Chronicle events.")]
    public async Task Handle(WorkspaceBackups backups, CancellationToken cancellationToken)
    {
        using var attempt = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        attempt.CancelAfter(TimeSpan.FromMinutes(4));
        if (!await BackupRequestFailure.Sanitize(() => backups.Prepare(attempt.Token), cancellationToken))
            throw new BackupRequestFailure(HttpStatusCode.Conflict, "backup-prepare-failed");
    }
}
