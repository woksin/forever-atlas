using System.Text;
using System.Text.Json;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using ForeverAtlas.Groups.Council;
using ForeverAtlas.Groups.Council.Importing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Specs.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Erasure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Profile = ForeverAtlas.Groups.LootProfile.LootProfile;

namespace ForeverAtlas.Specs.Groups.Council.for_ImportCouncilProfile;

public class when_importing_a_shared_file : Specification
{
    public enum ImportCase { Valid, Malformed, Oversized, Duplicate, UnknownField, WrongSchema, ForeignMember, RetiredBeforeCommit, ValidTooLong }

    [Theory]
    [InlineData(ImportCase.Valid)]
    [InlineData(ImportCase.Malformed)]
    [InlineData(ImportCase.Oversized)]
    [InlineData(ImportCase.Duplicate)]
    [InlineData(ImportCase.UnknownField)]
    [InlineData(ImportCase.WrongSchema)]
    [InlineData(ImportCase.ForeignMember)]
    [InlineData(ImportCase.RetiredBeforeCommit)]
    [InlineData(ImportCase.ValidTooLong)]
    public async Task should_commit_only_a_whole_v1_profile_for_a_member_of_the_active_workspace(ImportCase kind)
    {
        using var fixture = new PrivateMembersStore();
        using var directory = new CouncilTestDirectory();
        await using var scenario = new CommandScenario<ImportCouncilProfile>();
        fixture.ConfigureCommands(scenario.Services);
        var workspace = WorkspaceId.New();
        var member = new GroupMemberId(Guid.NewGuid());
        var now = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        const string previous = "previous profile";
        const string shared = "shared character";
        fixture.Store.Add(kind == ImportCase.ForeignMember ? Guid.NewGuid() : workspace.Value, member, "Local label", now);
        directory.Store.Save(workspace.Value, new StoredProfile(member, now.ToUnixTimeSeconds(), new(2026, 12, 10), false, previous));
        scenario.Services.AddSingleton(directory.Store);
        scenario.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(now));
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false));
        if (kind == ImportCase.RetiredBeforeCommit) scenario.AppendConcurrently(workspace, new WorkspaceSourceRetired(workspace, Guid.NewGuid()));
        var file = Encoding.UTF8.GetString(new Profile { Identity = new(shared, null, null, null) }.ToJson());
        var input = kind switch
        {
            ImportCase.Malformed => file[..^1],
            ImportCase.Oversized => file.Replace(shared, "Renée", StringComparison.Ordinal).PadRight(LootProfileReader.MaxBytes),
            ImportCase.Duplicate => file.Insert(1, "\"schemaVersion\":1,"),
            ImportCase.UnknownField => file.Insert(1, "\"notConsented\":\"content\","),
            ImportCase.WrongSchema => file.Replace("loot-profile/1", "loot-profile/2", StringComparison.Ordinal),
            ImportCase.ValidTooLong => file.Insert(1, "\"validUntil\":\"2027-03-02\","),
            _ => file,
        };

        var result = await scenario.Execute(new(workspace, member, input), TestContext.Current.CancellationToken);

        var stored = directory.Store.Read(workspace.Value).Single();
        if (kind != ImportCase.Valid)
        {
            result.ValidationResults.ShouldContain(validation => validation.Reason == (kind == ImportCase.RetiredBeforeCommit
                ? ValidationResultReason.ConcurrencyViolation : ValidationResultReason.Rule));
            await scenario.ShouldNotHaveAppendedEvents();
            stored.Contents.ShouldEqual(previous);
            return;
        }
        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<ImportCouncilProfile, CouncilProfilesImported>(workspace, fact => fact.WorkspaceId == workspace && fact.Count == 1);
        stored.Contents.ShouldEqual(file);
        stored.AssumedValidity.ShouldBeTrue();
        stored.ValidUntil.ShouldEqual(new DateOnly(2026, 12, 15));
        var log = await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, workspace);
        var serialized = JsonSerializer.Serialize(log.Select(row => row.Content));
        serialized.ShouldNotContain(shared);
        serialized.ShouldNotContain(member.Value.ToString());
    }
}

internal sealed class CouncilTestDirectory : IDisposable
{
    readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory();
    internal CouncilProfileChanges Changes { get; } = new();
    internal ProfileStore Store { get; }

    internal CouncilTestDirectory() => Store = new(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Storage:ChronicleDatabasePath"] = Path.Combine(_directory.FullName, "chronicle.db"),
    }).Build(), Changes);

    public void Dispose() => _directory.Delete(recursive: true);
}
