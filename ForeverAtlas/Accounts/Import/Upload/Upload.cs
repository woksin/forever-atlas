using ForeverAtlas.Characters.Preparation;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.Upload;

[Command]
public record PreviewSavedVariables(WorkspaceId WorkspaceId, [property: NotAudited] string Content, ImportAccountToken? AccountToken = null)
{
    [Unprotected("Preview is advisory and appends no events; confirmation protects the import decision.")]
    public async Task<Result<ImportPreview, ValidationResult>> Provide(IReadModels rm, CancellationToken cancellationToken, IHttpContextAccessor requests)
    {
        var parsed = LuaDataParser.Parse(Content, LuaParseLimits.Default);
        if (parsed.Error is { } parseError)
        {
            return ValidationResult.Error(
                $"Could not read literal SavedVariables data at line {parseError.Line}, column {parseError.Column} ({parseError.Reason}). Export the file again using the Forever Atlas addon.",
                [nameof(Content)], state: parseError.Reason.ToString());
        }

        var assignments = parsed.Values!;
        var hasAtlas = assignments.ContainsKey("ForeverAtlasDB");
        var hasAlts = assignments.ContainsKey("AltsForeverDB");
        var hasNova = assignments.TryGetValue("NITdatabase", out var nova);
        var hasAltStable = assignments.TryGetValue("AltStableDB", out var altStable);
        var hasWorldBuffs = assignments.TryGetValue("NWBdatabase", out var worldBuffs);
        if (new[] { hasAtlas, hasAlts, hasNova, hasAltStable, hasWorldBuffs }.Count(supported => supported) > 1)
        {
            return ValidationResult.Error("Choose a file with only one supported addon database.", [nameof(Content)]);
        }

        if (PinnedLayouts.Refusal(assignments, PinnedLayouts.AccountAdapterIds) is { } drift) return drift;

        var token = AccountToken?.Value ?? Guid.Empty;
        var (format, normalized) = hasWorldBuffs
            ? ("NovaWorldBuffs", NovaWorldBuffsSavedVariablesNormalizer.Normalize(worldBuffs!, token, Content))
            : (hasNova, hasAltStable, hasAlts) switch
        {
            (true, _, _) => ("Nova Instance Tracker", NovaSavedVariablesNormalizer.Normalize(nova!, token, Content)),
            (_, true, _) => ("AltStable", AltStableSavedVariablesNormalizer.Normalize(altStable!, token, Content)),
            (_, _, true) => ("Alts Forever", assignments["AltsForeverDB"] is LuaTable table
                ? AltsForeverSavedVariablesNormalizer.Normalize(table, token, Content)
                : new NormalizationResult(null, [], ["AltsForeverDB must be a table."])),
            _ => ("Forever Atlas addon", ForeverAtlasSavedVariablesNormalizer.Normalize(assignments))
        };
        if (normalized.AccountExport is not { } export)
        {
            return ValidationResult.Error(normalized.Errors[0], [nameof(Content)]);
        }

        return await ImportPreview.Build(WorkspaceId, BuffEvidence.CanReadPersonalLog(requests.HttpContext) ? export : BuffEvidence.WithoutPersonalLog(export),
            format, normalized.Warnings, rm, cancellationToken);
    }

    public ImportPreview Handle(ImportPreview preview) => preview;
}

public class PreviewSavedVariablesValidator : CommandValidator<PreviewSavedVariables>
{
    public PreviewSavedVariablesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
    }
}

