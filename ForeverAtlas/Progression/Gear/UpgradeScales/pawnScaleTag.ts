// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { fillTemplate } from '../../../Localization/fillTemplate';
import type { GearText } from '../gearText';

export const maximumPawnTagLength = 4096;

// Audited names and exact client tokens: docs/integrations/pawn.md.
const clientTokenByPawnStat = new Map([
    ['Strength', 'ITEM_MOD_STRENGTH_SHORT'],
    ['Agility', 'ITEM_MOD_AGILITY_SHORT'],
    ['Stamina', 'ITEM_MOD_STAMINA_SHORT'],
    ['Intellect', 'ITEM_MOD_INTELLECT_SHORT'],
    ['Spirit', 'ITEM_MOD_SPIRIT_SHORT'],
    ['Armor', 'RESISTANCE0_NAME'],
    ['Ap', 'ITEM_MOD_ATTACK_POWER_SHORT'],
    ['Rap', 'ITEM_MOD_RANGED_ATTACK_POWER_SHORT'],
    ['FeralAp', 'ITEM_MOD_FERAL_ATTACK_POWER_SHORT'],
    ['HitRating', 'ITEM_MOD_HIT_RATING_SHORT'],
    ['SpellHitRating', 'ITEM_MOD_HIT_SPELL_RATING_SHORT'],
    ['CritRating', 'ITEM_MOD_CRIT_RATING_SHORT'],
    ['SpellCritRating', 'ITEM_MOD_CRIT_SPELL_RATING_SHORT'],
    ['HasteRating', 'ITEM_MOD_HASTE_RATING_SHORT'],
    ['SpellHasteRating', 'ITEM_MOD_HASTE_SPELL_RATING_SHORT'],
    ['ArmorPenetration', 'ITEM_MOD_ARMOR_PENETRATION_RATING_SHORT'],
    ['ExpertiseRating', 'ITEM_MOD_EXPERTISE_RATING_SHORT'],
    ['SpellPenetration', 'ITEM_MOD_SPELL_PENETRATION_SHORT'],
    ['MasteryRating', 'ITEM_MOD_MASTERY_RATING_SHORT'],
    ['SpellDamage', 'ITEM_MOD_SPELL_DAMAGE_DONE_SHORT'],
    ['Healing', 'ITEM_MOD_SPELL_HEALING_DONE_SHORT'],
    ['SpellPower', 'ITEM_MOD_SPELL_POWER_SHORT'],
    ['DefenseRating', 'ITEM_MOD_DEFENSE_SKILL_RATING_SHORT'],
    ['DodgeRating', 'ITEM_MOD_DODGE_RATING_SHORT'],
    ['ParryRating', 'ITEM_MOD_PARRY_RATING_SHORT'],
    ['BlockRating', 'ITEM_MOD_BLOCK_RATING_SHORT'],
    ['BlockValue', 'ITEM_MOD_BLOCK_VALUE_SHORT'],
    ['ResilienceRating', 'ITEM_MOD_RESILIENCE_RATING_SHORT'],
    ['Mp5', 'ITEM_MOD_POWER_REGEN0_SHORT'],
    ['Hp5', 'ITEM_MOD_HEALTH_REGEN_SHORT'],
    ['FireResist', 'RESISTANCE2_NAME'],
    ['NatureResist', 'RESISTANCE3_NAME'],
    ['FrostResist', 'RESISTANCE4_NAME'],
    ['ShadowResist', 'RESISTANCE5_NAME'],
    ['ArcaneResist', 'RESISTANCE6_NAME'],
]);
const pawnStatByClientToken = new Map(Array.from(clientTokenByPawnStat, ([stat, token]) => [token, stat] as const));
const decimal = /^[+-]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?$/;

interface StatWeight {
    token: string;
    weight: number;
}

type MappedEntry = StatWeight & { kind: 'mapped'; stat: string };
type IgnoredEntry = { kind: 'ignored'; stat: string; value: string; reason: string };
type Invalid = { kind: 'invalid'; error: string };
export type PawnPreview = { kind: 'preview'; name: string; mapped: MappedEntry[]; ignored: IgnoredEntry[] };

