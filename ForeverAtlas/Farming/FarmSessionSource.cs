namespace ForeverAtlas.Farming;

/// <summary>
/// Who reported a farm session. Addon telemetry is a proposed extension; see docs/integrations/farm-session-import.md.
/// </summary>
public enum FarmSessionSource
{
    Manual = 0,
    AddonTelemetry = 1
}
