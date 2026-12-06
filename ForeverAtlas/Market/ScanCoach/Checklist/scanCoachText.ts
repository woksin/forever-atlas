// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const scanCoachText = defineTranslations('en', {
    tab: 'Scan coach',
    title: 'Next time at the auction house',
    help: 'Check watched items and stock from this house whose own scan is older than your cadence or has no known date. Nothing is scanned automatically. Import newer scans from Sources after you scan in game.',
    valueHelp: 'Estimates rank first and use a typical ask as of the last dated scan and only supported stock quantities. These are not current quotes or expected sale proceeds.',
    selectScope: 'Select a workspace and market to see the scan checklist. Import a scan in Sources if your market is missing.',
    empty: 'No watched or stocked items in this market need a scan at this cadence.',
    noChecklist: 'No checklist is available for this workspace and market.',
    cadence: 'Rescan cadence (this visit only)',
    hours: '{count} hours', day: '{count} day', days: '{count} days',
    watched: 'Watched', stocked: 'In observed stock',
    scan: 'Last dated scan: {age} · {time} · {source}',
    scanDay: 'Last scan day (assumed, UTC): {time} · about {age} · {source}',
    unknownScan: 'Last own scan age unknown',
    value: 'Estimated value at stake: {value}', unknownValue: 'Value at stake unknown',
    pricedStock: '{count} supported units · oldest stock observation {age}',
    previous: 'Previous page', next: 'Next page', page: 'Page {page} of {total}',
}, {
    nb: {
        tab: 'Skanneveileder',
        title: 'Neste gang på auksjonshuset',
        help: 'Sjekk overvåkede varer og lager i dette markedet hvis egen skanning er eldre enn intervallet eller har ukjent dato. Ingenting skannes automatisk. Importer nyere skanninger fra Kilder etter at du har skannet i spillet.',
        valueHelp: 'Anslag vises først og bruker typisk prisantydning ved siste daterte skanning og bare lagerantall med dekning. Dette er ikke gjeldende priser eller forventet salgsinntekt.',
        selectScope: 'Velg et arbeidsområde og marked for å se sjekklisten. Importer en skanning under Kilder hvis markedet mangler.',
        empty: 'Ingen overvåkede varer eller lagervarer i dette markedet trenger en ny skanning med dette intervallet.',
        noChecklist: 'Ingen sjekkliste er tilgjengelig for dette arbeidsområdet og markedet.',
        cadence: 'Skanneintervall (bare dette besøket)',
        hours: '{count} timer', day: '{count} dag', days: '{count} dager',
        watched: 'Overvåket', stocked: 'På observert lager',
        scan: 'Siste daterte skanning: {age} · {time} · {source}',
        scanDay: 'Siste skannedag (antatt, UTC): {time} · ca. {age} · {source}',
        unknownScan: 'Alder på siste egen skanning er ukjent',
        value: 'Anslått verdi på spill: {value}', unknownValue: 'Ukjent verdi på spill',
        pricedStock: '{count} enheter med dekning · eldste lagerobservasjon {age}',
        previous: 'Forrige side', next: 'Neste side', page: 'Side {page} av {total}',
    },
});
