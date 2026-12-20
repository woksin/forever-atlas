// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { formatSignedCopper } from '../../Farming/money';
import { layoutText } from '../layoutText';
import { QuickEntry } from './quickEntry';

type QuickEntryText = ReturnType<typeof layoutText.forLocale>['search']['quickEntry'];
type Fill = (template: string, values: Record<string, string | number>) => string;

const join = (...parts: (string | false)[]) => parts.filter(Boolean).join(' · ');

/** What a quick entry would prefill, for the live preview and its screen-reader announcement. */
export const describeQuickEntry = (entry: QuickEntry, text: QuickEntryText, fill: Fill, locale?: string): string => {
    switch (entry.kind) {
        case 'ledgerEntry':
            return join(entry.direction === 'income' ? text.income : text.expense, formatSignedCopper(entry.copper, false, locale), entry.description);
        case 'reminder':
            return join(`“${entry.text}”`, entry.dueText.replace('T', ' '));
        case 'goldGoal':
            return join(entry.name, formatSignedCopper(entry.copper, false, locale), entry.deadline);
        case 'farmSession': {
            const minutes = Math.round((new Date(entry.endText).getTime() - new Date(entry.startText).getTime()) / 60000);
            return join(fill(text.minutes, { count: minutes }), entry.copper > 0 && formatSignedCopper(entry.copper, false, locale), entry.note);
        }
    }
};
