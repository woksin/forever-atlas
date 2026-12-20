// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CharacterDetail } from '../../Characters/Roster/Detail/Detail';
import type { CharacterDirectoryEntry } from '../../Characters/Roster/Directory/Directory';
import type { CharacterPlayedTime } from '../../Progression/Leveling/PlayedTime/PlayedTime';
import type { FarmRateBest, LevelBest, SaleBest, WeekGoldBest } from '../../Recap/Bests/PersonalBests';
import type { AtlasFeat, FeatTier } from '../../Recap/Feats/Feats';
import { FeatId } from '../../Recap/Feats/FeatId.ts';
import { FeatMedal } from '../../Recap/Feats/FeatMedal.ts';
import type { WeeklyComparison } from '../../Recap/WeeklyReview/Comparison/Comparison';
import { WeekBlockOutcome } from '../../Recap/WeeklyReview/Comparison/WeekBlockOutcome.ts';

export type ShareCardRosterEntry = Pick<CharacterDirectoryEntry, 'id' | 'workspaceId' | 'name' | 'retiredAt' | 'archivedAt' | 'isLinkedAlias' | 'isDemo'>;
export type CardBest = { type: 'farm'; row: FarmRateBest } | { type: 'sale'; row: SaleBest } |
    { type: 'level'; row: LevelBest } | { type: 'week'; row: WeekGoldBest };

export const wrappedSlides = ['levels', 'exploration', 'encounters', 'farming', 'ledger', 'milestones'] as const;
export type WrappedSlide = typeof wrappedSlides[number];

interface WrappedCounts {
    levels?: number;
    highestLevel?: number;
    zones?: number;
    bosses?: number;
    deaths?: number;
    farms?: number;
    ledgerEntries?: number;
    goals?: number;
    feats?: number;
}

export type ShareCardSource =
    | { kind: 'character'; character: CharacterDetail; played?: CharacterPlayedTime; feats?: readonly AtlasFeat[] }
    | { kind: 'week'; start: string; end: string; comparison?: WeeklyComparison; netCopper?: number; isDemo: boolean }
    | { kind: 'best'; best: CardBest; isDemo: boolean }
    | { kind: 'feat'; feat: AtlasFeat; tier: FeatTier; isDemo: boolean }
    | { kind: 'wrapped'; slide: WrappedSlide; characterId: Id; counts: WrappedCounts };

interface CardOptions {
    includeNames?: boolean;
    includeGold?: boolean;
}

interface CardProfession {
    profession: string;
    skill: number;
    maxSkill?: number;
}

interface CardMedal {
    feat: Exclude<keyof typeof FeatId, number>;
    medal: Exclude<keyof typeof FeatMedal, number>;
}

interface CharacterFields {
    kind: 'character';
    demo: boolean;
    character?: string;
    characterClass?: string;
    level?: number;
    professions?: CardProfession[];
    playedSeconds?: number;
    topFeats?: { scope: 'character' | 'workspace'; entries: CardMedal[] };
    copper?: number;
}

interface WeekFields {
    kind: 'week';
    demo: boolean;
    start?: string;
    end?: string;
    recordedActivities?: number;
    plannedBlocks?: number;
    matchedBlocks?: number;
    characters?: string[];
    copper?: number;
}

interface BestFields {
    kind: 'best';
    demo: boolean;
    record: CardBest['type'];
    date?: string;
    character?: string;
    level?: number;
    playedSeconds?: number;
    copper?: number;
}

interface FeatFields {
    kind: 'feat';
    demo: boolean;
    feat?: CardMedal['feat'];
    medal?: CardMedal['medal'];
    earnedDate?: string;
    character?: string;
    goldThreshold?: number;
}

interface WrappedFields extends WrappedCounts {
    kind: 'wrapped';
    demo: false;
    slide?: WrappedSlide;
    character?: string;
}

export type ShareCardFields = CharacterFields | WeekFields | BestFields | FeatFields | WrappedFields;

type Id = { toString(): string };
type CharacterLabel = (id?: Id) => string | undefined;

const isActive = (row: ShareCardRosterEntry) => !row.retiredAt && !row.archivedAt && !row.isLinkedAlias;
// Letters only, 1-24 UTF-16 code units, no characters outside the Basic Multilingual Plane.
const isShareableName = (value: string) =>
    value.length >= 1 && value.length <= 24 && [...value].length === value.length && /^\p{L}+$/u.test(value);
const shareableName = (row: ShareCardRosterEntry) => !row.isDemo && isShareableName(row.name) ? row.name : undefined;

// Browser counterpart of SnapshotCharacterLabels.cs: active roster order, 1-based document-local
// aliases, and opt-in letter-only names. IDs are lookup keys only; never part of an alias.
const characterLabels = (workspaceId: Id, roster: readonly ShareCardRosterEntry[], includeNames: boolean): CharacterLabel => {
    const labels = new Map<string, string>();
    const active = roster.filter(row => row.workspaceId.toString() === workspaceId.toString() && isActive(row));
    for (const row of active) {
        const id = row.id.toString();
        if (labels.has(id)) continue;
        const name = includeNames ? shareableName(row) : undefined;
        labels.set(id, name ?? `#${labels.size + 1}`);
    }
    return id => id == null ? undefined : labels.get(id.toString());
};

