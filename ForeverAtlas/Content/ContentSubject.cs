namespace ForeverAtlas.Content;

/// <summary>
/// A typed reference to something a content fact affects.
/// </summary>
public record ContentSubject(ContentSubjectKind Kind, SubjectKey Key);
