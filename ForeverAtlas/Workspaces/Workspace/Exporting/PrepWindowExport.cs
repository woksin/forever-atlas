using ForeverAtlas.Agenda.EventPrep;
using ForeverAtlas.Agenda.EventPrep.Listing;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>The saved prep details, not the market prices or reminder state derived from them.</summary>
public record PrepWindowExport(Guid Id, PrepWindowDetails Details)
{
    internal static PrepWindowExport[]? From(PrepWindowBook? book) => book?.Windows is { Length: > 0 } windows
        ? [.. windows.OrderBy(window => window.Id.Value).Select(window => new PrepWindowExport(window.Id.Value, window.Details))]
        : null;
}
