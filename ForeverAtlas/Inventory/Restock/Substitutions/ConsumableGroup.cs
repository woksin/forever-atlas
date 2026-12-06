namespace ForeverAtlas.Inventory.Restock.Substitutions;

/// <summary>Player-defined alternatives for one use; membership is exclusive within a workspace.</summary>
public record ConsumableGroup(ConsumableGroupId Id, string Name, int[] ItemIds)
{
    internal const int MaximumGroups = 30;
    internal const int MaximumMembers = 12;
    internal const int MaximumNameLength = 80;

    internal static bool ValidName(string? name) => !string.IsNullOrWhiteSpace(name) && name.Length <= MaximumNameLength &&
        !name.Any(character => char.IsControl(character) || character is '\u2028' or '\u2029');

    internal static bool ValidMembers(int[]? items) => items is { Length: >= 2 and <= MaximumMembers } &&
        items.All(item => item > 0) && items.Distinct().Count() == items.Length;

    internal ConsumableGroup Canonical() => this with { Name = Name.Trim(), ItemIds = [.. ItemIds.Order()] };

    internal bool SameAs(ConsumableGroup? other) => other is not null && Id == other.Id && Name == other.Name && ItemIds.SequenceEqual(other.ItemIds);

    internal bool ConflictsWith(ConsumableGroup other) =>
        string.Equals(Name, other.Name, StringComparison.OrdinalIgnoreCase) || ItemIds.Intersect(other.ItemIds).Any();
}
