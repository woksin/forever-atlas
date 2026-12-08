namespace ForeverAtlas.Today.WelcomeBack.Reading;

/// <summary>The newest observed evidence timestamp the welcome-back offer was based on.</summary>
public record ReturnEvidenceTimestamp(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator ReturnEvidenceTimestamp(string value) => new(value);
}
