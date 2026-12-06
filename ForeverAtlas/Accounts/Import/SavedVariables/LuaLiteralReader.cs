using System.Globalization;
using static ForeverAtlas.Accounts.Import.SavedVariables.LuaParseErrorReason;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

sealed partial class LuaLiteralReader(string content, LuaParseLimits limits)
{
    int _index = content.StartsWith('\uFEFF') ? 1 : 0;
    int _line = 1;
    int _column = 1;
    int _entries;
    int _nodes;

    bool End => _index >= content.Length;

    internal IReadOnlyDictionary<string, LuaValue> ReadAssignments(Action<string, int, int>? track = null)
    {
        var values = new Dictionary<string, LuaValue>(StringComparer.Ordinal);
        SkipTrivia();
        while (!End)
        {
            var start = _index;
            var name = ReadAssignmentName();
            if (values.ContainsKey(name))
            {
                throw Error(DuplicateAssignment);
            }

            Expect('=', ExpectedAssignment);
            CountEntry();
            values.Add(name, ReadValue(0));
            var end = _index;
            SkipTrivia();
            if (Take(';')) end = _index;
            track?.Invoke(name, start, end);
            SkipTrivia();
        }

        return values;
    }

    // Auctioneer stores literal tables as strings prefixed by a Lua return statement.
    // Accept only that wrapper, not a Lua chunk, expression, or second statement.
    internal LuaTable ReadReturnedTable()
    {
        SkipTrivia();
        if (!IsNameStart(Peek()) || ReadName() != "return")
        {
            throw Error(ExpectedValue);
        }

        SkipTrivia();
        if (Peek() != '{')
        {
            throw Error(ExpectedValue);
        }

        CountNodes(1);
        var table = ReadTable(1);
        SkipTrivia();
        return End ? table : throw Error(UnsupportedSyntax(ExpectedValue));
    }

    LuaValue ReadValue(int depth)
    {
        SkipTrivia();
        return Peek() switch
        {
            '{' => ReadTable(depth + 1),
            '"' or '\'' => ReadQuotedString(),
            '[' when LongBracketLevel() >= 0 => new LuaString(ReadLongBracket(isComment: false)),
            '-' => ReadNumber(),
            '.' when char.IsAsciiDigit(Peek(1)) => ReadNumber(),
            var digit when char.IsAsciiDigit(digit) => ReadNumber(),
            var first when IsNameStart(first) => ReadLiteralName(ReadName()),
            _ => throw Error(UnsupportedSyntax(ExpectedValue))
        };
    }

    LuaTable ReadTable(int depth)
    {
        if (depth > limits.MaxDepth)
        {
            throw Error(TooDeep);
        }

        Advance();
        SkipTrivia();
        var entries = new List<KeyValuePair<LuaValue, LuaValue>>();
        var nextImplicitKey = 1;
        while (!Take('}'))
        {
            if (entries.Count >= limits.MaxEntriesPerTable)
            {
                throw Error(TooManyTableEntries);
            }

            CountEntry();
            entries.Add(ReadField(depth, ref nextImplicitKey));
            SkipTrivia();
            if (!Take(',') && !Take(';'))
            {
                Expect('}', ExpectedSeparator);
                break;
            }

            SkipTrivia();
        }

        return new(entries.AsReadOnly());
    }

    KeyValuePair<LuaValue, LuaValue> ReadField(int depth, ref int nextImplicitKey)
    {
        if (Peek() == '[' && LongBracketLevel() < 0)
        {
            Advance();
            var key = ReadKey();
            SkipTrivia();
            Expect(']', ExpectedKey);
            SkipTrivia();
            Expect('=', ExpectedAssignment);
            return new(key, ReadValue(depth));
        }

        if (IsNameStart(Peek()))
        {
            var name = ReadName();
            SkipTrivia();
            if (!IsReserved(name) && Take('='))
            {
                CheckStringLength(name);
                return new(new LuaString(name), ReadValue(depth));
            }

            return new(new LuaNumber(nextImplicitKey++), ReadLiteralName(name));
        }

        return new(new LuaNumber(nextImplicitKey++), ReadValue(depth));
    }