const classes = ['Death Knight', 'Demon Hunter', 'Druid', 'Evoker', 'Hunter', 'Mage', 'Monk', 'Paladin', 'Priest', 'Rogue', 'Shaman', 'Warlock', 'Warrior'];
const professions = ['Alchemy', 'Archaeology', 'Blacksmithing', 'Cooking', 'Enchanting', 'Engineering', 'First Aid', 'Fishing',
    'Herbalism', 'Inscription', 'Jewelcrafting', 'Leatherworking', 'Mining', 'Skinning', 'Tailoring'];
const token = (value?: string) => value?.trim().toLowerCase().replace(/[ _-]/g, '');
const canonical = (value: string | undefined, choices: readonly string[]) => choices.find(choice => token(choice) === token(value));
const isCount = (value?: number | null): value is number => typeof value === 'number' && Number.isSafeInteger(value) && value >= 0;
const isCopper = (value?: number | null): value is number => typeof value === 'number' && Number.isSafeInteger(value);
const isoDate = (value?: Date | null) => value instanceof Date && Number.isFinite(value.getTime()) ? value.toISOString().split('T')[0] : undefined;
const weekDate = (value: string) => /^\d{4}-\d{2}-\d{2}$/.test(value) && isoDate(new Date(`${value}T00:00:00Z`)) === value;

const professionField = (name: string, skill: number, maxSkill?: number): CardProfession | undefined => {
    const profession = canonical(name.replace(/^legacy:/i, ''), professions);
    if (!profession || !isCount(skill)) return undefined;
    return isCount(maxSkill) && maxSkill > 0 ? { profession, skill, maxSkill } : { profession, skill };
};

const professionFields = (character: CharacterDetail): CardProfession[] => {
    const observed = character.professionSkillLines?.lines.map(row => professionField(row.name, row.skill, row.maxSkill)) ?? [];
    const legacy = character.professions?.skills.map(row => professionField(row.professionKey, row.skill, row.maxSkill)) ?? [];
    return firstBy([...observed, ...legacy].filter(row => row !== undefined), row => row.profession).slice(0, 6);
};

const firstBy = <T, K>(rows: readonly T[], keyOf: (row: T) => K): T[] => {
    const unique = new Map<K, T>();
    for (const row of rows) {
        const key = keyOf(row);
        if (!unique.has(key)) unique.set(key, row);
    }
    return [...unique.values()];
};

const medalFields = (id: FeatId, tier: FeatTier): CardMedal | undefined => {
    const feat = Number.isInteger(id) ? FeatId[id] as CardMedal['feat'] | undefined : undefined;
    const medal = Number.isInteger(tier.medal) ? FeatMedal[tier.medal] as CardMedal['medal'] | undefined : undefined;
    return feat && medal && isoDate(tier.earnedAt) ? { feat, medal } : undefined;
};

const earnedMedal = (id: FeatId, tier: FeatTier, characterId?: Id) => {
    if (characterId && tier.characterId?.toString() !== characterId.toString()) return [];
    const fields = medalFields(id, tier);
    return fields && tier.earnedAt ? [{ fields, rank: tier.medal, at: tier.earnedAt.getTime() }] : [];
};

const rankedFeats = (feats: readonly AtlasFeat[], characterId?: Id): CardMedal[] => {
    const earned = feats.flatMap(feat => feat.tiers.flatMap(tier => earnedMedal(feat.id, tier, characterId)));
    earned.sort((left, right) => right.rank - left.rank || right.at - left.at);
    return firstBy(earned, row => row.fields.feat).slice(0, 3).map(row => row.fields);
};

const playedSecondsFor = (character: CharacterDetail, played?: CharacterPlayedTime) => {
    const belongsToCharacter = played?.id.toString() === character.id.toString() && played.workspaceId.toString() === character.workspaceId.toString();
    if (!belongsToCharacter) return undefined;
    return [...played.snapshots].reverse().find(snapshot => isCount(snapshot.totalPlayedSeconds))?.totalPlayedSeconds;
};

const topFeatsFor = (character: CharacterDetail, feats: readonly AtlasFeat[]): CharacterFields['topFeats'] => {
    const ownFeats = rankedFeats(feats, character.id);
    if (ownFeats.length) return { scope: 'character', entries: ownFeats };
    const workspaceFeats = rankedFeats(feats);
    return workspaceFeats.length ? { scope: 'workspace', entries: workspaceFeats } : undefined;
};

const count = (value?: number | null) => isCount(value) ? value : undefined;
const goldAmount = (includeGold: boolean, value?: number | null) => includeGold && isCopper(value) ? value : undefined;

