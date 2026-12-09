namespace ForeverAtlas.Security;

/// <summary>Access proofs an Arc operation can require from a browser request.</summary>
[Flags]
public enum LocalAccess
{
    /// <summary>Requires a direct loopback connection and same-origin request.</summary>
    DirectLoopback = 1,

    /// <summary>Also requires the origin proof used for private exports.</summary>
    PrivateRead = 2,

    /// <summary>Requires the owner session proof from the loopback boundary.</summary>
    Owner = 4
}

/// <summary>Requires every specified local access proof before an Arc operation executes.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class LocalOperationAttribute(LocalAccess access) : Attribute
{
    /// <summary>Gets the required proofs.</summary>
    public LocalAccess Access { get; } = access;
}
