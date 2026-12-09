using Cratis.Chronicle.Reactors;
using ForeverAtlas.Diagnostics.Logging;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Advisor.Chat.Conversations;

[Reactor("delete-advisor-workspace-conversations")]
internal sealed class ConversationCleanupReactor(ConversationStore conversations, ILogger<ConversationCleanupReactor> logger) : IReactor
{
    public async Task Deleted(WorkspaceDeleted deleted, EventContext context)
    {
        if (!Guid.TryParse(context.EventSourceId.Value, out var workspace) || workspace == Guid.Empty)
        {
            ReviewedDiagnostic.Log(logger, LogLevel.Warning, "Local advisor conversation cleanup received an invalid workspace identity.");
            return;
        }

        try { await conversations.DeleteWorkspace(workspace); }
        catch (Exception error) when (ConversationStore.IsStorageFailure(error))
        {
            const string failure = "Local advisor conversation cleanup failed.";
            ReviewedDiagnostic.Log(logger, LogLevel.Warning, failure);
            // Fail the delivery so Chronicle can retry, without recording file paths or transcript content.
            throw new IOException(failure);
        }
    }
}
