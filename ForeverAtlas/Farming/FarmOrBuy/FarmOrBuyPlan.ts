// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FarmOrBuyVerdict } from './FarmOrBuyVerdict.ts';

export interface FarmOrBuyPlan {
    farmHours: number;
    farmCopperPerHour: number;
    buyCopper: number;
    comparison?: {
        verdict: FarmOrBuyVerdict;
        incomeCopperPerHour: number;
        farmAlternativeCopper: number;
        buyHours: number;
        breakEvenCopper: number;
    };
    luck?: readonly { probability: number; tries: number; hours: number; capped: boolean }[];
}
