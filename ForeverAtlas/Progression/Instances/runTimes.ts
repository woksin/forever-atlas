// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** A run or split time as a clock: `4:05`, or `1:02:30` from an hour and up. */
export const runClock = (seconds: number): string => {
    const total = Math.round(seconds);
    const pad = (part: number) => String(part).padStart(2, '0');
    const hours = Math.floor(total / 3600);
    const minutes = Math.floor((total % 3600) / 60);
    return hours > 0 ? `${hours}:${pad(minutes)}:${pad(total % 60)}` : `${minutes}:${pad(total % 60)}`;
};

export type EncounterMark = { encounterId: number; name: string; phase: string; at: Date | string };
export type BossFight = { encounterId: number; name: string; startedAt?: Date; endedAt?: Date };

/** Pairs start and end marks per boss in time order. A mark without its counterpart stays a fight with one time missing. */
export const bossFights = (marks: readonly EncounterMark[]): BossFight[] => {
    const fights: BossFight[] = [];
    const running = new Map<number, BossFight>();
    const ordered = marks.map(mark => ({ ...mark, at: new Date(mark.at) })).sort((left, right) => left.at.getTime() - right.at.getTime());
    for (const { encounterId, name, phase, at } of ordered) {
        const started = running.get(encounterId);
        if (phase === 'end' && started) {
            started.endedAt = at;
            running.delete(encounterId);
            continue;
        }
        if (phase !== 'start' && phase !== 'end') continue;
        const fight: BossFight = { encounterId, name, ...(phase === 'start' ? { startedAt: at } : { endedAt: at }) };
        fights.push(fight);
        if (phase === 'start') running.set(encounterId, fight);
    }
    return fights;
};
