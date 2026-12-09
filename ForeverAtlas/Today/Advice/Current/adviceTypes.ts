// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { TodayAdvice } from './Current';

/** The advice types are read off the generated advice proxy, so the screens follow the server shape. */
export type Advice = TodayAdvice;
export type Activity = TodayAdvice['activities'][number];
export type Plan = TodayAdvice['plan'];
export type Hidden = TodayAdvice['hidden'][number];
export type Gold = NonNullable<Activity['gold']>;

/** The chip colour per eligibility token; the words live in the Today catalog. */
export const eligibilityColors: Record<string, 'success' | 'warning' | 'default'> = {
    'eligible': 'success',
    'verify-first': 'warning',
    'blocked': 'default',
};

/** The risk classes of the advisor model; the number itself is not a probability. Worded by the Today catalog. */
export const riskClass = (risk: number): 'low' | 'moderate' | 'elevated' => risk <= 0.05 ? 'low' : risk <= 0.2 ? 'moderate' : 'elevated';
