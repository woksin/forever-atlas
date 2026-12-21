using System.Text.Json;
using Cratis.Chronicle.Events;
using Cratis.Arc.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Chronicle.ReadModels;
using Cratis.Chronicle.Reactors;
using ForeverAtlas.Groups.LootRules.Decisions.Revising;
using ForeverAtlas.Groups.LootRules.Decisions.Voiding;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Groups.LootRules;

public interface ILootRulesCommand;

internal sealed class LootRulesCommandScope : IAsyncCommandExecutionScope, ICommandInvocationExecutionScope, ICommandOperationExecutionScope
{
    const string LeaseKey = "ForeverAtlas.LootRules.StoreLease";

    public bool IsCommitParticipant => false;
    public CommandCommitDisposition GetCommitDisposition(CommandContext context) => CommandCommitDisposition.NoCommit;
    public void Begin(CommandContext context) { }
    public Task Complete(CommandContext context, CommandResult result) => Task.CompletedTask;

    public async Task BeginAsync(CommandContext context)
    {
        if (context.Command is ILootRulesCommand && context.ServiceProvider is { } services)
            context.Values[LeaseKey] = await services.GetRequiredService<GroupMembersStore>().Lock(context.CancellationToken);
    }

    public void End(CommandContext context)
    {
        if (context.Values.Remove(LeaseKey, out var lease)) (lease as IDisposable)?.Dispose();
    }
}

internal sealed class ActiveLootRulesMembers(IReadModels models, TimeProvider clock) : IGroupMemberReferences
{
    public async Task<IReadOnlySet<Guid>> InUse(Guid workspace, CancellationToken token)
    {
        var book = await models.GetInstanceById<LootRulesBook>(workspace).WaitAsync(token);
        return (book?.InForce(clock.GetUtcNow())?.AgreedBy ?? []).Select(member => member.Value).ToHashSet();
    }
}

public record WritePrivateLootNote(WorkspaceId WorkspaceId, LootDecisionId DecisionId, Guid EditId, string RaidLabel, string Reason, Guid[] CurrentEdits) : ICommandOperation
{
    public void Execute(LootRulesPrivate store) => store.Save(WorkspaceId.Value, DecisionId.Value, EditId, new(RaidLabel, Reason), CurrentEdits);
    public void Compensate(LootRulesPrivate store) => store.Remove(WorkspaceId.Value, EditId);
    public override string ToString() => nameof(WritePrivateLootNote);
}

internal record PrivateLootNote(string RaidLabel, string Reason);

// Like the ADR 0360 label store, this is local, workspace-partitioned, never replayed, and never backed up.
// A fresh edit key allows compensation to remove only this attempt without disturbing a previous committed note.
public sealed class LootRulesPrivate(IConfiguration configuration)
{
    const UnixFileMode DirectoryMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    const UnixFileMode PrivateFileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    readonly string _root = DirectoryFor(configuration);

    internal static bool KnownMembers(GroupMembersStore members, WorkspaceId workspace, IEnumerable<GroupMemberId> ids)
    {
        var known = members.Read(workspace.Value).Select(member => member.Id).ToHashSet();
        return ids.All(known.Contains);
    }

    internal Dictionary<Guid, PrivateLootNote> Read(Guid workspace) => Access(workspace, SqliteOpenMode.ReadOnly, db =>
    {
        var notes = new Dictionary<Guid, PrivateLootNote>();
        if (db is null) return notes;
        using var command = Statement(db, "SELECT Id, RaidLabel, Reason FROM Notes");
        using var reader = command.ExecuteReader();
        while (reader.Read()) notes.Add(Guid.Parse(reader.GetString(0)), new(reader.GetString(1), reader.GetString(2)));
        return notes;
    });

    internal void Save(Guid workspace, Guid decision, Guid edit, PrivateLootNote note, Guid[] currentEdits) => Access(workspace, SqliteOpenMode.ReadWriteCreate, db =>
    {
        using var transaction = db!.BeginTransaction();
        // Use the pre-write book: a revision's previous edit stays current if the append fails.
        using var command = Statement(db, """
            CREATE TABLE IF NOT EXISTS Notes (Id TEXT PRIMARY KEY, Decision TEXT NOT NULL, RaidLabel TEXT NOT NULL, Reason TEXT NOT NULL);
            DELETE FROM Notes WHERE Id NOT IN (SELECT value FROM json_each($currentEdits));
            INSERT INTO Notes(Id, Decision, RaidLabel, Reason) VALUES ($id, $decision, $label, $reason);
            """, ("$id", edit.ToString("D")), ("$decision", decision.ToString("D")), ("$label", note.RaidLabel),
            ("$reason", note.Reason), ("$currentEdits", JsonSerializer.Serialize(currentEdits)));
        command.Transaction = transaction;
        var written = command.ExecuteNonQuery();
        transaction.Commit();
        return written;
    });

