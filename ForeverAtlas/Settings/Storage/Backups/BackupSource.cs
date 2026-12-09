using Cratis.Types;
using ForeverAtlas.Workspaces.Workspace.Backup;
// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Accounts.Import.Stress;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;
using Microsoft.Extensions.Options;
using JsonOptions = Microsoft.AspNetCore.Mvc.JsonOptions;

namespace ForeverAtlas.Settings.Storage.Backups;

internal sealed class BackupSource(
    IEventStore store, ForeverAtlasDbContext db, TimeProvider clock,
    IOptions<JsonOptions> json, MarketProviderRegistry providers, IInstancesOf<IWorkspaceBackupSection> sections)
{
    readonly WorkspaceExportReader _reader = new(db, store.ReadModels, clock, json.Value.JsonSerializerOptions, sections);
    readonly RetiredSources _retired = new(store);
    readonly FarmSessionBackupReader _sessions = new(store.EventLog, store.EventTypes);

    internal static async Task<BackupSource> Resolve(IServiceProvider services, CancellationToken token, bool beforeStartup = false)
    {
        var chronicle = services.GetRequiredService<IChronicleClient>();
        // Before the host starts, do not register or migrate artifacts. Read the already-provisioned installation.
        var mode = beforeStartup ? RegistrationMode.AtDeployment : chronicle.Options.RegistrationMode;
        var options = services.GetRequiredService<IOptions<ChronicleAspNetCoreOptions>>().Value;
        var store = await chronicle.GetEventStore(options.EventStore, EventStoreNamespaceName.Default, mode).WaitAsync(token);
        return new(store, services.GetRequiredService<ForeverAtlasDbContext>(), services.GetRequiredService<TimeProvider>(),
            services.GetRequiredService<IOptions<JsonOptions>>(), services.GetRequiredService<MarketProviderRegistry>(), services.GetRequiredService<IInstancesOf<IWorkspaceBackupSection>>());
    }

    internal Task<bool> IsRetired(Guid workspace) => _retired.IsRetired(new WorkspaceId(workspace));

    // Enumerate durable creation records, not an eventually consistent workspace list. A missing projection must
    // make the attempt fail, not allow an incomplete version checkpoint to be stamped as successful.
    internal async Task<Guid[]> Workspaces(CancellationToken token)
    {
        var created = store.EventTypes.GetEventTypeFor(typeof(WorkspaceCreated));
        var workspaces = new HashSet<Guid>();
        EventSequenceNumber? next = EventSequenceNumber.First;
        do
        {
            var page = await store.EventLog.GetPage(EventSequencePageRequest.Forward(next, 256, new(EventTypes: [created])), token);
            foreach (var entry in page.Events.Where(entry => entry.Content is WorkspaceCreated { IsDemo: false }))
            {
                if (!Guid.TryParse(entry.Context.EventSourceId.Value, out var workspace)) throw new InvalidDataException();
                if (!StressWorkspace.Is(workspace) && !await IsRetired(workspace).WaitAsync(token)) workspaces.Add(workspace);
            }
            next = page.Next;
        }
        while (next is not null);
        return [.. workspaces];
    }

    internal async Task<byte[]?> Capture(Guid workspace, CancellationToken token)
    {
        if ((await _reader.OverLimitAsync(workspace, token, _sessions, BackupAudience.StoredBackup)).Length != 0) return null;
        var read = await _reader.ReadAsync(workspace, token, _sessions, includeAddonSetupVault: true);
        if (read.OverLimit.Length != 0 || read.Export is not { IsDemo: false } export || !WorkspaceBackupFile.HasConsistentReferences(export))
            return null;

        var options = json.Value.JsonSerializerOptions;
        var bytes = WorkspaceBackupFile.Encode(export, options);
        if (bytes.Length > WorkspaceImportFile.MaxBytes || WorkspaceImportFile.Read(Encoding.UTF8.GetString(bytes), options, out _, sections) is not { } parsed ||
            WorkspaceImportPlan.Build(parsed, WorkspaceImportReading.PreviewName, out _, providers) is null) return null;
        return bytes;
    }
}
