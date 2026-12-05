using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Templates.Listing;

namespace ForeverAtlas.Inventory.Restock.Templates;

/// <summary>Overlays matching templates when reading stock targets, without changing a personal profile.</summary>
internal static class EffectiveRestock
{
    internal static RestockProfile[] Apply(RestockTemplate[] templates, IEnumerable<CharacterDetail> roster, IEnumerable<RestockProfile> profiles)
    {
        if (templates.Length == 0) return [.. profiles];

        var byOwner = profiles.ToDictionary(profile => profile.CharacterId);
        foreach (var character in roster)
        {
            if (ForCharacter(templates, character, byOwner.GetValueOrDefault(character.Id)) is { } effective)
                byOwner[character.Id] = effective;
        }
        return [.. byOwner.Values];
    }

    internal static RestockProfile? ForCharacter(RestockTemplate[] templates, CharacterDetail character, RestockProfile? profile)
    {
        if (character.RetiredAt is not null || templates.Length == 0) return profile;
        var matching = templates.Where(template => Matches(template, character)).OrderBy(template => template.Id.Value).ToArray();
        return matching.Length == 0 ? profile : Overlay(character, matching, profile);
    }

    static RestockProfile Overlay(CharacterDetail character, RestockTemplate[] matching, RestockProfile? profile)
    {
        // Largest inherited quantity wins; for equal quantities keep the first template in stable ID order.
        var targets = new Dictionary<int, RestockTarget>();
        foreach (var item in matching.SelectMany(template => template.Items))
        {
            if (!targets.TryGetValue(item.ItemId, out var inherited) || item.TargetQuantity > inherited.TargetQuantity)
                targets[item.ItemId] = new(item.ItemId, $"Item #{item.ItemId}", item.TargetQuantity, item.Note);
        }
        // An explicit target wins even when it is lower. Removing it reveals the inherited target again.
        foreach (var item in profile?.Items ?? []) targets[item.ItemId] = item;

        var savedAt = matching.Max(template => template.SavedAt);
        if (profile is not null && profile.SavedAt > savedAt) savedAt = profile.SavedAt;
        return new(RestockProfileId.For(character.WorkspaceId, character.Id), character.WorkspaceId, character.Id, [.. targets.Values], savedAt);
    }

    static bool Matches(RestockTemplate template, CharacterDetail character) =>
        (template.Class is null || string.Equals(template.Class, character.Class?.Trim(), StringComparison.OrdinalIgnoreCase)) &&
        (template.Role is null || (character.Roles?.Contains(template.Role.Value) ?? false));
}