    internal void Remove(Guid workspace, Guid edit) => Access(workspace, SqliteOpenMode.ReadWrite, db =>
    {
        if (db is null) return 0;
        using var command = Statement(db, "DELETE FROM Notes WHERE Id = $id", ("$id", edit.ToString("D")));
        return command.ExecuteNonQuery();
    });

    internal void RemoveDecision(Guid workspace, Guid decision) => Access(workspace, SqliteOpenMode.ReadWrite, db =>
    {
        if (db is null) return 0;
        using var command = Statement(db, "DELETE FROM Notes WHERE Decision = $id", ("$id", decision.ToString("D")));
        return command.ExecuteNonQuery();
    });

    internal bool Erase(Guid workspace) => Redacted(() =>
    {
        var paths = PathsFor(workspace);
        if (!Directory.Exists(_root)) return true;
        CheckDirectory();
        foreach (var path in paths) File.Delete(path);
        return paths.All(path => !File.Exists(path));
    });

    T Access<T>(Guid workspace, SqliteOpenMode mode, Func<SqliteConnection?, T> action) => Redacted(() =>
    {
        var path = PathsFor(workspace)[0];
        if (mode != SqliteOpenMode.ReadWriteCreate && !File.Exists(path)) return action(null);
        if (mode == SqliteOpenMode.ReadWriteCreate) EnsureDirectory();
        CheckDirectory();
        if (new FileInfo(path).LinkTarget is not null) throw new IOException();
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false }.ToString());
        db.Open();
        if (mode != SqliteOpenMode.ReadOnly) SecureWrites(db, path);
        return action(db);
    });

    void EnsureDirectory()
    {
        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(_root);
        else
        {
            Directory.CreateDirectory(_root, DirectoryMode);
            CheckDirectory();
            File.SetUnixFileMode(_root, DirectoryMode);
        }
    }

    static void SecureWrites(SqliteConnection db, string path)
    {
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, PrivateFileMode);
        using var pragmas = Statement(db, "PRAGMA secure_delete = ON; PRAGMA journal_mode = DELETE;");
        pragmas.ExecuteNonQuery();
    }

    static T Redacted<T>(Func<T> work)
    {
        try { return work(); }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            throw new IOException("Private loot decision storage is unavailable.");
        }
    }

    void CheckDirectory()
    {
        if (new DirectoryInfo(_root).Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new IOException();
    }

    string[] PathsFor(Guid workspace)
    {
        var path = Path.Combine(_root, $"{workspace:D}.db");
        return [path, path + "-journal", path + "-wal", path + "-shm"];
    }

    static SqliteCommand Statement(SqliteConnection db, string sql, params (string Key, string Value)[] parameters)
    {
        var statement = db.CreateCommand();
        statement.CommandText = sql;
        foreach (var (key, value) in parameters) statement.Parameters.AddWithValue(key, value);
        return statement;
    }

    static string DirectoryFor(IConfiguration configuration)
    {
        var chronicle = configuration["Storage:ChronicleDatabasePath"];
        var parent = Path.IsPathFullyQualified(chronicle ?? "") ? Path.GetDirectoryName(chronicle!)! :
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ForeverAtlas");
        if (!Path.IsPathFullyQualified(parent)) throw new IOException("Private loot decisions require an absolute local data directory.");
        return Path.Combine(parent, "loot-rules-private");
    }
}

[Reactor("maintain-private-loot-decisions")]
[StartAtTail]
internal sealed class LootRulesCleanup(GroupMembersStore members, LootRulesPrivate store) : IReactor
{
    [OnceOnly]
    public Task Revised(LootDecisionRevised revised, EventContext context) => members.Locked(() =>
    {
        if (revised.PreviousEditId != Guid.Empty) store.Remove(revised.WorkspaceId.Value, revised.PreviousEditId);
        return Task.FromResult(true);
    }, CancellationToken.None);
    [OnceOnly]
    public Task Voided(LootDecisionVoided voided, EventContext context) => members.Locked(() =>
    {
        store.RemoveDecision(voided.WorkspaceId.Value, voided.DecisionId.Value);
        return Task.FromResult(true);
    }, CancellationToken.None);

    [OnceOnly]
    public Task Deleted(WorkspaceDeleted deleted, EventContext context) => members.Locked(() =>
    {
        if (!Guid.TryParse(context.EventSourceId.Value, out var workspace) || workspace == Guid.Empty) return Task.FromResult(true);
        if (!store.Erase(workspace)) throw new IOException("Private loot decision cleanup failed.");
        return Task.FromResult(true);
    }, CancellationToken.None);

}
