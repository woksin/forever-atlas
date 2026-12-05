// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { TodayAdvice } from './Current';

/** The advice types are read off the generated advice proxy, so the screens follow the server shape. */
export type Advice = TodayAdvice;
export type Activity = TodayAdvice['activities'][number];
export type Plan = TodayAdvice['plan'];
export type Hidden = TodayAdvice['hidden'][number];
export type Gold = NonNullable<Activity['gold']>;

export const kindLabels: Record<string, string> = {
    'craft': 'Crafting',
    'sell': 'Selling',
    'cooldown': 'Cooldowns',
    'farm': 'Farming',
    'timer': 'Timers and lockouts',
    'reminder': 'Reminders',
    'collect-data': 'Collecting data',
    'refresh-market': 'Refreshing market data',
    'watch-alert': 'Watchlist alerts',
    'gear-upgrade': 'Gear upgrades',
    'instance-cap': 'Instance cap estimates',
    'alert-history': 'Alert history',
    'profession-training': 'Profession training',
    'market-deal': 'Market deals',
};

export const objectiveLabels: Record<string, string> = {
    'liquid-gold': 'Liquid gold',
    'balanced': 'Balanced',
    'progress': 'Progress',
    'custom': 'Custom weights',
};

export const eligibilityLabels: Record<string, { label: string; color: 'success' | 'warning' | 'default' }> = {
    'eligible': { label: 'Can do now', color: 'success' },
    'verify-first': { label: 'Verify first', color: 'warning' },
    'blocked': { label: 'Blocked', color: 'default' },
};

export const confidenceLabels: Record<string, string> = {
    'observed': 'Observed',
    'inferred': 'Inferred',
    'estimated': 'Estimated',
    'manual': 'Manual',
    'community': 'Community benchmark',
};

export const hiddenLabels: Record<string, string> = {
    'dismissed': 'Dismissed',
    'snoozed': 'Snoozed',
    'completed': 'Marked done',
    'avoided-kind': 'Excluded by your playstyle filter',
    'above-risk-limit': 'Above your risk limit',
    'over-budget-after-reserve': 'Costs more than your gold above the reserve',
};

export const placedLabels: Record<string, string> = {
    'pinned': 'Bookmarked',
    'deadline': 'Deadline in this session',
    'score': 'By score',
};

/** The risk classes of the advisor model, worded; the number itself is not a probability. */
export const riskLabel = (risk: number): string => risk <= 0.05 ? 'Low' : risk <= 0.2 ? 'Moderate' : 'Elevated';
