// Frozen legacy reader (D5): no new members.
namespace ForeverAtlas.Workspaces.Changes;

/// <summary>What the player changed. Only player-authored statements appear here; imported observations never do.</summary>
public enum RecentChangeKind
{
    GoalDefined = 1,
    GoalRenamed = 2,
    GoalEdited = 3,
    GoalLinked = 4,
    GoalMarkedDone = 5,

    /// <summary>The done mark was cleared. Not undoable: the time of the earlier mark cannot be restored.</summary>
    GoalMarkCleared = 6,
    GoalArchived = 7,

    /// <summary>Only an undo restores a goal, and the entry an undo creates is never undoable itself.</summary>
    GoalRestored = 8,
    WantedItemAdded = 9,
    WantedItemChanged = 10,
    WantedItemRemoved = 11,

    /// <summary>An edit that changed the deadline. Not undoable: writing the old deadline back would be a new deadline change for alerts.</summary>
    GoalDeadlineChanged = 12,

    // The kinds below are recorded on streams of their own (ADR 0202), except the two character link kinds.
    ReminderCreated = 13,
    ReminderSnoozed = 14,

    /// <summary>The player closed a reminder, or stopped a repeating one.</summary>
    ReminderCompleted = 15,

    /// <summary>An occurrence of a repeating reminder was marked done or skipped.</summary>
    ReminderAdvanced = 16,

    /// <summary>Only an undo puts a reminder back as it was.</summary>
    ReminderPutBack = 17,

    /// <summary>Only the undo of creating a reminder removes it.</summary>
    ReminderRemoved = 18,
    WeekBlockPlaced = 19,
    WeekBlockMoved = 20,
    WeekBlockRemoved = 21,

    /// <summary>Only an undo restores a week block.</summary>
    WeekBlockRestored = 22,
    MailRuleDefined = 23,
    MailRuleUpdated = 24,
    MailRuleRemoved = 25,

    /// <summary>Only an undo restores a mail routing rule.</summary>
    MailRuleRestored = 26,

    /// <summary>An item reserve was set, changed or cleared.</summary>
    ItemReserveSet = 27,
    RestockProfileSaved = 28,

    /// <summary>Only an undo puts a restock profile back as it was.</summary>
    RestockProfilePutBack = 29,
    CharacterRolesSet = 30,
    CharacterArchived = 31,

    /// <summary>Not undoable: archiving again would stamp a new archive time.</summary>
    CharacterRestored = 32,
    CharacterLinked = 33,

    /// <summary>Not undoable: linking again would stamp a new link time.</summary>
    CharacterUnlinked = 34,
    SellKeepAdded = 35,
    SellKeepRemoved = 36,
    GdkpCashRecorded = 37,
    GdkpCashRevised = 38,
    GdkpCashVoided = 39,
    GdkpCashUnvoided = 40,
    PlaceNoteAdded = 41,
    PlaceNoteEdited = 42,
    PlaceNoteRemoved = 43,
    PlaceNoteRestored = 44,
    PvpBonusWeekNoteSet = 45,
    PvpBonusWeekNoteCleared = 46,
    GoldGoalChanged = 47,
    CollectionGoalChanged = 48,
    ReputationGoalChanged = 49,
    GearGoalChanged = 50,
    ReminderCharacterChanged = 51,
    BulkEdit = 52,
    FarmSessionNoteAdded = 53,
    FarmSessionNoteRemoved = 54,
    AuctionFeeAssumptionsChanged = 55,

    /// <summary>A player saved or removed a manual posting rule.</summary>
    AuctionPostingRuleChanged = 56,
    JournalNoteAdded = 57,
    JournalNoteEdited = 58,
    JournalNoteDeleted = 59,
    JournalNotePinChanged = 60,
    JournalNoteRestored = 61,
    WeeklyReflectionChanged = 62,

    /// <summary>A player saved, renamed, deleted or targeted a talent build plan.</summary>
    TalentPlanChanged = 63,

    /// <summary>A player set or removed a manual auction buy rule.</summary>
    AuctionBuyRuleChanged = 64,

    /// <summary>A player set or cleared the weapon type tracked for trainer visits.</summary>
    TrackedWeaponTypeChanged = 86,

    /// <summary>A player saved an alt roster plan.</summary>
    RosterPlanSet = 94,

    /// <summary>A player cleared an alt roster plan.</summary>
    RosterPlanCleared = 95,

    /// <summary>A player chose a source to follow for a character section.</summary>
    SectionSourcePinned = 104,

    /// <summary>A player returned a character section to automatic source selection.</summary>
    SectionSourcePinCleared = 105,

    /// <summary>A player recorded a profession specialization note.</summary>
    ProfessionSpecializationRecorded = 108,

    /// <summary>A player cleared a profession specialization note.</summary>
    ProfessionSpecializationCleared = 109,

    /// <summary>A player saved or restored a farm route version.</summary>
    FarmRouteVersionChanged = 110,

    /// <summary>A player linked or unlinked a farm session to a route version.</summary>
    FarmSessionRouteChanged = 111,

    /// <summary>A watchlist group was created, renamed or removed.</summary>
    WatchlistGroupChanged = 120,

    /// <summary>A watched item’s groups or tags changed, or a suggestion was confirmed.</summary>
    WatchlistItemOrganized = 121,

    /// <summary>A consumable substitution group was saved.</summary>
    ConsumableGroupSaved = 126,

    /// <summary>A consumable substitution group was removed.</summary>
    ConsumableGroupRemoved = 127,

    /// <summary>A player saved a note for an encounter and build.</summary>
    EncounterPrepNoteSaved = 134,

    /// <summary>A player removed a note for an encounter and build.</summary>
    EncounterPrepNoteRemoved = 135,

    /// <summary>A player saved an addon setup vault entry.</summary>
    AddonSetupSaved = 136,

    /// <summary>A player removed an addon setup vault entry.</summary>
    AddonSetupRemoved = 137,

    /// <summary>A player re-dated a manual timer during welcome-back reconciliation.</summary>
    TimerRedated = 142,

    /// <summary>A player dismissed a manual timer during welcome-back reconciliation.</summary>
    TimerDismissed = 143,

    /// <summary>A player saved a reputation turn-in recipe.</summary>
    ReputationTurnInSaved = 148,

    /// <summary>A player removed a reputation turn-in recipe.</summary>
    ReputationTurnInRemoved = 149,

    /// <summary>A player set or edited an alt's leveling target.</summary>
    LevelingTargetSet = 168,

    /// <summary>A player cleared an alt's leveling target.</summary>
    LevelingTargetCleared = 169
}
