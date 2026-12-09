using System.Text;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.Preparation;

public record ActiveBuff(int SpellId, string Name, int? RemainingSeconds);

public record ExportedActiveBuffs(int Version, SectionCompleteness Completeness, DateTimeOffset ObservedAt, ActiveBuff[] Buffs)
{
    internal const int CurrentVersion = 1;
    internal const int MaximumBuffs = 40;

    internal bool IsValid() => Version == CurrentVersion && ObservedAt > DateTimeOffset.UnixEpoch &&
        Completeness is SectionCompleteness.Complete or SectionCompleteness.Partial && Buffs is { Length: <= MaximumBuffs } &&
        Buffs.All(buff => buff is not null && buff.SpellId > 0 && BuffEvidence.IsPlain(buff.Name) && buff.RemainingSeconds is null or (>= 0 and <= 604800));
}

public record WorldBuffGain(string Id, int SpellId, string Name, DateTimeOffset At, string? Zone);

public record ExportedPersonalWorldBuffs(int Version, SectionCompleteness Completeness, DateTimeOffset ObservedAt, bool Supported, WorldBuffGain[] Rows)
{
    internal const int CurrentVersion = 1;
    internal const int MaximumRows = 50;

    internal bool IsValid() => Version == CurrentVersion && Completeness == SectionCompleteness.Partial && ObservedAt > DateTimeOffset.UnixEpoch &&
        Rows is { Length: <= MaximumRows } && Rows.All(row => row is not null &&
            BuffEvidence.IsPlain(row.Id) && KnownWorldBuffs.ForSpell(row.SpellId, 1) is not null && BuffEvidence.IsPlain(row.Name) &&
            row.At > DateTimeOffset.UnixEpoch && row.At <= ObservedAt && (row.Zone is null || BuffEvidence.IsPlain(row.Zone))) &&
        Rows.DistinctBy(row => row.Id, StringComparer.Ordinal).Count() == Rows.Length;

    internal ExportedPersonalWorldBuffs Merge(ExportedPersonalWorldBuffs? earlier)
    {
        if (earlier is null) return this;
        var latest = ObservedAt >= earlier.ObservedAt ? this : earlier;
        return latest with
        {
            Rows = [.. earlier.Rows.Concat(Rows).DistinctBy(row => row.Id, StringComparer.Ordinal)
                .OrderByDescending(row => row.At).ThenBy(row => row.Id, StringComparer.Ordinal).Take(MaximumRows)]
        };
    }
}

internal static class BuffEvidence
{
    internal static bool IsPlain(string? text) => !string.IsNullOrWhiteSpace(text) && Encoding.UTF8.GetByteCount(text) <= 128 &&
        !text.Contains('|') && !text.Any(char.IsControl);

    internal static bool CanReadPersonalLog(HttpContext? http) => http is not null &&
        LocalRequest.IsDirectLoopback(http) && LocalRequest.IsSameOrigin(http.Request, requireOrigin: false);

    internal static AccountExport WithoutPersonalLog(AccountExport export) => export with
    {
        Characters = export.Characters.Select(character => character.Sections?.PersonalWorldBuffs is not null
            ? character with { Sections = character.Sections with { PersonalWorldBuffs = null } }
            : character).ToArray()
    };
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("active-buffs-observed")]
public record ActiveBuffsObserved(WorkspaceId WorkspaceId, ImportBatchId BatchId, ExportedActiveBuffs Snapshot);

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("personal-world-buff-gains-observed")]
public record PersonalWorldBuffGainsObserved(WorkspaceId WorkspaceId, ImportBatchId BatchId, ExportedPersonalWorldBuffs Log);
