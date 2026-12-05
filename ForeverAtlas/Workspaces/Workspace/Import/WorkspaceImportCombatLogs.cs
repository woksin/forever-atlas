using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.CombatLogs;
using ForeverAtlas.Progression.CombatLogs.Importing;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddCombatLogs()
        {
            if (export.CombatLogs is not { Length: > 0 } logs) return null;
            if (logs.Length > CombatLogCapture.MaximumFiles) return $"The combat logs section {Invalid}";

            HashSet<Guid> indexed = [.. seed?.CombatLogIds ?? []];
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var restored = 0;
            foreach (var log in logs)
            {
                if (log is null || !log.IsValid() || !seen.Add(log.Hash)) return $"A combat log entry {Invalid}";
                var id = CombatLogId.For(workspace, log.Hash).Value;
                if (indexed.Contains(id)) continue;
                var capture = RestoreCombatLog(log);
                if (!capture.HasObservations) continue;
                if (indexed.Count >= CombatLogCapture.MaximumFiles) return $"The combat logs section {Invalid}";
                indexed.Add(id);
                Events.AddRange(CombatLogImported.Events(workspace, capture));
                restored++;
            }
            Sections.Add(new(WorkspaceImportSections.CombatLogs, restored, logs.Length - restored));
            return null;
        }

        CombatLogCapture RestoreCombatLog(CombatLogCapture log)
        {
            var partial = log.Partial;
            var owners = log.Raids.SelectMany(raid => raid.CharacterIds).Concat(log.Deaths.Select(death => death.CharacterId)).Distinct()
                .ToDictionary(character => character, character => CombatLogOwner(character.Value));
            if (owners.Values.Any(owner => owner is null))
            {
                Warn(WorkspaceImportWarnings.CombatLogCharacterUnavailable);
                partial = true;
            }
            var raids = log.Raids.Select(raid => raid with
            {
                CharacterIds = [.. raid.CharacterIds.Select(id => owners[id]).OfType<CharacterId>().Distinct()],
                Uses = [.. raid.Uses.Where(use => owners[use.CharacterId] is not null)
                    .Select(use => use with { CharacterId = owners[use.CharacterId]! })]
            }).Where(raid => raid.CharacterIds.Length > 0).ToArray();
            var deaths = log.Deaths.Where(death => owners[death.CharacterId] is not null)
                .Select(death => death with { CharacterId = owners[death.CharacterId]! }).ToArray();
            return CombatLogCapture.From(log.Hash, partial, raids, deaths);
        }

        CharacterId? CombatLogOwner(Guid oldId) =>
            Entered(oldId) is { } owner && !IsRetiredHere(owner) && !IsLinkedAway(oldId) ? owner : null;
    }
}