public record ImportPreview(AccountExport Export, bool AlreadyImported, IEnumerable<ImportPreviewCharacter> Characters,
    IEnumerable<string> Warnings, string Format)
{
    internal static async Task<ImportPreview> Build(WorkspaceId workspaceId, AccountExport export, string format,
        IEnumerable<string> warnings, IReadModels rm, CancellationToken cancellationToken)
    {
        // Both preview callers are advisory. The batch key is derived from the normalized export.
        var batchId = ImportBatchId.For(workspaceId, export.BatchId);
        // A session read folds the batch's events instead of waiting for its materialized row.
        var alreadyImported = await rm.GetInstanceById<ImportBatch>(batchId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken) is not null;
        // Archived and linked entries are known too: an import adds to them, or to the character a link names (ADR 0160).
        var known = await rm.Current<CharacterDirectoryEntry>(character => character.WorkspaceId == workspaceId).WaitAsync(cancellationToken);
        var route = IdentityRoutes.Resolver((await rm.GetInstanceById<WorkspaceContents>(workspaceId.Value))?.IdentityRoutes);
        var ids = known.Select(character => character.Id).ToHashSet();
        var names = known.Select(character => character.Name.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var characters = export.Characters.Select(character =>
        {
            var isKnown = ids.Contains(route(CharacterId.For(workspaceId, export.AccountAlias, character.SourceCharacterKey)));
            return new ImportPreviewCharacter(character.Name, character.Level, SectionsOf(character.Sections), isKnown,
                !isKnown && names.Contains(character.Name.Value), character.ObservedAt);
        }).ToArray();
        return new(export, alreadyImported, characters, warnings, format);
    }

    static ImportPreviewSection[] SectionsOf(ExportedSections sections) =>
    [
        new("Bags", sections.Bags?.Completeness ?? SectionCompleteness.Unknown, sections.Bags?.ObservedAt),
        new("Bank", sections.Bank?.Completeness ?? SectionCompleteness.Unknown, sections.Bank?.ObservedAt),
        new("Mail", sections.Mail?.Completeness ?? SectionCompleteness.Unknown, sections.Mail?.ObservedAt),
        .. sections.OutgoingMail is { } outgoing ? new[] { new ImportPreviewSection("outgoingMail", outgoing.Completeness, outgoing.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        new("Auctions", sections.Auctions?.Completeness ?? SectionCompleteness.Unknown, sections.Auctions?.ObservedAt),
        .. sections.AuctionMail is { } auctionMail ? new[] { new ImportPreviewSection(auctionMail.Version == ExportedAuctionMail.CurrentVersion ? "auctionMail" : "Auction invoices", auctionMail.Completeness, auctionMail.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        new("Equipment", sections.Equipment?.Completeness ?? SectionCompleteness.Unknown, sections.Equipment?.ObservedAt),
        new("Professions", sections.ProfessionSkillLines?.Completeness ?? sections.Professions?.Completeness ?? SectionCompleteness.Unknown,
            sections.ProfessionSkillLines?.ObservedAt ?? sections.Professions?.ObservedAt),
        .. sections.PlaySessions is { } sessions ? new[] { new ImportPreviewSection("playSessions", sessions.Completeness, sessions.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        .. sections.ItemSetProgress is { } sets ? new[] { new ImportPreviewSection("itemSetProgress", sets.Completeness, sets.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        .. sections.WeaponSkillLines is { } skills ? new[] { new ImportPreviewSection("weaponSkillLines", skills.Completeness, skills.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        new("Currency", sections.Currency?.Completeness ?? SectionCompleteness.Unknown, sections.Currency?.ObservedAt),
        .. sections.Reputation is { Standings: not null } reputation ? new[] { new ImportPreviewSection("Reputation", reputation.Completeness, reputation.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        .. ForeverProgressionPreview.SectionsOf(sections.ForeverProgression),
        .. sections.PvpProgress is { } pvp ? new[] { new ImportPreviewSection("pvpProgress", pvp.Completeness, pvp.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        .. sections.SpecSnapshot is { } spec ? new[] { new ImportPreviewSection("specSnapshot", spec.Completeness, spec.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        .. sections.Talents is { } talents ? new[] { new ImportPreviewSection("Talents", talents.Completeness, talents.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        .. sections.AddonCost is { } cost ? new[] { new ImportPreviewSection("addonCost", SectionCompleteness.Partial, cost.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        .. sections.ClientBuild is { } clientBuild ? new[] { new ImportPreviewSection("Client build", clientBuild.Completeness, clientBuild.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        .. sections.Lockouts is { } lockouts ? new[] { new ImportPreviewSection("Instance lockouts", lockouts.Completeness, lockouts.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        .. sections.InstanceEntries is { } entries ? new[] { new ImportPreviewSection("Instance entries", entries.Completeness, entries.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        .. sections.WorldBuffs is { } buffs ? new[] { new ImportPreviewSection("World buffs (as observed)", buffs.Completeness, buffs.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        .. sections.ActiveBuffs is { } active ? new[] { new ImportPreviewSection("activeBuffs", active.Completeness, active.ObservedAt) } : [],
        .. sections.PersonalWorldBuffs is { Supported: true } log ? new[] { new ImportPreviewSection("personalWorldBuffs", log.Completeness, log.ObservedAt) } : [],
        .. sections.RepeatableQuests is { } repeatables ? new[] { new ImportPreviewSection("repeatableQuests", SectionCompleteness.Partial, repeatables.ObservedAt) } : [],
        .. sections.XpGains is { } xp ? new[] { new ImportPreviewSection("xpGains", xp.Completeness, xp.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        .. sections.Deaths is { } deaths ? new[] { new ImportPreviewSection("deaths", deaths.Completeness, deaths.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        .. sections.PlayedTime is { } playedTime ? new[] { new ImportPreviewSection("Played time and level snapshots", playedTime.Completeness, playedTime.ObservedAt) } : Array.Empty<ImportPreviewSection>(),
        .. sections.Companions is { } companions ? new[] { new ImportPreviewSection("companions", companions.Completeness, companions.ObservedAt) } : [],
        .. sections.Titles is { } titles ? new[] { new ImportPreviewSection("titles", titles.Completeness, titles.ObservedAt) } : [],
        .. sections.Toys is { } toys ? new[] { new ImportPreviewSection("toys", toys.Completeness, toys.ObservedAt) } : [],
        .. sections.Mounts is { } mounts ? new[] { new ImportPreviewSection("Mount journal (positive evidence)", mounts.Completeness, mounts.ObservedAt) } : Array.Empty<ImportPreviewSection>()
    ];
}

public record ImportPreviewCharacter(CharacterName Name, int? Level, IEnumerable<ImportPreviewSection> Sections, bool IsKnown,
    bool HasNameConflict, DateTimeOffset ObservedAt);

public record ImportPreviewSection(string Name, SectionCompleteness Completeness, DateTimeOffset? ObservedAt);
