namespace ForeverAtlas.Composition;

/// <summary>
/// Stops a start that would silently show an empty application while earlier Chronicle data is still in the data folder.
/// </summary>
internal static class OldChronicleData
{
    internal const string ChoiceFile = ".chronicle-store-choice";
    internal const string InstructionsFile = "MOVE-CHRONICLE-DATA.txt";

    /// <summary>What to tell the user, or <see langword="null"/> when there is nothing to choose. Changes no file.</summary>
    internal static string? Instructions(string dataFolder, string volume) =>
        !File.Exists(Path.Combine(dataFolder, "chronicle.db")) || File.Exists(Path.Combine(dataFolder, ChoiceFile))
            ? null
            : $"""
              Forever Atlas now keeps Chronicle's data in the Docker volume `{volume}`. Your earlier data is in `{dataFolder}` and has not been changed.
              To keep it: make sure the app is stopped, then run this command. It copies only into an empty volume.
              docker run --rm -v "{dataFolder}":/from:ro -v {volume}:/to busybox sh -c 'if [ -n "$(ls -A /to)" ]; then echo "The volume already has data. Nothing was copied."; exit 1; fi; cd /from && cp {FilesToCopy(dataFolder)} /to/'
              To start empty instead, skip that command.
              Then create the file `{Path.Combine(dataFolder, ChoiceFile)}` and start again. If the command failed, do not create the file.
              A copy that stopped halfway leaves an incomplete volume: remove it with `docker volume rm {volume}` and run the command again.
              """;

    // Each database and, when present, its write-ahead log. SQLite rebuilds the shared-memory file.
    static string FilesToCopy(string dataFolder) =>
        string.Join(' ', Directory.GetFiles(dataFolder, "chronicle*")
            .Select(file => Path.GetFileName(file))
            .Where(name => name.EndsWith(".db", StringComparison.Ordinal) || name.EndsWith(".db-wal", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(name => $"\"{name}\""));
}
