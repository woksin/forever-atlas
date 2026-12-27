// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const groupOverviewText = defineTranslations('en', {
    title: 'Next raid', workspace: 'Choose a real workspace to see the next raid.',
    night: 'Raid night', nightChosen: '{night} is chosen.', nightOpen: 'No night is chosen yet.',
    nightNone: 'No raid night is planned.', nightLink: 'Pick a night',
    supplies: 'Supplies', suppliesOpenOne: '{name}: 1 item still needs more.', suppliesOpen: '{name}: {count} items still need more.',
    suppliesCovered: '{name}: everything is handed in or promised.', suppliesEmpty: '{name}: no items are listed yet.',
    suppliesNone: 'No supply drive is open.', suppliesLink: 'Open supply drive',
    profiles: 'Loot profiles', profilesReady: '{ready} of {total} members have a current profile.', profilesLink: 'Open council',
    splits: 'Splits', splitsOpenOne: '1 split is not closed.', splitsOpen: '{count} splits are not closed.',
    splitsNone: 'No split is waiting.', splitsLink: 'Open splits',
    noMembers: 'Add the group\'s members first.', membersLink: 'Open members',
}, {
    nb: {
        title: 'Neste raid', workspace: 'Velg et ekte arbeidsområde for å se neste raid.',
        night: 'Raidkveld', nightChosen: '{night} er valgt.', nightOpen: 'Ingen kveld er valgt ennå.',
        nightNone: 'Ingen raidkveld er planlagt.', nightLink: 'Velg raidkveld',
        supplies: 'Forsyninger', suppliesOpenOne: '{name}: 1 gjenstand mangler fortsatt noe.', suppliesOpen: '{name}: {count} gjenstander mangler fortsatt noe.',
        suppliesCovered: '{name}: alt er levert eller lovet.', suppliesEmpty: '{name}: ingen gjenstander er lagt til ennå.',
        suppliesNone: 'Ingen innsamling er åpen.', suppliesLink: 'Åpne innsamlingen',
        profiles: 'Bytteprofiler', profilesReady: '{ready} av {total} medlemmer har en gyldig profil.', profilesLink: 'Åpne bytterådet',
        splits: 'Fordelinger', splitsOpenOne: '1 fordeling er ikke avsluttet.', splitsOpen: '{count} fordelinger er ikke avsluttet.',
        splitsNone: 'Ingen fordeling venter.', splitsLink: 'Åpne fordelingene',
        noMembers: 'Legg til gruppens medlemmer først.', membersLink: 'Åpne gruppemedlemmer',
    },
});
