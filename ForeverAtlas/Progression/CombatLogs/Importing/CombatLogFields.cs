using System.Globalization;

namespace ForeverAtlas.Progression.CombatLogs.Importing;

/// <summary>CSV field reader for the Classic log envelope; fields remain spans of the current line only.</summary>
internal ref struct CombatLogFields(ReadOnlySpan<char> input)
{
    ReadOnlySpan<char> _input = input;
    bool _finished;

    internal bool Read(out ReadOnlySpan<char> field)
    {
        field = default;
        if (_finished) return false;
        if (_input.IsEmpty || _input[0] != '"')
        {
            var delimiter = _input.IndexOf(',');
            var end = delimiter < 0 ? _input.Length : delimiter;
            field = _input[..end];
            if (field.Contains('"')) return false;
            Advance(end);
            return true;
        }

        for (var index = 1; index < _input.Length; index++)
        {
            if (_input[index] != '"') continue;
            if (index + 1 < _input.Length && _input[index + 1] == '"')
            {
                index++;
                continue;
            }
            if (index + 1 < _input.Length && _input[index + 1] != ',') return false;
            field = _input[1..index];
            Advance(index + 1);
            return true;
        }
        return false;
    }

    internal bool SkipRemaining()
    {
        while (!_finished)
            if (!Read(out _)) return false;
        return true;
    }

    internal bool Integer(out int value)
    {
        value = 0;
        return Read(out var text) && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    internal bool Flags() => Read(out var text) && text.StartsWith("0x", StringComparison.OrdinalIgnoreCase) &&
        uint.TryParse(text[2..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _);

    void Advance(int index)
    {
        _finished = index == _input.Length;
        _input = _finished ? default : _input[(index + 1)..];
    }
}
