using ForeverAtlas.Accounts.Import.Demo;

namespace ForeverAtlas.Specs.Accounts.Import.Demo.given;

/// <summary>Every concrete demo seed of the application assembly, as production discovery sees them.</summary>
public static class all_demo_seeds
{
    public static IDemoSeed[] Create() =>
    [
        .. typeof(IDemoSeed).Assembly.GetTypes()
            .Where(type => typeof(IDemoSeed).IsAssignableFrom(type) && type is { IsClass: true, IsAbstract: false })
            .Select(type => (IDemoSeed)Activator.CreateInstance(type)!)
    ];
}
