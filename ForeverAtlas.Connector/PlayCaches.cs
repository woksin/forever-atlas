using System.Globalization;
using System.Text.Json;

namespace ForeverAtlas.Connector;

/// <summary>Writes the five generated addon files that need no choices from the player, for one character.</summary>
/// <param name="settings">The Connector settings.</param>
/// <param name="cursorPath">Where write times are kept.</param>
/// <param name="report">Receives each line for the player. A line never holds a character key, a path or file content.</param>
internal sealed class PlayCaches(ConnectorSettings settings, string cursorPath, Action<string>? report = null)
{
    const string NothingWritten = "Nothing written:";
    const string UnexplainedRefusal = "The app cannot make this file for the character now.";
    const string LinkedHint = "This character is linked to another one in the app. Importing the latest addon data may help.";

    static readonly PlayFile[] _files =
    [
        new("goals", "Goals", AddonExportKind.Goals, Goals.Write),
        new("targets", "Targets", AddonExportKind.Targets, Targets.Write),
        new("tooltip-prices", "Tooltip prices", AddonExportKind.TooltipPrices, TooltipPrices.Write),
        new("farm-pace", "Farm pace", AddonExportKind.FarmPace, FarmPace.Write),
        new("level-splits", "Level splits", AddonExportKind.LevelSplits, LevelSplits.Write)
    ];

    readonly Action<string> _report = report ?? ConnectorLog.Write;

    internal static bool Writes(string cache) => _files.Any(file => file.Cache == cache);

    /// <summary>
    /// Writes the files for the character with this name, or for <c>Name#number</c> when several share it.
    /// Expected failures are reported, not thrown.
    /// </summary>
    /// <returns>Whether all five files are written or unchanged.</returns>
    internal async Task<bool> Write(AppClient app, string name, CancellationToken cancellationToken)
    {
        if (!await HasNonDemoWorkspace(app, cancellationToken) ||
            await Find(name, cancellationToken) is not { } character ||
            await TargetFor(app, character, cancellationToken) is not { } target) return false;

        var usable = 0;
        foreach (var file in _files)
        {
            var (isUsable, outcome) = await Write(app, file, character, target, cancellationToken);
            _report($"{file.Label}: {outcome}");
            if (isUsable) usable++;
        }

        if (usable > 0) _report("Log in, or type /reload, to see it.");
        return usable == _files.Length;
    }

    async Task<bool> HasNonDemoWorkspace(AppClient app, CancellationToken cancellationToken)
    {
        var confirmed = false;
        try { confirmed = await app.HasNonDemoWorkspace(cancellationToken); }
        catch (Exception error) when (IsExpected(error, cancellationToken)) { }
        if (!confirmed) _report($"{NothingWritten} the paired workspace is a demo or could not be confirmed. Check that the app is running.");
        return confirmed;
    }

    async Task<AddonCharacter?> Find(string name, CancellationToken cancellationToken)
    {
        AddonCharacter[] characters;
        try { characters = await AddonCharacter.ReadConfigured(settings, cancellationToken); }
        catch (Exception error) when (IsExpected(error, cancellationToken))
        {
            _report($"{NothingWritten} the characters in a configured ForeverAtlas.lua file could not be read. Check sources in connector.json, then log in and out once.");
            return null;
        }

        var (sharedName, number) = SplitNumber(name);
        // The game may write its characters in another order each time, so the number follows the id instead.
        var sameName = characters.Where(character => character.Name.Equals(sharedName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(character => character.Id).ToArray();
        if (number is null && sameName.Length == 1) return sameName[0];
        if (number is { } chosen && chosen >= 1 && chosen <= sameName.Length) return sameName[chosen - 1];

        if (sameName.Length > 0)
        {
            _report($"{NothingWritten} choose one of these characters by its number.");
            for (var index = 0; index < sameName.Length; index++)
                _report(FormattableString.Invariant($"  {sameName[index].Name}#{index + 1}"));
        }
        else if (characters.Length > 0)
        {
            _report($"{NothingWritten} no character has that name. These were found:");
            foreach (var found in characters.Select(character => character.Name).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase))
                _report($"  {found}");
        }
        else _report($"{NothingWritten} no characters were found in the configured ForeverAtlas.lua files.");
        return null;
    }

    static (string Name, int? Number) SplitNumber(string name)
    {
        var mark = name.LastIndexOf('#');
        return mark > 0 && int.TryParse(name.AsSpan(mark + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? (name[..mark], number) : (name, null);
    }

    async Task<AddonExportTarget?> TargetFor(AppClient app, AddonCharacter character, CancellationToken cancellationToken)
    {
        try { return await app.ExportTargetFor(character, cancellationToken); }
        catch (Exception error) when (IsExpected(error, cancellationToken))
        {
            _report($"{NothingWritten} the app could not tell whether this character is linked to another one.");
            return null;
        }
    }

    async Task<(bool IsUsable, string Outcome)> Write(AppClient app, PlayFile file, AddonCharacter character, AddonExportTarget target, CancellationToken cancellationToken)
    {
        try
        {
            // A linked character is asked for with its own key. The app refuses when that is not the key it saw last.
            var characterId = target switch
            {
                AddonExportTarget.Own own => own.CharacterId,
                AddonExportTarget.Linked linked => linked.KeptCharacterId,
                _ => throw new ArgumentOutOfRangeException(nameof(target))
            };
            var export = await app.Export(file.Kind, characterId, character.Key, cancellationToken);
            if (export is AddonExport.Refused refused) return (false, $"not written. {Explain(refused, target)}");
            if (export is not AddonExport.Document document) throw new ArgumentOutOfRangeException(nameof(app));

            var expected = new ExpectedScope(settings.WorkspaceId, character.Key);
            if (!await file.Write(settings, document.Content, expected, cancellationToken)) return (true, "unchanged.");
            await CacheWriteCursor.Record(settings, cursorPath, file.Cache, cancellationToken);
            return (true, "written.");
        }
        catch (Exception error) when (IsExpected(error, cancellationToken))
        {
            return (false, $"not written. {Explain(error)}");
        }
    }

    static string Explain(AddonExport.Refused refused, AddonExportTarget target)
    {
        var reasons = refused.Reasons.Length > 0 ? string.Join(' ', refused.Reasons) : UnexplainedRefusal;
        return target is AddonExportTarget.Linked ? $"{reasons} {LinkedHint}" : reasons;
    }

    // Only the Connector's own InvalidDataException messages are fixed text; others can hold a path or part of a document.
    static string Explain(Exception error) => error switch
    {
        InvalidDataException => error.Message,
        HttpRequestException or OperationCanceledException => "The app did not answer or refused the request.",
        JsonException => "The app sent a file the Connector cannot read.",
        _ => "The addon folder could not be read or changed."
    };

    static bool IsExpected(Exception error, CancellationToken cancellationToken) =>
        !cancellationToken.IsCancellationRequested && Errors.IsExpected(error);

    delegate Task<bool> Writer(ConnectorSettings settings, ReadOnlyMemory<byte> json, ExpectedScope expected, CancellationToken cancellationToken);

    sealed record PlayFile(string Cache, string Label, AddonExportKind Kind, Writer Write);
}
