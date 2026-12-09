// Frozen legacy oracle (D5, D25): no new members.
using Cratis.Chronicle.Events;
using ForeverAtlas.Professions.Specializations.Recording;

namespace ForeverAtlas.Workspaces.Changes.Journal;

public record SpecializationChange(string ProfessionKey, ProfessionSpecialization? Before, ProfessionSpecialization? After);

internal partial record StreamChanges
{
    internal static StreamChanges? Reduce(ProfessionSpecializationRecorded recorded, StreamChanges? current, EventContext context) =>
        SpecializationChanged(current, context, recorded.WorkspaceId, recorded.Entry.ProfessionKey,
            CharacterSpecializations.Reduce(recorded, current?.Specializations, context), RecentChangeKind.ProfessionSpecializationRecorded);

    internal static StreamChanges? Reduce(ProfessionSpecializationCleared cleared, StreamChanges? current, EventContext context) =>
        SpecializationChanged(current, context, cleared.WorkspaceId, cleared.ProfessionKey,
            CharacterSpecializations.Reduce(cleared, current?.Specializations), RecentChangeKind.ProfessionSpecializationCleared);

    static StreamChanges? SpecializationChanged(StreamChanges? current, EventContext context, WorkspaceId workspace, string professionKey,
        CharacterSpecializations? specializations, RecentChangeKind kind)
    {
        var before = current?.Specializations?.Find(professionKey);
        var after = specializations?.Find(professionKey);
        if (before == after) return current;

        var state = Start(current, context, workspace) with { Specializations = specializations };
        return state.Record(context, kind, $"specialization:{professionKey}", state.State, professionKey, state.Character(), null,
            specialization: new(professionKey, before, after));
    }
}