const validName = (name: string) => name.trim().length > 0 && name.trim().length <= 80 && !/["\p{Cc}]/u.test(name);
const invalid = (error: string): Invalid => ({ kind: 'invalid', error });

/** The localized messages the parser reports; see the `pawn` section of the Gear catalog. */
export type PawnMessages = GearText['pawn'];
const isExclusion = (value: string, weight: number) => /^[xX]$/.test(value) || (Number.isFinite(weight) && weight <= -1000000);
const isTooSmall = (value: string, weight: number) => weight === 0
    ? /[1-9]/.test(value.split(/[eE]/, 1)[0])
    : Math.abs(weight) < 1e-28;

const parseEntry = (stat: string, value: string, messages: PawnMessages): MappedEntry | IgnoredEntry | Invalid => {
    if (stat === 'Class' || stat === 'Spec') return { kind: 'ignored', stat, value, reason: messages.defaults };
    const token = clientTokenByPawnStat.get(stat);
    if (!token) return { kind: 'ignored', stat, value, reason: messages.noMapping };

    const weight = decimal.test(value) ? Number(value) : NaN;
    if (isExclusion(value, weight)) {
        return { kind: 'ignored', stat, value, reason: messages.exclusion };
    }
    if (!Number.isFinite(weight) || Math.abs(weight) > 1000) {
        return invalid(fillTemplate(messages.badWeight, { stat }));
    }
    if (isTooSmall(value, weight)) {
        return invalid(fillTemplate(messages.tooSmall, { stat }));
    }
    return { kind: 'mapped', stat, token, weight };
};

const previewStats = (name: string, stats: string, messages: PawnMessages): PawnPreview | Invalid => {
    const mapped: MappedEntry[] = [];
    const ignored: IgnoredEntry[] = [];
    const seen = new Set<string>();
    for (const pair of stats.split(',')) {
        const match = /^([A-Za-z0-9]+)\s*=\s*([A-Za-z0-9.+-]+)$/.exec(pair.trim());
        if (!match) return invalid(messages.badPair);
        const [, stat, value] = match;
        if (seen.has(stat)) return invalid(fillTemplate(messages.duplicate, { stat }));
        seen.add(stat);
        const entry = parseEntry(stat, value, messages);
        if (entry.kind === 'invalid') return entry;
        if (entry.kind === 'mapped') mapped.push(entry);
        else ignored.push(entry);
    }
    if (mapped.length > 32) return invalid(messages.tooMany);
    return { kind: 'preview', name, mapped, ignored };
};

export const parsePawnScaleTag = (text: string, messages: PawnMessages): PawnPreview | Invalid => {
    if (text.length > maximumPawnTagLength) return invalid(fillTemplate(messages.tooLong, { max: maximumPawnTagLength }));
    const tag = /^\(\s*Pawn\s*:\s*v1\s*:\s*"([^"]+)"\s*:\s*([\s\S]+)\)$/.exec(text.trim());
    if (!tag) return invalid(messages.badTag);
    const [, name, stats] = tag;
    if (!validName(name)) return invalid(messages.badName);
    return previewStats(name.trim(), stats, messages);
};

// Use a plain decimal even for tiny weights: Pawn v1's lexer does not accept a sign inside an exponent.
const plainDecimal = (weight: number) => String(weight).replace(/^(-?)(\d)(?:\.(\d+))?e-(\d+)$/, (_, sign, digit, rest, exponent) =>
    `${sign}0.${'0'.repeat(Number(exponent) - 1)}${digit}${rest ?? ''}`);

export const formatPawnScaleTag = (name: string, weights: readonly StatWeight[]): string | undefined => {
    if (!validName(name)) return undefined;
    const pairs = weights.flatMap(({ token, weight }) => {
        const stat = pawnStatByClientToken.get(token);
        return stat ? [`${stat}=${plainDecimal(weight)}`] : [];
    });
    return pairs.length > 0 ? `( Pawn: v1: "${name}": ${pairs.join(', ')} )` : undefined;
};
