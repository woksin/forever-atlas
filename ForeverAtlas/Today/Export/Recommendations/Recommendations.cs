using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Today.Advice.Current;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Workshop.Comparison.Compare;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Export.Recommendations;

/// <summary>
/// The addon's own keys of a character, kept from its last import. They are the exact SavedVariables keys the
/// addon checks a generated dataset against, and they never leave the machine.
/// </summary>
[ReadModel]
public record CharacterAddonIdentity(
    CharacterId Id,
    WorkspaceId WorkspaceId,
    AccountAlias AccountToken,
    SourceCharacterKey CharacterKey,
    ImportBatchId LatestBatchId,
    bool IsDemo)
{
    public static CharacterAddonIdentity Reduce(CharacterObserved observed, CharacterAddonIdentity? current, EventContext context) => new(
        current?.Id ?? new CharacterId(Guid.Parse(context.EventSourceId.Value)),
        observed.WorkspaceId,
        observed.AccountAlias,
        observed.SourceCharacterKey,
        observed.ImportBatchId,
        observed.IsDemo);
}

/// <summary>
/// The game build an import batch was exported from.
/// </summary>
[ReadModel]
public record ImportedGameBuild(ImportBatchId Id, WorkspaceId WorkspaceId, GameBuild GameBuild, SourceName Source)
{
    public static ImportedGameBuild Reduce(AccountExportImported imported, ImportedGameBuild? current, EventContext context) => new(
        current?.Id ?? new ImportBatchId(Guid.Parse(context.EventSourceId.Value)),
        imported.WorkspaceId,
        imported.GameBuild, imported.SourceName);
}

public record AddonScope(string AccountToken, string CharacterKey, string GameBuild, string Market);

public record AddonAction(string Title, string ReasonCode, string Reason, string Confidence, string? Prerequisite, string? Assumption, string? Alternative);

public record AddonStep(string Id, string Title, int? ItemId, int? Quantity, string? Prerequisite);

/// <summary>
/// Cached values of one item. The writer renders these rows as the <c>items</c> map keyed by item ID.
/// The market net value is left out: the app only knows gross reference prices.
/// </summary>
public record AddonItem(int? VendorCopper, int? DisenchantCopper);

/// <summary>
/// The typed dataset of <c>Generated/Recommendations.lua</c>, schema 1. It holds data only; the writer renders it
/// as Lua literals. Timestamps are whole UTC Unix seconds.
/// </summary>
public record AddonRecommendations(
    int Schema,
    AddonScope Scope,
    long IssuedAt,
    long ExpiresAt,
    string Source,
    string Model,
    string PlanId,
    IEnumerable<AddonAction> Actions,
    IEnumerable<AddonStep> Steps,
    IReadOnlyDictionary<int, AddonItem> Items);

