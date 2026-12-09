// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const characterRolesText = defineTranslations('en', {
    bulkChange: 'Replace character roles',
    bulkSame: 'Already has these roles',
    bulkFailed: 'Could not change character roles.',
    bulkSelect: 'Select character {name}',
    title: 'Character roles',
    character: 'Character',
    filter: 'Filter by role',
    all: 'All characters',
    noMatches: 'No active characters have that role.',
    main: 'Main',
    banker: 'Banker',
    crafter: 'Crafter',
    farmer: 'Farmer',
    save: 'Save roles',
    saved: 'Roles saved.',
    failed: 'Could not save roles.',
}, {
    nb: {
        bulkChange: 'Erstatt karakterroller',
        bulkSame: 'Har allerede disse rollene',
        bulkFailed: 'Kunne ikke endre karakterrollene.',
        bulkSelect: 'Velg karakteren {name}',
        title: 'Karakterroller',
        character: 'Karakter',
        filter: 'Filtrer etter rolle',
        all: 'Alle karakterer',
        noMatches: 'Ingen aktive karakterer har denne rollen.',
        main: 'Hovedkarakter',
        banker: 'Bankkarakter',
        crafter: 'Håndverker',
        farmer: 'Sanker',
        save: 'Lagre roller',
        saved: 'Rollene er lagret.',
        failed: 'Kunne ikke lagre rollene.',
    },
});
