using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Diagnostics.Redaction;
using ForeverAtlas.Market;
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
internal sealed record EgressObservation(string Id, string Tool, string Source, JsonElement Observation);
internal sealed record EgressEvidence(string Id, string Source, string FactType, DateTimeOffset? ObservedAt, bool IsFixture, bool IsStale);

internal static class Egress
{
    // These references are created once per provider document, never persisted or derived from the ID text.
    public static IReadOnlyDictionary<Guid, string> References(IEnumerable<Guid> identities) => identities.Distinct().Order()
        .Select((id, index) => (id, reference: FormattableString.Invariant($"C{index + 1}")))
        .ToDictionary(row => row.id, row => row.reference);

    public static EgressPage<EgressCharacter> Characters(ToolPage<CharacterObservation> page,
        IReadOnlyDictionary<Guid, string> references, bool includeName = false) =>
        Page(page, WorkspaceReads.RosterSource, row => new EgressCharacter(references[row.CharacterId], includeName ? Clean(row.Name) : null,
            row.Level, row.ObservedAt, row.IsDemo, Section(row.Bags), Section(row.Bank), Section(row.Currency)));

    public static EgressPage<EgressInventory> Inventory(ToolPage<InventoryObservation> page,
        IReadOnlyDictionary<Guid, string> references, bool includeName = false) =>
        Page(page, WorkspaceReads.RosterSource, row => new EgressInventory(references[row.CharacterId], includeName ? Clean(row.Name) : null,
            Section(row.Bags), Section(row.Bank), row.IsDemo));

    public static EgressPage<EgressImport> Imports(ToolPage<ImportObservation> page) =>
        Page(page, WorkspaceReads.ImportSource, row => new EgressImport(row.ExportedAt, row.ImportedAt, row.CharacterCount, row.IsDemo, WorkspaceReads.ImportSource));

    static EgressPage<TOutput> Page<TInput, TOutput>(ToolPage<TInput> page, string source, Func<TInput, TOutput> map) =>
        new(source, [.. page.Items.Select(map)], page.NextPage, page.HasMore);

    public static EgressActivity Activity(string id, RankedActivity activity, string? reference, bool includeTitle, EgressEvidence[] evidence) =>
        new(Clean(id), activity.Rank, Clean(activity.Kind), Clean(activity.Module), Clean(activity.ReasonCode), activity.Minutes,
            Clean(activity.Confidence), Clean(activity.Eligibility), activity.Deadline, reference, includeTitle ? Clean(activity.Title.Text) : null, evidence);

    static readonly Regex Label = new(@"\A[\p{L}\p{Nd}][\p{L}\p{Nd} ._()&'-]*\z", RegexOptions.NonBacktracking);
    static readonly Regex SecretLike = new(@"\b(?:bearer|basic|password|passwd|secret|credentials?|tokens?|api[ _-]?key)\b|\b(?:sk|pk|rk)-|\b(?:gh[pousr]_|xox[abprs]-|AIza)|[\p{L}\p{Nd}_-]{20,}",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public static EgressEvidence Evidence(string id, EvidenceRef evidence, bool includeLabel)
    {
        var provenance = evidence.IsFixture ? FactTypes.Fixture : evidence.FactType switch
        {
            FactTypes.Official or FactTypes.Observed or FactTypes.Inferred or FactTypes.Estimated or FactTypes.Community or FactTypes.Manual or FactTypes.Fixture
                => evidence.FactType,
            _ => "unknown"
        };
        var label = includeLabel ? SafeLabel(evidence.Source) : null;
        return new(Clean(id), label ?? provenance, provenance, evidence.ObservedAt, evidence.IsFixture, evidence.IsStale);
    }

    static string? SafeLabel(string label)
    {
        // Check the whole original label before truncation. Only send short, plain provenance labels that need no redaction.
        if (label.Length is 0 or > 64 || !Label.IsMatch(label) || SecretLike.IsMatch(label)) return null;
        return DiagnosticsRedaction.RedactText(label, []) == label ? Clean(label) : null;
    }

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
