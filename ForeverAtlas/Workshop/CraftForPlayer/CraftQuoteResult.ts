// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CraftForPlayerDraft } from './CraftForPlayerDraft.ts';
import type { CraftQuote } from './CraftQuote.ts';

export type CraftQuoteResult =
    | { state: 'empty' }
    | { state: 'tooLarge' }
    | { state: 'invalid'; fields: Exclude<keyof CraftForPlayerDraft, 'item' | 'materials'>[]; unreadLines: number[] }
    | { state: 'ready'; quote: CraftQuote };
