using System.Diagnostics.CodeAnalysis;
using System.Net;
using Cratis.Arc.Exceptions;

namespace ForeverAtlas.Workspaces.PlayersMet;

internal sealed class PlayersMetRequestFailure(string code) : Exception(code)
{
    internal const string InvalidPage = "players-met.invalid-page";
    internal const string InactiveWorkspace = "players-met.inactive-workspace";
    internal const string InvalidPerson = "players-met.invalid-person";
    internal const string StorageUnavailable = "players-met.storage-unavailable";

    internal string Code { get; } = code;
}

internal sealed class PlayersMetExceptionResponseMapper : IExceptionResponseMapper
{
    public bool TryMap(Exception exception, [NotNullWhen(true)] out ExceptionResponse? response)
    {
        response = exception switch
        {
            PlayersMetRequestFailure { Code: PlayersMetRequestFailure.InvalidPage } failure =>
                new(HttpStatusCode.BadRequest, failure.Code),
            PlayersMetRequestFailure { Code: PlayersMetRequestFailure.InactiveWorkspace or PlayersMetRequestFailure.InvalidPerson } failure =>
                new(HttpStatusCode.NotFound, failure.Code),
            PlayersMetRequestFailure { Code: PlayersMetRequestFailure.StorageUnavailable } failure =>
                new(HttpStatusCode.ServiceUnavailable, failure.Code),
            _ => null,
        };
        return response is not null;
    }
}
