// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const calmText = defineTranslations('en', {
    setting: 'Calm Today mode',
    settingHelp: 'Shows only a few Today actions in a fixed order and keeps the rest behind a list that says why they are hidden. Urgency colours go away, times are coarse, and only reminders you set can notify you, up to {cap} a day. Nothing is deleted or marked done, and a due reminder or expiring mail always stays visible. Kept on this device.',
    limit: 'Actions shown',
    moreHidden: '{count} more, why they are hidden',
    reason: {
        beyondLimit: 'Beyond the {limit} you chose to see',
        blocked: 'Blocked until a prerequisite is met',
        superseded: 'Another action covers the same thing',
    },
    evidenceLabel: 'Evidence',
    due: 'due {time}',
    overdue: 'overdue',
}, {
    nb: {
        setting: 'Rolig Today-modus',
        settingHelp: 'Viser bare noen få Today-handlinger i fast rekkefølge og holder resten i en liste som forklarer hvorfor de er skjult. Hastefarger forsvinner, tidspunkter er grove, og bare påminnelser du har satt kan varsle deg, opptil {cap} per dag. Ingenting slettes eller markeres som ferdig, og en forfalt påminnelse eller e-post som snart utløper vises alltid. Lagres på denne enheten.',
        limit: 'Handlinger som vises',
        moreHidden: '{count} til, hvorfor de er skjult',
        reason: {
            beyondLimit: 'Utover de {limit} du valgte å se',
            blocked: 'Blokkert til et forhåndskrav er oppfylt',
            superseded: 'En annen handling dekker det samme',
        },
        evidenceLabel: 'Grunnlag',
        due: 'forfaller {time}',
        overdue: 'forfalt',
    },
});
