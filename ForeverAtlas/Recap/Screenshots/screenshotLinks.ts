// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CharacterPlayReceipt } from '../../Agenda/PlaySessions/Listing/Listing';
import type { JournalNoteBook } from '../../Characters/Journal/Listing/Listing';
import type { InstanceRecapCard } from '../../Progression/Instances/Recaps/Recaps';

interface NearbyRecord {
    key: string;
    kind: 'session' | 'run' | 'boss' | 'journal';
    name?: string;
    start: number;
    end: number;
}

export const screenshotSources = (sessions: CharacterPlayReceipt[], runs: InstanceRecapCard[], journals: JournalNoteBook[]): NearbyRecord[] => [
    ...sessions.filter(session => !session.isDemo).map(({ characterId, name, receipt }): NearbyRecord => ({
        key: `session/${characterId}/${receipt.receiptId}`, kind: 'session', name, start: +receipt.startedAt, end: +receipt.endedAt,
    })),
    ...runs.flatMap(({ characterId, run }): NearbyRecord[] => {
        const key = `run/${characterId}/${run.id}`;
        return [
            { key, kind: 'run', name: run.name, start: +run.enteredAt, end: +(run.exitedAt ?? run.enteredAt) },
            ...run.encounters.map(({ encounterId, name, phase, at }): NearbyRecord => ({
                key: `boss/${key}/${encounterId}/${phase}/${+at}`, kind: 'boss', name, start: +at, end: +at,
            })),
        ];
    }),
    ...journals.flatMap(({ notes }) => notes.map(({ id, createdAt, inGame }): NearbyRecord => {
        const at = +(inGame?.notedAt ?? createdAt);
        return { key: `journal/${id}`, kind: 'journal', start: at, end: at };
    })),
];

const duration = ({ start, end }: NearbyRecord): number => end - start;

// A more specific (shorter) record wins an equal gap, then the earlier record and finally its stable key.
const compareTies = (left: NearbyRecord, right: NearbyRecord): number =>
    duration(left) - duration(right) || left.start - right.start || Number(left.key > right.key) - Number(left.key < right.key);

/** Distance to an interval is zero inside it; a point is a zero-length interval. */
export const nearestScreenshotRecord = (modifiedAt: Date, records: readonly NearbyRecord[], windowMinutes: number) => {
    const at = +modifiedAt;
    const limit = windowMinutes * 60_000;
    let nearest: { record: NearbyRecord; gap: number } | undefined;
    for (const record of records) {
        const gap = Math.max(0, record.start - at, at - record.end);
        if (!(gap <= limit)) continue;
        const order = nearest ? gap - nearest.gap || compareTies(record, nearest.record) : -1;
        if (order < 0) nearest = { record, gap };
    }
    return nearest;
};
