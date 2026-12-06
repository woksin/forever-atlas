namespace ForeverAtlas.Accounts.Import.SavedVariables;

public sealed record LuaParseLimits(
    int MaxInputBytes = 16 * 1024 * 1024,
    int MaxDepth = 32,
    int MaxStringBytes = 64 * 1024,
    int MaxEntries = 500_000,
    int MaxEntriesPerTable = 100_000,
    int MaxNumberCharacters = 64)
{
    public static readonly LuaParseLimits Default = new();

    public int MaxNodes { get; init; } = 1_000_001;

    internal LuaParseLimits Bounded(int maxStringBytes = 64 * 1024) => new(
        Math.Clamp(MaxInputBytes, 0, Default.MaxInputBytes),
        Math.Clamp(MaxDepth, 0, Default.MaxDepth),
        Math.Clamp(MaxStringBytes, 0, maxStringBytes),
        Math.Clamp(MaxEntries, 0, Default.MaxEntries),
        Math.Clamp(MaxEntriesPerTable, 0, Default.MaxEntriesPerTable),
        Math.Clamp(MaxNumberCharacters, 0, Default.MaxNumberCharacters))
    {
        MaxNodes = Math.Clamp(MaxNodes, 0, Default.MaxNodes)
    };
}

public enum LuaParseErrorReason
{
    InputTooLarge,
    InvalidEncoding,
    TooDeep,
    StringTooLong,
    TooManyEntries,
    TooManyTableEntries,
    NumberTooLong,
    DuplicateAssignment,
    FunctionCall,
    Concatenation,
    IdentifierValue,
    UnsupportedOperator,
    Varargs,
    ExpectedAssignment,
    ExpectedValue,
    ExpectedKey,
    ExpectedSeparator,
    UnterminatedString,
    UnterminatedComment,
    InvalidEscape,
    InvalidNumber,
    TooManyNodes
}

public sealed record LuaParseError(int Line, int Column, LuaParseErrorReason Reason);

public sealed record LuaParseResult(IReadOnlyDictionary<string, LuaValue>? Values, LuaParseError? Error);
