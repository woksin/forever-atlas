using System.Diagnostics.CodeAnalysis;
using System.Net;
using Cratis.Arc.Exceptions;

namespace ForeverAtlas.Groups.Members;

internal sealed class GroupMembersRequestFailure(string code) : Exception(code)
{
    internal const string InactiveWorkspace = "group-members.inactive-workspace";
    internal const string LimitReached = "group-members.limit-reached";
    internal const string StorageUnavailable = "group-members.storage-unavailable";

    internal string Code { get; } = code;
}

internal sealed class GroupMembersExceptionResponseMapper : IExceptionResponseMapper
{
    public bool TryMap(Exception exception, [NotNullWhen(true)] out ExceptionResponse? response)
    {
        response = exception switch
        {
            GroupMembersRequestFailure { Code: GroupMembersRequestFailure.InactiveWorkspace } failure => new(HttpStatusCode.NotFound, failure.Code),
            GroupMembersRequestFailure { Code: GroupMembersRequestFailure.LimitReached } failure => new(HttpStatusCode.Conflict, failure.Code),
            GroupMembersRequestFailure { Code: GroupMembersRequestFailure.StorageUnavailable } failure =>
                new(HttpStatusCode.ServiceUnavailable, failure.Code),
            _ => null,
        };
        return response is not null;
    }
}
