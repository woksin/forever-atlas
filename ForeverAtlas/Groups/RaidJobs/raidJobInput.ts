// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RaidJobInputIssue } from './RaidJobInputIssue.ts';

export const maxJobs = 20;
export const maxPlayers = 40;
export const maxNeed = 40;
export const maxNameCharacters = 40;
const maxNameBytes = 100;
const encoder = new TextEncoder();
export const utf8Bytes = (value: string): number => encoder.encode(value).byteLength;

const nameKey = (name: string): string => name.toLowerCase();
const tooLong = (name: string): boolean => [...name].length > maxNameCharacters || utf8Bytes(name) > maxNameBytes;

const readJob = (line: string): { name: string; need: number; names: string[] } | RaidJobInputIssue['kind'] => {
    const [heading, namesText, extra] = line.split(':');
    if (namesText === undefined || extra !== undefined) return 'unreadable';
    const [job, count, extraCount] = heading.split(',');
    const name = job.trim();
    const names = namesText.trim() ? namesText.split(',').map(value => value.trim()) : [];
    if (!name || extraCount !== undefined || names.some(value => !value)) return 'unreadable';
    const need = count === undefined ? 1 : Number(count);
    if ((count !== undefined && !/^\d+$/.test(count.trim())) || need < 1 || need > maxNeed) return 'need';
    if (tooLong(name) || names.some(tooLong)) return 'nameLength';
    return { name, need, names };
};

/** Keeps the first spelling of each player and indexes the jobs by that shared list. */
export const readRaidJobs = (draft: string) => {
    const players = new Map<string, number>();
    const playerNames: string[] = [];
    const firstJobLines = new Map<string, number>();
    const jobs: { name: string; need: number; candidates: number[] }[] = [];
    const issues: RaidJobInputIssue[] = [];
    let jobCount = 0;

    for (const [index, rawLine] of draft.split(/\r\n?|\n/).entries()) {
        const line = rawLine.trim();
        if (!line) continue;
        const lineNumber = index + 1;
        if (++jobCount > maxJobs) {
            issues.push({ kind: 'jobLimit', lines: [lineNumber] });
            break;
        }

        const entry = readJob(line);
        if (typeof entry === 'string') {
            issues.push({ kind: entry, lines: [lineNumber] });
            continue;
        }
        const key = nameKey(entry.name);
        const firstLine = firstJobLines.get(key);
        if (firstLine !== undefined) {
            issues.push({ kind: 'duplicate', lines: [firstLine, lineNumber] });
            continue;
        }
        firstJobLines.set(key, lineNumber);

        const candidates = new Set<number>();
        for (const name of entry.names) {
            const key = nameKey(name);
            const player = players.get(key);
            if (player !== undefined) {
                candidates.add(player);
            } else if (playerNames.length < maxPlayers) {
                players.set(key, playerNames.length);
                candidates.add(playerNames.length);
                playerNames.push(name);
            } else {
                issues.push({ kind: 'playerLimit', lines: [lineNumber] });
                break;
            }
        }
        jobs.push({ name: entry.name, need: entry.need, candidates: [...candidates] });
    }
    return { playerNames, jobs, issues };
};
