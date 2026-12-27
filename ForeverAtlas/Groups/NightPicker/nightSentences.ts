// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { fillTemplate } from '../../Localization/fillTemplate.ts';
import { nightPickerText } from './nightPickerText.ts';

/** A calendar date, as a DateOnly or as yyyy-mm-dd. */
type Night = { toString(): string };

const textFor = (locale: string | undefined) => nightPickerText.forLocale(locale?.startsWith('nb') ? 'nb' : 'en');
const startSentence = (value: string, locale: string | undefined) => value.charAt(0).toLocaleUpperCase(locale) + value.slice(1);

/** Formats the date as the same calendar day in every time zone. */
export const formatNight = (night: Night, locale: string | undefined, style: Intl.DateTimeFormatOptions = { weekday: 'long', day: 'numeric', month: 'long' }): string =>
    new Intl.DateTimeFormat(locale, { ...style, timeZone: 'UTC' }).format(new Date(`${night}T00:00:00Z`));

export interface NightCounts {
    bestDates: readonly Night[];
    dates: readonly { date: Night; yes: number; maybe: number }[];
}

/** The best night, or all the nights tied for it. The server decides which those are. */
export const headline = ({ bestDates, dates }: NightCounts, locale: string | undefined): string => {
    const text = textFor(locale);
    const best = dates.find(row => row.date.toString() === bestDates[0]?.toString());
    if (!best) return text.needAnswers;
    const nights = bestDates.map(night => formatNight(night, locale));
    const counts = { yes: best.yes, maybe: best.maybe };
    return startSentence(nights.length === 1
        ? fillTemplate(text.best, { night: nights[0], ...counts })
        : fillTemplate(text.bestTie, { nights: new Intl.ListFormat(locale).format(nights), ...counts }), locale);
};

/** The question to copy to the group. It holds the dates and no names. */
export const questionText = (nights: readonly Night[], locale: string | undefined): string => {
    const text = textFor(locale);
    const rows = nights.map(night => `- ${startSentence(formatNight(night, locale), locale)}`);
    return [text.questionTitle, ...rows, text.questionEnd].join('\n');
};
