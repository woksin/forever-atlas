using System.Text;

namespace ForeverAtlas.Accounts.Import;

public record ExportedTalents(
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    ObservedTalentTab[] Tabs,
    int? UnspentPoints)
{
    public const int MaximumTabs = 8;

    public bool IsValid() => Completeness == SectionCompleteness.Partial && ObservedAt.HasValue &&
        UnspentPoints is null or >= 0 && HasValidTabs() && HasObservation();

    bool HasValidTabs() => Tabs is { Length: <= MaximumTabs } &&
        Tabs.All(tab => tab is not null && tab.IsValid()) && Tabs.DistinctBy(tab => tab.Index).Count() == Tabs.Length;

    bool HasObservation() => UnspentPoints.HasValue || Tabs.Any(tab => tab.Name is not null || tab.Talents.Length > 0);

    internal static bool IsPlainText(string value, int maximum) => value.Length <= maximum &&
        Encoding.UTF8.GetByteCount(value) <= maximum && !string.IsNullOrWhiteSpace(value) && !value.Contains('|') && !value.Any(char.IsControl);
}

public record ObservedTalentTab(
    int Index,
    string? Name,
    int? PointsSpent,
    string? Icon,
    string? Background,
    ObservedTalent[] Talents)
{
    public const int MaximumTalents = 60;

    internal bool IsValid() =>
        Index is >= 1 and <= ExportedTalents.MaximumTabs && PointsSpent is null or >= 0 &&
        HasValidLabels() && HasValidTalents();

    bool HasValidLabels() => (Name is null || ExportedTalents.IsPlainText(Name, 128)) &&
        (Icon is null || ExportedTalents.IsPlainText(Icon, 260)) && (Background is null || ExportedTalents.IsPlainText(Background, 260));

    bool HasValidTalents() => Talents is { Length: <= MaximumTalents } &&
        Talents.All(talent => talent is not null && talent.IsValid()) && Talents.DistinctBy(talent => talent.Index).Count() == Talents.Length;
}

public record ObservedTalent(int Index, string Name, int Tier, int Column, int Rank, int MaxRank)
{
    internal bool IsValid() => Index is >= 1 and <= ObservedTalentTab.MaximumTalents &&
        Name is not null && ExportedTalents.IsPlainText(Name, 128) && Tier > 0 && Column > 0 &&
        MaxRank is >= 1 and <= 20 && Rank >= 0 && Rank <= MaxRank;
}