    LuaValue ReadKey()
    {
        SkipTrivia();
        return Peek() switch
        {
            '"' or '\'' => ReadQuotedString(),
            '[' when LongBracketLevel() >= 0 => new LuaString(ReadLongBracket(isComment: false)),
            '-' => ReadNumber(),
            '.' when char.IsAsciiDigit(Peek(1)) => ReadNumber(),
            var digit when char.IsAsciiDigit(digit) => ReadNumber(),
            't' or 'f' => ReadLiteralName(ReadName()) is LuaBoolean boolean ? boolean : throw Error(ExpectedKey),
            _ => throw Error(UnsupportedSyntax(ExpectedKey))
        };
    }

    string ReadAssignmentName()
    {
        if (!IsNameStart(Peek()))
        {
            throw Error(UnsupportedSyntax(ExpectedAssignment));
        }

        var name = ReadName();
        SkipTrivia();
        if (IsReserved(name))
        {
            throw Error(name == "function" ? FunctionCall : ExpectedAssignment);
        }

        CheckStringLength(name);
        return name;
    }

    string ReadName()
    {
        var start = _index;
        do
        {
            Advance();
            if (_index - start > limits.MaxStringBytes)
            {
                throw Error(StringTooLong);
            }
        }
        while (IsNameStart(Peek()) || char.IsAsciiDigit(Peek()));
        return content[start.._index];
    }

    LuaValue ReadLiteralName(string name) => name switch
    {
        "true" => new LuaBoolean(true),
        "false" => new LuaBoolean(false),
        "nil" => LuaNil.Value,
        "function" => throw Error(FunctionCall),
        _ => throw Error(UnexpectedIdentifier())
    };

    LuaParseErrorReason UnexpectedIdentifier()
    {
        SkipTrivia();
        while (Peek() == ':' || (Peek() == '.' && Peek(1) != '.'))
        {
            Advance();
            SkipTrivia();
            if (!IsNameStart(Peek()))
            {
                return IdentifierValue;
            }

            ReadName();
            SkipTrivia();
        }

        return UnsupportedSyntax(IdentifierValue);
    }

    LuaNumber ReadNumber()
    {
        var start = _index;
        var negative = Take('-');
        if (Peek() == '0' && Peek(1) is 'x' or 'X')
        {
            Advance();
            Advance();
            return ReadHexInteger(start, negative);
        }

        var digits = ReadDigits(start, hex: false);
        if (Peek() == '.' && Peek(1) != '.')
        {
            Advance();
            digits += ReadDigits(start, hex: false);
        }

        if (digits == 0)
        {
            throw Error(InvalidNumber);
        }

        if (Peek() is 'e' or 'E')
        {
            Advance();
            if (!Take('+'))
            {
                Take('-');
            }

            if (ReadDigits(start, hex: false) == 0)
            {
                throw Error(InvalidNumber);
            }
        }

        var literal = NumberText(start);
        if (long.TryParse(literal, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var integer))
        {
            return new(integer);
        }

        if (!double.TryParse(literal, NumberStyles.Float, CultureInfo.InvariantCulture, out var fractional) || !double.IsFinite(fractional))
        {
            throw Error(InvalidNumber);
        }

        return decimal.TryParse(literal, NumberStyles.Float, CultureInfo.InvariantCulture, out var exact) &&
            exact == decimal.Truncate(exact) && exact is >= long.MinValue and <= long.MaxValue && (double)exact == fractional
            ? new LuaNumber((long)exact)
            : new LuaNumber(fractional);
    }

