// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { JourneyMomentKind } from '../Characters/Journey/JourneyMomentKind';
import { FarmSessionView } from '../Farming/Sessions/Journal/Journal';
import { CharacterPlayedTimeRow } from '../Progression/Leveling/PlayedTime/PlayedTime';
import { CharacterMoment } from './CharacterMoment';
import { RecapEvidence } from './RecapEvidence';
import { RecapSample } from './RecapSample';
import { isoWeekEnd, isoWeekStart, recapDayOf, recapPreviousRange, RecapPeriod } from './recapPeriod';

type DayOf = ReturnType<typeof recapDayOf>;

type DateRange = Pick<RecapPeriod, 'start' | 'end'>;

type DatedValue = { day: string; amount: number };
type DatedPlayed = DatedValue & { at: number };

const isIn = (range: DateRange | undefined, day: string) => range != null && day >= range.start && day <= range.end;

const summarize = (values: number[]): RecapSample | undefined => {
    const amount = values.reduce((total, value) => total + value, 0);
    return values.length && Number.isSafeInteger(amount) ? { amount, count: values.length } : undefined;
};

const append = <T,>(groups: Map<string, T[]>, key: string, entry: T) => {
    const group = groups.get(key);
    if (group) group.push(entry);
    else groups.set(key, [entry]);
};

const completedWeeks = <T extends { day: string }>(rows: T[], before: string) => {
    const weeks = new Map<string, T[]>();
    for (const row of rows) {
        if (row.day < before) append(weeks, isoWeekStart(row.day), row);
    }
    return weeks;
};

const bestWeek = (weeks: Map<string, number[]>): RecapEvidence['best'] => {
    let best: RecapEvidence['best'];
    for (const [start, values] of weeks) {
        const sample = summarize(values);
        if (sample && (!best || sample.amount > best.sample.amount || (sample.amount === best.sample.amount && start > best.start))) {
            best = { start, end: isoWeekEnd(start), sample };
        }
    }
    return best;
};

const datedActivity = (rows: DatedValue[], period: DateRange, previous: DateRange | undefined, before: string): RecapEvidence => ({
    current: summarize(rows.filter(row => isIn(period, row.day)).map(row => row.amount)),
    previous: summarize(rows.filter(row => isIn(previous, row.day)).map(row => row.amount)),
    best: bestWeek(new Map([...completedWeeks(rows, before)].map(([start, bucket]) => [start, bucket.map(row => row.amount)]))),
});

const farmingTime = (sessions: FarmSessionView[], dayOf: DayOf): DatedValue[] => sessions.flatMap(session => {
    const day = dayOf(session.endedAt);
    const amount = session.activeSeconds;
    return !session.isSample && day && amount != null && Number.isSafeInteger(amount) && amount >= 0 ? [{ day, amount }] : [];
});

const gainedLevels = (played: CharacterPlayedTimeRow[], moments: CharacterMoment[], dayOf: DayOf): DatedValue[] => {
    const datedLevels = played.flatMap(character => character.timeline.map(entry => ({ id: character.id.toString(), level: entry.level, at: entry.reachedAt })));
    const journeyLevels = moments.filter(({ moment }) => moment.kind === JourneyMomentKind.levelReached)
        .sort((left, right) => +new Date(left.moment.occurredAt) - +new Date(right.moment.occurredAt))
        .map(({ characterId, moment }) => ({ id: characterId, level: moment.number, at: moment.occurredAt }));
    const seen = new Set<string>();
    // Prefer the addon's explicit level-up timestamp. Journey fills gaps, but neither source implies skipped levels.
    return [...datedLevels, ...journeyLevels].flatMap(({ id, level, at }) => {
        const day = dayOf(at);
        if (!day || level == null || level <= 1 || !Number.isSafeInteger(level)) return [];
        const key = `${id}/${level}`;
        if (seen.has(key)) return [];
        seen.add(key);
        return [{ day, amount: 1 }];
    });
};

const questTurnIns = (moments: CharacterMoment[], dayOf: DayOf): DatedValue[] => moments.flatMap(({ moment }) => {
    const day = dayOf(moment.occurredAt);
    return day && moment.kind === JourneyMomentKind.questTurnedIn ? [{ day, amount: 1 }] : [];
});

const observedSeconds = (rows: DatedPlayed[]): number | undefined => {
    if (rows.length < 2) return undefined;
    const first = rows[0];
    const last = rows[rows.length - 1];
    if (first.at === last.at) return undefined;
    for (let index = 1; index < rows.length; index++) {
        const row = rows[index];
        const previous = rows[index - 1];
        if (row.amount < previous.amount || (row.at === previous.at && row.amount !== previous.amount)) return undefined;
    }
    return last.amount - first.amount;
};

const measuredTime = (played: CharacterPlayedTimeRow[], dayOf: DayOf, period: DateRange, previous: DateRange | undefined, before: string): RecapEvidence => {
    const current: number[] = [];
    const earlier: number[] = [];
    const weeks = new Map<string, number[]>();
    for (const character of played) {
        const rows = character.playedObservations.flatMap(observation => {
            const day = dayOf(observation.at);
            const amount = observation.totalPlayedSeconds;
            return day && Number.isSafeInteger(amount) && amount >= 0 ? [{ day, amount, at: +new Date(observation.at) }] : [];
        }).sort((left, right) => left.at - right.at);
        const currentSeconds = observedSeconds(rows.filter(row => isIn(period, row.day)));
        if (currentSeconds != null) current.push(currentSeconds);
        const previousSeconds = observedSeconds(rows.filter(row => isIn(previous, row.day)));
        if (previousSeconds != null) earlier.push(previousSeconds);
        for (const [start, bucket] of completedWeeks(rows, before)) {
            const seconds = observedSeconds(bucket);
            if (seconds != null) append(weeks, start, seconds);
        }
    }
    return { current: summarize(current), previous: summarize(earlier), best: bestWeek(weeks) };
};

export const recapActivity = (period: RecapPeriod, now: Date, sessions: FarmSessionView[], characters: CharacterPlayedTimeRow[], moments: CharacterMoment[]) => {
    const dayOf = recapDayOf(period.timeZone, now);
    const before = isoWeekStart(dayOf(now)!);
    const previous = recapPreviousRange(period);
    const played = characters.filter(character => !character.isDemo);
    const journey = moments.filter(moment => !moment.isDemo);
    return {
        previous,
        farm: datedActivity(farmingTime(sessions, dayOf), period, previous, before),
        levels: datedActivity(gainedLevels(played, journey, dayOf), period, previous, before),
        played: measuredTime(played, dayOf, period, previous, before),
        quests: datedActivity(questTurnIns(journey, dayOf), period, previous, before),
    };
};
