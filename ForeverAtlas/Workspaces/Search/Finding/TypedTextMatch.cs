using ForeverAtlas.Progression.EncounterPrep;

namespace ForeverAtlas.Workspaces.Search.Finding;

/// <summary>A local search candidate. Private body text may be matched but never becomes result data.</summary>
internal sealed record TypedText(string Kind, string Key, string Title, string? Body = null, string? Owner = null,
    DateTimeOffset? At = null, bool TitleOnly = false)
{
    internal bool Matches(string word) => TypedTextMatch.Contains(Title, word) || TypedTextMatch.Contains(Body, word);

    public override string ToString() => Kind;
}

internal static class TypedTextMatch
{
    const int SnippetLength = 80;

    internal static SearchHit? Find(TypedText candidate, string term, bool isDemo = false)
    {
        var words = Words(term);
        if (words.Length == 0 || !words.All(candidate.Matches)) return null;

        return candidate.TitleOnly
            ? new(candidate.Key, candidate.Title, null, [], 0, isDemo)
            : new(candidate.Key, candidate.Title, Snippet(candidate.Body, words), [], 0, isDemo,
                NoteOwner: candidate.Owner, NoteAt: candidate.At);
    }

    internal static bool EncounterMatches(EncounterPrepNote note, string term, bool includeBody) =>
        Contains(note.Key.Boss, term) || Contains(note.Key.Instance, term) || Contains(note.Key.Build, term) ||
        (includeBody && Contains(note.Text, term));

    static string? Snippet(string? body, string[] words)
    {
        if (body is null) return null;
        var line = string.Join(' ', Words(body));
        var match = line.IndexOf(string.Join(' ', words), StringComparison.OrdinalIgnoreCase);
        if (match < 0) match = words.Select(word => line.IndexOf(word, StringComparison.OrdinalIgnoreCase)).FirstOrDefault(index => index >= 0, -1);
        if (match < 0) return null;
        if (line.Length <= SnippetLength) return line;

        const int window = SnippetLength - 2;
        var start = Math.Clamp(match - (window - WorkspaceSearch.LongestTerm) / 2, 0, line.Length - window);
        var end = start + window;
        if (char.IsLowSurrogate(line[start])) ++start;
        if (end < line.Length && char.IsLowSurrogate(line[end])) --end;
        return $"{(start > 0 ? "…" : "")}{line[start..end].Trim()}{(end < line.Length ? "…" : "")}";
    }

    static string[] Words(string value) => value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    internal static bool Contains(string? value, string term) => value?.Contains(term, StringComparison.OrdinalIgnoreCase) == true;
}
