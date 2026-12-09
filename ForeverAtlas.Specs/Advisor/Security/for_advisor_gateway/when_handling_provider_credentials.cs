using ForeverAtlas.Specs.Advisor.Security.for_advisor_gateway.given;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Advisor;
using ForeverAtlas.Advisor.Providers;
using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Diagnostics.Bundle.Download;
using ForeverAtlas.Diagnostics.Bundle.Logging;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using Microsoft.Extensions.Configuration;

namespace ForeverAtlas.Specs.Advisor.Security.for_advisor_gateway;

public class when_handling_provider_credentials
{
    [Fact]
    public async Task should_keep_the_cloud_key_out_of_commands_responses_logs_and_plaintext_storage()
    {
        using var advisor = new an_advisor();
        var configure = await advisor.Request(advisor.Api.Configure, new { kind = 1, model = "fixture", apiKey = an_advisor.KeyCanary });
        Assert.Equal(202, configure.Status);
        var command = Assert.IsType<ConfigureAiProvider>(Assert.Single(advisor.Commands));
        var settings = advisor.Cloud(command.Configuration.CredentialId) with { Revision = command.Configuration.Revision };
        advisor.Project(advisor.Own, settings);
        var status = await advisor.Request(advisor.Api.Status);
        var ask = await advisor.Request(advisor.Api.Ask, an_advisor.AskPayload(await advisor.Preview()));
        Assert.Equal(200, status.Status);
        Assert.Equal(200, ask.Status);
        Assert.Equal(1, advisor.Handler.Calls);
        Assert.Equal(an_advisor.KeyCanary, advisor.Handler.Bearer);
        foreach (var surface in new[] { configure.Body, status.Body, ask.Body, advisor.Handler.Body!, JsonSerializer.Serialize(command),
            System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(Assert.Single(advisor.ProtectedFiles))) }.Concat(advisor.Logs))
            Assert.DoesNotContain(an_advisor.KeyCanary, surface);
    }

    [Fact]
    public async Task should_not_log_the_provider_body_host_or_key_when_transport_fails()
    {
        using var advisor = new an_advisor();
        advisor.Project(advisor.Own, advisor.Cloud(advisor.Credentials.Store(an_advisor.KeyCanary)));
        advisor.Handler.Fail = true;
        var ask = await advisor.Request(advisor.Api.Ask, an_advisor.AskPayload(await advisor.Preview()));
        Assert.Equal(503, ask.Status);
        Assert.NotEmpty(advisor.Logs);
        foreach (var surface in advisor.Logs.Append(ask.Body))
        {
            Assert.DoesNotContain(an_advisor.KeyCanary, surface);
            Assert.DoesNotContain("api.openai.com", surface);
            Assert.DoesNotContain("What can I verify?", surface);
        }
    }

    [Fact]
    public void should_keep_only_referenced_and_recent_credential_files()
    {
        using var advisor = new an_advisor();
        var retained = advisor.Credentials.Store("fixture-retained");
        var fresh = advisor.Credentials.Store("fixture-fresh");
        var expired = advisor.Credentials.Store("fixture-expired");
        File.SetLastWriteTimeUtc(FileFor(retained), advisor.Now.AddMinutes(-20).UtcDateTime);
        File.SetLastWriteTimeUtc(FileFor(expired), advisor.Now.AddMinutes(-20).UtcDateTime);
        File.SetLastWriteTimeUtc(FileFor(fresh), advisor.Now.AddMinutes(-5).UtcDateTime);
        Assert.Equal(1, advisor.Credentials.RemoveOrphans(new HashSet<ProviderCredentialId> { retained }, advisor.Now, TimeSpan.FromMinutes(10)));
        Assert.True(File.Exists(FileFor(retained)));
        Assert.True(File.Exists(FileFor(fresh)));
        Assert.DoesNotContain(advisor.ProtectedFiles, path => Path.GetFileNameWithoutExtension(path) == expired.Value.ToString("N"));

        string FileFor(ProviderCredentialId id) => advisor.ProtectedFiles.Single(path => Path.GetFileNameWithoutExtension(path) == id.Value.ToString("N"));
    }

    [Fact]
    public void should_not_expose_credentials_in_the_workspace_export_contract()
    {
        var visited = new HashSet<Type>();
        var pending = new Queue<Type>();
        pending.Enqueue(typeof(WorkspaceExport));
        while (pending.TryDequeue(out var type))
        {
            if (!visited.Add(type)) continue;
            Assert.False(type.Namespace?.StartsWith("ForeverAtlas.Advisor", StringComparison.Ordinal) ?? false);
            if (type.HasElementType && type.GetElementType() is { } element) pending.Enqueue(element);
            foreach (var argument in type.GetGenericArguments()) pending.Enqueue(argument);
            if (type.Assembly != typeof(WorkspaceExport).Assembly) continue;
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                Assert.DoesNotContain("ApiKey", property.Name, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("Credential", property.Name, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("Secret", property.Name, StringComparison.OrdinalIgnoreCase);
                pending.Enqueue(property.PropertyType);
            }
        }
    }

    [Fact]
    public void should_never_add_keys_to_advisor_events()
    {
        var events = typeof(AdvisorApi).Assembly.GetTypes().Where(type =>
            type.Namespace?.StartsWith("ForeverAtlas.Advisor", StringComparison.Ordinal) == true && type.GetCustomAttribute<EventTypeAttribute>() is not null);
        Assert.NotEmpty(events);
        foreach (var property in events.SelectMany(type => type.GetProperties(BindingFlags.Instance | BindingFlags.Public)))
        {
            if (property.PropertyType == typeof(ProviderCredentialId) || property.PropertyType == typeof(ProviderHost) ||
                property.PropertyType == typeof(ProviderModel)) continue;
            Assert.DoesNotContain("ApiKey", property.Name, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Credential", property.Name, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Secret", property.Name, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Key", property.PropertyType.Name, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task should_redact_the_mcp_grant_in_the_support_bundle()
    {
        using var log = new SupportLog(TimeProvider.System);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["Advisor:Mcp:Token"] = an_advisor.KeyCanary }).Build();
        var bundle = new BundleContents(Substitute.For<IReadModels>(), configuration, new MarketAnalyticsStore(configuration), log, TimeProvider.System);
        var entries = await bundle.Read(CancellationToken.None);
        Assert.Equal("[redacted]", JsonNode.Parse(entries["config.json"])!["mcpGrant"]!.GetValue<string>());
        Assert.All(entries.Values, value => Assert.DoesNotContain(an_advisor.KeyCanary, value));
    }
}
