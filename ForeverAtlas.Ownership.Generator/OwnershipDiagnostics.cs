using Microsoft.CodeAnalysis;

namespace ForeverAtlas.Ownership.Generator;

internal static class OwnershipDiagnostics
{
    const string Category = "ForeverAtlas.Ownership";

    static DiagnosticDescriptor Error(string id, string title, string message) =>
        new(id, title, message, Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor MissingOwnership = Error(
        "ATLOWN001", "Event type declares no erasure ownership", "Event type '{0}' must declare [OwnedBy] so workspace erasure knows who owns the fact");

    internal static readonly DiagnosticDescriptor OrphanOwnership = Error(
        "ATLOWN002", "Ownership declared on a type that is not an event", "Type '{0}' declares [OwnedBy] but is not an [EventType]");

    internal static readonly DiagnosticDescriptor InvalidOwnership = Error(
        "ATLOWN003", "Undefined erasure ownership", "Event type '{0}' declares an [OwnedBy] value that is not a defined EventOwnership");

    internal static readonly DiagnosticDescriptor DuplicateEventId = Error(
        "ATLOWN004", "Duplicate event type id", "Event type id '{0}' is declared by more than one type: '{1}' and '{2}'");

    internal static readonly DiagnosticDescriptor UnsupportedEvent = Error(
        "ATLOWN005", "Unsupported event type declaration", "Event type '{0}' is not supported by workspace erasure: {1}");

    internal static readonly DiagnosticDescriptor MissingSymbol = Error(
        "ATLOWN006", "Erasure ownership inputs are unavailable", "Workspace erasure ownership cannot be generated: {0}");
}
