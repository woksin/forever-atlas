// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ResetCadence } from './ResetCadence.ts';
import type { RegionalReset } from './Upcoming/Upcoming';

/** Only the weekly rule for the character's own region applies to an undated raid lockout. */
export const weeklyResetForCharacter = (characterId: string, regions: ReadonlyMap<string, string>, resets: readonly RegionalReset[]) =>
    resets.find(row => row.cadence === ResetCadence.weekly && String(row.region) === regions.get(characterId));
