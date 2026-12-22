namespace ForeverAtlas.Composition;

/// <summary>
/// Stops a start that would silently show an empty application while earlier Chronicle data is still in the data folder.
/// </summary>
internal static class OldChronicleData
{
    internal const string ChoiceFile = ".chronicle-store-choice";

    /// <summary>What to tell the user, or <see langword="null"/> when there is nothing to choose. Changes no file.</summary>
    internal static string? Instructions(string dataFolder, string volume) =>
        !File.Exists(Path.Combine(dataFolder, "chronicle.db")) || File.Exists(Path.Combine(dataFolder, ChoiceFile))
            ? null
            : $"""
              Forever Atlas now keeps Chronicle's data in the Docker volume `{volume}`. Your earlier data is in `{dataFolder}` and has not been changed.
              To keep it: make sure the app is stopped, then run (only into an empty volume)
              docker run --rm -v "{dataFolder}":/from:ro -v {volume}:/to busybox sh -ec 'for db in /from/chronicle*.db; do cp "$db" /to/; if [ -f "$db-wal" ]; then cp "$db-wal" /to/; fi; done'
              To start empty instead, skip that command.
              Then create the file `{Path.Combine(dataFolder, ChoiceFile)}` and start again.
              """;
}
