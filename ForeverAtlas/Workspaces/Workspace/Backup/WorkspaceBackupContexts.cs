using System.Collections.Concurrent;
using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Providers;

namespace ForeverAtlas.Workspaces.Workspace.Backup;

/// <summary>Who the captured JSON is for. A section may leave out what the audience must not receive.</summary>
public enum BackupAudience
{
    /// <summary>The snapshot a merge compares against the file; it never leaves the application.</summary>
    MergeSnapshot,

    /// <summary>A backup kept by the application.</summary>
    StoredBackup,

    /// <summary>A file handed to the player.</summary>
    PrivateExport
}

/// <summary>A character identity of the workspace; retired characters are part of a backup.</summary>
public record BackupCharacter(Guid Id, bool IsRetired);

/// <summary>What a section sees when it captures.</summary>
/// <param name="Workspace">The workspace being captured.</param>
/// <param name="Characters">Every character identity of the workspace, including retired ones.</param>
/// <param name="SelectedCharacterIds">The identities the backup selected.</param>
/// <param name="Audience">Who receives the JSON.</param>
/// <param name="IsDemo">Whether the workspace is the demo workspace.</param>
/// <param name="Json">The application's serializer options.</param>
public sealed record BackupCaptureContext(WorkspaceId Workspace, IReadOnlyList<BackupCharacter> Characters, IReadOnlySet<Guid> SelectedCharacterIds,
    BackupAudience Audience, bool IsDemo, JsonSerializerOptions Json)
{
    readonly ConcurrentDictionary<(string Key, Type Type), object> _shared = new();

    /// <summary>Reads once per capture run what several sections of one release group derive their value from. The producer owns the key.
    /// The memo lives on this context, one instance per capture run, never on a section.</summary>
    public Task<T> Shared<T>(string key, Func<CancellationToken, Task<T>> load, CancellationToken cancellationToken) =>
        ((Lazy<Task<T>>)_shared.GetOrAdd((key, typeof(T)), _ => new Lazy<Task<T>>(() => load(cancellationToken)))).Value;
}

/// <summary>The protected reads a merge command injected, keyed by the type of each read.</summary>
public sealed class BackupGuardedReads(IReadOnlyDictionary<Type, object?> reads)
{
    /// <summary>No protected reads.</summary>
    public static BackupGuardedReads None { get; } = new(new Dictionary<Type, object?>());

    /// <summary>The injected read of the type, or null when the command holds none.</summary>
    public T? Get<T>() where T : class => reads.TryGetValue(typeof(T), out var read) ? read as T : null;
}

/// <summary>A section's destination value as the protected reads hold it.</summary>
/// <param name="Value">The value in the file's shape; null when the destination holds none.</param>
public sealed record BackupGuarded(JsonElement? Value);

/// <summary>What a section needs to read the destination before a restore.</summary>
/// <param name="Workspace">The destination workspace.</param>
/// <param name="Merging">Whether the restore is part of a merge.</param>
/// <param name="Guarded">The protected reads of the merge command; none for a new import.</param>
/// <param name="File">The JSON of a present section of the file by name.</param>
/// <param name="Fingerprint">The fingerprint of the file.</param>
public sealed record BackupDestination(WorkspaceId Workspace, bool Merging, BackupGuardedReads Guarded, Func<string, JsonElement?> File, string Fingerprint);

/// <summary>How an incoming row relates to the destination.</summary>
public enum BackupMatchState
{
    /// <summary>The destination has no such row.</summary>
    New,

    /// <summary>The destination holds the same row.</summary>
    Identical,

    /// <summary>The destination holds a different row under the same key.</summary>
    Conflicting,

    /// <summary>The row repeats an earlier row of the file.</summary>
    Shadowed
}

/// <summary>One incoming row, the destination row it matched and how they relate.</summary>
public record BackupMatch(BackupEntry Incoming, BackupEntry? Live, BackupMatchState State);

/// <summary>What the merge compared and the player chose, as the restore reads it. Access is limited to the section's own name, its groups and its dependencies.</summary>
public sealed class BackupMergeView
{
    /// <summary>The JSON of a section in the file.</summary>
    public Func<string, JsonElement?> File { get; init; } = _ => null;

    /// <summary>The JSON of a section in the destination.</summary>
    public Func<string, JsonElement?> Live { get; init; } = _ => null;

    /// <summary>The comparison of the group's rows.</summary>
    public Func<string, IReadOnlyList<BackupMatch>> Matches { get; init; } = _ => [];

    /// <summary>The rows the player took for the group; null when the group wrote nothing.</summary>
    public Func<string, IReadOnlyList<BackupEntry>?> Taken { get; init; } = _ => null;
}

/// <summary>How the rows of a group are placed against the destination.</summary>
public enum BackupRowPlacement
{
    /// <summary>The central dispatch of the legacy comparison.</summary>
    Auto,

