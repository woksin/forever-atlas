using System.Globalization;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.Pvp.NoteSetting;

[Command]
public record SetPvpBonusWeekNote(WorkspaceId WorkspaceId, string? ResetDate, string? Text) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<ActiveWorkspace, ValidationResult> Provide(WorkspaceContents? workspace) => workspace is { IsDeleted: false, IsDemo: false }
        ? new ActiveWorkspace(workspace.Id)
        : ValidationResult.Error("Choose an active, non-demo workspace.", [nameof(WorkspaceId)]);

    public PvpBonusWeekNoteSet Handle(ActiveWorkspace workspace) => new(ResetDate, Text?.Trim());

    public sealed record ActiveWorkspace(WorkspaceId Id);
}

public class SetPvpBonusWeekNoteValidator : CommandValidator<SetPvpBonusWeekNote>
{
    public SetPvpBonusWeekNoteValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ResetDate).Must((command, date) =>
            command.Text is null ? date is null
                : PvpBonusWeekNote.IsResetDate(date));
        RuleFor(command => command.Text).NotEmpty().MaximumLength(PvpBonusWeekNote.MaximumTextLength).When(command => command.Text is not null);
    }
}

[EventType("pvp-bonus-week-note-set")]
public record PvpBonusWeekNoteSet(string? ResetDate, string? Text);

[ReadModel]
public record PvpBonusWeekNote(WorkspaceId Id, string ResetDate, string Text)
{
    internal const int MaximumTextLength = 300;

    internal static bool IsResetDate(string? date) =>
        DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    public static ISubject<IEnumerable<PvpBonusWeekNote>> PvpBonusWeekNoteInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<PvpBonusWeekNote>(note => note.Id == workspaceId);

    public static PvpBonusWeekNote? Reduce(PvpBonusWeekNoteSet set, PvpBonusWeekNote? current, EventContext context) =>
        set.ResetDate is { } date && set.Text is { } text ? new(new(Guid.Parse(context.EventSourceId.Value)), date, text) : null;

    public static PvpBonusWeekNote? Reduce(WorkspaceDeleted deleted, PvpBonusWeekNote? current) => null;
}
