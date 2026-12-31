// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { normalizeEntry } from '../repeatableShuffle.ts';
import { maxNameCharacters, utf8Bytes } from '../RaidJobs/raidJobInput.ts';
import type { FairBenchInputIssue } from './FairBenchInputIssue.ts';

export const maxPlaces = 40;
export const maxPlayers = 80;
export const maxCount = 999;
export const maxNameBytes = 100;

const roleWords = new Map<string, 'tank' | 'healer' | 'damage'>([
    ['tank', 'tank'], ['healer', 'healer'], ['heal', 'healer'], ['helbreder', 'healer'],
    ['damage', 'damage'], ['dps', 'damage'], ['skade', 'damage'],
]);

const wholeNumber = (value: string, min: number, max: number): number | undefined => {
    if (!/^\d+$/.test(value.trim())) return undefined;
    const number = Number(value);
    return number >= min && number <= max ? number : undefined;
};

const readPlayer = (line: string) => {
    const [heading, details, extra] = line.split(':');
    const name = heading.trim();
    if (!name || name.includes(',') || details === '' || extra !== undefined) return 'unreadable' as const;
    if ([...name].length > maxNameCharacters || utf8Bytes(name) > maxNameBytes) return 'nameLength' as const;

    const [first, second, extraDetail] = details?.split(',').map(value => value.trim()) ?? [];
    if (extraDetail !== undefined) return 'unreadable' as const;
    const countOnly = second === undefined && first !== undefined && /^[+\d.-]/.test(first);
    const count = wholeNumber((countOnly ? first : second) ?? '0', 0, maxCount);
    if (count === undefined) return 'count' as const;

    const roles = new Set<'tank' | 'healer' | 'damage'>();
    for (const word of (countOnly || !first ? 'damage' : first).split('/')) {
        const role = roleWords.get(normalizeEntry(word));
        if (!role) return 'role' as const;
        roles.add(role);
    }
    return { name, key: normalizeEntry(name), roles: [...roles], roleText: countOnly || !first ? '' : first, timesSatOut: count };
};

/** Reads the list without dropping any invalid line silently. */
export const readFairBench = (draft: string, placesText = '25', tankText = '0', healerText = '0') => {
    const issues: FairBenchInputIssue[] = [];
    const places = wholeNumber(placesText, 1, maxPlaces);
    const tank = wholeNumber(tankText.trim() || '0', 0, Number.MAX_SAFE_INTEGER);
    const healer = wholeNumber(healerText.trim() || '0', 0, Number.MAX_SAFE_INTEGER);
    if (places === undefined) issues.push({ kind: 'places', lines: [] });
    if (tank === undefined) issues.push({ kind: 'tankNeed', lines: [] });
    if (healer === undefined) issues.push({ kind: 'healerNeed', lines: [] });
    if (places !== undefined && tank !== undefined && healer !== undefined && tank + healer > places) {
        issues.push({ kind: 'needTotal', lines: [] });
    }

    const players: Extract<ReturnType<typeof readPlayer>, object>[] = [];
    const firstLines = new Map<string, number>();
    let playerCount = 0;
    for (const [index, rawLine] of draft.split(/\r\n?|\n/).entries()) {
        const line = rawLine.trim();
        if (!line) continue;
        const lineNumber = index + 1;
        if (++playerCount > maxPlayers) {
            issues.push({ kind: 'playerLimit', lines: [lineNumber] });
            break;
        }
        const player = readPlayer(line);
        if (typeof player === 'string') {
            issues.push({ kind: player, lines: [lineNumber] });
            continue;
        }
        const first = firstLines.get(player.key);
        if (first !== undefined) {
            issues.push({ kind: 'duplicate', lines: [first, lineNumber] });
            continue;
        }
        firstLines.set(player.key, lineNumber);
        players.push(player);
    }
    return { players, places: places ?? 0, needs: { tank: tank ?? 0, healer: healer ?? 0 }, issues };
};
