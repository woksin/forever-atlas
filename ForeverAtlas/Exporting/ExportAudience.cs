namespace ForeverAtlas.Exporting;

/// <summary>The intended destination of a supported export, independent of source redistribution rights.</summary>
public enum ExportAudience
{
    Private,
    Shareable,
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class ExportAudienceAttribute(ExportAudience audience) : Attribute
{
    public ExportAudience Audience { get; } = audience;
}
