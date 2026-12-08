// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using ForeverAtlas.Exporting;
using ForeverAtlas.Security;

namespace ForeverAtlas.Settings.Storage.Backups;

[ReadModel]
[LocalOperation(LocalAccess.Owner)]
public sealed record BackupOverview(BackupPreferences Preferences, RestorePoint[] Points, string? Failure)
{
    [NotAnExport("Reads backup preferences and local restore-point metadata, not backup contents.")]
    public static Task<BackupOverview> GetBackupOverview(WorkspaceBackups backups, CancellationToken cancellationToken) =>
        BackupRequestFailure.Sanitize(() => backups.Overview(cancellationToken), cancellationToken);
}
