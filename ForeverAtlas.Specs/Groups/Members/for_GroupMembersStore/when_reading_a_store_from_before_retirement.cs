using ForeverAtlas.Groups.Members;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace ForeverAtlas.Specs.Groups.Members.for_GroupMembersStore;

public class when_reading_a_store_from_before_retirement : Specification
{
    [Fact]
    public void should_include_legacy_members_when_excluding_retired_members()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var workspace = Guid.NewGuid();
            var member = new GroupMemberId(Guid.NewGuid());
            var path = Directory.CreateDirectory(Path.Combine(directory.FullName, "group-members"));
            using (var db = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = Path.Combine(path.FullName, $"{workspace:D}.db"), Pooling = false
            }.ToString()))
            {
                db.Open();
                using var command = db.CreateCommand();
                command.CommandText = """
                    CREATE TABLE Members (Id TEXT PRIMARY KEY, Label TEXT NOT NULL, Created INTEGER NOT NULL, LastUsed INTEGER NOT NULL);
                    CREATE INDEX MemberAge ON Members(LastUsed);
                    INSERT INTO Members (Id, Label, Created, LastUsed) VALUES ($id, 'Sample-SampleRealm', 1, 1);
                    """;
                command.Parameters.AddWithValue("$id", member.Value.ToString("D"));
                command.ExecuteNonQuery();
            }
            var settings = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Storage:ChronicleDatabasePath"] = Path.Combine(directory.FullName, "chronicle.db")
            }).Build();
            using var store = new GroupMembersStore(settings);

            var members = store.Read(workspace, includeRetired: false);

            Assert.Single(members).Id.ShouldEqual(member);
        }
        finally { directory.Delete(recursive: true); }
    }
}
