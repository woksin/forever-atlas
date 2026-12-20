using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.LootAddons.Reading;
using ForeverAtlas.Agenda.Lockouts.Attendance;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Characters.Talents.SpecSnapshot;
using ForeverAtlas.Farming.LootLog.OwnLoot;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Progression.Gear.UpgradeScales;

namespace ForeverAtlas.Groups.LootProfile;

sealed class LootProfileRead(IReadModels models, CharacterDetail character, DateTimeOffset now, CancellationToken cancellationToken)
{
    readonly EquipmentSection? _equipment = character.Equipment is { Completeness: not SectionCompleteness.Unknown } observed ? observed : null;

    internal async Task<LootProfile> For(LootProfileRequest request)
    {
        var targets = request.NeedsTargets ? await Targets() : [];
        var (wins, deltas) = await ReadItemSections(request, targets);
        return new()
        {
            Identity = request.Identity ? await Identity() : null,
            Equipped = request.Equipped ? Equipment() : null,
            Targets = request.Targets ? [.. targets.Select(target => new LootProfileTarget(target.Slot, target.ItemId, target.Rank, target.Horizon))] : null,
            UpgradeDeltas = deltas,
            SimDelta = request.SimDelta,
            Wins = wins,
            Attendance = request.Attendance ? await Attendance() : null,
            ValidUntil = request.Validity ? request.ValidUntil ?? UtcDate(now).AddDays(LootProfileRequest.DefaultValidityDays) : null,
        };
    }

    async Task<(LootProfileWins?, LootProfileDeltas?)> ReadItemSections(LootProfileRequest request, GearTarget[] targets)
    {
        var weeks = request.WinsWeeks ?? LootProfileRequest.DefaultWinsWeeks;
        var receipts = request.Wins ? await Receipts(weeks) : [];
        var itemIds = receipts.Select(row => row.ItemId);
        if (request.UpgradeDeltas)
            itemIds = itemIds.Concat(targets.Select(row => row.ItemId)).Concat(_equipment?.Slots.Select(row => row.ItemId) ?? []);
        var items = await Catalog(itemIds.Distinct().ToArray());
        return (request.Wins ? Wins(weeks, receipts, targets, items) : null,
            request.UpgradeDeltas ? new LootProfileScoring(_equipment, character.Level, await AssignedScale(), items).Deltas(targets) : null);
    }

    async Task<Dictionary<int, ItemInfoObservation>> Catalog(int[] itemIds)
    {
        if (itemIds.Length == 0) return [];
        var workspace = character.WorkspaceId;
        var catalog = await models.Current<ItemInfo>(row => row.WorkspaceId == workspace && itemIds.Contains(row.Observation.ItemId)).WaitAsync(cancellationToken);
        return catalog.ToDictionary(row => row.Observation.ItemId, row => row.Observation);
    }

    async Task<UpgradeScale?> AssignedScale()
    {
        var workspace = character.WorkspaceId;
        var book = await models.GetInstanceById<UpgradeScaleBook>(UpgradeScaleBookId.For(workspace).Value).WaitAsync(cancellationToken);
        return book?.WorkspaceId == workspace ? book?.ForCharacter(character.Id) : null;
    }

    async Task<LootProfileIdentity> Identity()
    {
        var spec = await models.GetInstanceById<CharacterSpecSnapshot>(character.Id.Value).WaitAsync(cancellationToken);
        return new(character.Name.Value, character.ClientBuild?.Realm, character.Class,
            spec?.WorkspaceId == character.WorkspaceId && spec.Id == character.Id ? spec.Snapshot.Name : null);
    }

    LootProfileEquipment Equipment() => new(_equipment?.ObservedAt,
        _equipment?.ObservedAt is { } observed ? Math.Max(0, (now - observed).Days) : null,
        _equipment is null ? null : [.. _equipment.Slots.OrderBy(row => row.Slot).Select(row => new LootProfileSlot(row.Slot, row.ItemId))]);

    async Task<GearTarget[]> Targets()
    {
        var list = await models.GetInstanceById<GearTargetList>(character.WorkspaceId.Value).WaitAsync(cancellationToken);
        return list?.Id == character.WorkspaceId
            ? [.. list.Targets.Where(row => row.CharacterId == character.Id).OrderBy(row => row.Slot)
                .ThenBy(row => row.Rank ?? int.MaxValue).ThenBy(row => row.ItemId)] : [];
    }

    async Task<Receipt[]> Receipts(int weeks)
    {
        var id = character.Id;
        var since = now.AddDays(-7 * weeks);
        var chat = await models.GetInstanceById<CharacterOwnLoot>(id.Value).WaitAsync(cancellationToken);
        var addon = await models.GetInstanceById<CharacterLootAddonHistory>(id.Value).WaitAsync(cancellationToken);
        IEnumerable<Receipt> awards = addon?.Id == id && addon.WorkspaceId == character.WorkspaceId
            ? addon.Entries.Where(row => !row.IsSoftReserve).Select(row => new Receipt(row.ItemId,
                DateOnly.TryParseExact(row.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null,
                "lootAddon")) : [];
        IEnumerable<Receipt> loot = chat?.Id == id && chat.WorkspaceId == character.WorkspaceId
            ? chat.Evidence.Rows.Where(row => row.At >= since && row.At <= now)
                .Select(row => new Receipt(row.ItemId, UtcDate(row.At), "lootChat")) : [];
        return [.. awards.Where(row => row.Day >= UtcDate(since) && row.Day <= UtcDate(now)).Concat(loot)
            .OrderByDescending(row => row.Day).ThenBy(row => row.ItemId).ThenBy(row => row.Source, StringComparer.Ordinal)];
    }

    static LootProfileWins Wins(int weeks, Receipt[] receipts, GearTarget[] targets, Dictionary<int, ItemInfoObservation> items)
    {
        var byItem = targets.ToLookup(row => row.ItemId, row => row.Rank);
        return new(weeks, [.. receipts.Select(row =>
        {
            var ranks = byItem[row.ItemId].Distinct().ToArray();
            return new LootProfileWin(row.ItemId, items.GetValueOrDefault(row.ItemId)?.Name, row.Day!.Value,
                ranks.Length == 1 ? ranks[0] : null, row.Source);
        })]);
    }

    async Task<LootProfileAttendance> Attendance()
    {
        var id = character.Id;
        var directory = await models.GetInstanceById<CharacterDirectoryEntry>(id.Value).WaitAsync(cancellationToken);
        var evidence = await models.GetInstanceById<RaidAttendanceEvidence>(id.Value).WaitAsync(cancellationToken);
        var period = AttendanceWeeks.For(new(id, now, 0), directory?.Id == id && directory.WorkspaceId == character.WorkspaceId ? directory : null,
            evidence?.Id == id && evidence.WorkspaceId == character.WorkspaceId ? evidence : null);
        return new(period.ScheduleVersion is null ? null : [.. period.Weeks.Select(week => new LootProfileWeek(
            UtcDate(week.StartsAt), UtcDate(week.EndsAt), week.CapturedAt is null ? null : week.Raids.Length > 0 ? "raidObserved" : "captureOnly"))]);
    }

    static DateOnly UtcDate(DateTimeOffset timestamp) => DateOnly.FromDateTime(timestamp.UtcDateTime);

    sealed record Receipt(int ItemId, DateOnly? Day, string Source);
}
