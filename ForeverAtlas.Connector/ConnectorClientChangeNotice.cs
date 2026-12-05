using System.Globalization;
using ForeverAtlas.Diagnostics.Redaction;

namespace ForeverAtlas.Connector;

internal sealed record ConnectorClientChangeNotice(string? Name, DateTimeOffset LatestObservationAt, DateTimeOffset? FirstAffectedAt)
{
    internal void Write()
    {
        var bokmal = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName is "nb" or "no";
        // The returned name is workspace data, not a diagnostic identifier.
        var observer = DiagnosticsRedaction.WithholdUntrustedText();
        ConnectorLog.Error(FirstAffectedAt is { } affected
            ? Changed(observer, affected.ToLocalTime(), bokmal)
            : Withheld(observer, LatestObservationAt.ToLocalTime(), bokmal));
    }

    static string Changed(string observer, DateTimeOffset affected, bool bokmal) => bokmal
        ? $"{observer}: Realmnavnet ble ikke lenger rapportert fra målingen {affected:g}. Dette er ikke bevis på duplikater eller tap av data og endrer ikke totalene. Se gjennom mulige duplikater før du bruker samlede totaler."
        : $"{observer}: Realm name stopped being reported. First affected capture: {affected:g}. This is not evidence of duplicates or data loss and does not change totals. Review suspected duplicates before relying on combined totals.";

    static string Withheld(string observer, DateTimeOffset latest, bool bokmal) => bokmal
        ? $"{observer}: Sammenligningen er holdt tilbake for observasjonen {latest:g}. Tillegget kan være for gammelt, eller målemetadata kan mangle eller sprike. Oppdater tillegget og importer en ny måling."
        : $"{observer}: Comparison withheld for the observation on {latest:g}. The addon may be too old, or capture metadata may be missing or conflicting. Update the addon and import a fresh capture.";
}
