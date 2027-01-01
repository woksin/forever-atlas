// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { maxNameCharacters, utf8Bytes } from '../RaidJobs/raidJobInput.ts';
import { maxNameBytes } from '../FairBench/fairBenchInput.ts';
import { normalizeEntry } from '../repeatableShuffle.ts';
import type { SettleUpInputIssue } from './SettleUpInputIssue.ts';

export const minPlayers = 2;
export const maxPlayers = 40;
export const draftLines = (draft: string) => draft.split(/\r\n?|\n/);
export const nameTooLong = (name: string) => [...name].length > maxNameCharacters || utf8Bytes(name) > maxNameBytes;

export const readPlayers = (draft: string) => {
    const names: string[] = [];
    const byKey = new Map<string, number>();
    const firstLines = new Map<string, number>();
    const issues: SettleUpInputIssue[] = [];
    let count = 0;
    let lastLine = 0;
    for (const [index, line] of draftLines(draft).entries()) {
        const lineNumber = index + 1;
        for (const raw of line.split(',')) {
            const name = raw.trim();
            if (!name) continue;
            lastLine = lineNumber;
            if (++count > maxPlayers) {
                issues.push({ field: 'players', kind: 'playerLimit', lines: [lineNumber] });
                return { names, byKey, issues };
            }
            const key = normalizeEntry(name);
            const first = firstLines.get(key);
            if (nameTooLong(name)) issues.push({ field: 'players', kind: 'nameLength', lines: [lineNumber] });
            else if (name.includes(':')) issues.push({ field: 'players', kind: 'unreadable', lines: [lineNumber] });
            else if (first !== undefined) issues.push({ field: 'players', kind: 'duplicate', lines: first === lineNumber ? [first] : [first, lineNumber] });
            else {
                byKey.set(key, names.length);
                firstLines.set(key, lineNumber);
                names.push(name);
            }
        }
    }
    if (!issues.length && count > 0 && count < minPlayers) {
        issues.push({ field: 'players', kind: 'tooFewPlayers', lines: [lastLine] });
    }
    return { names, byKey, issues };
};
