// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const workspaceSettingsText = defineTranslations('en', {
    equipment: {
        title: 'Group run equipment warnings',
        intro: 'Group run prep and its assistant tool use these workspace thresholds.',
        repair: 'Repair warning threshold (%)',
        repairHelp: 'Warn below this percentage (0–100). Default: {default}%.',
        enchants: 'Slots to check for enchants',
        enchantsHelp: 'Comma-separated slot numbers (0–30). Leave blank to skip this check.',
        save: 'Save equipment warnings',
        saveFailed: 'The equipment warning settings could not be saved.',
    },
    age: {
        title: 'Evidence age limits',
        intro: 'Set age limits in hours. Evidence past the default is still marked as older than default. These settings do not change forecast or action eligibility rules.',
        range: 'Default: {hours} h. Allowed: 0–{max} h.',
        characterSection: 'Character observations',
        recordedTimer: 'Recorded timers',
        mailbox: 'Mailbox observations',
        marketFresh: 'Market observations: fresh',
        marketStale: 'Market observations: stale',
        unsavedLockout: 'Unsaved lockouts',
        save: 'Save age limits',
        reset: 'Restore default limits',
        saveFailed: 'The evidence age limits could not be saved.',
    },
}, {
    nb: {
        equipment: {
            title: 'Utstyrsvarsler for gruppeforberedelse',
            intro: 'Gruppeforberedelse og assistentverktøyet bruker disse grensene for arbeidsområdet.',
            repair: 'Grense for reparasjonsvarsel (%)',
            repairHelp: 'Varsle under denne prosenten (0–100). Standard: {default} %.',
            enchants: 'Plasser som sjekkes for fortryllelser',
            enchantsHelp: 'Plassnumre (0–30) atskilt med komma. La feltet stå tomt for å hoppe over sjekken.',
            save: 'Lagre utstyrsvarsler',
            saveFailed: 'Kunne ikke lagre innstillingene for utstyrsvarsler.',
        },
        age: {
            title: 'Aldersgrenser for observasjoner',
            intro: 'Angi aldersgrensene i timer. Observasjoner som er eldre enn standardgrensen, merkes fortsatt. Innstillingene endrer ikke prognoser eller reglene for hvilke handlinger som kan utføres.',
            range: 'Standard: {hours} t. Tillatt: 0–{max} t.',
            characterSection: 'Karakterobservasjoner',
            recordedTimer: 'Registrerte tidsur',
            mailbox: 'Postkasseobservasjoner',
            marketFresh: 'Markedsobservasjoner: ferske',
            marketStale: 'Markedsobservasjoner: utdaterte',
            unsavedLockout: 'Ikke-lagrede bindinger',
            save: 'Lagre aldersgrenser',
            reset: 'Gjenopprett standardgrenser',
            saveFailed: 'Kunne ikke lagre aldersgrensene.',
        },
    },
});
