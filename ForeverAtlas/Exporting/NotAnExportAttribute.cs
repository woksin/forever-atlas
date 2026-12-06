namespace ForeverAtlas.Exporting;

/// <summary>Explains why an endpoint with an export-like route is not an export boundary.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class NotAnExportAttribute(string reason) : Attribute
{
    public string Reason { get; } = reason;
}
