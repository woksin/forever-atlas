using System.Diagnostics.CodeAnalysis;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders;
using ForeverAtlas.Agenda.Reminders.Creating;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Reminders.Recurring;
using ForeverAtlas.Agenda.Reminders.Snoozing;
using ForeverAtlas.Agenda.WeekPlan;
using ForeverAtlas.Agenda.WeekPlan.Placing;
using ForeverAtlas.Characters.Roster;
using ForeverAtlas.Characters.Roster.Sources;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Selling.Keeping;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Market.Selling.PostingRules.Setting;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Selling.Thresholds;
using ForeverAtlas.Market.Sources.Preferences;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.Adding;
using ForeverAtlas.Market.Watchlist.AlertThreshold;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Market.Watchlist.OrganizingItem;
using ForeverAtlas.Notifications.Delivery.GoalDeadline;
using ForeverAtlas.Progression.Leveling.Preferences;
using ForeverAtlas.Settings.Accessibility.Preferences;
using ForeverAtlas.Today.Preferences.Setting;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

// Player-authored settings (ADR 0136, amended). Each entry goes through the validator of the command the screen uses
// and becomes the event that command records. Entries are validated before any is left out, so a character the file
// cannot place never hides an invalid entry.
public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddReminders()
        {
            if (export.Reminders is not { } reminders) return null;
            if (reminders.Length > WorkspaceImportLimits.MaxReminders) return $"The reminders section {Invalid}";
            int restored = 0, skipped = 0;
            var validator = new CreateReminderValidator();
            var seen = new HashSet<Guid>();
            foreach (var reminder in reminders)
            {
                if (reminder is null || reminder.Id == Guid.Empty || reminder.CharacterId == Guid.Empty || reminder.CreatedAt == default || !seen.Add(reminder.Id))
                    return $"A reminder {Invalid}";
                var owner = Character(reminder.CharacterId);
                if (!TryPlanReminder(reminder, owner, validator, out var events))
                    return $"The reminder \"{Shown(reminder.Text)}\" {Invalid}";

                if (reminder.CharacterId is not null && owner is null)
                {
                    skipped++;
                    Warn(WorkspaceImportWarnings.ReminderCharacterNotFound);
                    continue;
                }

                Events.AddRange(events);
                restored++;
            }

            if (restored + skipped > 0) Sections.Add(new(WorkspaceImportSections.Reminders, restored, skipped));
            return null;
        }

        bool TryPlanReminder(ReminderExport snapshot, CharacterId? owner, CreateReminderValidator validator, out IEnumerable<EventForEventSourceId> events)
        {
            events = [];
            var create = new CreateReminder(workspace, owner, snapshot.Text, snapshot.DueAt);
            if (!validator.Validate(create).IsValid) return false;
            if (snapshot.Recurrence is { } rule && ReminderSchedule.Parse(rule) is null) return false;

            // A merge salts the id with the file, as every entry with an id of its own (ADR 0161).
            ReminderId id = ObservationIdentifier.For("imported-reminder", workspace, Old(snapshot.Id));
            var open = new Reminder(id, workspace, owner, create.Text, snapshot.DueAt, snapshot.CreatedAt, Recurrence: snapshot.Recurrence);
            if (!TryPlanSnooze(open, snapshot.SnoozedUntil, out var snoozed)) return false;

            IEnumerable<EventForEventSourceId> created = snapshot.Recurrence is { } recurrence
                ? new CreateRecurringReminder(workspace, owner, snapshot.Text, recurrence).Events(id, snapshot.DueAt)
                : [create.Event(id)];
            events = (snoozed is null ? created : created.Append(new(id, snoozed))).Select(@event => At(@event, snapshot.CreatedAt));
            return true;
        }

        static bool TryPlanSnooze(Reminder reminder, DateTimeOffset? until, out ReminderSnoozed? snoozed)
        {
            snoozed = null;
            if (until is null) return true;
            // Use the snapshot's creation time, not the import clock: a portable snooze may now be past.
            var snooze = new SnoozeReminder(reminder.Id, until.Value, reminder.Recurrence is null ? null : reminder.DueAt);
            return snooze.Decide(reminder, reminder.CreatedAt).TryGetResult(out snoozed);
        }

        // A block keeps where it came from as a label only: saved Today and Workshop plans are not in the file, so the
        // pointer to one would name nothing in the new workspace.
        string? AddWeekBlocks()
        {
            if (export.WeekBlocks is not { } blocks) return null;
            if (blocks.Length > WorkspaceImportLimits.MaxWeekBlocks) return $"The week plan section {Invalid}";
            int restored = 0, skipped = 0;
            var validator = new PlaceWeekBlockValidator();
            var seen = new HashSet<Guid>();
            foreach (var block in blocks)
            {
                if (block is null || block.Id == Guid.Empty || block.StartMinute is not { } startMinute || block.PlacedAt == default || !seen.Add(block.Id))
                    return $"A planned week block {Invalid}";
                var owner = Entered(block.CharacterId);
                // An empty character id reaches the validator as it is, so it is refused there and not counted as unknown.
                var place = new PlaceWeekBlock(workspace, owner ?? (block.CharacterId is { } named ? named == Guid.Empty ? CharacterId.NotSet : CharacterId.New() : null),
                    block.Kind, block.Title ?? string.Empty, block.Day, startMinute, block.Minutes, block.Source, null);
                if (!validator.Validate(place).IsValid) return $"The planned week block \"{Shown(block.Title)}\" {Invalid}";
                if (block.CharacterId is not null && owner is null)
                {
                    skipped++;
                    Warn(WorkspaceImportWarnings.WeekBlockCharacterNotFound);
                    continue;
                }

                // A merge never moves a block to another character, and plans nothing for one that is off the roster (ADR 0191).
                if (owner is { } placed && (IsLinkedAway(block.CharacterId) || IsRetiredHere(placed)))
                {
                    skipped++;
                    Warn(WorkspaceImportWarnings.WeekBlockCharacterRetired);
                    continue;
                }

                WeekBlockId id = ObservationIdentifier.For("imported-week-block", workspace, Old(block.Id));
                Events.AddRange(place.Events(id).Select(@event => At(@event, block.PlacedAt)));
                restored++;
            }

            if (restored + skipped > 0) Sections.Add(new(WorkspaceImportSections.WeekBlocks, restored, skipped));
            return null;
        }

        string? AddSellPreferences()
        {
            if (export.SellPreferences is not { } sell) return null;
            var rules = sell.PostingRules ?? [];
            if (rules.Length > PostingRule.MaximumRules || rules.Any(rule => rule is not { IsValid: true }) ||
                rules.Select(rule => rule.Scope).Distinct().Count() != rules.Length) return $"The auction posting rules {Invalid}";
            if (sell is not { KeepItemIds: { Length: <= WorkspaceImportLimits.MaxSellKeepItems } keep } || keep.Distinct().Count() != keep.Length ||
                (sell.Thresholds is null && sell.AuctionAssumptions is null && keep.Length == 0 && rules.Length == 0))
                return $"The sell preferences section {Invalid}";
            var id = SellPreferencesId.For(workspace);
            var restored = 0;
            if (sell.Thresholds is { } thresholds)
            {
                var set = new SetSellThresholds(workspace, thresholds.MaxAgeHours, thresholds.MinimumConfidence, thresholds.IncludeFixture);
                if (!new SetSellThresholdsValidator().Validate(set).IsValid) return $"The sell thresholds {Invalid}";
                Events.Add(set.Handle(id));
                restored++;
            }

            if (sell.AuctionAssumptions is { } assumptions)
            {
                var set = new SetAuctionFeeAssumptions(workspace, assumptions.CutBasisPoints, assumptions.DepositModel,
                    assumptions.DepositBasisPoints, assumptions.FlatDepositCopper);
                if (!new SetAuctionFeeAssumptionsValidator().Validate(set).IsValid) return $"The auction fee assumptions {Invalid}";
                Events.Add(set.Handle(id));
                restored++;
            }

            var keepValidator = new SetSellKeepItemValidator();
            foreach (var itemId in keep.Order())
            {
                var set = new SetSellKeepItem(workspace, itemId, true);
                if (!keepValidator.Validate(set).IsValid) return $"A sell keep item {Invalid}";
                Events.Add(set.Handle(id));
                restored++;
            }

            foreach (var rule in rules) Events.Add(new(id, new AuctionPostingRuleSet(rule)));
            if (restored > 0) Sections.Add(new(WorkspaceImportSections.SellPreferences, restored, 0));
            if (rules.Length > 0) Sections.Add(new(WorkspaceImportSections.PostingRules, rules.Length, 0));
            return null;
        }

        string? AddWatchlist()
        {
            if (export.Watchlist is not { } entries) return null;
            if (entries.Length > WorkspaceImportLimits.MaxWatchlistEntries) return $"The watchlist section {Invalid}";
            var addValidator = new AddWatchlistItemValidator();
            var thresholdValidator = new SetWatchlistAlertThresholdValidator();
            var seen = new HashSet<Guid>();
            foreach (var entry in entries)
            {
                if (entry is not { MarketKey: { Length: > 0 and <= WorkspaceImportLimits.MaxMarketKeyLength } market } || !IsCanonicalScope(market) || entry.AddedAt == default)
                    return $"A watchlist entry {Invalid}";
                var key = new MarketKey(market);
                var add = new AddWatchlistItem(workspace, key, entry.ItemId);
                if (!addValidator.Validate(add).IsValid) return $"A watchlist entry {Invalid}";
                var id = WatchlistEntryId.For(workspace, key, entry.ItemId);
                // The same item twice in one market would leave whichever band came last.
                if (!seen.Add(id.Value)) return $"A watchlist entry {Invalid}";
                Events.AddRange(add.Handle(null).Select(added => At(new(id, added), entry.AddedAt)));
                if (entry.Organization is { } organization)
                {
                    if (!organization.IsValid || organization.GroupIds.Any(id => !_watchGroupIds.Contains(id)))
                        return $"A watchlist entry {Invalid} Include the matching watchlist groups and valid tags.";
                    Events.Add(At(new(id, new WatchlistItemOrganized(workspace, key, entry.ItemId, organization.Canonical())), entry.AddedAt));
                }
                if (entry.AlertBelowCopper is null && entry.AlertAboveCopper is null) continue;
                var threshold = new SetWatchlistAlertThreshold(workspace, key, entry.ItemId, entry.AlertBelowCopper, entry.AlertAboveCopper);
                var watched = new WatchlistEntry(id, workspace, key, entry.ItemId, null, null, entry.AddedAt);
                if (!thresholdValidator.Validate(threshold).IsValid || !threshold.Handle(watched).TryGetResult(out var recorded))
                    return $"A watchlist entry {Invalid}";
                Events.Add(At(new(id, recorded), entry.AddedAt));
            }

            if (entries.Length > 0) Sections.Add(new(WorkspaceImportSections.Watchlist, entries.Length, 0));
            return null;
        }

        // The scope key Forever Atlas writes: region/ruleset/house, each part non-empty, lower case and without spaces,
        // as MarketKey.For makes it. Local price data is not needed: the key names a scope, it does not prove one.
        static bool IsCanonicalScope(string key) =>
            key.Split('/') is { Length: 3 } parts && parts.All(part => part.Length > 0 && part == MarketKey.For(part, part, part).Value.Split('/')[0] &&
                !part.Any(character => char.IsWhiteSpace(character) || char.IsControl(character)));

        string? AddPriceSourcePreferences()
        {
            if (export.PriceSourcePreferences is not { } preference) return null;
            if (preference is not { Sources: { Length: > 0 and <= WorkspaceImportLimits.MaxPriceSources } sources } || _providers is null)
                return $"The price source preferences section {Invalid}";
            // The command's own check: distinct sources this installation can rank, each with a maximum age.
            var set = new SetPriceSourcePreference(workspace, false, sources);
            if (!set.Provide(new WorkspaceContents(workspace, false, [], []), _providers).TryGetResult(out var id))
                return $"The price source preferences section {Invalid}";
            Events.Add(set.Handle(id));
            Sections.Add(new(WorkspaceImportSections.PriceSourcePreferences, sources.Length, 0));
            return null;
        }

        string? AddPlanningPreferences()
        {
            if (export.PlanningPreferences is not { } planning) return null;
            // The command keeps the first of a repeated kind, and the screen cannot put one kind in both lists (avoid and prefer).
            if (planning is not { AvoidedKinds: not null, PreferredKinds: not null } || planning.SetAt == default ||
                planning.AvoidedKinds.Distinct().Count() != planning.AvoidedKinds.Length ||
                planning.PreferredKinds.Distinct().Count() != planning.PreferredKinds.Length ||
                planning.AvoidedKinds.Intersect(planning.PreferredKinds).Any())
                return $"The planning preferences section {Invalid}";
            var set = new SetPlanningPreferences(workspace, planning.Objective, planning.AvailableMinutes, planning.ReserveCopper, planning.MaxRisk,
                planning.AvoidedKinds, planning.PreferredKinds, planning.GoldWeight, planning.ProgressWeight, planning.RiskWeight,
                planning.PreferenceWeight, planning.DemoteContentAffected);
            if (!new SetPlanningPreferencesValidator().Validate(set).IsValid) return $"The planning preferences section {Invalid}";
            Events.Add(At(new(workspace, set.Handle()), planning.SetAt));
            Sections.Add(new(WorkspaceImportSections.PlanningPreferences, 1, 0));
            return null;
        }

        string? AddLevelingPreferences()
        {
            if (export.LevelingPreferences is not { } preferences) return null;
            int restored = 0, skipped = 0;
            var validator = new SetLevelingPreferencesValidator();
            var seen = new HashSet<Guid>();
            foreach (var preference in preferences)
            {
                if (preference is null || preference.CharacterId == Guid.Empty || !seen.Add(preference.CharacterId))
                    return $"A leveling preference {Invalid}";
                var owner = Character(preference.CharacterId);
                var set = new SetLevelingPreferences(owner ?? CharacterId.New(), preference.Style, preference.AvoidPvp, preference.Solo, preference.Horizon);
                if (!validator.Validate(set).IsValid) return $"A leveling preference {Invalid}";
                if (owner is null)
                {
                    skipped++;
                    Warn(WorkspaceImportWarnings.LevelingCharacterNotFound);
                    continue;
                }

                Events.Add(new(owner, set.Handle()));
                restored++;
            }

            if (restored + skipped > 0) Sections.Add(new(WorkspaceImportSections.LevelingPreferences, restored, skipped));
            return null;
        }

        string? AddAccessibilityPreferences()
        {
            if (export.AccessibilityPreferences is not { } accessibility) return null;
            var set = new SetAccessibilityPreferences(workspace, accessibility.ReducedMotion, accessibility.Contrast, accessibility.TextScalePercent, accessibility.TimeFormat,
                RowDensity: accessibility.RowDensity, ChipIcons: accessibility.ChipIcons);
            if (!new SetAccessibilityPreferencesValidator().Validate(set).IsValid) return $"The accessibility preferences section {Invalid}";
            Events.Add(new(workspace, set.Handle()));
            Sections.Add(new(WorkspaceImportSections.AccessibilityPreferences, 1, 0));
            return null;
        }

        string? AddGoalDeadlineLead()
        {
            if (export.GoalDeadlineLead is not { } lead) return null;
            var set = new SetGoalDeadlineLead(workspace, lead.LeadDays);
            if (!new SetGoalDeadlineLeadValidator().Validate(set).IsValid) return $"The goal deadline lead section {Invalid}";
            Events.Add(new(workspace, new GoalDeadlineLeadSet(set.LeadDays)));
            Sections.Add(new(WorkspaceImportSections.GoalDeadlineLead, 1, 0));
            return null;
        }

        // The live command's rule for a source name, and a section the file names: a pin cannot be cleared by a file.
        static bool IsWellFormed([NotNullWhen(true)] SectionSourcePreferenceExport? pin) =>
            pin is { Section: not null } && pin.CharacterId != Guid.Empty && Enum.IsDefined(pin.Section.Value) &&
            PinSectionSourceValidator.IsSourceName(pin.Source);

        // The pin is restored as written. The file carries one observation per section, so the pinned source need not
        // have one here yet; until it is imported again the section follows what the file holds (ADR 0151).
        string? AddSectionSourcePreferences()
        {
            if (export.SectionSourcePreferences is not { } pins) return null;
            int restored = 0, skipped = 0;
            var seen = new HashSet<(Guid, SourcedSection)>();
            foreach (var pin in pins)
            {
                if (!IsWellFormed(pin) || !seen.Add((pin.CharacterId, pin.Section.Value))) return $"A pinned section source {Invalid}";
                var owner = Character(pin.CharacterId);
                if (owner is null)
                {
                    skipped++;
                    Warn(WorkspaceImportWarnings.SectionSourceCharacterNotFound);
                    continue;
                }

                Events.Add(new(owner, new SectionSourcePreferenceSet(pin.Section.Value, pin.Source)));
                restored++;
            }

            if (restored + skipped > 0) Sections.Add(new(WorkspaceImportSections.SectionSourcePreferences, restored, skipped));
            return null;
        }
    }
}
