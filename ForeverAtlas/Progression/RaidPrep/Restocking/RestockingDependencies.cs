using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Progression.Raids;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.RaidPrep.Restocking;

/// <summary>Reads each needed restock dependency in the parent command's protected unit.</summary>
internal sealed class RestockingDependencies(ICommandPipeline pipeline, CancellationToken cancellationToken)
{
    internal Task<CharacterDirectoryEntry?> DirectoryEntryAt(CharacterId source) => Read<CharacterDirectoryEntry>(new ReadRestockingDirectoryEntry(source));

    internal Task<RaidPlan?> RaidPlanAt(RaidPlanId source) => Read<RaidPlan>(new ReadRestockingRaidPlan(source));

    internal Task<RestockProfile?> ProfileAt(RestockProfileId source) => Read<RestockProfile>(new ReadRestockingProfile(source));

    internal Task<RestockTemplateBook?> TemplatesAt(WorkspaceId source) => Read<RestockTemplateBook>(new ReadRestockingTemplates(source));

    internal Task<CharacterDetail?> CharacterDetailAt(CharacterId source) => Read<CharacterDetail>(new ReadRestockingCharacterDetail(source));

    async Task<T?> Read<T>(object command) where T : class
    {
        RequireReadProtection();
        var read = await pipeline.Execute<RestockingSnapshot<T>>(command, cancellationToken);
        if (!read.IsSuccess)
            throw new RestockingDependencyReadFailed(read);

        var snapshot = read.Response ?? throw new RestockingDependencyReadFailed(
            CommandResult.Error(read.CorrelationId, "The restocking dependency read did not return a snapshot."));
        return snapshot.Value;
    }

    // The parent and each child resolve their own effective mode.
    internal static void RequireReadProtection()
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }
    }
}

// A successful protected read can find no row; a missing envelope is a pipeline failure.
internal sealed record RestockingSnapshot<T>(T? Value) where T : class;

[Command, ProtocolOnly]
internal sealed record ReadRestockingDirectoryEntry(CharacterId CharacterSource)
{
    public RestockingSnapshot<CharacterDirectoryEntry> Handle([LookUpBy(nameof(CharacterSource))] CharacterDirectoryEntry? character)
    {
        RestockingDependencies.RequireReadProtection();
        return new(character);
    }
}

[Command, ProtocolOnly]
internal sealed record ReadRestockingRaidPlan(RaidPlanId PlanSource)
{
    public RestockingSnapshot<RaidPlan> Handle([LookUpBy(nameof(PlanSource))] RaidPlan? plan)
    {
        RestockingDependencies.RequireReadProtection();
        return new(plan);
    }
}

[Command, ProtocolOnly]
internal sealed record ReadRestockingProfile(RestockProfileId ProfileSource)
{
    public RestockingSnapshot<RestockProfile> Handle([LookUpBy(nameof(ProfileSource))] RestockProfile? profile)
    {
        RestockingDependencies.RequireReadProtection();
        return new(profile);
    }
}

[Command, ProtocolOnly]
internal sealed record ReadRestockingTemplates(WorkspaceId WorkspaceSource)
{
    public RestockingSnapshot<RestockTemplateBook> Handle([LookUpBy(nameof(WorkspaceSource))] RestockTemplateBook? templates)
    {
        RestockingDependencies.RequireReadProtection();
        return new(templates);
    }
}

[Command, ProtocolOnly]
internal sealed record ReadRestockingCharacterDetail(CharacterId CharacterSource)
{
    public RestockingSnapshot<CharacterDetail> Handle([LookUpBy(nameof(CharacterSource))] CharacterDetail? character)
    {
        RestockingDependencies.RequireReadProtection();
        return new(character);
    }
}

internal sealed class RestockingDependencyReadFailed(CommandResult result) : Exception("The restocking dependency read failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class RestockingDependencyReadFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = (exception as RestockingDependencyReadFailed)?.Result;
        return result is not null;
    }
}
