// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Range } from './Range';
import type { Scenario } from './Scenario';
import type { SandboxBaseline, SandboxGoldGoal, SandboxLevel } from './SandboxBaseline';

export const day = 86_400_000;
const week = 7 * day;
const maxDuration = 3650 * day;

const range = (low?: number, high?: number): Range | undefined =>
    low != null && high != null && Number.isFinite(low) && Number.isFinite(high) && low <= high ? { low, high } : undefined;

const dates = (from?: Date, to?: Date) => range(from == null ? undefined : +new Date(from), to == null ? undefined : +new Date(to));

const reschedule = (asOf: number, estimate: Range | undefined, factor: number | undefined): Range | undefined => {
    if (!estimate || !factor) return undefined;
    const low = Math.max(0, estimate.low - asOf) / factor;
    const high = Math.max(0, estimate.high - asOf) / factor;
    return high <= maxDuration ? { low: asOf + low, high: asOf + high } : undefined;
};

// Scenarios that name no allocations keep the original ledger pace rather than inventing an observed mix.
const modeledRate = (activities: SandboxBaseline['activities'], mix: readonly number[], hours?: number): Range | undefined => {
    if (!hours || !validMix(mix)) return undefined;
    let low = 0;
    let high = 0;
    for (const [activity, percent] of mix.entries()) {
        if (percent === 0) continue;
        const evidence = activities.find(row => row.activity === activity);
        const hourly = range(evidence?.lowCopperPerHour, evidence?.highCopperPerHour);
        if (!hourly) return undefined;
        low += hourly.low * percent;
        high += hourly.high * percent;
    }
    return range(low * hours / 700, high * hours / 700);
};

export const validMix = (mix: readonly number[]) => mix.length === 4 && mix.every(value => Number.isInteger(value) && value >= 0) &&
    mix.reduce((total, value) => total + value, 0) === 100;

const atRate = (asOf: number, remaining?: Range, rate?: Range) => {
    if (!remaining || !rate) return undefined;
    if (rate.low <= 0) return undefined;
    const high = remaining.high / rate.low * day;
    return high <= maxDuration ? range(asOf + remaining.low / rate.high * day, asOf + high) : undefined;
};

const remainingAfter = (copper: number | undefined, sale: Range | null, expense: number) => copper == null || !sale ? undefined
    : range(Math.max(0, copper + expense - sale.high), Math.max(0, copper + expense - sale.low));

/** The original valuation supplies only ranged, priced contributors. Missing selected items are not a zero-value sale. */
export const saleRange = (ids: readonly number[], contributors: readonly { itemId: number; lowCopper: number; highCopper: number }[]): Range | null => {
    const byId = new Map(contributors.map(row => [row.itemId, row]));
    let low = 0;
    let high = 0;
    for (const id of new Set(ids)) {
        const contributor = byId.get(id);
        if (!contributor) return null;
        low += contributor.lowCopper;
        high += contributor.highCopper;
    }
    return { low, high };
};

const atPlayedPace = (asOf: number, level: SandboxLevel, hours?: number) => {
    const played = range(level.lowPlayedSeconds, level.highPlayedSeconds);
    if (!played || !hours) return undefined;
    const calendarPerSecond = week / (hours * 3600);
    const high = played.high * calendarPerSecond;
    return high <= maxDuration ? range(asOf + played.low * calendarPerSecond, asOf + high) : undefined;
};

const ledgerRate = (goal: SandboxGoldGoal, factor?: number) => {
    const historical = range(goal.lowCopperPerDay, goal.highCopperPerDay);
    return historical && factor ? range(historical.low * factor, historical.high * factor) : undefined;
};

const goldProjection = (baseline: SandboxBaseline, scenario: Scenario, sale: Range | null, factor?: number) => {
    const expense = Math.round((scenario.purchaseGold ?? 0) * 10_000);
    const changed = factor !== 1 || scenario.mix != null || expense > 0 || !sale || sale.high > 0;
    const mix = scenario.mix;
    const mixRate = mix && modeledRate(baseline.activities, mix, scenario.hours ?? baseline.observedHoursPerWeek);
    const asOf = +new Date(baseline.asOf);
    const rows = baseline.goldGoals.map(goal => {
        const remaining = remainingAfter(goal.remainingCopper, sale, expense);
        const finish = changed ? atRate(asOf, remaining, mix ? mixRate : ledgerRate(goal, factor)) : dates(goal.projectedFrom, goal.projectedTo);
        return { remaining, finish };
    });
    return { changed, rows };
};

/** What-if math runs only on retained evidence supplied by the baseline query. */
export const simulate = (baseline: SandboxBaseline, scenario: Scenario = {}, sale: Range | null = { low: 0, high: 0 }) => {
    const asOf = +new Date(baseline.asOf);
    const observed = baseline.observedHoursPerWeek;
    const hours = scenario.hours ?? observed;
    const factor = hours === observed ? 1 : observed && hours ? hours / observed : undefined;
    const gold = goldProjection(baseline, scenario, sale, factor);
    const goldFinishes = new Map(baseline.goldGoals.map((goal, index) => [goal.id.toString(), gold.rows[index].finish]));
    const calendar = (from?: Date, to?: Date) => {
        const estimate = dates(from, to);
        return factor === 1 ? estimate : reschedule(asOf, estimate, factor);
    };
    return {
        gold: gold.rows,
        level: baseline.levels.map(level => atPlayedPace(asOf, level, hours)),
        profession: baseline.professions.map(row => calendar(row.projectedFrom, row.projectedTo)),
        tree: baseline.treeGoals.map(row => {
            if (!row.goldGoalId) return calendar(row.projectedFrom, row.projectedTo);
            return gold.changed ? goldFinishes.get(row.goldGoalId.toString()) : dates(row.projectedFrom, row.projectedTo);
        }),
    };
};
