namespace ForeverAtlas.Inventory.MailRouting.Planning;

/// <summary>
/// Whether a matched quantity may be mailed. Only <see cref="Ready"/> is a routing; every other state is a
/// reason it is not routed. Append new states at the end.
/// </summary>
public enum MailLineStatus
{
    /// <summary>Observed as not bound, and nothing else stands in the way.</summary>
    Ready = 0,

    /// <summary>The source of the stacks does not say whether they are bound. Not routed; the player checks in game.</summary>
    BindingUnknown = 1,

    /// <summary>Observed as bound to the character, whatever kind of binding the client means. Cannot be mailed; never routed.</summary>
    Soulbound = 2,

    /// <summary>In an imported gear set, so the Sell advisor keeps it too. Never routed.</summary>
    KeptForGearSet = 3,

    /// <summary>Faction, account, region or ruleset of the two characters differ or are unknown.</summary>
    ScopeUnconfirmed = 4,

    /// <summary>The share of the workspace's reserve that stays on this source.</summary>
    KeptForReserve = 5
}