    /// <summary>Rows are placed by where their character lands, skipping routed rows.</summary>
    Landed,

    /// <summary>Rows are placed by where their character lands, keeping routed rows.</summary>
    LandedKeepRouted,

    /// <summary>Rows are matched by key alone.</summary>
    Keyed
}

/// <summary>Where a character of the file lands in the destination.</summary>
public record BackupLanding(bool Routed, Guid? LiveId, bool ArchivedHere);

/// <summary>The comparison of one merge group, which a section may adjust through <see cref="IWorkspaceBackupSection.Matched"/>.</summary>
public sealed class BackupMatchRows(IEnumerable<BackupMatch> rows, IReadOnlyList<BackupEntry> live, Func<Guid, BackupLanding> lands, WorkspaceId workspace, string salt)
{
    readonly List<BackupMatch> _rows = [.. rows];

    /// <summary>The incoming rows with their state.</summary>
    public IReadOnlyList<BackupMatch> Rows => _rows;

    /// <summary>The destination rows of the group.</summary>
    public IReadOnlyList<BackupEntry> Live { get; } = live;

    /// <summary>Where a character of the file lands.</summary>
    public Func<Guid, BackupLanding> Lands { get; } = lands;

    /// <summary>The destination workspace.</summary>
    public WorkspaceId Workspace { get; } = workspace;

    /// <summary>The file's fingerprint salt.</summary>
    public string Salt { get; } = salt;

    /// <summary>JSON options used to produce the preview rows.</summary>
    internal JsonSerializerOptions Json { get; init; } = JsonSerializerOptions.Web;

    /// <summary>What <see cref="IWorkspaceBackupSection.LoadDestination"/> returned for this section.</summary>
    public object? Destination { get; init; }

    /// <summary>Units the destination holds that its preview does not show (an entry held but not yet projected). The merge cap counts them with the destination rows.</summary>
    public int HeldUnits { get; set; }

    /// <summary>Sets the state of the row at the index.</summary>
    public void Mark(int index, BackupMatchState state) => _rows[index] = _rows[index] with { State = state };
}

/// <summary>What a section sees when it restores. The central builder owns the character remap and the event budget; a section only asks.</summary>
public sealed class BackupRestoreContext
{
    /// <summary>The workspace the restored events belong to.</summary>
    public required WorkspaceId Workspace { get; init; }

    /// <summary>Whether the restore is part of a merge into an existing workspace.</summary>
    public bool IsMerge { get; init; }

    /// <summary>The destination character for an old id, or null when it cannot be landed on (not entered, retired here or linked away).</summary>
    public required Func<Guid, CharacterId?> Character { get; init; }

    /// <summary>The destination character the file's identities enter for an old id, whether or not it is retired here.</summary>
    public Func<Guid, CharacterId?> Entered { get; init; } = _ => null;

    /// <summary>Whether the destination character is off the roster: archived, or linked away by this merge. Never so outside a merge.</summary>
    public Func<CharacterId, bool> IsRetiredHere { get; init; } = _ => false;

    /// <summary>Whether the workspace linked the old character id away.</summary>
    public Func<Guid?, bool> IsLinkedAway { get; init; } = _ => false;

    /// <summary>Whether the destination character is archived.</summary>
    public Func<CharacterId, bool> IsArchived { get; init; } = _ => false;

    /// <summary>Whether the destination character is an identity the workspace linked into another (ADR 0160). In a new import the links
    /// are the ones the file's own identity rows establish, so it is known only once the identity decisions have been read.</summary>
    public Func<CharacterId, bool> IsLinkedAlias { get; init; } = _ => false;

    /// <summary>Whether entries may be placed on the destination character: not archived and not a linked alias. Unlike <see cref="IsRetiredHere"/>
    /// this holds in a new import too, where the file's identity links count.</summary>
    public Func<CharacterId, bool> IsActiveOwner { get; init; } = _ => true;

    /// <summary>The part of a derived id that names the file's entry. A merge adds the file's fingerprint salt to it.</summary>
    public Func<Guid, string> Old { get; init; } = id => id.ToString("N");

    /// <summary>Whether the item is in the item catalog the file or the workspace holds.</summary>
    public Func<int, bool> ItemInfo { get; init; } = _ => false;

    /// <summary>The market sources, when the caller has them.</summary>
    public MarketProviderRegistry? Providers { get; init; }

    /// <summary>What <see cref="IWorkspaceBackupSection.LoadDestination"/> returned for this section.</summary>
    public object? Preload { get; init; }

    /// <summary>String map published by an earlier section, restricted to the dependencies the section declares.</summary>
    public Func<string, IReadOnlyDictionary<string, string>> Published { get; init; } = _ => new Dictionary<string, string>();

