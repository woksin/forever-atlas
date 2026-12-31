// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { readRaidJobs, utf8Bytes } from './raidJobInput.ts';
import type { RaidJobPlan } from './RaidJobPlan.ts';
import type { RaidJobResult } from './RaidJobResult.ts';

const chatLineBytes = 255;

/** A residual path transfers one job at each step, changing only the first and last players' loads. */
const findTransfer = (start: number, loads: readonly number[], jobs: ReturnType<typeof readRaidJobs>['jobs'], assigned: readonly Set<number>[]) => {
    const seenPlayers = new Set([start]);
    const seenJobs = new Set<number>();
    const queue = [{ player: start, path: [] as { job: number; from: number; to: number }[] }];

    for (const { player, path } of queue) {
        for (const [job, { candidates }] of jobs.entries()) {
            if (!assigned[job].has(player) || seenJobs.has(job)) continue;
            seenJobs.add(job);
            for (const to of candidates) {
                if (assigned[job].has(to) || seenPlayers.has(to)) continue;
                const next = [...path, { job, from: player, to }];
                if (loads[start] - loads[to] >= 2) return next;
                seenPlayers.add(to);
                queue.push({ player: to, path: next });
            }
        }
    }
    return undefined;
};

const nextTransfer = (loads: readonly number[], jobs: ReturnType<typeof readRaidJobs>['jobs'], assigned: readonly Set<number>[]) => {
    const least = Math.min(...loads);
    for (const [start, load] of loads.entries()) {
        if (load < least + 2) continue;
        const transfer = findTransfer(start, loads, jobs, assigned);
        if (transfer) return transfer;
    }
    return undefined;
};

const spreadJobs = (jobs: ReturnType<typeof readRaidJobs>['jobs'], playerCount: number) => {
    const assigned = jobs.map(({ candidates, need }) => new Set(candidates.slice(0, need)));
    const loads = Array<number>(playerCount).fill(0);
    for (const players of assigned) for (const player of players) loads[player]++;

    // Each improving transfer lowers the sum of squared loads. Without one the flow is optimal:
    // any better assignment would decompose into residual paths, at least one with cheaper endpoints.
    for (;;) {
        const transfer = nextTransfer(loads, jobs, assigned);
        if (!transfer) return assigned;
        for (const { job, from, to } of transfer) {
            assigned[job].delete(from);
            assigned[job].add(to);
            loads[from]--;
            loads[to]++;
        }
    }
};

/** Fills every possible place first, then spreads the load, using input order for choices. */
export const planRaidJobs = (draft: string): RaidJobResult => {
    const { jobs, playerNames, issues } = readRaidJobs(draft);
    if (issues.length) return { state: 'invalid', issues };
    if (!jobs.length) return { state: 'empty' };

    const assigned = spreadJobs(jobs, playerNames.length);
    const players = playerNames.map((name, player) => ({ name, jobs: jobs.flatMap((job, index) => assigned[index].has(player) ? [job.name] : []) }));
    const byJob = jobs.map(({ name, need, candidates }, index) => ({
        name,
        players: candidates.filter(player => assigned[index].has(player)).map(player => playerNames[player]),
        missing: need - assigned[index].size,
    }));
    return { state: 'ready', plan: {
        jobs: byJob,
        players,
        missing: byJob.reduce((sum, job) => sum + job.missing, 0),
        mostJobs: Math.max(0, ...players.map(player => player.jobs.length)),
    } };
};

/** Uses whole names and a short, localized shortage label. Each continuation repeats the job name. */
export const raidJobsMessage = (plan: RaidJobPlan, missingLabel: (missing: number) => string): string => {
    const lines: string[] = [];
    for (const { name, players, missing } of plan.jobs) {
        const prefix = `${name}: `;
        const parts = missing ? [...players, missingLabel(missing)] : players;
        let line = prefix;
        for (const part of parts) {
            const next = line === prefix ? line + part : `${line}, ${part}`;
            if (utf8Bytes(next) > chatLineBytes) {
                lines.push(line);
                line = prefix + part;
            } else {
                line = next;
            }
        }
        lines.push(line);
    }
    return lines.join('\n');
};
