// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';
import { formatRange } from '../../../Design/evidence';
import { formatCopper, formatRelative } from '../../../Design/format';
import { fillTemplate } from '../../../Localization/fillTemplate';
import type { ExportedRepairQuote as RepairQuote } from '../../../Accounts/Import/ExportedRepairQuote';

const repairText = defineTranslations('en', {
    unknown: 'Repair cost unknown; open a repairer and import a new capture',
    quote: 'Last repairer: about {range} · {age}',
    unverified: 'Unverified client data',
}, {
    nb: {
        unknown: 'Ukjent reparasjonspris; åpne en reparatør og importer en ny avlesning',
        quote: 'Hos forrige reparatør: ca. {range} · {age}',
        unverified: 'Ubekreftede klientdata',
    },
});

/** Display the bracket around the last quote, not a forecast of the character's current repair bill. */
export const repairQuoteLabel = (quote: RepairQuote | null | undefined, now: Date, locale = 'en'): string => {
    const text = repairText.forLocale(locale);
    if (!quote) return `${text.unknown} · ${text.unverified}`;
    const { copper, observedAt } = quote;
    const step = copper >= 10_000 ? 10_000 : copper >= 100 ? 100 : 1;
    const lower = Math.floor(copper / step) * step;
    const upper = Math.min(Number.MAX_SAFE_INTEGER, Math.ceil(copper / step) * step);
    const range = formatRange(formatCopper(lower, locale), formatCopper(upper, locale), locale);
    return `${fillTemplate(text.quote, { range, age: formatRelative(observedAt, now, locale) })} · ${text.unverified}`;
};
