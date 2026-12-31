// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const readinessCardText = defineTranslations('en', {
    title: 'My raid readiness',
    character: 'Character',
    raid: 'Raid plan or instance',
    general: 'No raid selected',
    noCharacters: 'No active characters to share.',
    copy: 'Copy my readiness',
    copied: 'Readiness copied.',
    copyFailed: 'Clipboard unavailable. Select and copy the preview instead.',
}, {
    nb: {
        title: 'Mine raidforberedelser',
        character: 'Karakter',
        raid: 'Raidplan eller instans',
        general: 'Ingen raid valgt',
        noCharacters: 'Ingen aktive karakterer å dele.',
        copy: 'Kopier mine raidforberedelser',
        copied: 'Raidforberedelsene er kopiert.',
        copyFailed: 'Utklippstavlen er utilgjengelig. Marker og kopier forhåndsvisningen.',
    },
});
