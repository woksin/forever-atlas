using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Leveling.PlayedTime;

namespace ForeverAtlas.Recap.TimeCapsules.Sealing;

/// <summary>Enrolls each linked character's observation sources in the parent command's protected append.</summary>
[Command, ProtocolOnly]
internal sealed record ReadCapsuleCharacter(CharacterId CharacterSource)
{
    public CapsuleCharacterRead Handle([LookUpBy(nameof(CharacterSource))] CharacterDirectoryEntry? directory,
        [LookUpBy(nameof(CharacterSource))] CharacterPlayedTime? played)
    {
        RequireProtection();
        return new(directory, played);
    }

    internal async Task<CapsuleCharacterRead> Read(ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        RequireProtection();
        var result = await pipeline.Execute<CapsuleCharacterRead>(this, cancellationToken);
        if (!result.IsSuccess) throw new CapsuleCharacterReadFailed(result);
        return result.Response ?? throw new CapsuleCharacterReadFailed(CommandResult.Error(result.CorrelationId, "The capsule character read returned no decision."));
    }

    static void RequireProtection()
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On) throw new ProtectedDecisionReadRequiresProtectedCommand();
    }
}

internal sealed class CapsuleCharacterReadFailed(CommandResult result) : Exception("The capsule character read failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class CapsuleCharacterReadFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = (exception as CapsuleCharacterReadFailed)?.Result;
        return result is not null;
    }
}
