namespace ForeverAtlas.Progression.Gear.Targets;

public record GearTargetSourceNote(string Value) : ConceptAs<string>(Value)
{
    internal static bool IsValid(string? value) => value is not { Length: > 80 };
}

public record GearTargetGuideLink(string Value) : ConceptAs<string>(Value)
{
    internal const int MaximumLength = 300;

    internal static bool IsValid(string? value) => value is null ||
        (value.Length <= MaximumLength && Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
         uri.IsWellFormedOriginalString() && uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0);
}
