using ForeverAtlas.Composition;

namespace ForeverAtlas.Specs.Composition.for_OldChronicleData;

public sealed class when_earlier_chronicle_data_is_in_the_data_folder : IDisposable
{
    const string Volume = "atlas-data";
    readonly string _folder = Directory.CreateTempSubdirectory("atlas-old-data-").FullName;

    public when_earlier_chronicle_data_is_in_the_data_folder() => File.WriteAllText(Path.Combine(_folder, "chronicle.db"), "earlier");

    [Fact]
    public void should_refuse_to_start_with_instructions_and_leave_the_data_alone()
    {
        var instructions = OldChronicleData.Instructions(_folder, Volume);

        Assert.Contains(Volume, instructions);
        Assert.Contains(_folder, instructions);
        Assert.Equal("earlier", File.ReadAllText(Path.Combine(_folder, "chronicle.db")));
    }

    [Fact]
    public void should_start_once_the_choice_is_recorded()
    {
        File.WriteAllText(Path.Combine(_folder, OldChronicleData.ChoiceFile), string.Empty);

        Assert.Null(OldChronicleData.Instructions(_folder, Volume));
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);
}
