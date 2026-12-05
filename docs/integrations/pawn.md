# Pawn scale tags

In **Progression → Upgrades**, choose **Paste Pawn scale**, paste one v1 tag, and review the mapped weights and the warning listing entries that will be ignored. **Create workspace scale** saves a new scale, even if another has the same name. Assign it to a character separately if desired. To export, select an existing scale and choose **Copy as Pawn tag**. Only saved weights with a Pawn mapping are included. If clipboard access fails, Atlas shows the tag for manual copying.

```text
( Pawn: v1: "My scale": Strength=1, CritRating=0.75, Dps=2 )
```

In this example Atlas saves `Strength` and `CritRating`; `Dps` is listed under ignored entries. This is an example of the format, not a recommended scale. Atlas accepts one tag of at most 4,096 characters and applies the scale book's name, count, and weight limits. Duplicate names **within the stat list** are rejected rather than choosing a weight. Export requires a name without double quotes and at least one mapped stat.

## Source and licence

Verified against [`VgerMods/Pawn`, tag `Pawn-2.9.14`, commit `53c7daae935cee0d7fb073c5d0ccca403e5f1e42`](https://github.com/VgerMods/Pawn/tree/53c7daae935cee0d7fb073c5d0ccca403e5f1e42). The pinned [readme's fine print](https://github.com/VgerMods/Pawn/blob/53c7daae935cee0d7fb073c5d0ccca403e5f1e42/Readme.htm#L400-L405) specifies [CC BY-NC-ND 3.0](https://creativecommons.org/licenses/by-nc-nd/3.0/). The source was read only; Atlas includes no Pawn code, assets, or template weights.

- [`Pawn.lua`: import lexer](https://github.com/VgerMods/Pawn/blob/53c7daae935cee0d7fb073c5d0ccca403e5f1e42/Pawn.lua#L3079-L3117) and [exporter](https://github.com/VgerMods/Pawn/blob/53c7daae935cee0d7fb073c5d0ccca403e5f1e42/Pawn.lua#L5294-L5342) confirm the parentheses, version, double-quoted name, and comma-separated `Stat=Value` fields. Pawn can emit `Class` and `Spec` with overrides only, omitting weights inherited from its template. Atlas never fills those in. `X` (or the numeric ignore sentinel `-1000000`) excludes items in Pawn, not a weight Atlas can apply.
- [`UIStrings.lua`](https://github.com/VgerMods/Pawn/blob/53c7daae935cee0d7fb073c5d0ccca403e5f1e42/UIStrings.lua#L25-L169) ties the case-sensitive tag keys to client stat names and feature flags. [`TooltipParsing.lua`](https://github.com/VgerMods/Pawn/blob/53c7daae935cee0d7fb073c5d0ccca403e5f1e42/TooltipParsing.lua) provides the tooltip meaning where the display name is localized separately. Exact client keys were checked against extracted enUS client globals for [Forever 1.60.1](https://github.com/Ketho/BlizzardInterfaceResources/blob/bac27281b3eefc8d1cce526c96ad63a2039d41ad/Resources/GlobalStrings/enUS.lua), [Classic Era 1.15.9](https://github.com/Ketho/BlizzardInterfaceResources/blob/1f1dec331d23927fefe3d50c3d7f6e0915cda96f/Resources/GlobalStrings/enUS.lua), [Burning Crusade 2.5.6](https://github.com/Ketho/BlizzardInterfaceResources/blob/d6d4a8f445f198c5c73ff5f8f5002ad8f04451e4/Resources/GlobalStrings/enUS.lua), and, for the spell haste key absent from those dumps, [Wrath 3.4.3](https://github.com/Ketho/BlizzardInterfaceResources/blob/642e0b8e0068c4d7526fa5a12be0dd66e18ada85/Resources/GlobalStrings/enUS.lua).

## Exact mapping

The flavour column is where the **pinned Pawn UI exposes the stat**, restricted here to Classic. The tag does not carry a flavour. Atlas uses the same allowlist for all tags, does not merge spell-only and general ratings, and performs no percent-to-rating conversions. A key in the client global strings does not mean it is emitted on every flavour or item. Scoring still uses exact keys from the item observation. For example, the Atlas observer recognizes `RESISTANCE0_NAME` as an armor key; the Pawn mapping does not add aliases for the other armor forms.

| Pawn key | Atlas client stat token | Pawn Classic UI flavour |
|---|---|---|
| `Strength` | `ITEM_MOD_STRENGTH_SHORT` | Era, TBC, Wrath, Cata |
| `Agility` | `ITEM_MOD_AGILITY_SHORT` | Era, TBC, Wrath, Cata |
| `Stamina` | `ITEM_MOD_STAMINA_SHORT` | Era, TBC, Wrath, Cata |
| `Intellect` | `ITEM_MOD_INTELLECT_SHORT` | Era, TBC, Wrath, Cata |
| `Spirit` | `ITEM_MOD_SPIRIT_SHORT` | Era, TBC, Wrath, Cata |
| `Armor` | `RESISTANCE0_NAME` | Era, TBC, Wrath, Cata |
| `Ap` | `ITEM_MOD_ATTACK_POWER_SHORT` | Era, TBC, Wrath, Cata |
| `Rap` | `ITEM_MOD_RANGED_ATTACK_POWER_SHORT` | Era, TBC, Wrath |
| `FeralAp` | `ITEM_MOD_FERAL_ATTACK_POWER_SHORT` | Era, TBC, Wrath |
| `HitRating` | `ITEM_MOD_HIT_RATING_SHORT` | Era, TBC, Wrath, Cata |
| `SpellHitRating` | `ITEM_MOD_HIT_SPELL_RATING_SHORT` | Era, TBC |
| `CritRating` | `ITEM_MOD_CRIT_RATING_SHORT` | Era, TBC, Wrath, Cata |
| `SpellCritRating` | `ITEM_MOD_CRIT_SPELL_RATING_SHORT` | Era, TBC |
| `HasteRating` | `ITEM_MOD_HASTE_RATING_SHORT` | TBC, Wrath, Cata |
| `SpellHasteRating` | `ITEM_MOD_HASTE_SPELL_RATING_SHORT` | TBC (Pawn UI has a display fallback) |
| `ArmorPenetration` | `ITEM_MOD_ARMOR_PENETRATION_RATING_SHORT` | TBC, Wrath, Cata |
| `ExpertiseRating` | `ITEM_MOD_EXPERTISE_RATING_SHORT` | TBC, Wrath, Cata |
| `SpellPenetration` | `ITEM_MOD_SPELL_PENETRATION_SHORT` | Era, TBC, Wrath, Cata |
| `MasteryRating` | `ITEM_MOD_MASTERY_RATING_SHORT` | Cata |
| `SpellDamage` | `ITEM_MOD_SPELL_DAMAGE_DONE_SHORT` | Era, TBC |
| `Healing` | `ITEM_MOD_SPELL_HEALING_DONE_SHORT` | Era, TBC |
| `SpellPower` | `ITEM_MOD_SPELL_POWER_SHORT` | Wrath, Cata |
| `DefenseRating` | `ITEM_MOD_DEFENSE_SKILL_RATING_SHORT` | Era, TBC, Wrath |
| `DodgeRating` | `ITEM_MOD_DODGE_RATING_SHORT` | Era, TBC, Wrath, Cata |
| `ParryRating` | `ITEM_MOD_PARRY_RATING_SHORT` | Era, TBC, Wrath, Cata |
| `BlockRating` | `ITEM_MOD_BLOCK_RATING_SHORT` | Era, TBC, Wrath, Cata |
| `BlockValue` | `ITEM_MOD_BLOCK_VALUE_SHORT` | Era, TBC, Wrath |
| `ResilienceRating` | `ITEM_MOD_RESILIENCE_RATING_SHORT` | TBC, Wrath, Cata |
| `Mp5` | `ITEM_MOD_POWER_REGEN0_SHORT` | Era, TBC, Wrath, Cata |
| `Hp5` | `ITEM_MOD_HEALTH_REGEN_SHORT` | Era, TBC, Wrath, Cata |
| `FireResist` | `RESISTANCE2_NAME` | Era, TBC, Wrath, Cata |
| `NatureResist` | `RESISTANCE3_NAME` | Era, TBC, Wrath, Cata |
| `FrostResist` | `RESISTANCE4_NAME` | Era, TBC, Wrath, Cata |
| `ShadowResist` | `RESISTANCE5_NAME` | Era, TBC, Wrath, Cata |
| `ArcaneResist` | `RESISTANCE6_NAME` | Era, TBC, Wrath, Cata |

## Ignored entries

Atlas lists every ignored entry from the pasted tag and will not save a scale with no mapped weights. The following pinned Pawn keys are outside the mapping:

- `Dps`, `Speed`, `SpeedBaseline`, `MinDamage`, `MaxDamage`, and the `Dps`, `Speed`, `MinDamage`, `MaxDamage` variants prefixed with `Melee`, `Ranged`, `MainHand`, `OffHand`, `OneHand`, or `TwoHand`. Pawn [derives `Dps` from weapon damage and speed](https://github.com/VgerMods/Pawn/blob/53c7daae935cee0d7fb073c5d0ccca403e5f1e42/Pawn.lua#L2402-L2412); the `STAT_DPS_SHORT` label does not establish an observed stat key.
- Item flags: `IsCloth`, `IsLeather`, `IsMail`, `IsPlate`, `IsShield`, `IsAxe`, `Is2HAxe`, `IsBow`, `IsCrossbow`, `IsDagger`, `IsFist`, `IsGun`, `IsMace`, `Is2HMace`, `IsPolearm`, `IsRelic`, `IsStaff`, `IsSword`, `Is2HSword`, `IsThrown`, `IsWand`, `IsWarglaive`, `IsOffHand`, `IsFrill`.
- `MetaSocketEffect` and school-specific weights `FireSpellDamage`, `ShadowSpellDamage`, `NatureSpellDamage`, `ArcaneSpellDamage`, `FrostSpellDamage`, `HolySpellDamage`.
- Retail-only keys `Versatility`, `MovementSpeed`, `Avoidance`, `Leech`, `Indestructible`.
- `Class`, `Spec`, item exclusions, and any other key not in the mapping.

This is a text exchange, not a SavedVariables or connector adapter. No live Pawn or Forever round trip has been verified.
