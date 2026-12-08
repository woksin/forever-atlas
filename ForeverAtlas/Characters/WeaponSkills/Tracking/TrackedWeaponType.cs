using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Characters.WeaponSkills.Tracking;

public record TrackedWeaponType(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator TrackedWeaponType?(string? value) => value is null ? null : new(value);
}
