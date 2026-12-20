// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const groupMembersText = defineTranslations('en', {
    title: 'Group members',
    notice: 'Labels you type for the people you play with. They stay on this device, in this workspace only: never in backups, exports, shareable snapshots or assistant tools. A label is removed 90 days after you last use it, or when you forget it.',
    label: 'Label',
    add: 'Add member',
    empty: 'No group members yet.',
    emptyWorkspace: 'Choose a real workspace to keep group members.',
    forget: 'Forget',
    forgetLabel: 'Forget {label}',
    confirm: 'Forget',
    cancel: 'Cancel',
    confirmForget: 'Forget this group member? Anything that used them will show "Forgotten member".',
    failed: 'Group members could not be updated. Try again.',
    unavailable: 'Group members are not available for this workspace.',
    pick: 'Pick from Players met',
    pickLoading: 'Loading Players met…',
    pickEmpty: 'Players met has no recent players, or it is turned off for this workspace.',
    pickFailed: 'Players met could not be read.',
    pickOne: 'Use {name}',
    lastUsed: 'Last used: {time}',
}, {
    nb: {
        title: 'Gruppemedlemmer',
        notice: 'Etiketter du selv skriver for folk du spiller med. De blir på denne enheten, bare i dette arbeidsområdet: aldri i sikkerhetskopier, eksporter, delbare øyeblikksbilder eller assistentverktøy. En etikett fjernes 90 dager etter at du sist brukte den, eller når du glemmer den.',
        label: 'Etikett',
        add: 'Legg til medlem',
        empty: 'Ingen gruppemedlemmer ennå.',
        emptyWorkspace: 'Velg et ekte arbeidsområde for å ta vare på gruppemedlemmer.',
        forget: 'Glem',
        forgetLabel: 'Glem {label}',
        confirm: 'Glem',
        cancel: 'Avbryt',
        confirmForget: 'Glemme dette gruppemedlemmet? Alt som brukte dem viser «Glemt medlem».',
        failed: 'Gruppemedlemmer kunne ikke oppdateres. Prøv igjen.',
        unavailable: 'Gruppemedlemmer er ikke tilgjengelige for dette arbeidsområdet.',
        pick: 'Velg fra Spillere du har møtt',
        pickLoading: 'Laster Spillere du har møtt …',
        pickEmpty: 'Spillere du har møtt har ingen nylige spillere, eller er slått av for dette arbeidsområdet.',
        pickFailed: 'Spillere du har møtt kunne ikke leses.',
        pickOne: 'Bruk {name}',
        lastUsed: 'Sist brukt: {time}',
    },
});
