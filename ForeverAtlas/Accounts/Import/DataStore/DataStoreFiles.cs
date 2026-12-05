using System.Text;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Accounts.Import.DataStore;

sealed record DataStoreFiles(IReadOnlyList<DataStoreCharacter> Characters)
{
    internal const string Source = "datastore";
    internal const string Layout = "forever-16001-savedvariables-2026-10-14";
    internal const string Revision = "Thaoky/Altoholic_Forever@873969817e8aa1a4f37cf1fe3d9e7f88218a9a2d";
    internal const int MaxFiles = 6;
    internal const int MaxBytes = 8 * 1024 * 1024;
    internal const int MaxCharacters = 200;
    const int MaxObservations = 50_000;
    const string CharacterIds = "DataStore_CharacterIDs";
    static readonly string[][] _moduleRoots =
    [
        [CharacterIds],
        ["DataStore_Containers_Characters", "DataStore_Containers_Banks"],
        ["DataStore_Characters_Info"],
        ["DataStore_Mails_Characters"],
        ["DataStore_Auctions_Characters", "DataStore_Auctions_AuctionsList"],
        ["DataStore_Currencies_Characters"],
    ];

    internal static bool WithinSize(string[]? files) => files is { Length: >= 2 and <= MaxFiles } &&
        files.All(file => !string.IsNullOrWhiteSpace(file)) && files.Sum(file => (long)file.Length) <= MaxBytes;

    internal static Result<DataStoreFiles, ValidationResult> Parse(string[] files)
    {
        if (!WithinSize(files)) return Invalid("Choose DataStore.lua and one to five supported module files (8 MiB total).");

        try
        {
            if (files.Sum(file => (long)LuaDataParser.Utf8.GetByteCount(file)) > MaxBytes)
            {
                return Invalid("The selected DataStore files exceed 8 MiB total.");
            }

            var roots = ReadRoots(files);
            if (!roots.TryGetValue(CharacterIds, out var identity))
            {
                return Invalid("Include DataStore.lua from the same account SavedVariables folder as its module files.");
            }

            var characters = ReadCharacters(identity);
            var observations = new DataStoreObservations(roots, characters.Select(character => character.Id).ToHashSet());
            var count = 0;
            var preview = new List<DataStoreCharacter>(characters.Length);
            foreach (var character in characters)
            {
                var withInventory = character with { Sections = observations.For(character.Id) };
                count += withInventory.ObservationCount;
                if (count > MaxObservations) return Invalid("The selected DataStore files contain more than 50,000 supported inventory rows.");
                preview.Add(withInventory);
            }
            return new DataStoreFiles(preview);
        }
        catch (InvalidSavedVariablesException error)
        {
            return Invalid(error.Message);
        }
        catch (EncoderFallbackException)
        {
            return Invalid("DataStore files must be valid UTF-8 text.");
        }
    }

    static Dictionary<string, DataStoreTable> ReadRoots(string[] files)
    {
        var roots = new Dictionary<string, DataStoreTable>(StringComparer.Ordinal);
        foreach (var file in files)
        {
            foreach (var (name, table) in ReadModule(file))
            {
                if (!roots.TryAdd(name, table))
                {
                    throw new InvalidSavedVariablesException("Choose only one SavedVariables file per DataStore module.");
                }
            }
        }
        return roots;
    }

    static IEnumerable<KeyValuePair<string, DataStoreTable>> ReadModule(string file)
    {
        var parsed = LuaDataParser.Parse(file, LuaParseLimits.Default);
        if (parsed.Error is { } error)
        {
            throw new InvalidSavedVariablesException($"Could not read literal DataStore data at line {error.Line}, column {error.Column} ({error.Reason}).");
        }

        var values = parsed.Values!;
        var groups = _moduleRoots.Where(group => group.Any(values.ContainsKey)).ToArray();
        if (groups.Length != 1 || groups[0].Any(root => values.GetValueOrDefault(root) is not LuaTable))
        {
            throw new InvalidSavedVariablesException("Unsupported DataStore layout. Choose separate SavedVariables files from the supported DataStore modules.");
        }
        if (PinnedLayouts.For("datastore") is { } layout && PinnedLayouts.Check(layout, values) is { Length: > 0 } differences)
            throw new InvalidSavedVariablesException(PinnedLayouts.Message(layout, differences));
        return groups[0].Select(root => KeyValuePair.Create(root, new DataStoreTable((LuaTable)values[root])));
    }

    static DataStoreCharacter[] ReadCharacters(DataStoreTable identity)
    {
        var active = identity.Table("Set");
        var list = identity.Table("List");
        if (active is null || list is null || active.Values.Count > MaxCharacters)
        {
            throw new InvalidSavedVariablesException("DataStore.lua must contain an identity index with at most 200 active characters.");
        }

        return [.. active.Values.Select(pair => ReadCharacter(pair.Key, pair.Value, list))
            .OrderBy(character => character.Name, StringComparer.OrdinalIgnoreCase).ThenBy(character => character.Id)];
    }

    static DataStoreCharacter ReadCharacter(LuaValue key, LuaValue value, DataStoreTable list)
    {
        if (key is not LuaString { Value: { Length: > 0 and <= 200 } text } || text.Any(char.IsControl))
        {
            throw new InvalidSavedVariablesException("The DataStore character index contains an invalid key.");
        }
        if (DataStoreTable.PositiveInt(value) is not { } id || list.At(id) != key)
        {
            throw new InvalidSavedVariablesException("The DataStore character index contains an invalid or inconsistent entry.");
        }

        var parts = text.Split('.');
        if (parts is not ["Default", var realm, var name] || string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidSavedVariablesException("The DataStore character index does not use the supported account.realm.name format.");
        }
        return new(id, name, realm, new());
    }

    static ValidationResult Invalid(string message) => ValidationResult.Error(message, ["Files"]);
}

sealed record DataStoreCharacter(int Id, string Name, string Realm, ExportedSections Sections)
{
    internal bool HasInventory => Sections.Bags is not null || Sections.Bank is not null || Sections.Mail is not null ||
        Sections.Auctions is not null || Sections.Currency is not null;

    internal int ObservationCount => (Sections.Bags?.Items?.Count() ?? 0) + (Sections.Bank?.Items?.Count() ?? 0) +
        (Sections.Mail?.Items?.Count() ?? 0) + (Sections.Auctions?.Listings?.Count() ?? 0) + (Sections.Currency?.Currencies?.Count() ?? 0);
}
