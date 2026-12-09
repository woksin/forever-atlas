using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.Stress;

/// <summary>
/// The one workspace that may hold the synthetic stress fixture (B-390, ADR 0197). Its identity is fixed and reserved,
/// so the generator can only ever write here, and imports and exports refuse it so its rows never reach a real workspace.
/// </summary>
public static class StressWorkspace
{
    /// <summary>The setting that must be true, in the Development environment only, before the generator answers.</summary>
    public const string EnabledSetting = "ForeverAtlas:StressFixture:Enabled";

    /// <summary>The name every screen shows for the workspace.</summary>
    public const string Name = "Synthetic stress workspace (not real data)";

    /// <summary>The account alias every stress character belongs to.</summary>
    public const string Alias = "synthetic-stress-account";

    /// <summary>The source every stress observation names.</summary>
    public const string Source = "forever-atlas-stress-fixture";

    /// <summary>What a refused import or export tells the player.</summary>
    public const string Refusal = "The synthetic stress workspace holds generated load data only. Choose a real workspace.";

    /// <summary>The reserved workspace identity. Real workspaces get a random identity, so they never collide with it.</summary>
    public static readonly WorkspaceId Id = new(Guid.Parse("57e55000-b390-4000-8000-0000b3900000"));

    /// <summary>Whether a workspace is the stress workspace.</summary>
    /// <param name="workspace">The workspace to check.</param>
    /// <returns>True for the reserved stress workspace.</returns>
    public static bool Is(WorkspaceId? workspace) => workspace is not null && workspace.Value == Id.Value;

    /// <summary>Whether the generator may run: Development only, and only when explicitly switched on.</summary>
    /// <param name="environment">The host environment.</param>
    /// <param name="configuration">The configuration.</param>
    /// <returns>True when both conditions hold.</returns>
    public static bool IsEnabled(IHostEnvironment environment, IConfiguration configuration) =>
        environment.IsDevelopment() && configuration.GetValue<bool>(EnabledSetting);
}
