using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Workspaces.Workspace.Backup;

internal static class WorkspaceBackupSectionOrder
{
    /// <summary>Orders the sections that own a name, by dependency and then ordinal name. A discovered section whose name the central
    /// code still handles (<paramref name="builtInSections"/>) is inert: it is checked against the legacy table and left out, so the
    /// central code keeps sole ownership until teardown releases the name. A released name needs exactly one owner.</summary>
    internal static IWorkspaceBackupSection[] OrderSections(IEnumerable<IWorkspaceBackupSection> sections, IEnumerable<string> builtInSections)
    {
        var all = sections.ToDictionary(section => section.Name, StringComparer.OrdinalIgnoreCase);
        // Built-in names satisfy dependencies without changing the order of the legacy reader or planner steps.
        var handled = new HashSet<string>(builtInSections, StringComparer.OrdinalIgnoreCase);
        if (all.Keys.FirstOrDefault(WorkspaceBackupLegacy.IsCore) is { } core)
            throw new InvalidOperationException($"The backup section '{core}' uses the name of the workspace envelope.");

        foreach (var inert in all.Values.Where(section => handled.Contains(section.Name)))
            RequireLegacyPosition(inert);
        foreach (var section in all.Values)
            RequireMergeGroups(section);
        var pending = all.Where(pair => !handled.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase);
        RequireOwners(handled, pending);
        foreach (var released in pending.Values)
            WorkspaceImportLimits.RequireOwnedCaps(released.Name, released.CapRules);

        var completed = new HashSet<string>(handled, StringComparer.OrdinalIgnoreCase);
        var ordered = new List<IWorkspaceBackupSection>();
        while (pending.Count != 0)
        {
            var next = pending.Values.Where(section => section.DependsOn.All(completed.Contains)).OrderBy(section => section.Name, StringComparer.Ordinal).FirstOrDefault()
                ?? throw new InvalidOperationException("Unknown or cyclic workspace backup dependency.");
            completed.Add(next.Name);
            ordered.Add(next);
            pending.Remove(next.Name);
        }

        RequireRestoreAfterDependencies(ordered);
        return [.. ordered];
    }

    // An inert section is the future owner of the name, so it must already run exactly where the legacy step runs.
    static void RequireLegacyPosition(IWorkspaceBackupSection section)
    {
        if (WorkspaceBackupLegacy.TryGet(section.Name, out var legacy) && section.Position != legacy)
            throw new InvalidOperationException($"The backup section '{section.Name}' does not sit at its legacy position.");
    }

    // A section without merge groups is either not merged at all (it has a NotMerged slot) or compared by the central code; otherwise the
    // player could never choose its rows. A not-merged section has no choices to make.
    static void RequireMergeGroups(IWorkspaceBackupSection section)
    {
        var central = WorkspaceBackupLegacy.CentralComparisons.Contains(section.Name, StringComparer.OrdinalIgnoreCase);
        var notMerged = section.Position.NotMerged >= 0;
        var groups = section.MergeGroups.Count;
        if (notMerged && groups != 0)
            throw new InvalidOperationException($"The backup section '{section.Name}' is not merged and so declares no merge groups.");
        if (central && groups != 0)
            throw new InvalidOperationException($"The backup section '{section.Name}' is compared by the central code and so declares no merge groups.");
        if (section.MergeGroups.Any(group => (group.Compare ?? section.Position.Compare) < 0))
            throw new InvalidOperationException($"The backup section '{section.Name}' declares merge groups but has no compare slot to run them.");
        if (groups == 0 && !central && !notMerged)
            throw new InvalidOperationException($"The backup section '{section.Name}' declares no merge groups but is neither compared centrally nor not merged.");
    }

    static void RequireOwners(HashSet<string> handled, Dictionary<string, IWorkspaceBackupSection> owners)
    {
        if (WorkspaceBackupLegacy.ReleasableNames.FirstOrDefault(name => !handled.Contains(name) && !owners.ContainsKey(name)) is { } orphan)
            throw new InvalidOperationException($"The backup section '{orphan}' was released from the central code but has no owner.");
        foreach (var group in WorkspaceBackupLegacy.ReleaseGroups)
        {
            var released = group.Count(name => !handled.Contains(name));
            if (released != 0 && released != group.Length)
                throw new InvalidOperationException($"The backup sections {string.Join(", ", group)} share state and must be released together.");
        }
    }

    // Dependencies that are discovered sections or still-legacy names carry a restore position. The envelope does not: it restores
    // first in a merge and late in a new import, and discovered sections have never waited for it.
    static void RequireRestoreAfterDependencies(List<IWorkspaceBackupSection> ordered)
    {
        var positions = ordered.ToDictionary(section => section.Name, section => section.Position, StringComparer.OrdinalIgnoreCase);
        foreach (var section in ordered)
        {
            if (section.Position.Restore < 0) continue;
            foreach (var dependency in section.DependsOn)
            {
                var known = positions.TryGetValue(dependency, out var position) || WorkspaceBackupLegacy.TryGet(dependency, out position);
                if (known && position.Restore >= section.Position.Restore)
                    throw new InvalidOperationException($"The backup section '{section.Name}' restores at or before its dependency '{dependency}'.");
            }
        }
    }
}