    /// <summary>This section's JSON in the destination workspace, in the file's shape; null when the destination has none or the restore is not a merge.</summary>
    public JsonElement? Live { get; init; }

    /// <summary>The refusal when the events planned so far plus the given section events pass the import's event cap; otherwise null.</summary>
    public Func<int, string?> CheckEventBudget { get; init; } = _ => null;

    /// <summary>The comparison and the player's choices of a merge; null outside a merge.</summary>
    public BackupMergeView? Merge { get; init; }

    /// <summary>The protected reads of the merge command.</summary>
    public BackupGuardedReads Guarded { get; init; } = BackupGuardedReads.None;

    /// <summary>The JSON of a section this one depends on, from the file.</summary>
    public Func<string, JsonElement?> Dependency { get; init; } = _ => null;

    /// <summary>The destination character the file's raw identity maps to, whether or not it is entered; null when not known.</summary>
    public Func<Guid, CharacterId?> RawCharacter { get; init; } = _ => null;

    /// <summary>The destination characters the file's character key names.</summary>
    public Func<string, IReadOnlyCollection<CharacterId>> CharactersByKey { get; init; } = _ => [];

    /// <summary>The application's serializer options.</summary>
    public JsonSerializerOptions Json { get; init; } = JsonSerializerOptions.Web;

    /// <summary>A context that only knows the character resolver, which is all the legacy contract passed.</summary>
    public static BackupRestoreContext FromResolver(WorkspaceId workspace, Func<Guid, CharacterId?> resolve) =>
        new() { Workspace = workspace, Character = resolve, Entered = resolve };
}

/// <summary>One side of a merge comparison, the file or the destination.</summary>
public sealed class BackupPreviewSide
{
    /// <summary>The display name of the character for an old id; null when not known.</summary>
    public Func<Guid?, string?> Who { get; init; } = _ => null;

    /// <summary>The JSON of a section this one depends on, on the same side; null when that side has none.</summary>
    public Func<string, JsonElement?> Dependency { get; init; } = _ => null;

    /// <summary>The application's serializer options.</summary>
    public JsonSerializerOptions Json { get; init; } = JsonSerializerOptions.Web;

    /// <summary>Whether the destination workspace is the demo workspace.</summary>
    public bool DestinationIsDemo { get; init; }

    /// <summary>What <see cref="IWorkspaceBackupSection.LoadDestination"/> returned for this section.</summary>
    public object? Destination { get; init; }

    /// <summary>A side that knows nothing.</summary>
    public static BackupPreviewSide Empty { get; } = new();
}

/// <summary>Which validation the call is for.</summary>
public enum BackupValidationPhase
{
    /// <summary>Before the file is deserialized, at <see cref="WorkspaceBackupPosition.Shape"/>.</summary>
    Shape,

    /// <summary>After the file is deserialized, at <see cref="WorkspaceBackupPosition.Typed"/>.</summary>
    Typed
}

/// <summary>A size cap on a path of the file. Rules interleave with the legacy cap list by <paramref name="Order"/>, a multiple
/// of ten that is the legacy cap's index times ten, so the first refusal is the one the legacy code reported.</summary>
/// <param name="Path">Property names from the root; "*" stands for every element of an array.</param>
/// <param name="Limit">Largest array length accepted at the path.</param>
/// <param name="Order">Where the rule sits among the caps.</param>
public record BackupCapRule(string[] Path, int Limit, int Order);

/// <summary>How a merge group is compared.</summary>
public enum BackupMergeGroupKind
{
    /// <summary>Keyed rows the player takes one by one.</summary>
    Entries,

    /// <summary>One value taken or kept as a whole.</summary>
    Settings,

    /// <summary>A whole value whose destination is guarded by a protected read.</summary>
    GuardedSettings,

    /// <summary>Observed facts that are only reported.</summary>
    Observed
}

/// <summary>One choice a player makes in a merge. A section with several groups (for example sell preferences and posting rules)
/// writes one JSON and gives each entry a <see cref="BackupEntry.Group"/>.</summary>
/// <param name="Name">The group name, the section name when the section has one group.</param>
/// <param name="Kind">How the group is compared.</param>
/// <param name="Cap">Most units the merged destination may hold, or null when uncapped.</param>
/// <param name="Compare">Compare position of this group when it differs from the section's; null to use the section's.</param>
public sealed record BackupMergeGroup(string Name, BackupMergeGroupKind Kind, int? Cap = null, int? Compare = null)
{
    /// <summary>How the rows are placed against the destination.</summary>
    public BackupRowPlacement Placement { get; init; } = BackupRowPlacement.Auto;

    /// <summary>Whether a row that repeats an earlier row of the file is shadowed whatever the destination holds.</summary>
    public bool ShadowRepeats { get; init; }
}
