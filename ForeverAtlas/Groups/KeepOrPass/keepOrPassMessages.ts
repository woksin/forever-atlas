// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { fillTemplate } from '../../Localization/fillTemplate.ts';

export interface MessageFacts { item: string; rank?: number; wearing?: string; evenWeeks?: number }

export interface MessageText { keep: string; give: string; rank: string; wearing: string; even: string; keepEnd: string; giveEnd: string }

const reasons = (text: MessageText, { rank, wearing }: MessageFacts) => [
    rank !== undefined && fillTemplate(text.rank, { rank }),
    wearing && fillTemplate(text.wearing, { wearing }),
];

const sentences = (parts: readonly (string | false | undefined)[]) => parts.filter(Boolean).join(' ');

/** What to say when keeping the item. A wait of one week is no argument, so it is left out. */
export const keepMessage = (text: MessageText, facts: MessageFacts): string => sentences([
    fillTemplate(text.keep, { item: facts.item }),
    ...reasons(text, facts),
    facts.evenWeeks !== undefined && facts.evenWeeks > 1 && fillTemplate(text.even, { weeks: facts.evenWeeks }),
    text.keepEnd,
]);

/** What to say when passing. The rank stays in, so the group knows what was given up. */
export const passMessage = (text: MessageText, facts: MessageFacts): string => sentences([
    fillTemplate(text.give, { item: facts.item }),
    facts.rank !== undefined && fillTemplate(text.rank, { rank: facts.rank }),
    text.giveEnd,
]);
