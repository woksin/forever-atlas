// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { FarmOrBuyDraft } from './FarmOrBuyDraft.ts';
import type { FarmOrBuyPlan } from './FarmOrBuyPlan.ts';

export type FarmOrBuyResult =
    | { state: 'empty' }
    | { state: 'invalid'; fields: readonly Exclude<keyof FarmOrBuyDraft, 'useDropChance'>[] }
    | { state: 'ready'; plan: FarmOrBuyPlan };
