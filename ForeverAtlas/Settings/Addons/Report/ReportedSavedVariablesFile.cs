namespace ForeverAtlas.Settings.Addons.Report;

/// <summary>
/// File system metadata of a declared SavedVariables file. For the character scope the newest of the account's
/// character files is reported and <paramref name="FileCount"/> says how many exist.
/// </summary>
public record ReportedSavedVariablesFile(string Name, string Scope, string Account, DateTimeOffset LastWrite, long SizeBytes, int FileCount);
