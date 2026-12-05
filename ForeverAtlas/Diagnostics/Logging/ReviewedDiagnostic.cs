using ForeverAtlas.Diagnostics.Redaction;

namespace ForeverAtlas.Diagnostics.Logging;

/// <summary>
/// A deliberate opt-in for fixed guidance and reviewed safe facts. Never pass user, request, configuration,
/// third-party or exception text here. Ordinary ILogger calls retain only safe metadata.
/// </summary>
internal sealed record ReviewedDiagnostic(string Message, byte[]? AuditDigest)
{
    internal static void Log(ILogger logger, LogLevel level, string message, byte[]? auditDigest = null) =>
        logger.Log(level, default, new ReviewedDiagnostic(message, auditDigest), null, static (entry, _) => entry.Redact());

    internal string Redact()
    {
        var message = DiagnosticsRedaction.RedactText(Message, []);
        // This separate field is only for the keyed MCP audit digest, not a raw argument or credential.
        return AuditDigest is { Length: 32 } ? $"{message} Input hash: {Convert.ToHexString(AuditDigest)}." : message;
    }
}
