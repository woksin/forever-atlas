using System.Globalization;
using System.Text;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Today.Planning;

namespace ForeverAtlas.Advisor.Chat.Evidence;

internal sealed record EgressSection(string Completeness, DateTimeOffset? ObservedAt);
internal sealed record EgressCharacter(string Ref, string? Name, int? Level, DateTimeOffset ObservedAt, bool IsDemo,
    EgressSection Bags, EgressSection Bank, EgressSection Currency);
internal sealed record EgressInventory(string Ref, string? Name, EgressSection Bags, EgressSection Bank, bool IsDemo);
internal sealed record EgressImport(DateTimeOffset ExportedAt, DateTimeOffset ImportedAt, int CharacterCount, bool IsDemo, string Source);
internal sealed record EgressPage<T>(string Source, T[] Items, int? NextPage, bool HasMore);

internal sealed record EgressActivity(string Id, int Rank, string Kind, string Module, string ReasonCode, int Minutes,
    string Confidence, string Eligibility, DateTimeOffset? Deadline, string? CharacterRef, string? Title, EgressEvidence[] Evidence);
internal sealed record EgressEvidence(string Id, string Source, string FactType, DateTimeOffset? ObservedAt, bool IsFixture, bool IsStale);

internal static class Egress
{
    public static EgressCharacter Character(CharacterObservation row, string reference, bool includeName) =>
        new(reference, includeName ? Clean(row.Name) : null, row.Level, row.ObservedAt, row.IsDemo,
            Section(row.Bags), Section(row.Bank), Section(row.Currency));

    public static EgressInventory Inventory(InventoryObservation row, string reference, bool includeName) =>
        new(reference, includeName ? Clean(row.Name) : null, Section(row.Bags), Section(row.Bank), row.IsDemo);

    public static EgressImport Import(ImportObservation row) =>
        new(row.ExportedAt, row.ImportedAt, row.CharacterCount, row.IsDemo, Clean(WorkspaceReads.ImportSource));

    public static EgressPage<TOutput> Page<TInput, TOutput>(ToolPage<TInput> page, Func<TInput, TOutput> map) =>
        new(Clean(page.Source), [.. page.Items.Select(map)], page.NextPage, page.HasMore);

    public static EgressActivity Activity(string id, RankedActivity activity, string? reference, bool includeTitle, EgressEvidence[] evidence) =>
        new(Clean(id), activity.Rank, Clean(activity.Kind), Clean(activity.Module), Clean(activity.ReasonCode), activity.Minutes,
            Clean(activity.Confidence), Clean(activity.Eligibility), activity.Deadline, reference, includeTitle ? Clean(activity.Title) : null, evidence);

    public static EgressEvidence Evidence(string id, EvidenceRef evidence) =>
        new(Clean(id), Clean(evidence.Source), Clean(evidence.FactType), evidence.ObservedAt, evidence.IsFixture, evidence.IsStale);

    public static string Clean(string value, int max = 64)
    {
        var cleaned = new StringBuilder();
        var space = false;
        foreach (var rune in value.EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format) continue;
            if (Rune.IsWhiteSpace(rune))
            {
                space = cleaned.Length > 0;
                continue;
            }
            if (cleaned.Length + rune.Utf16SequenceLength + (space ? 1 : 0) > max) break;
            if (space) cleaned.Append(' ');
            cleaned.Append(rune.ToString());
            space = false;
        }
        return cleaned.ToString();
    }

    static EgressSection Section(SectionObservation section) => new(Clean(section.Completeness), section.ObservedAt);
}
