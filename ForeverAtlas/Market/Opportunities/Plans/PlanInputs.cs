// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Opportunities.Candidates;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Opportunities.Plans;

internal static class PlanInputs
{
    internal const int MaxPlans = 500;
    internal const int MaxItemClaims = 20;
    const long MaxBudgetCopper = 9_999_999_999_999;

    internal static bool IsOwned(WorkspaceContents? workspace, WorkspaceId id) =>
        id is not null && id != WorkspaceId.NotSet && workspace is { IsDeleted: false, IsDemo: false } && workspace.Id == id;

    internal static bool IsCandidateKey(string? key, string? strategy = null)
    {
        if (key is not { Length: > 37 and <= 74 } || key[36] != '~') return false;
        var item = key[..36];
        return Guid.TryParseExact(item, "D", out var id) && id != Guid.Empty && id.ToString("D") == item &&
            Enum.TryParse<StrategyType>(key[37..], out var parsed) && Enum.IsDefined(parsed) && parsed.ToString() == key[37..] &&
            (strategy is null || strategy == key[37..]);
    }

    internal static bool IsBudget(long copper) => copper is >= 0 and <= MaxBudgetCopper;

    internal static bool AreClaimsValid(OpportunityItemClaim[]? claims) => claims is { Length: <= MaxItemClaims } &&
        claims.All(claim => claim is { ItemId: > 0, Quantity: > 0 and <= 1_000_000 } && claim.CharacterId != CharacterId.NotSet) &&
        claims.Select(claim => (claim.ItemId, claim.CharacterId)).Distinct().Count() == claims.Length;
}
