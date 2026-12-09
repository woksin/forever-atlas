using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Specs.Workspaces.Changes.UndoingGroup.for_UndoChanges.given;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Workspaces.Changes.UndoingGroup.for_UndoChanges;

public class when_read_protection_is_disabled_at_runtime : two_retained_leveling_changes
{
    CommandResult _result = null!;

    void Establish() => scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
        new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = "Off" }).Build());

    async Task Because() => _result = await scenario.Execute(command);

    [Fact]
    public void should_fail_the_otherwise_valid_undo() => _result.HasExceptions.ShouldBeTrue();

    [Fact]
    public Task should_append_neither_compensation_nor_undo_marker() => scenario.ShouldNotHaveAppendedEvents();
}
