namespace ForeverAtlas.Progression.Gear.GearSets;

/// <summary>
/// The addon a gear set was read from. Append new sources at the end: stored events keep the numbers.
/// </summary>
public enum GearSetAddon
{
    ItemRack = 0,
    Outfitter = 1
}

/// <summary>
/// One slot of a gear set.
/// </summary>
/// <param name="Slot">The client's inventory slot number: 0 is ammo, 1 to 19 match the observed equipment slots.</param>
/// <param name="ItemId">The item the set puts in the slot. Null means the set leaves the slot empty on purpose.</param>
public record GearSetSlot(int Slot, int? ItemId);

/// <summary>
/// A gear set as read from an addon file. Enchants, suffixes and runes in the source are not kept.
/// </summary>
/// <param name="Name">The name the player gave the set.</param>
/// <param name="Slots">The slots the set changes, in slot order. Slots the set does not touch are absent.</param>
public record ObservedGearSet(string Name, GearSetSlot[] Slots);

/// <summary>
/// A gear set kept for a character.
/// </summary>
/// <param name="Name">The name the player gave the set.</param>
/// <param name="Source">The addon the set came from.</param>
/// <param name="ObservedAt">When the addon saved the set. Unknown for every current source, because neither file records it.</param>
/// <param name="ImportedAt">When the file was imported. This is not an observation time.</param>
/// <param name="Slots">The slots the set changes.</param>
public record GearSet(string Name, GearSetAddon Source, DateTimeOffset? ObservedAt, DateTimeOffset ImportedAt, GearSetSlot[] Slots);
