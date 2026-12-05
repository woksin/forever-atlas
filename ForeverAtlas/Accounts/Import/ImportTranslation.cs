using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import;

public static class ImportTranslation
{
    public static IEnumerable<EventForEventSourceId> Translate(WorkspaceId workspaceId, AccountExport export, bool isDemo, bool? viaConnector = null)
    {
        BatchKey batchKey = export.BatchId;
        var batchId = ImportBatchId.For(workspaceId, batchKey);
        var characters = export.Characters.ToArray();
        yield return new(batchId, new AccountExportImported(
            workspaceId, batchKey, export.AccountAlias, export.Source.Id, export.Source.Version,
            export.Source.ExportGeneration, export.Game.Build, export.ExportedAt, characters.Length, isDemo, viaConnector));

        foreach (var character in characters)
        {
            var id = CharacterId.For(workspaceId, export.AccountAlias, character.SourceCharacterKey);
            yield return new(id, new CharacterObserved(
                workspaceId, batchId, export.AccountAlias, character.SourceCharacterKey, character.Name,
                character.Class, character.Race, character.Level, character.Faction, character.Region ?? export.Game.Region,
                character.Ruleset ?? export.Game.Ruleset, character.ObservedAt, isDemo));
            foreach (var fact in SectionsOf(batchId, export.Source.Id, character.Sections))
            {
                yield return new(id, fact);
            }
        }
    }

    static IEnumerable<object> SectionsOf(ImportBatchId batchId, SourceName source, ExportedSections sections)
    {
        if (sections.Bags is { } bags)
        {
            yield return new InventorySectionObserved(batchId, InventoryContainer.Bags, bags.Completeness, bags.ObservedAt, bags.Items ?? []);
        }

        if (sections.Bank is { } bank)
        {
            yield return new InventorySectionObserved(batchId, InventoryContainer.Bank, bank.Completeness, bank.ObservedAt, bank.Items ?? []);
        }

        if (sections.Mail is { } mail)
        {
            yield return new InventorySectionObserved(batchId, InventoryContainer.Mail, mail.Completeness, mail.ObservedAt, mail.Items ?? []);
        }

        if (sections.Auctions is { } auctions)
        {
            yield return new AuctionListingsObserved(batchId, auctions.Completeness, auctions.ObservedAt, auctions.Listings ?? []);
        }

        if (sections.Lockouts is { } lockouts)
        {
            yield return new LockoutsObserved(batchId, source, lockouts.Completeness, lockouts.ObservedAt, lockouts.Instances ?? []);
        }

        if (sections.Equipment is { } equipment)
        {
            yield return new EquipmentObserved(batchId, equipment.Completeness, equipment.ObservedAt, equipment.Slots ?? []);
        }

        if (sections.Professions is { } professions)
        {
            yield return new ProfessionsObserved(batchId, professions.Completeness, professions.ObservedAt, professions.Skills ?? []);
        }

        if (sections.Currency is { } currency)
        {
            yield return new CurrencyObserved(batchId, currency.Completeness, currency.ObservedAt, currency.Copper);
        }

        if (sections.Mounts is { } mounts)
        {
            yield return new MountJournalObserved(batchId, mounts);
        }

        if (sections.Quests is { } quests)
        {
            yield return new QuestStateObserved(batchId, quests.Completeness, quests.ObservedAt, quests.Completed ?? [], quests.Active ?? []);
        }

        if (sections.Reputation is { } reputation)
        {
            yield return new ReputationObserved(batchId, reputation.Completeness, reputation.ObservedAt, reputation.Factions ?? []);
        }

        if (sections.Attunements is { } attunements)
        {
            yield return new AttunementStateObserved(batchId, attunements.Completeness, attunements.ObservedAt, attunements.Attunements ?? []);
        }
    }
}
