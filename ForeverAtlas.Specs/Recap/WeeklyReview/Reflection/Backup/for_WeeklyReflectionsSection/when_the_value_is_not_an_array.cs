using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Recap.WeeklyReview.Reflection.Backup;

namespace ForeverAtlas.Specs.Recap.WeeklyReview.Reflection.Backup.for_WeeklyReflectionsSection;

public class when_the_value_is_not_an_array : Specification
{
    WeeklyReflectionsSection _section = null!;
    Exception? _error;

    void Establish() => _section = new(Substitute.For<IReadModels>());

    void Because()
    {
        using var document = JsonDocument.Parse("""{"weekStart":"2031-06-02"}""");
        try
        {
            _section.Bind(document.RootElement.Clone(), new(JsonSerializerDefaults.Web));
        }
        catch (JsonException error)
        {
            _error = error;
        }
    }

    [Fact] public void should_refuse_the_file_as_unreadable() => _error.ShouldNotBeNull();
}
