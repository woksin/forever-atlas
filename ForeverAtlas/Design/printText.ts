// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const printText = defineTranslations('en', {
    print: 'Print',
    copyText: 'Copy as text',
    copied: 'Text copied.',
    copyFailed: 'Clipboard unavailable. Select and copy the text below.',
    copyPreviewFailed: 'Clipboard unavailable. Select and copy the preview.',
    textLabel: 'Plain text',
    hint: 'Printing hides navigation and keeps every label and age shown on this screen.',
    generated: 'Forever Atlas · {title}',
}, {
    nb: {
        print: 'Skriv ut',
        copyText: 'Kopier som tekst',
        copied: 'Teksten er kopiert.',
        copyFailed: 'Utklippstavlen er ikke tilgjengelig. Marker og kopier teksten under.',
        copyPreviewFailed: 'Utklippstavlen er ikke tilgjengelig. Marker og kopier forhåndsvisningen.',
        textLabel: 'Ren tekst',
        hint: 'Utskrift skjuler navigasjonen og beholder alle etiketter og aldre som vises på denne skjermen.',
        generated: 'Forever Atlas · {title}',
    },
});
