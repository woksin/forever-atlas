// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { repeatableShuffle } from '../repeatableShuffle.ts';
import { utf8Bytes } from '../RaidJobs/raidJobInput.ts';
import { maxCount, readFairBench } from './fairBenchInput.ts';
import type { FairBenchPlan } from './FairBenchPlan.ts';
import type { FairBenchResult } from './FairBenchResult.ts';

const chatLineBytes = 255;

const drawOrder = (players: ReturnType<typeof readFairBench>['players']) => {
    const byKey = new Map(players.map(player => [player.key, player]));
    const keys = [...byKey.keys()].sort();
    const draw = repeatableShuffle(JSON.stringify(keys), keys);
    return draw.map(key => byKey.get(key)!).sort((left, right) => left.timesSatOut - right.timesSatOut);
};

/** With just two required roles, match specialists first, then share the flexible players between the gaps. */
const matchRoles = (players: ReturnType<typeof readFairBench>['players'], needs: ReturnType<typeof readFairBench>['needs']) => {
    const tanks = players.filter(({ roles }) => roles.includes('tank') && !roles.includes('healer')).slice(0, needs.tank);
    const healers = players.filter(({ roles }) => roles.includes('healer') && !roles.includes('tank')).slice(0, needs.healer);
    const flexible = players.filter(({ roles }) => roles.includes('tank') && roles.includes('healer'));
    tanks.push(...flexible.splice(0, needs.tank - tanks.length));
    healers.push(...flexible.slice(0, needs.healer - healers.length));
    return { tanks, healers, size: tanks.length + healers.length };
};

/** Bench the earliest players in the draw that leave a maximum matching of the needed roles. */
export const planFairBench = (draft: string, placesText?: string, tankText?: string, healerText?: string): FairBenchResult => {
    const { players, places, needs, issues } = readFairBench(draft, placesText, tankText, healerText);
    if (issues.length) return { state: 'invalid', issues };
    if (!players.length) return { state: 'empty' };

    const order = drawOrder(players);
    const benchSize = Math.max(0, players.length - places);
    const target = matchRoles(order, needs).size;
    const benched = new Set<typeof players[number]>();
    let kept = order;
    // A matching uses at most `places` players, so there are always enough removable players to fill the bench.
    for (const player of order) {
        if (benched.size === benchSize) break;
        const remaining = kept.filter(candidate => candidate !== player);
        if (matchRoles(remaining, needs).size < target) continue;
        benched.add(player);
        kept = remaining;
    }

    const { tanks, healers } = matchRoles(kept, needs);
    // A skipped player was needed in every maximum matching, so the final matching gives them a role.
    const keptForRole = order.slice(0, benchSize).filter(player => !benched.has(player)).map(player => ({
        name: player.name,
        role: tanks.includes(player) ? 'tank' as const : 'healer' as const,
    }));
    const missing = [
        { role: 'tank' as const, count: needs.tank - tanks.length },
        { role: 'healer' as const, count: needs.healer - healers.length },
    ].filter(({ count }) => count > 0);
    return { state: 'ready', plan: {
        bench: [...benched].map(({ name, timesSatOut }) => ({ name, timesSatOut: timesSatOut + 1 })),
        keptForRole,
        missing,
        nextList: players.map(player => {
            const { name, roleText, timesSatOut } = player;
            // The roles go back as they were typed, in the reader's own language.
            return `${name}: ${roleText && `${roleText}, `}${Math.min(maxCount, timesSatOut + Number(benched.has(player)))}`;
        }).join('\n'),
    } };
};

/** Packs whole names on each chat line, repeating the heading when a new line is needed. */
export const fairBenchMessage = ({ bench }: FairBenchPlan, benchLabel: string, noBench: string): string => {
    if (!bench.length) return noBench;
    const prefix = `${benchLabel}: `;
    const lines: string[] = [];
    let line = prefix;
    for (const { name } of bench) {
        const next = line === prefix ? line + name : `${line}, ${name}`;
        if (utf8Bytes(next) > chatLineBytes) {
            lines.push(line);
            line = prefix + name;
        } else {
            line = next;
        }
    }
    return [...lines, line].join('\n');
};
