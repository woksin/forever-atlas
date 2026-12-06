// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Statement;

namespace ForeverAtlas.Market.Opportunities.Plans;

internal static class OpportunityLedgerCash
{
    internal static bool IsKey(string? id) => CashFlowKeys.IsValid(id) ||
        (id is { Length: 37 } && id.StartsWith("gdkp:", StringComparison.Ordinal) &&
         Guid.TryParseExact(id[5..], "N", out var entry) && id == CashFlowKeys.Gdkp(entry));

    internal static bool CanAttribute(LedgerLine line) => LedgerMath.IsCounted(line) && line.Category != LedgerCategory.Deposits;
}
