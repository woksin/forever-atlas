using System.Net.Http.Headers;
using System.Text.Json;
using ForeverAtlas.Advisor.Providers;

namespace ForeverAtlas.Advisor.Chat.GroundedChat;

internal interface IAdvisorModelAdapter
{
    object Payload(string model, string instructions, string input, int maxTokens);
    void Authorize(HttpRequestMessage request, string key);
    ModelOutput Read(JsonElement body);
}

internal sealed record ModelOutput(string? Text, int? InputTokens, int? OutputTokens);

internal static class ModelAdapters
{
    static readonly OllamaAdapter Ollama = new();
    static readonly OpenAiCompatibleAdapter OpenAiCompatible = new();
    static readonly AnthropicAdapter Anthropic = new();

    public static IAdvisorModelAdapter For(AiProviderKind kind) => kind switch
    {
        AiProviderKind.Ollama => Ollama,
        AiProviderKind.OpenAiCompatible or AiProviderKind.LocalOpenAiCompatible => OpenAiCompatible,
        AiProviderKind.Anthropic => Anthropic,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    static object Message(string role, string content) => new { role, content };

    static JsonElement Property(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : default;

    static int? Count(JsonElement element, string name) =>
        Property(element, name) is { ValueKind: JsonValueKind.Number } count && count.TryGetInt32(out var value) && value >= 0 ? value : null;

    sealed class OllamaAdapter : IAdvisorModelAdapter
    {
        public object Payload(string model, string instructions, string input, int maxTokens) => new
        {
            model,
            messages = new[] { Message("system", instructions), Message("user", input) },
            stream = false,
            format = "json",
            options = new { num_predict = maxTokens }
        };

        public void Authorize(HttpRequestMessage request, string key) { }

        public ModelOutput Read(JsonElement body) => new(body.GetProperty("message").GetProperty("content").GetString(),
            Count(body, "prompt_eval_count"), Count(body, "eval_count"));
    }

    sealed class OpenAiCompatibleAdapter : IAdvisorModelAdapter
    {
        public object Payload(string model, string instructions, string input, int maxTokens) => new
        {
            model,
            messages = new[] { Message("system", instructions), Message("user", input) },
            stream = false,
            response_format = new { type = "json_object" },
            max_completion_tokens = maxTokens
        };

        public void Authorize(HttpRequestMessage request, string key) => request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);

        public ModelOutput Read(JsonElement body)
        {
            var usage = Property(body, "usage");
            return new(body.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString(),
                Count(usage, "prompt_tokens"), Count(usage, "completion_tokens"));
        }
    }

    sealed class AnthropicAdapter : IAdvisorModelAdapter
    {
        public object Payload(string model, string instructions, string input, int maxTokens) => new
        {
            model,
            system = instructions,
            messages = new[] { Message("user", input) },
            max_tokens = maxTokens
        };

        public void Authorize(HttpRequestMessage request, string key)
        {
            request.Headers.Add("x-api-key", key);
            request.Headers.Add("anthropic-version", "2023-06-01");
        }

        public ModelOutput Read(JsonElement body)
        {
            var usage = Property(body, "usage");
            return new(body.GetProperty("content")[0].GetProperty("text").GetString(), Count(usage, "input_tokens"), Count(usage, "output_tokens"));
        }
    }
}
