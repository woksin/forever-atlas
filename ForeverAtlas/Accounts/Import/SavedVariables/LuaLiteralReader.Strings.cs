using System.Buffers;
using System.Text;
using static ForeverAtlas.Accounts.Import.SavedVariables.LuaParseErrorReason;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

sealed partial class LuaLiteralReader
{
    LuaString ReadQuotedString()
    {
        var quote = Peek();
        Advance();
        var bytes = new ArrayBufferWriter<byte>();
        while (!End && Peek() != quote)
        {
            if (Peek() is '\r' or '\n')
            {
                throw Error(UnterminatedString);
            }

            if (Take('\\'))
            {
                ReadEscape(bytes);
            }
            else
            {
                var length = char.IsHighSurrogate(Peek()) ? 2 : 1;
                var encoded = bytes.GetSpan(4);
                bytes.Advance(LuaDataParser.Utf8.GetBytes(content.AsSpan(_index, length), encoded));
                for (var unit = 0; unit < length; unit++)
                {
                    Advance();
                }
            }

            if (bytes.WrittenCount > limits.MaxStringBytes)
            {
                throw Error(StringTooLong);
            }
        }

        if (!Take(quote))
        {
            throw Error(UnterminatedString);
        }

        var value = DecodeQuotedString(bytes.WrittenSpan);
        CheckStringLength(value);
        return new(value);
    }

    void ReadEscape(ArrayBufferWriter<byte> bytes)
    {
        var escape = Peek();
        if (End)
        {
            throw Error(UnterminatedString);
        }

        if (char.IsAsciiDigit(escape))
        {
            var value = 0;
            for (var digit = 0; digit < 3 && char.IsAsciiDigit(Peek()); digit++)
            {
                value = (value * 10) + Peek() - '0';
                Advance();
            }

            if (value > byte.MaxValue)
            {
                throw Error(InvalidEscape);
            }

            Append(bytes, (byte)value);
            return;
        }

        Advance();
        if (escape == 'z')
        {
            while (!End && IsWhitespace(Peek()))
            {
                Advance();
            }

            return;
        }

        Append(bytes, escape switch
        {
            '\\' or '\'' or '"' => (byte)escape,
            'n' => (byte)'\n',
            't' => (byte)'\t',
            'r' => (byte)'\r',
            'x' => (byte)((ReadHexDigit() * 16) + ReadHexDigit()),
            _ => throw Error(InvalidEscape)
        });
    }

    int ReadHexDigit()
    {
        var digit = Peek();
        if (!IsHexDigit(digit))
        {
            throw Error(InvalidEscape);
        }

        Advance();
        return char.IsAsciiDigit(digit) ? digit - '0' : char.ToLowerInvariant(digit) - 'a' + 10;
    }

    string ReadLongBracket(bool isComment)
    {
        var level = LongBracketLevel();
        for (var token = 0; token < level + 2; token++)
        {
            Advance();
        }

        if (Take('\r'))
        {
            Take('\n');
        }
        else
        {
            Take('\n');
        }

        var start = _index;
        while (!End && !AtLongBracketEnd(level))
        {
            Advance();
            if (!isComment && _index - start > limits.MaxStringBytes)
            {
                throw Error(StringTooLong);
            }
        }

        if (End)
        {
            throw Error(isComment ? UnterminatedComment : UnterminatedString);
        }

        var value = isComment ? string.Empty : content[start.._index];
        CheckStringLength(value);
        for (var token = 0; token < level + 2; token++)
        {
            Advance();
        }

        return value;
    }

    int LongBracketLevel()
    {
        if (Peek() != '[')
        {
            return -1;
        }

        var level = 0;
        while (Peek(level + 1) == '=')
        {
            level++;
        }

        return Peek(level + 1) == '[' ? level : -1;
    }

    bool AtLongBracketEnd(int level)
    {
        if (Peek() != ']')
        {
            return false;
        }

        for (var index = 1; index <= level; index++)
        {
            if (Peek(index) != '=')
            {
                return false;
            }
        }

        return Peek(level + 1) == ']';
    }

    void CheckStringLength(string value)
    {
        if (LuaDataParser.Utf8.GetByteCount(value) > limits.MaxStringBytes)
        {
            throw Error(StringTooLong);
        }
    }

    static void Append(ArrayBufferWriter<byte> buffer, byte value)
    {
        buffer.GetSpan(1)[0] = value;
        buffer.Advance(1);
    }

    static string DecodeQuotedString(ReadOnlySpan<byte> bytes)
    {
        try
        {
            return LuaDataParser.Utf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            // Numeric escapes can spell arbitrary byte strings, not only UTF-8.
            return Encoding.Latin1.GetString(bytes);
        }
    }
}
