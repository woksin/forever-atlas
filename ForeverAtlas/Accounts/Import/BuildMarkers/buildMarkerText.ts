// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const buildMarkerText = defineTranslations('en', {
    summary: 'Reported client changes ({count})',
    source: 'Workspace addon reports. Dates show when a change was observed, not when a patch went live.',
    spansChange: 'This window spans a reported change in client build, Interface, or season.',
    observed: '{when} ({age})',
    build: 'Build: {value}',
    interface: 'Interface: {value}',
    season: 'Season: {state}, ID: {id}',
    unknown: 'unknown',
    active: 'active',
    inactive: 'inactive',
    changed: '{field} (changed)',
}, {
    nb: {
        summary: 'Rapporterte klientendringer ({count})',
        source: 'Rapporter fra tillegget i arbeidsområdet. Datoene viser når en endring ble observert, ikke når en oppdatering ble lansert.',
        spansChange: 'Dette tidsrommet omfatter en rapportert endring i klientbygg, Interface eller sesong.',
        observed: '{when} ({age})',
        build: 'Bygg: {value}',
        interface: 'Interface: {value}',
        season: 'Sesong: {state}, ID: {id}',
        unknown: 'ukjent',
        active: 'aktiv',
        inactive: 'inaktiv',
        changed: '{field} (endret)',
    },
});
