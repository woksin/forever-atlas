using ForeverAtlas.Advisor.Chat.Evidence;
using ForeverAtlas.Advisor.Chat.GroundedChat;
using ForeverAtlas.Advisor.Providers;

namespace ForeverAtlas.Advisor.Chat.Conversations;

internal sealed record SavedConversation(Guid Id, string Title, string Question, EvidenceItem[] Observations,
    AdvisorAnswer Result, ProviderDescription Provider, DateTimeOffset ConsentedAt, DateTimeOffset AnsweredAt, DateTimeOffset UpdatedAt)
{
    public SavedConversationSummary Summary() => new(Id, Title, UpdatedAt);
}

internal sealed record SavedConversationSummary(Guid Id, string? Title, DateTimeOffset? UpdatedAt);
