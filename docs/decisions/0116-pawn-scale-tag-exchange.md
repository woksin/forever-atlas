# ADR 0116: Exchange workspace stat weights with Pawn v1 tags

**Status:** Accepted for B-106. Verified against pinned source; build, tests, and live-client verification pending.

## Context

[ADR 0112](0112-observed-gear-upgrade-advisor.md) keeps user-entered stat weights as exact client tokens, with no inferred class weights. Players already using Pawn should be able to bring over explicitly exported weights without installing an adapter or overwriting an existing workspace scale.

## Decision

Use the `( Pawn: v1: "Name": Stat=Value, ... )` text contract from [`VgerMods/Pawn`, `Pawn-2.9.14` at `53c7daae935cee0d7fb073c5d0ccca403e5f1e42`](https://github.com/VgerMods/Pawn/tree/53c7daae935cee0d7fb073c5d0ccca403e5f1e42). The upstream readme specifies **CC BY-NC-ND 3.0**. The implementation was written independently from the format and stat identifiers; no Pawn code, assets, or presets are included. See [Pawn integration](../integrations/pawn.md) for the source evidence, client string pins, and distinctions between Classic flavours.

Import only the following exact Pawn key → client token pairs; export uses the inverse:

| Pawn key | Client token |
|---|---|
| `Strength` | `ITEM_MOD_STRENGTH_SHORT` |
| `Agility` | `ITEM_MOD_AGILITY_SHORT` |
| `Stamina` | `ITEM_MOD_STAMINA_SHORT` |
| `Intellect` | `ITEM_MOD_INTELLECT_SHORT` |
| `Spirit` | `ITEM_MOD_SPIRIT_SHORT` |
| `Armor` | `RESISTANCE0_NAME` |
| `Ap` | `ITEM_MOD_ATTACK_POWER_SHORT` |
| `Rap` | `ITEM_MOD_RANGED_ATTACK_POWER_SHORT` |
| `FeralAp` | `ITEM_MOD_FERAL_ATTACK_POWER_SHORT` |
| `HitRating` | `ITEM_MOD_HIT_RATING_SHORT` |
| `SpellHitRating` | `ITEM_MOD_HIT_SPELL_RATING_SHORT` |
| `CritRating` | `ITEM_MOD_CRIT_RATING_SHORT` |
| `SpellCritRating` | `ITEM_MOD_CRIT_SPELL_RATING_SHORT` |
| `HasteRating` | `ITEM_MOD_HASTE_RATING_SHORT` |
| `SpellHasteRating` | `ITEM_MOD_HASTE_SPELL_RATING_SHORT` |
| `ArmorPenetration` | `ITEM_MOD_ARMOR_PENETRATION_RATING_SHORT` |
| `ExpertiseRating` | `ITEM_MOD_EXPERTISE_RATING_SHORT` |
| `SpellPenetration` | `ITEM_MOD_SPELL_PENETRATION_SHORT` |
| `MasteryRating` | `ITEM_MOD_MASTERY_RATING_SHORT` |
| `SpellDamage` | `ITEM_MOD_SPELL_DAMAGE_DONE_SHORT` |
| `Healing` | `ITEM_MOD_SPELL_HEALING_DONE_SHORT` |
| `SpellPower` | `ITEM_MOD_SPELL_POWER_SHORT` |
| `DefenseRating` | `ITEM_MOD_DEFENSE_SKILL_RATING_SHORT` |
| `DodgeRating` | `ITEM_MOD_DODGE_RATING_SHORT` |
| `ParryRating` | `ITEM_MOD_PARRY_RATING_SHORT` |
| `BlockRating` | `ITEM_MOD_BLOCK_RATING_SHORT` |
| `BlockValue` | `ITEM_MOD_BLOCK_VALUE_SHORT` |
| `ResilienceRating` | `ITEM_MOD_RESILIENCE_RATING_SHORT` |
| `Mp5` | `ITEM_MOD_POWER_REGEN0_SHORT` |
| `Hp5` | `ITEM_MOD_HEALTH_REGEN_SHORT` |
| `FireResist` | `RESISTANCE2_NAME` |
| `NatureResist` | `RESISTANCE3_NAME` |
| `FrostResist` | `RESISTANCE4_NAME` |
| `ShadowResist` | `RESISTANCE5_NAME` |
| `ArcaneResist` | `RESISTANCE6_NAME` |

Preview the mapped and [ignored entries](../integrations/pawn.md#ignored-entries) before saving. Ignore tooltip-derived weapon stats (including `Dps`), template metadata, exclusions, and all unmapped keys with a warning. Do not infer omitted template weights or convert between rating and percentage units. Bound the input to 4,096 characters, reject duplicate stat keys, and use existing scale-book limits. Require at least one mapped weight to import. On confirmation, generate a new scale ID and use `SaveUpgradeScale` / `UpgradeScaleSaved`; leave assignment, observed tokens, scoring, and retention unchanged. Do not store or send the original tag.

## Consequences

The same allowlist handles all tags without auto-detecting the originating flavour. A recognised token may not occur in local item observations. Atlas exports only saved mapped weights with no `Class` or `Spec`, so there is no imported Pawn template to fill in. This is a deliberately lossy exchange, not a reproduction of Pawn's evaluation or a SavedVariables / connector adapter.