const characterFields = ({ character, played, feats = [] }: Extract<ShareCardSource, { kind: 'character' }>,
    label: CharacterLabel, includeGold: boolean): CharacterFields => {
    const skills = professionFields(character);
    return {
        kind: 'character',
        demo: character.isDemo === true,
        character: label(character.id),
        characterClass: canonical(character.class, classes),
        level: count(character.level),
        professions: skills.length ? skills : undefined,
        playedSeconds: count(playedSecondsFor(character, played)),
        topFeats: topFeatsFor(character, feats),
        copper: goldAmount(includeGold, character.currency?.copper),
    };
};

const weekFields = (source: Extract<ShareCardSource, { kind: 'week' }>, label: CharacterLabel, includeGold: boolean): WeekFields => {
    const { start, end, comparison, netCopper } = source;
    const fields: WeekFields = { kind: 'week', demo: source.isDemo === true };
    if (weekDate(start)) fields.start = start;
    if (weekDate(end)) fields.end = end;
    if (comparison?.available) {
        fields.recordedActivities = comparison.activities.length;
        fields.plannedBlocks = comparison.blocks.length;
        fields.matchedBlocks = comparison.blocks.filter(row => row.outcome === WeekBlockOutcome.hit).length;
        const labels = [...new Set(comparison.activities.map(row => label(row.characterId)).filter(value => value !== undefined))].slice(0, 6);
        if (labels.length) fields.characters = labels;
    }
    if (includeGold && isCopper(netCopper)) fields.copper = netCopper;
    return fields;
};

const bestAmount = (best: Exclude<CardBest, { type: 'level' }>) => {
    switch (best.type) {
        case 'farm': return best.row.copperPerHour;
        case 'sale': return best.row.copper;
        case 'week': return best.row.netCopper;
    }
};

const bestFields = ({ best, isDemo }: Extract<ShareCardSource, { kind: 'best' }>, label: CharacterLabel, includeGold: boolean): BestFields => {
    const fields: BestFields = { kind: 'best', demo: isDemo === true, record: best.type, date: isoDate(best.row.at) };
    if (best.type !== 'level') {
        fields.copper = goldAmount(includeGold, bestAmount(best));
        return fields;
    }
    fields.character = label(best.row.characterId);
    fields.level = count(best.row.level);
    fields.playedSeconds = count(best.row.playedSeconds);
    return fields;
};

const goldFeat = (feat: FeatId) => feat === FeatId.sale || feat === FeatId.weekGold;
const goldThreshold = (target: number) => Number.isFinite(target) && target >= 0 ? target : undefined;

const featFields = ({ feat, tier, isDemo }: Extract<ShareCardSource, { kind: 'feat' }>, label: CharacterLabel, includeGold: boolean): FeatFields => {
    const fields: FeatFields = { kind: 'feat', demo: isDemo === true };
    const medal = medalFields(feat.id, tier);
    if (!medal) return fields;
    fields.feat = medal.feat;
    fields.medal = medal.medal;
    fields.earnedDate = isoDate(tier.earnedAt);
    fields.character = label(tier.characterId);
    if (includeGold && goldFeat(feat.id)) fields.goldThreshold = goldThreshold(tier.target);
    return fields;
};

const wrappedFields = ({ slide, characterId, counts }: Extract<ShareCardSource, { kind: 'wrapped' }>, label: CharacterLabel): WrappedFields => {
    const fields: WrappedFields = { kind: 'wrapped', demo: false, character: label(characterId) };
    switch (slide) {
        case 'levels': return { ...fields, slide, levels: count(counts.levels), highestLevel: count(counts.highestLevel) };
        case 'exploration': return { ...fields, slide, zones: count(counts.zones) };
        case 'encounters': return { ...fields, slide, bosses: count(counts.bosses), deaths: count(counts.deaths) };
        case 'farming': return { ...fields, slide, farms: count(counts.farms) };
        case 'ledger': return { ...fields, slide, ledgerEntries: count(counts.ledgerEntries) };
        case 'milestones': return { ...fields, slide, goals: count(counts.goals), feats: count(counts.feats) };
        default: return fields;
    }
};

// Only called on freshly constructed allowlisted records, never on source data.
const withoutMissing = <T extends ShareCardFields>(fields: T): T => {
    for (const key in fields) if (fields[key] === undefined) delete fields[key];
    return fields;
};

/** Only this allowlisted output may reach the share preview, SVG, PNG, or clipboard. */
export const buildCardFields = (workspaceId: Id, roster: readonly ShareCardRosterEntry[], source: ShareCardSource,
    { includeNames = false, includeGold = false }: CardOptions = {}): ShareCardFields => {
    const label = characterLabels(workspaceId, roster, includeNames);
    switch (source.kind) {
        case 'character': return withoutMissing(characterFields(source, label, includeGold));
        case 'week': return weekFields(source, label, includeGold);
        case 'best': return withoutMissing(bestFields(source, label, includeGold));
        case 'feat': return withoutMissing(featFields(source, label, includeGold));
        case 'wrapped': return withoutMissing(wrappedFields(source, label));
    }
};
