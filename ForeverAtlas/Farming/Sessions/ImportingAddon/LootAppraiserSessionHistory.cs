using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Farming.Sessions.ImportingAddon;

/// <summary>
/// Reads LootAppraiser Reloaded's v2 session history, not its legacy last-session export.
/// </summary>
static class LootAppraiserSessionHistory
{
    const int HistoryLimit = 500;

    internal static AddonSessionFile Read(WorkspaceId workspaceId, LuaTable table)
    {
        var warnings = new List<string>();
        var root = new SavedVariablesFields(table, "LALootDB", warnings);
        var global = root.OptionalObject("global");
        // AceDB omits values equal to its defaults when writing SavedVariables.
        if (global is not null && global.OptionalInteger("dbVersion") is { } version && version != 2)
        {
            throw global.Invalid("dbVersion", "must be 2 when present");
        }

        var reports = global?.Array("sessions", ReadRow, HistoryLimit) ?? [];
        return AddonSessionFile.FromReports(reports, warnings);

        AddonFarmSessionReport? ReadRow(SavedVariablesFields row)
        {
            try
            {
                return ReadSession(workspaceId, row);
            }
            catch (InvalidSavedVariablesException invalid)
            {
                warnings.Add(invalid.Message);
                return null;
            }
        }
    }

    static AddonFarmSessionReport ReadSession(WorkspaceId workspaceId, SavedVariablesFields row)
    {
        var id = row.OptionalPositiveInteger("id") ?? throw row.Invalid("id", "must be a positive integer");
        var player = row.Text("player");
        if (player.Length > 128)
        {
            throw row.Invalid("player", "must be at most 128 characters");
        }

        var startedAt = row.Timestamp("startTime");
        var endedAt = row.Timestamp("endTime");
        var wallSeconds = (long)(endedAt - startedAt).TotalSeconds;
        if (startedAt <= DateTimeOffset.UnixEpoch || wallSeconds is <= 0 or > 86_400)
        {
            throw row.Invalid("endTime", "must close a session of at most 24 hours that started after the Unix epoch");
        }

        var activeSeconds = row.Integer("duration");
        if (activeSeconds <= 0 || activeSeconds > wallSeconds)
        {
            throw row.Invalid("duration", "must be positive and fit within the session window");
        }

        var key = ObservationIdentifier.For("loot-appraiser-reloaded-session", workspaceId, player,
            id.ToString(CultureInfo.InvariantCulture), startedAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        return new(key.ToString("N"), null, player, startedAt, endedAt, activeSeconds, null, null, [], null,
            ObservationNotes(player, ReportedEstimate(row), activeSeconds), FarmSessionSource.LootAppraiserReloaded);
    }

    static long? ReportedEstimate(SavedVariablesFields row)
    {
        try
        {
            return row.OptionalInteger("totalValue") is long value && value is > 0 and <= SessionLimits.MaxCopperPerEntry ? value : null;
        }
        catch (InvalidSavedVariablesException)
        {
            // An unsupported estimate must not discard otherwise usable timings.
            return null;
        }
    }

    static IReadOnlyList<string> ObservationNotes(string player, long? reportedEstimate, long activeSeconds)
    {
        var notes = new List<string>
        {
            $"Reported for {player}; no Atlas character is linked.",
            "Saved through the reported end time; the addon can save while a session is running.",
            "Cash is unknown. Loot rows may include group drops and were not imported as owned loot."
        };
        if (reportedEstimate is long estimate)
        {
            notes.Add(FormattableString.Invariant($"Addon-reported loot estimate: {estimate} copper (not cash)."));
            if (activeSeconds >= 60)
            {
                var perHour = (long)Math.Round(estimate * 3600m / activeSeconds);
                notes.Add(FormattableString.Invariant($"Addon estimate per active hour: {perHour} copper."));
            }
        }
        else
        {
            notes.Add("No supported positive loot estimate was reported.");
        }

        return notes;
    }
}
