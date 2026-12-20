// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { PaletteAction } from './PaletteAction';
import { QuickEntry } from './quickEntry';

/** A palette action to open, optionally with the values a quick entry line asked for. */
export interface PaletteRequest {
    action: PaletteAction['id'];
    prefill?: QuickEntry;
}

let last: PaletteRequest | undefined;

/** The last action opened from the palette in this tab, for the repeat shortcut. */
export const lastPaletteRequest = () => last;
export const rememberPaletteRequest = (request: PaletteRequest) => { last = request; };
