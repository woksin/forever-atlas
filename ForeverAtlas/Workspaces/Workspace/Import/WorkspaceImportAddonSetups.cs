// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json.Serialization;
using ForeverAtlas.Settings.SetupVault;
using ForeverAtlas.Settings.SetupVault.Listing;

namespace ForeverAtlas.Workspaces.Workspace.Import;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AddonSetupExport(Guid Id, AddonSetupDetails Details)
{
    internal static AddonSetupExport[]? From(AddonSetupVault? vault) => vault?.Entries is { Length: > 0 } entries
        ? [.. entries.OrderBy(entry => entry.Id).Select(entry => new AddonSetupExport(entry.Id, entry.Details))] : null;

    internal static bool Valid(AddonSetupExport[] entries) => entries.Length <= AddonSetupDetails.MaximumEntries &&
        entries.All(entry => entry is { Id: var id } && id != Guid.Empty && entry.Details?.IsValid() == true) &&
        entries.Select(entry => entry.Id).Distinct().Count() == entries.Length && AddonSetupDetails.Fits(entries.Select(entry => entry.Details));
}

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddAddonSetupVault()
        {
            if (export.AddonSetupVault is not { Length: > 0 } entries) return null;
            var existing = seed?.AddonSetupVault ?? [];
            if (!AddonSetupExport.Valid(entries) || !AddonSetupExport.Valid([.. existing, .. entries]))
                return $"The addon setup vault section {Invalid}";
            foreach (var entry in entries)
                Events.Add(new(workspace, new AddonSetupRestored(workspace, entry.Id, entry.Details)));
            Sections.Add(new(WorkspaceImportSections.AddonSetupVault, entries.Length, 0));
            return null;
        }
    }
}
