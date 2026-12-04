namespace ForeverAtlas.Content;

/// <summary>
/// Review state of a content fact. A fact is <see cref="Tentative"/> until a human verifies it.
/// </summary>
public enum ContentFactStatus
{
    Tentative,
    Confirmed,
    Rescheduled,
    Cancelled,
    Rejected
}

public static class ContentFactStatusExtensions
{
    /// <summary>
    /// Whether a fact in this state may drive plans and forecasts. Tentative, rejected and cancelled facts never do.
    /// </summary>
    /// <param name="status">The status to check.</param>
    /// <returns>True for verified facts, including rescheduled ones.</returns>
    public static bool DrivesPlans(this ContentFactStatus status) => status is ContentFactStatus.Confirmed or ContentFactStatus.Rescheduled;
}
