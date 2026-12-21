using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Groups.LootProfile;

/// <summary>The per-copy selections. IDs identify the input only; they are not part of the file.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record LootProfileRequest
{
    public Guid WorkspaceId { get; init; }
    public Guid CharacterId { get; init; }
    public bool Identity { get; init; }
    public bool Equipped { get; init; }
    public bool Targets { get; init; }
    public bool UpgradeDeltas { get; init; }
    public bool Wins { get; init; }
    public bool Attendance { get; init; }
    public decimal? SimDelta { get; init; }
    public DateOnly? ValidUntil { get; init; }
    public int? WinsWeeks { get; init; }
    public bool Validity { get; init; } = true;

    internal const int DefaultWinsWeeks = 4;
    internal const int MaximumWinsWeeks = 12;
    internal const int DefaultValidityDays = 14;
    internal const int MaximumValidityDays = 90;

    internal bool NeedsTargets => Targets || UpgradeDeltas || Wins;

    internal bool IsValid(DateOnly today) => HasIds && HasSection && HasValidDate(today) && HasValidLookback && HasValidDelta;

    bool HasIds => WorkspaceId != Guid.Empty && CharacterId != Guid.Empty;
    bool HasSection => Validity || Identity || Equipped || NeedsTargets || Attendance || SimDelta.HasValue;
    bool HasValidDate(DateOnly today) => ValidUntil is not { } validUntil ||
        (Validity && validUntil.DayNumber - today.DayNumber is >= 0 and <= MaximumValidityDays);
    bool HasValidLookback => WinsWeeks is null || (Wins && WinsWeeks is >= 1 and <= MaximumWinsWeeks);
    bool HasValidDelta => SimDelta is null or (>= -1_000_000_000 and <= 1_000_000_000);
}

/// <summary>Produces the exact JSON the owner reviews before saving it locally.</summary>
[ApiController]
[Route("api/groups/loot-profile/export")]
[ExportAudienceAttribute(ExportAudience.Shareable)]
public class LootProfileExportController(IReadModels models, TimeProvider clock) : ControllerBase
{
    /// <summary>Builds a profile for one active character in the selected workspace.</summary>
    [HttpPost]
    [Cratis.Arc.AspNetResult]
    [RequestSizeLimit(4096)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] LootProfileRequest request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        if (!request.IsValid(today)) return BadRequest();

        var workspace = new WorkspaceId(request.WorkspaceId);
        var id = new CharacterId(request.CharacterId);
        var roster = await models.GetInstanceById<WorkspaceContents>(workspace.Value).WaitAsync(cancellationToken);
        if (!OwnsCharacter(roster, workspace, id)) return NotFound();

        // Do not use CharacterById: it also combines observations from other roster entries (linked aliases).
        var character = await models.GetInstanceById<CharacterDetail>(id.Value).WaitAsync(cancellationToken);
        if (character is not { IsDemo: false, RetiredAt: null, LinkedInto: null }) return NotFound();
        if (character.Id != id || character.WorkspaceId != workspace) return NotFound();

        var profile = await new LootProfileRead(models, character, now, cancellationToken).For(request);
        return File(profile.ToJson(), "application/json; charset=utf-8");
    }

    static bool OwnsCharacter(WorkspaceContents? roster, WorkspaceId workspace, CharacterId id) =>
        roster is { IsDemo: false } && roster.Id == workspace && WorkspaceContents.OwnsCharacter(roster, id);
}