    LuaNumber ReadHexInteger(int start, bool negative)
    {
        var digits = _index;
        ReadDigits(start, hex: true);
        NumberText(start);
        if (!ulong.TryParse(content.AsSpan(digits, _index - digits), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
        {
            throw Error(InvalidNumber);
        }

        if (value <= long.MaxValue)
        {
            return new(negative ? -(long)value : (long)value);
        }

        return negative && value == 1UL << 63 ? new(long.MinValue) : new(negative ? -(double)value : value);
    }

    int ReadDigits(int start, bool hex)
    {
        var digitStart = _index;
        while (hex ? IsHexDigit(Peek()) : char.IsAsciiDigit(Peek()))
        {
            Advance();
            CheckNumberLength(start);
        }

        return _index - digitStart;
    }

    ReadOnlySpan<char> NumberText(int start)
    {
        CheckNumberLength(start);
        if (IsNameStart(Peek()))
        {
            throw Error(InvalidNumber);
        }

        return content.AsSpan(start, _index - start);
    }

    void CheckNumberLength(int start)
    {
        if (_index - start > limits.MaxNumberCharacters)
        {
            throw Error(NumberTooLong);
        }
    }

    void CountEntry()
    {
        if (++_entries > limits.MaxEntries)
        {
            throw Error(TooManyEntries);
        }
        CountNodes(2); // The entry key and value, counting a table value once before visiting its children.
    }

    void CountNodes(int count)
    {
        _nodes += count;
        if (_nodes > limits.MaxNodes) throw Error(TooManyNodes);
    }

    void SkipTrivia()
    {
        while (!End)
        {
            if (IsWhitespace(Peek()))
            {
                Advance();
            }
            else if (Peek() == '-' && Peek(1) == '-')
            {
                SkipComment();
            }
            else
            {
                return;
            }
        }
    }

    void SkipComment()
    {
        Advance();
        Advance();
        if (LongBracketLevel() >= 0)
        {
            ReadLongBracket(isComment: true);
            return;
        }

        while (!End && Peek() is not ('\r' or '\n'))
        {
            Advance();
        }
    }

    void Expect(char value, LuaParseErrorReason reason)
    {
        if (!Take(value))
        {
            throw Error(UnsupportedSyntax(reason));
        }
    }

    bool Take(char value)
    {
        if (End || Peek() != value)
        {
            return false;
        }

        Advance();
        return true;
    }

    char Peek(int offset = 0) => _index + offset < content.Length ? content[_index + offset] : '\0';

    void Advance()
    {
        var previous = _index > 0 ? content[_index - 1] : '\0';
        var current = content[_index++];
        if (current is '\n' or '\r')
        {
            _line += current == '\n' && previous == '\r' ? 0 : 1;
            _column = 1;
        }
        else
        {
            _column++;
        }
    }

    LuaSyntaxException Error(LuaParseErrorReason reason) => new(new(_line, _column, reason));

    LuaParseErrorReason UnsupportedSyntax(LuaParseErrorReason otherwise) => Peek() switch
    {
        '(' => FunctionCall,
        '.' when Peek(1) == '.' && Peek(2) == '.' => Varargs,
        '.' when Peek(1) == '.' => Concatenation,
        '+' or '-' or '*' or '/' or '%' or '^' or '#' or '<' or '>' or '~' or '|' or '&' => UnsupportedOperator,
        _ => otherwise
    };

    static bool IsNameStart(char character) => character == '_' || char.IsAsciiLetter(character);

    static bool IsHexDigit(char character) => char.IsAsciiHexDigit(character);

    static bool IsWhitespace(char character) => character is ' ' or '\t' or '\r' or '\n' or '\v' or '\f';

    static bool IsReserved(string name) => name is "and" or "break" or "do" or "else" or "elseif" or "end" or "false" or "for" or
        "function" or "goto" or "if" or "in" or "local" or "nil" or "not" or "or" or "repeat" or "return" or "then" or "true" or "until" or "while";
}
