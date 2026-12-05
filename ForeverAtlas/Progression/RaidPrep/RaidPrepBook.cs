using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.RaidPrep.Assigning;
using ForeverAtlas.Progression.RaidPrep.Checking;
using ForeverAtlas.Progression.RaidPrep.Templates;
using ForeverAtlas.Progression.Raids;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.RaidPrep;

public record RaidPrepTemplateId(Guid Value) : ConceptAs<Guid>(Value);

public record RaidPrepAssignmentId(Guid Value) : ConceptAs<Guid>(Value);

public record RaidPrepItem(int ItemId, string ItemName, int RequiredQuantity, CharacterId? CharacterId, string? Role)
{
    internal bool AppliesTo(CharacterId characterId, string? role) =>
        (CharacterId is null || CharacterId == characterId) && (Role is null || string.Equals(Role, role, StringComparison.OrdinalIgnoreCase));
}

public record RaidPrepTemplate(RaidPrepTemplateId Id, string Name, RaidPrepItem[] Items, string[] ManualItems);

public record RaidPrepRequirement(int ItemId, string ItemName, long RequiredQuantity);

public record RaidPrepAssignment(
    RaidPrepAssignmentId Id,
    RaidPrepTemplateId TemplateId,
    string TemplateName,
    CharacterId CharacterId,
    RaidPlanId? RaidPlanId,
    string? Role,
    RaidPrepRequirement[] Items,
    string[] ManualItems,
    int[] CheckedItems);

/// <summary>Player-entered templates and independent assignment snapshots, keyed by the workspace source.</summary>
[ReadModel]
public record RaidPrepBook(WorkspaceId Id, RaidPrepTemplate[] Templates, RaidPrepAssignment[] Assignments, bool IsDeleted)
{
    public static RaidPrepBook Reduce(RaidPrepTemplateSaved saved, RaidPrepBook? current, EventContext context)
    {
        var book = current ?? Empty(context);
        return book.IsDeleted ? book : book with
        {
            Templates = [.. book.Templates.Where(template => template.Id != saved.Template.Id), saved.Template]
        };
    }

    public static RaidPrepBook? Reduce(RaidPrepAssigned assigned, RaidPrepBook? current) =>
        current is { IsDeleted: false } ? current with { Assignments = [.. current.Assignments, assigned.Assignment] } : current;

    public static RaidPrepBook? Reduce(RaidPrepManualItemChanged changed, RaidPrepBook? current) =>
        current is { IsDeleted: false } ? current with
        {
            Assignments = [.. current.Assignments.Select(assignment => assignment.Id != changed.AssignmentId ? assignment : assignment with
            {
                CheckedItems = changed.IsChecked
                    ? [.. assignment.CheckedItems.Append(changed.ItemIndex).Distinct()]
                    : [.. assignment.CheckedItems.Where(index => index != changed.ItemIndex)]
            })]
        } : current;

    public static RaidPrepBook Reduce(WorkspaceDeleted deleted, RaidPrepBook? current, EventContext context) =>
        Empty(context) with { IsDeleted = true };

    static RaidPrepBook Empty(EventContext context) => new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), [], [], false);
}
