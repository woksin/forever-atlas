// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const savedViewsText = defineTranslations('en', {
    title: 'Saved views',
    saveCurrent: 'Save current view',
    name: 'View name',
    save: 'Save',
    cancel: 'Cancel',
    rename: 'Rename {name}',
    delete: 'Delete {name}',
    deleteTitle: 'Delete saved view?',
    deleteBody: 'Remove “{name}” from navigation and search in this browser?',
    deleteConfirm: 'Delete view',
    saveFailed: 'Could not change saved views in this browser.',
    deleteFailed: 'Could not delete the saved view.',
    characterLoading: 'Checking the saved character…',
    characterMissing: 'Unavailable: the saved character is not in this workspace.',
    characterCheckFailed: 'Unavailable: could not verify the saved character.',
}, {
    nb: {
        title: 'Lagrede visninger',
        saveCurrent: 'Lagre gjeldende visning',
        name: 'Navn på visningen',
        save: 'Lagre',
        cancel: 'Avbryt',
        rename: 'Gi {name} nytt navn',
        delete: 'Slett {name}',
        deleteTitle: 'Slette lagret visning?',
        deleteBody: 'Fjerne «{name}» fra navigasjonen og søket i denne nettleseren?',
        deleteConfirm: 'Slett visningen',
        saveFailed: 'Kunne ikke endre lagrede visninger i denne nettleseren.',
        deleteFailed: 'Kunne ikke slette den lagrede visningen.',
        characterLoading: 'Kontrollerer den lagrede karakteren …',
        characterMissing: 'Utilgjengelig: Den lagrede karakteren finnes ikke i dette arbeidsområdet.',
        characterCheckFailed: 'Utilgjengelig: Kunne ikke bekrefte den lagrede karakteren.',
    },
});
