// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Twelve dungeons give 4096 plans, which a phone compares without a pause. */
export const maxDungeons = 12;
export const maxPlayers = 40;

export interface Want {
    player: string;
    /** What the player wants there, when they wrote it. */
    reason?: string;
}

export interface Dungeon {
    name: string;
    wants: readonly Want[];
}

export interface Wishes {
    players: readonly string[];
    dungeons: readonly Dungeon[];
    /** Lines without a name or without a dungeon. */
    unread: readonly string[];
    /** Dungeons and players beyond the limits, which are left out. */
    overLimit: readonly string[];
}

export interface TimedDungeon extends Dungeon {
    minutes: number;
}

export interface Plan {
    runs: readonly TimedDungeon[];
    minutes: number;
    helped: readonly string[];
    /** Players who wrote a wish that no run in the plan covers. */
    leftOut: readonly string[];
}

/** Hours as typed, such as 2.5 or 2,5, in whole minutes. */
export const parseHours = (text: string): number | undefined => {
    const trimmed = text.trim().replace(',', '.');
    if (!/^\d{1,2}(\.\d{1,2})?$/.test(trimmed)) return undefined;
    const hours = Number(trimmed);
    return hours >= 0.5 && hours <= 12 ? Math.round(hours * 60) : undefined;
};

/** The same text apart from case and spacing is the same name. */
export const nameKey = (name: string): string => name.trim().replace(/\s+/g, ' ').toLocaleLowerCase();

/** Splits on commas and semicolons, but not on those inside a reason. */
const splitWishes = (text: string): string[] => text.split(/[,;](?![^(]*\))/).map(part => part.trim()).filter(Boolean);

const readWish = (text: string): { dungeon: string; reason?: string } => {
    const match = /^([^(]+)\((.*?)\)?$/.exec(text);
    const reason = match?.[2].trim();
    return { dungeon: (match?.[1] ?? text).trim(), ...(reason ? { reason } : {}) };
};

/** Reads one player per line, as in `Ana: Deadmines (quest), Gnomeregan`. */
export const parseWishes = (text: string): Wishes => {
    const players = new Map<string, string>();
    const dungeons = new Map<string, { name: string; wants: Map<string, Want> }>();
    const unread: string[] = [];
    const overLimit = new Map<string, string>();

    for (const line of text.split('\n').map(value => value.trim()).filter(Boolean)) {
        const colon = line.indexOf(':');
        const player = line.slice(0, Math.max(colon, 0)).trim();
        const wishes = splitWishes(line.slice(colon + 1)).map(readWish).filter(wish => wish.dungeon);
        if (!player || wishes.length === 0) {
            unread.push(line);
            continue;
        }
        const playerKey = nameKey(player);
        if (!players.has(playerKey) && players.size === maxPlayers) {
            overLimit.set(playerKey, player);
            continue;
        }
        if (!players.has(playerKey)) players.set(playerKey, player);
        for (const { dungeon, reason } of wishes) {
            const key = nameKey(dungeon);
            const known = dungeons.get(key);
            if (!known && dungeons.size === maxDungeons) {
                overLimit.set(key, dungeon);
                continue;
            }
            const entry = known ?? { name: dungeon, wants: new Map<string, Want>() };
            dungeons.set(key, entry);
            const reasons = [entry.wants.get(playerKey)?.reason, reason].filter(Boolean);
            entry.wants.set(playerKey, { player: players.get(playerKey)!, ...(reasons.length > 0 ? { reason: [...new Set(reasons)].join(', ') } : {}) });
        }
    }

    return {
        players: [...players.values()],
        dungeons: [...dungeons.values()].map(({ name, wants }) => ({ name, wants: [...wants.values()] })),
        unread,
        overLimit: [...overLimit.values()],
    };
};

/** The run that helps most players who have nothing yet goes first, so the evening is worth it even if it ends early. */
const inOrder = (runs: readonly TimedDungeon[]): TimedDungeon[] => {
    const left = [...runs];
    const helped = new Set<string>();
    const ordered: TimedDungeon[] = [];
    while (left.length > 0) {
        const fresh = (run: TimedDungeon) => run.wants.filter(want => !helped.has(want.player)).length;
        const next = left.reduce((best, run) =>
            (fresh(run) - fresh(best) || run.wants.length - best.wants.length || best.minutes - run.minutes) > 0 ? run : best);
        left.splice(left.indexOf(next), 1);
        next.wants.forEach(want => helped.add(want.player));
        ordered.push(next);
    }
    return ordered;
};

const planOf = (runs: readonly TimedDungeon[], players: readonly string[]): Plan => {
    const helped = new Set(runs.flatMap(run => run.wants.map(want => want.player)));
    return {
        runs: inOrder(runs),
        minutes: runs.reduce((sum, run) => sum + run.minutes, 0),
        helped: players.filter(player => helped.has(player)),
        leftOut: players.filter(player => !helped.has(player)),
    };
};

/** Every combination of runs with at least one run, with what a comparison needs. */
const combinations = (dungeons: readonly TimedDungeon[]) => Array.from({ length: 2 ** dungeons.length - 1 }, (_, index) => {
    const runs = dungeons.filter((_dungeon, position) => (index + 1) & (1 << position));
    return {
        runs,
        minutes: runs.reduce((sum, run) => sum + run.minutes, 0),
        helped: new Set(runs.flatMap(run => run.wants.map(want => want.player))).size,
        wishes: runs.reduce((sum, run) => sum + run.wants.length, 0),
    };
});

/** The plan that helps most players within the time, then grants most wishes, then is shortest. */
export const bestPlan = (dungeons: readonly TimedDungeon[], players: readonly string[], available: number): Plan | undefined => {
    const fitting = combinations(dungeons).filter(plan => plan.minutes <= available);
    if (fitting.length === 0) return undefined;
    const best = fitting.reduce((kept, plan) =>
        (plan.helped - kept.helped || plan.wishes - kept.wishes || kept.minutes - plan.minutes) > 0 ? plan : kept);
    return planOf(best.runs, players);
};

/** The shortest plan that has something for everyone, whatever the time. */
export const planForEveryone = (dungeons: readonly TimedDungeon[], players: readonly string[]): Plan | undefined => {
    const covering = combinations(dungeons).filter(plan => plan.helped === players.length);
    if (covering.length === 0) return undefined;
    return planOf(covering.reduce((kept, plan) => plan.minutes < kept.minutes ? plan : kept).runs, players);
};
