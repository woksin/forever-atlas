// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const chartText = defineTranslations('en', {
    showTable: 'Show as table',
    hideTable: 'Hide table',
    showChart: 'Show chart',
    noData: 'No data to chart.',
    tooFew: 'Too few points to describe a trend ({count}). Latest {latest}, {age}.',
    summary: 'Latest {latest}, {age}. Range {low} to {high} between {start} and {end}, {count} points. {direction}.',
    rose: 'Rose {percent}% from the first to the latest point',
    fell: 'Fell {percent}% from the first to the latest point',
    flat: 'Roughly unchanged from the first to the latest point',
    notPublished: 'Not published',
    gapsNote: 'Points without a value are left out of the figures above and shown as gaps.',
    tableLimit: 'Showing the latest {shown} of {total} rows.',
    tableOf: 'Table of the points drawn in: {label}',
    time: 'Time',
}, {
    nb: {
        showTable: 'Vis som tabell',
        hideTable: 'Skjul tabell',
        showChart: 'Vis diagram',
        noData: 'Ingen data å vise i diagrammet.',
        tooFew: 'For få punkter til å beskrive en trend ({count}). Siste {latest}, {age}.',
        summary: 'Siste {latest}, {age}. Spenn {low} til {high} mellom {start} og {end}, {count} punkter. {direction}.',
        rose: 'Økte {percent} % fra første til siste punkt',
        fell: 'Falt {percent} % fra første til siste punkt',
        flat: 'Omtrent uendret fra første til siste punkt',
        notPublished: 'Ikke publisert',
        gapsNote: 'Punkter uten verdi er utelatt fra tallene over og vises som hull.',
        tableLimit: 'Viser de siste {shown} av {total} radene.',
        tableOf: 'Tabell over punktene i diagrammet: {label}',
        time: 'Tid',
    },
});
