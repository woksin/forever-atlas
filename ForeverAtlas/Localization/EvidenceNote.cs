namespace ForeverAtlas.Localization;

/// <summary>
/// A sentence the server explains something with. <see cref="Key"/> names the meaning so a page can translate it,
/// <see cref="Text"/> is the complete English sentence and <see cref="Values"/> are the values inserted in it, in order.
/// </summary>
public record EvidenceNote(string Key, string Text, IEnumerable<string> Values);