/// <summary>
/// The recommendation export for one character: the dataset when it is valid, otherwise the reasons it was
/// rejected. A rejected export has no dataset, so a writer can never write a partial file.
/// </summary>
public record AddonRecommendationsExport(
    bool IsValid,
    bool IsDemo,
    IEnumerable<string> Rejections,
    IEnumerable<string> Omissions,
    string? ContentHash,
    AddonRecommendations? Dataset)
{
    public const int SchemaVersion = 1;
    public const int MaxActions = 12;
    public const int MaxSteps = 60;
    public const int MaxItems = 1000;

    static readonly TimeSpan _lifetime = TimeSpan.FromHours(6);

    /// <summary>
    /// Builds the export for one character from the current advice.
    /// </summary>
    /// <param name="workspaceId">Workspace the character belongs to.</param>
    /// <param name="characterId">Character the addon dataset is scoped to.</param>
    /// <param name="characterKey">Exact local SavedVariables key, checked against the imported digest.</param>
    /// <param name="marketKey">Market the advice reads prices from.</param>
    /// <param name="rm">Chronicle read models.</param>
    /// <param name="clock">The clock.</param>
    /// <param name="priceLookups">Registered price sources.</param>
    /// <returns>The export, valid or rejected.</returns>
    internal static async Task<AddonRecommendationsExport> RecommendationsForCharacter(
        WorkspaceId workspaceId,
        CharacterId characterId,
        string characterKey,
        string marketKey,
        IReadModels rm,
        TimeProvider clock,
        IEnumerable<IItemPriceLookup> priceLookups)
    {
        if (string.IsNullOrWhiteSpace(marketKey)) return new(false, false, ["Choose a market explicitly."], [], null, null);
        var lookups = priceLookups.ToArray();
        var advice = await TodayAdvice.AdviceForWorkspace(workspaceId, marketKey, rm, clock, lookups);
        var identity = (await rm.Current<CharacterAddonIdentity>(candidate => candidate.WorkspaceId == workspaceId)).FirstOrDefault(candidate => candidate.Id == characterId);
        var rejections = new List<string>();
        var omissions = new List<string>();
        if (identity is null)
        {
            return new(false, advice.IsDemo, ["The character has no addon identity in this workspace: it was never imported from the addon."], [], null, null);
        }

        var batch = (await rm.Current<ImportedGameBuild>(candidate => candidate.WorkspaceId == workspaceId)).FirstOrDefault(candidate => candidate.Id == identity.LatestBatchId);
        var build = batch?.GameBuild;
        if (batch?.Source.Value != "forever-atlas-addon" || !Fits(characterKey, 128) || Hash(characterKey)[..32] != identity.CharacterKey.Value)
        {
            return new(false, advice.IsDemo, ["The supplied local character key does not match a SavedVariables import."], [], null, null);
        }
        if (build is null || build == GameBuild.Unknown || string.IsNullOrWhiteSpace(build.Value))
        {
            rejections.Add("The game build of the character's last import is unknown, and the addon only accepts a dataset for its exact build.");
        }

        var scope = new AddonScope(
            identity.AccountToken.Value, characterKey, build?.Value ?? string.Empty,
            advice.Strip.MarketIsFixture ? $"{advice.Strip.MarketKey} (fixture, not live)" : advice.Strip.MarketKey);
        Require(rejections, "scope.accountToken", scope.AccountToken, 128);
        Require(rejections, "scope.characterKey", scope.CharacterKey, 128);
        Require(rejections, "scope.gameBuild", scope.GameBuild, 80);
        Require(rejections, "scope.market", scope.Market, 96);

        // Only what this character can act on: its own activities and those not tied to a character.
        var mine = advice.Activities
            .Where(activity => activity.Eligibility != Eligibilities.Blocked && activity.SupersededByKey is null)
            .Where(activity => activity.CharacterId == characterId || (activity.CharacterId is null && activity.Kind is ActivityKinds.RefreshMarket or ActivityKinds.WatchAlert or ActivityKinds.Reminder))
            .ToArray();
        var actions = new List<AddonAction>();
        foreach (var activity in mine)
        {
            var action = new AddonAction(
                Clean(TitleOf(activity)),
                activity.ReasonCode,
                Clean(activity.Why),
                ConfidenceOf(activity),
                activity.HasPlayerText ? null : Optional(activity.Prerequisites.FirstOrDefault(prerequisite => prerequisite.State == PrerequisiteStates.Unknown) is { } unknown ? unknown.Resolution ?? unknown.Label : null),
                Optional(activity.Gold?.Basis ?? activity.GoldUnknownReason),
                null);
            if (!Fits(action.Title, 96) || !Fits(action.Reason, 240) || !IsCode(action.ReasonCode) ||
                !FitsOptional(action.Prerequisite) || !FitsOptional(action.Assumption) || !FitsOptional(action.Alternative))
            {
                omissions.Add($"Left out \"{activity.Key}\": its text does not fit the addon contract.");
                continue;
            }

            if (actions.Count == MaxActions)
            {
                omissions.Add($"Left out {mine.Length - Array.IndexOf(mine, activity)} lower-ranked activities: the addon shows at most {MaxActions}.");
                break;
            }

            actions.Add(action);
        }

        if (actions.Count == 0)
        {
            rejections.Add("There is no activity this character can act on, so there is nothing to send.");
        }

        var byKey = mine.ToDictionary(activity => activity.Key, StringComparer.Ordinal);
        var steps = advice.Plan.Steps
            .Where(step => byKey.ContainsKey(step.Key))
            .Select(step => byKey[step.Key])
            .Where(activity => Fits(Clean(TitleOf(activity)), 96))
            .Take(MaxSteps)
            .Select((activity, index) =>
            {
                var hasItem = activity is { ItemId: > 0, Quantity: >= 1 and <= 100_000 } && !activity.HasPlayerText;
                return new AddonStep($"step-{index + 1}", Clean(TitleOf(activity)), hasItem ? activity.ItemId : null, hasItem ? activity.Quantity : null, null);
            })
            .ToArray();

        var comparison = await WorkshopComparison.CompareForWorkspace(workspaceId, advice.Strip.MarketKey, rm, clock, lookups);
        var items = comparison.Disposals
            .Where(disposal => disposal.OwnedQuantity > 0 && disposal.ItemId > 0)
            .Select(disposal => (disposal.ItemId, Item: new AddonItem(Int32OrNull(disposal.VendorCopper),
                disposal.DisenchantStatus == WorkshopComparison.DisenchantValued ? Int32OrNull(disposal.DisenchantExpectedCopper) : null)))
            .Where(row => row.Item.VendorCopper is not null || row.Item.DisenchantCopper is not null)
            .OrderBy(row => row.ItemId).Take(MaxItems).ToDictionary(row => row.ItemId, row => row.Item);

        if (rejections.Count > 0)
        {
            return new(false, advice.IsDemo, rejections, omissions, null, null);
        }

        var issuedAt = advice.EvaluatedAt.ToUnixTimeSeconds();
        var body = JsonSerializer.Serialize(new { scope, actions, steps, items, advice.ModelVersion });
        var dataset = new AddonRecommendations(
            SchemaVersion, scope, issuedAt, issuedAt + (long)_lifetime.TotalSeconds,
            advice.IsDemo ? "Forever Atlas demo fixtures (synthetic)" : "Forever Atlas local advisor",
            advice.ModelVersion,

            // The plan id follows the content, so an unchanged guide keeps its id and a changed one gets a new one.
            Hash(body)[..16],
            actions, steps, items);
        return new(true, advice.IsDemo, [], omissions, Hash(JsonSerializer.Serialize(dataset, WireOptions)), dataset);
    }

    internal static readonly JsonSerializerOptions WireOptions = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    // Timer labels and reminder texts are typed by the player and stay in the app; the addon gets a neutral title.
    static string TitleOf(RankedActivity activity) => !activity.HasPlayerText ? activity.Title : activity.Kind switch
    {
        _ when activity.Eligibility == Eligibilities.VerifyFirst => "Verify the recorded timer in game",
        ActivityKinds.Reminder => "A reminder you set is due",
        ActivityKinds.Cooldown => "A recorded cooldown is ready",
        _ => "A timer you recorded is ready"
    };

    static string ConfidenceOf(RankedActivity activity) =>
        activity.HasStaleInputs || activity.Eligibility != Eligibilities.Eligible ? "low" : activity.Confidence switch
        {
            AdvisorConfidence.Observed => "high",
            AdvisorConfidence.Inferred or AdvisorConfidence.Manual => "medium",
            _ => "low"
        };

    // Plain text for the addon: no control or invisible formatting characters and no WoW markup delimiter.
    static string Clean(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var character in text.Normalize(NormalizationForm.FormC))
        {
            var category = char.GetUnicodeCategory(character);
            if (character == '|' || category is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.Surrogate or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned)
            {
                continue;
            }

            builder.Append(character);
        }

        return builder.ToString().Trim();
    }

    static string? Optional(string? text) => string.IsNullOrWhiteSpace(text) ? null : Clean(text) is { Length: > 0 } cleaned ? cleaned : null;

    static bool Fits(string text, int maxBytes) => text.Length > 0 && Encoding.UTF8.GetByteCount(text) <= maxBytes;

    static bool FitsOptional(string? text) => text is null || Fits(text, 160);

    static bool IsCode(string code) => code.Length is > 0 and <= 64 && code.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-');

    static void Require(List<string> rejections, string field, string value, int maxBytes)
    {
        if (value != Clean(value) || !Fits(value, maxBytes))
        {
            rejections.Add($"{field} is empty, longer than {maxBytes} bytes or holds characters the addon rejects.");
        }
    }

    static int? Int32OrNull(long? copper) => copper is >= 0 and <= int.MaxValue ? (int)copper.Value : null;

    static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}

public record ExportRequest(Guid WorkspaceId, Guid CharacterId, string MarketKey, string CharacterKey);

// The connector supplies the exact local key in a POST body, never in a URL. Only a digest was imported.
[ApiController]
[Route("api/today/export/recommendations")]
public class RecommendationsController(IReadModels models, TimeProvider clock, IEnumerable<IItemPriceLookup> prices) : ControllerBase
{
    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] ExportRequest request)
    {
        var result = await AddonRecommendationsExport.RecommendationsForCharacter(request.WorkspaceId, request.CharacterId,
            request.CharacterKey, request.MarketKey, models, clock, prices);
        return result.IsValid ? new JsonResult(result.Dataset, AddonRecommendationsExport.WireOptions) : UnprocessableEntity(result.Rejections);
    }
}
