// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { coins } from '../Design/coins.ts';

/** Compact price: `12g 34s 56c` without zero units. Missing stays missing; it is never shown as zero. */
export const formatPrice = (copper: number | undefined | null, locale = 'en-US'): string =>
    copper === undefined || copper === null ? '—' : coins(Math.round(copper), locale);

/** Parses `12g 34s 56c`, `12g`, `34s` or a plain copper number. Returns undefined when the text is not a price. */
export const parsePrice = (text: string): number | undefined => {
    const trimmed = text.trim().toLowerCase();
    if (/^\d+$/.test(trimmed)) return Number(trimmed);
    const match = /^(?:(\d+)\s*g)?\s*(?:(\d+)\s*s)?\s*(?:(\d+)\s*c)?$/.exec(trimmed);
    if (!match || !trimmed) return undefined;
    return (Number(match[1] ?? 0) * 10000) + (Number(match[2] ?? 0) * 100) + Number(match[3] ?? 0);
};
