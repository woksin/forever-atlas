using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Settings.Addons.ErrorDigest;

internal static class AddonErrorReportSanitizer
{
    const int MaximumCharacters = 2048;

    // Resolve only server-known names in the selected workspace, including retired/linked characters.
    // Do not persist free text when a complete set of known names cannot be loaded.
    internal static async Task<AddonErrorReport?> Clean(AddonErrorReport report, WorkspaceContents workspace, IReadModels models, CancellationToken cancellationToken)
    {
        if (report.Groups.Length == 0) return report;
        if (workspace.CharacterIds.Length > MaximumCharacters) return null;

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var id in workspace.CharacterIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var character = await models.GetInstanceById<CharacterDetail>(id).WaitAsync(cancellationToken);
            if (character is not { IsDemo: false } || character.WorkspaceId != workspace.Id) return null;
            names.Add(character.Name.Value);
            if (character.AccountAlias is { } alias) names.Add(alias.Value);
        }

        var masking = new AddonErrorMasking(names);
        var groups = report.Groups.Select(group => CleanGroup(group, masking))
            .GroupBy(group => group.Addon, StringComparer.OrdinalIgnoreCase).Select(Merge)
            .OrderByDescending(group => group.Occurrences).ThenBy(group => group.Addon, StringComparer.OrdinalIgnoreCase).ToArray();
        return report with { Groups = groups };
    }

    static AddonErrorGroup CleanGroup(AddonErrorGroup group, AddonErrorMasking masking)
    {
        var addon = group.Addon is { } name && masking.IsAddonFolder(name) && !AddonErrorMasking.CharacterRealm().IsMatch(name) ? name : null;
        return group with
        {
            Addon = addon,
            Version = addon is not null ? masking.Version(group.Version) : null,
            SampleMessage = masking.Apply(group.SampleMessage, AddonErrorReport.MaximumMessage),
            SampleStack = group.SampleStack is { } stack ? masking.Apply(stack, AddonErrorReport.MaximumStack) : null
        };
    }

    // Several redacted folder names can collapse into the same unknown bucket.
    static AddonErrorGroup Merge(IGrouping<string?, AddonErrorGroup> group) => group.MaxBy(row => row.LastSeen)! with
    {
        FirstSeen = group.Min(row => row.FirstSeen),
        Occurrences = group.Sum(row => row.Occurrences)
    };
}
