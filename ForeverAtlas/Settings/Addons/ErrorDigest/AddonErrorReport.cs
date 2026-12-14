using System.Text.RegularExpressions;

namespace ForeverAtlas.Settings.Addons.ErrorDigest;

// Persisted in addon-errors-reported; never renumber.
public enum ErrorCaptureState { Unscanned = 0, Missing = 1, Recorded = 2, Unavailable = 3 }

public sealed record AddonErrorGroup(string? Addon, string? Version, DateTimeOffset FirstSeen, DateTimeOffset LastSeen,
    int Occurrences, string SampleMessage, string? SampleStack);

public sealed partial record AddonErrorReport(ErrorCaptureState State, bool Truncated, AddonErrorGroup[] Groups)
{
    public const int MaximumErrors = 100;
    public const int MaximumCounter = 1_000_000;
    public const int MaximumMessage = 320;
    public const int MaximumStack = 1000;
    public const int MaximumVersion = 40;

    internal bool IsValid() => Groups is { Length: <= MaximumErrors } && State switch
    {
        ErrorCaptureState.Recorded => (!Truncated || Groups.Length > 0) && Groups.All(ValidGroup) &&
            Groups.Sum(group => (long)group.Occurrences) <= MaximumCounter * MaximumErrors &&
            Groups.DistinctBy(group => group.Addon, StringComparer.OrdinalIgnoreCase).Count() == Groups.Length,
        ErrorCaptureState.Missing or ErrorCaptureState.Unavailable => !Truncated && Groups.Length == 0,
        _ => false
    };

    static bool ValidGroup(AddonErrorGroup? group) => group is
    {
        Occurrences: > 0 and <= MaximumCounter * MaximumErrors,
        SampleMessage.Length: > 0 and <= MaximumMessage
    } && group.FirstSeen >= DateTimeOffset.UnixEpoch && group.LastSeen >= group.FirstSeen &&
        (group.Addon is null || FolderName().IsMatch(group.Addon)) &&
        (group.Version is null || (group.Addon is not null && group.Version.Length is > 0 and <= MaximumVersion)) &&
        (group.SampleStack is null || group.SampleStack.Length is > 0 and <= MaximumStack);

    [GeneratedRegex(@"\A[!A-Za-z0-9_][A-Za-z0-9_.! \-]{0,63}\z", RegexOptions.CultureInvariant)]
    internal static partial Regex FolderName();
}
