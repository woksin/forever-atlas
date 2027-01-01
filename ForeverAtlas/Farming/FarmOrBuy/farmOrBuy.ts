// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { attemptsForChance } from '../DropAttempts/Tracking/hundredHunters.ts';
import type { FarmOrBuyPlan } from './FarmOrBuyPlan.ts';
import { FarmOrBuyVerdict } from './FarmOrBuyVerdict.ts';

const verdictFor = (farmCopperPerHour: number, incomeCopperPerHour: number): FarmOrBuyVerdict => {
    const relativeWorth = farmCopperPerHour / incomeCopperPerHour;
    // Include both edges despite floating-point error in the rate and its comparison.
    if (Math.abs(relativeWorth - 1) <= 0.05 + Number.EPSILON) return FarmOrBuyVerdict.Similar;
    return relativeWorth > 1 ? FarmOrBuyVerdict.Farm : FarmOrBuyVerdict.Buy;
};

export const planAtRate = (priceCopper: number, need: number, itemsPerHour: number, incomeCopperPerHour?: number): FarmOrBuyPlan => {
    const farmHours = need / itemsPerHour;
    const farmCopperPerHour = priceCopper * itemsPerHour;
    const buyCopper = need * priceCopper;
    if (incomeCopperPerHour === undefined) return { farmHours, farmCopperPerHour, buyCopper };
    return {
        farmHours, farmCopperPerHour, buyCopper,
        comparison: {
            verdict: verdictFor(farmCopperPerHour, incomeCopperPerHour),
            incomeCopperPerHour,
            farmAlternativeCopper: farmHours * incomeCopperPerHour,
            buyHours: buyCopper / incomeCopperPerHour,
            breakEvenCopper: incomeCopperPerHour / itemsPerHour,
        },
    };
};

export const planAtChance = (priceCopper: number, need: number, chancePercent: number, minutesPerTry: number, incomeCopperPerHour?: number): FarmOrBuyPlan => {
    const chance = chancePercent / 100;
    const itemsPerHour = chancePercent * 0.6 / minutesPerTry;
    const luck = [0.5, 0.9].map(probability => {
        const attempts = attemptsForChance(chance, probability);
        // The helper stops at a million. Beyond that, show a lower bound for both tries and time.
        const tries = attempts ?? 1_000_000;
        return { probability, tries, hours: tries * minutesPerTry / 60, capped: attempts === undefined };
    });
    return { ...planAtRate(priceCopper, need, itemsPerHour, incomeCopperPerHour), luck };
};
