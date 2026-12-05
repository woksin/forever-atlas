// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const hardcoreText = defineTranslations('en', {
    title: 'Hardcore facts',
    notice: 'Atlas shows observations only. It does not evaluate Hardcore rules or determine eligibility.',
    flag: 'Client-reported Hardcore flag: {value}',
    unknown: 'Unknown',
    active: 'Active',
    inactive: 'Not active',
    level: 'Observed level: {value}',
    playedTime: 'Observed played time: {value}',
}, {
    nb: {
        title: 'Fakta om Hardcore',
        notice: 'Atlas viser bare observasjoner. Atlas vurderer ikke Hardcore-regler og avgjør ikke hvem som kvalifiserer.',
        flag: 'Hardcore-status rapportert av klienten: {value}',
        unknown: 'Ukjent',
        active: 'Aktiv',
        inactive: 'Ikke aktiv',
        level: 'Observert nivå: {value}',
        playedTime: 'Observert spilletid: {value}',
    },
});
