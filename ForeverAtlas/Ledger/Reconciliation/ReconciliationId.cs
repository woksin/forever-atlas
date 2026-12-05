using System.Security.Cryptography;
using System.Text;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Reconciliation;

/// <summary>
/// Identity of the reconciliation decisions of one workspace: the stream of its links, dismissals and transfer marks.
/// </summary>
public record ReconciliationId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly ReconciliationId NotSet = new(Guid.Empty);

    public static ReconciliationId For(WorkspaceId workspaceId)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"forever-atlas-ledger-reconciliation:{workspaceId.Value:N}"))[..16];
        // RFC 9562 custom UUID (version 8), with the standard UUID variant.
        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x80);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        return new(new Guid(bytes, bigEndian: true));
    }

    public static implicit operator ReconciliationId(Guid value) => new(value);
}
