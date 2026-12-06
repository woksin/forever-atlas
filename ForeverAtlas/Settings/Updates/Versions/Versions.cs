using System.Reflection;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Settings.Updates.Versions;

/// <summary>Reports the running app and supported addon import schema without accessing the network.</summary>
[ReadModel]
public sealed record InstalledVersions(string? App, int Schema)
{
    internal static string? AppVersion { get; } = typeof(InstalledVersions).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+', 2)[0];

    public static InstalledVersions CurrentVersions() => new(AppVersion, ForeverAtlasSavedVariablesNormalizer.SupportedSchema);
}
