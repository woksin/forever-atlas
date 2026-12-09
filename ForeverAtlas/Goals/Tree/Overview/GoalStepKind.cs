namespace ForeverAtlas.Goals.Tree.Overview;

/// <summary>
/// A next step the app can point at because one of its own screens already holds the detail. A step is a
/// pointer for the player; the app performs nothing in the game.
/// </summary>
public enum GoalStepKind
{
    // Keep the earlier wire values; the overview now emits only the row-level kinds.
    ImportObservation = 0,
    SetGoldGoal = 1,
    ReviewGoldPace = 2,
    FarmGold = 3,
    LevelCharacter = 4,
    EarnReputation = 5,
    RaiseProfession = 6,
    TransferFromCharacter = 7,
    BuyOnMarket = 8,
    CraftInWorkshop = 9,
    AddCollectionTarget = 10,
    PlanCollection = 11,
    MarkDone = 12,
    ShoppingNeed = 13,
    MailRoute = 14,
    RestockTarget = 15,
    Recipe = 16,
    ProductionPlan = 17,
    FarmRoute = 18
}
