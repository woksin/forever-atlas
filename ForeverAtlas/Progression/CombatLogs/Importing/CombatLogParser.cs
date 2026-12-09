using System.Globalization;
using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Progression.CombatLogs.Importing;

internal sealed class CombatLogParser(int year, TimeSpan offset, Dictionary<string, CharacterId> roster,
    IReadOnlyDictionary<int, ConsumableRule> rules)
{
    const string TimestampFormat = "yyyy/M/d HH:mm:ss.fff";
    readonly List<CombatLogRaid> _raids = [];
    readonly List<CombatLogDeath> _deaths = [];
    DateTimeOffset? _lastAt;
    Zone? _zone;
    int _year = year;
    int _facts;
    bool _partial;

    internal string? LimitExceeded { get; private set; }

    internal void MarkPartial() => _partial = true;

    internal void BreakCoverage()
    {
        MarkPartial();
        FinishZone(null);
    }

    internal CombatLogCapture Finish(string hash)
    {
        FinishZone(null);
        return CombatLogCapture.From(hash, _partial, [.. _raids], [.. _deaths]);
    }

    internal void Read(ReadOnlySpan<char> line)
    {
        if (line.IsWhiteSpace()) return;
        if (line.StartsWith("COMBAT_LOG_VERSION,", StringComparison.Ordinal))
        {
            FinishZone(null);
            return;
        }
        var separator = line.IndexOf("  ", StringComparison.Ordinal);
        if (separator < 0 || !TryTimestamp(line[..separator], out var at))
        {
            BreakCoverage();
            return;
        }
        var csv = new CombatLogFields(line[(separator + 2)..]);
        if (!csv.Read(out var kind) || kind.IsEmpty)
        {
            BreakCoverage();
            return;
        }
        switch (kind)
        {
            case "COMBAT_LOG_VERSION": FinishZone(null); break;
            case "ZONE_CHANGE": ChangeZone(at, ref csv); break;
            case "ENCOUNTER_START": Encounter(at, false, ref csv); break;
            case "ENCOUNTER_END": Encounter(at, true, ref csv); break;
            case "SPELL_CAST_SUCCESS": OwnEvent(at, ref csv, UseTrigger.Cast); break;
            case "SPELL_AURA_APPLIED": OwnEvent(at, ref csv, UseTrigger.Aura); break;
            case "UNIT_DIED": OwnEvent(at, ref csv, null); break;
        }
    }

    bool TryTimestamp(ReadOnlySpan<char> text, out DateTimeOffset at)
    {
        at = default;
        if (text.Length is < 16 or > 18) return false;
        Span<char> full = stackalloc char[23];
        full[4] = '/';
        text.CopyTo(full[5..]);
        DateTime local;
        var nextYear = _lastAt?.Month == 12 && (text.StartsWith("1/", StringComparison.Ordinal) || text.StartsWith("01/", StringComparison.Ordinal));
        var candidate = nextYear ? _year + 1 : _year;
        if (candidate > 9998 || !candidate.TryFormat(full[..4], out _, "D4", CultureInfo.InvariantCulture) ||
            !DateTime.TryParseExact(full[..(text.Length + 5)], TimestampFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out local)) return false;
        at = new(local, offset);
        if (_lastAt is { } last && at < last) return false;
        _year = candidate;
        _lastAt = at;
        return true;
    }

    void ChangeZone(DateTimeOffset at, ref CombatLogFields csv)
    {
        if (!csv.Integer(out _) || !ReadLabel(ref csv, out var name) || !csv.SkipRemaining())
        {
            BreakCoverage();
            return;
        }
        FinishZone(at);
        _zone = new(name, at);
    }

    void Encounter(DateTimeOffset at, bool ending, ref CombatLogFields csv)
    {
        if (!ReadEncounter(ref csv, out var id, out var boss, out var groupSize) || !ReadOutcome(ref csv, ending, out var success))
        {
            BreakCoverage();
            return;
        }
        if (groupSize <= 5) return;
        if (_zone is not { } zone)
        {
            MarkPartial();
            return;
        }
        zone.IsRaid = true;
        if (ending)
        {
            if (!zone.EndAttempt(id, boss, at, success)) MarkPartial();
            return;
        }
        if (!ReserveFact()) return;
        if (zone.HasOpenAttempt) MarkPartial();
        zone.StartAttempt(id, boss, at);
    }

    bool ReadEncounter(ref CombatLogFields csv, out int id, out string boss, out int groupSize)
    {
        boss = string.Empty;
        groupSize = 0;
        return csv.Integer(out id) && id > 0 && ReadLabel(ref csv, out boss) && csv.Integer(out _) && csv.Integer(out groupSize);
    }

    static bool ReadOutcome(ref CombatLogFields csv, bool ending, out bool success)
    {
        success = false;
        if (!ending) return csv.SkipRemaining();
        if (!csv.Integer(out var outcome) || outcome > 1 || !csv.SkipRemaining()) return false;
        success = outcome == 1;
        return true;
    }

    void OwnEvent(DateTimeOffset at, ref CombatLogFields csv, UseTrigger? trigger)
    {
        if (!Participant(ref csv, out var source) || !Participant(ref csv, out var destination) ||
            !ReadSpell(ref csv, trigger.HasValue, out var spellId))
        {
            MarkPartial();
            return;
        }
        if (source is null && destination is null) return;
        RegisterParticipants(source, destination);
        if (trigger is { } use) RecordUse(at, use, spellId, source, destination);
        else if (destination is not null && ReserveFact()) _deaths.Add(new(destination, at, _zone?.Name));
    }

    static bool ReadSpell(ref CombatLogFields csv, bool hasSpell, out int spellId)
    {
        spellId = 0;
        if (!hasSpell) return csv.SkipRemaining();
        return csv.Integer(out spellId) && spellId > 0 && csv.Read(out _) && csv.Flags() && csv.SkipRemaining();
    }

    void RegisterParticipants(CharacterId? source, CharacterId? destination)
    {
        if (_zone is not { } zone) return;
        if (!zone.AddCharacter(source) || !zone.AddCharacter(destination))
            LimitExceeded = $"A combat log raid may contain at most {CombatLogCapture.MaximumCharacters} roster characters.";
    }

    void RecordUse(DateTimeOffset at, UseTrigger trigger, int spellId, CharacterId? source, CharacterId? destination)
    {
        if (source is null || !rules.TryGetValue(spellId, out var rule) || rule.Trigger != trigger) return;
        if (trigger == UseTrigger.Aura && source != destination) return;
        if (_zone is not { } zone) MarkPartial();
        else if (zone.CharacterIds.Contains(source) && ReserveFact()) zone.Uses.Add(new(source, rule.ItemId, at));
    }

    bool Participant(ref CombatLogFields csv, out CharacterId? character)
    {
        character = null;
        if (!csv.Read(out var guid) || !csv.Read(out var name) || !csv.Flags() || !csv.Flags()) return false;
        if (guid.Length > 7 && guid.StartsWith("Player-", StringComparison.Ordinal) && name.Contains('-'))
            roster.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(name, out character);
        return true;
    }

    bool ReadLabel(ref CombatLogFields csv, out string label)
    {
        label = string.Empty;
        if (!csv.Read(out var raw)) return false;
        if (raw.Length > CombatLogCapture.MaximumLabel)
        {
            LimitExceeded = $"A combat log label may not exceed {CombatLogCapture.MaximumLabel} characters.";
            return false;
        }
        label = raw.ToString().Replace("\"\"", "\"", StringComparison.Ordinal);
        return CombatLogCapture.IsLabel(label);
    }

    bool ReserveFact()
    {
        if (_facts < CombatLogCapture.MaximumFacts)
        {
            _facts++;
            return true;
        }
        LimitExceeded = $"A combat log may contain at most {CombatLogCapture.MaximumFacts} retained observations.";
        return false;
    }

    void FinishZone(DateTimeOffset? at)
    {
        if (_zone is not { } zone) return;
        _zone = null;
        if (zone.HasOpenAttempt) MarkPartial();
        if (!zone.IsRaid || zone.CharacterIds.Count == 0)
        {
            _facts -= zone.Uses.Count + zone.Attempts.Count;
            return;
        }
        if (_raids.Count >= CombatLogCapture.MaximumRaids)
            LimitExceeded = $"A combat log may contain at most {CombatLogCapture.MaximumRaids} raids.";
        else _raids.Add(new(zone.Name, zone.At, at, [.. zone.CharacterIds], [.. zone.Uses], [.. zone.Attempts]));
    }

    sealed class Zone(string name, DateTimeOffset at)
    {
        (int Id, int Index)? _open;
        internal string Name => name;
        internal DateTimeOffset At => at;
        internal bool IsRaid { get; set; }
        internal bool HasOpenAttempt => _open.HasValue;
        internal HashSet<CharacterId> CharacterIds { get; } = [];
        internal List<CombatLogUse> Uses { get; } = [];
        internal List<CombatLogAttempt> Attempts { get; } = [];

        internal bool AddCharacter(CharacterId? character) => character is null || CharacterIds.Contains(character) ||
            (CharacterIds.Count < CombatLogCapture.MaximumCharacters && CharacterIds.Add(character));

        internal void StartAttempt(int id, string boss, DateTimeOffset at)
        {
            _open = (id, Attempts.Count);
            Attempts.Add(new(boss, at, null, null));
        }

        internal bool EndAttempt(int id, string boss, DateTimeOffset at, bool success)
        {
            if (_open is not { } open || open.Id != id || Attempts[open.Index].Boss != boss) return false;
            _open = null;
            Attempts[open.Index] = Attempts[open.Index] with { EndedAt = at, Success = success };
            return true;
        }
    }
}
