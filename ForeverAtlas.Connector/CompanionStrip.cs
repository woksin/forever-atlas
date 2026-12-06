using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

namespace ForeverAtlas.Connector;

internal static class CompanionStrip
{
    internal static int Open(ConnectorSettings settings)
    {
        var url = new Uri(settings.LocalEndpoint(), $"/companion?workspace={settings.WorkspaceId:D}");
        try
        {
            using var browser = Process.Start(new ProcessStartInfo(url.AbsoluteUri) { UseShellExecute = true });
            return 0;
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            ConnectorLog.Error(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "nb"
                ? "Kunne ikke åpne ledsagervinduet i standardnettleseren."
                : "Could not open the companion strip in the default browser.");
            return 1;
        }
    }
}
