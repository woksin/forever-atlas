namespace ForeverAtlas.Market.Providers;

/// <summary>
/// The outcome of a provider call: a value, or a classified failure. Providers do not throw for expected failures.
/// </summary>
public record ProviderResult<T>(T? Value, string? FailureClass, string? Reason)
{
    public bool IsSuccess => FailureClass is null;

    public static ProviderResult<T> Success(T value) => new(value, null, null);

    public static ProviderResult<T> Failure(string failureClass, string reason) => new(default, failureClass, reason);
}
