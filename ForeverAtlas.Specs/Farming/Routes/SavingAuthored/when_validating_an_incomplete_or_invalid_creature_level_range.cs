// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Routes.SavingAuthored;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Farming.Routes.SavingAuthored;

public class when_validating_an_incomplete_or_invalid_creature_level_range : Specification
{
    [Theory]
    [InlineData(10, null)]
    [InlineData(null, 10)]
    [InlineData(0, 10)]
    [InlineData(10, 256)]
    [InlineData(20, 10)]
    public void should_reject_the_route_definition(int? minimum, int? maximum)
    {
        var definition = new FarmRouteDefinition("Loop", "1.15", "A", "B", ["Zone"], [], null, null, null,
            null, null, null, null, null, null) { CreatureLevelMin = minimum, CreatureLevelMax = maximum };
        var command = new SaveFarmRouteVersion(WorkspaceId.New(), new(Guid.NewGuid().ToString("D")), new(Guid.NewGuid()), null, definition);

        new SaveFarmRouteVersionValidator().Validate(command).Errors.Select(error => error.PropertyName)
            .ShouldContainOnly(nameof(command.Definition));
    }
}
