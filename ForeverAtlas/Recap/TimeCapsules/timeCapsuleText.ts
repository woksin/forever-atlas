import { defineTranslations } from '@cratis/arc/localization';

export const timeCapsuleText = defineTranslations('en', {
    heading: 'Time capsules', privacy: 'Write a private note to your future self. Capsules are included in your workspace backup, not copied recaps.',
    empty: 'No time capsules yet.', loading: 'Loading time capsules…', failedToRead: 'Could not load time capsules.',
    add: 'New capsule', seal: 'Seal capsule', cancel: 'Cancel', discard: 'Discard capsule', note: 'Note to your future self',
    when: 'Open when', onDate: 'On a date', atLevel: 'A character reaches a level', date: 'Opening date', character: 'Character',
    chooseCharacter: 'Choose a character', level: 'Target level', dateTarget: 'Opens on {date}', dateOpened: 'Opened on {date}', levelTarget: '{character} reaches level {level}',
    sealed: 'Sealed', opened: 'Opened', characterRemoved: 'Character no longer in workspace',
    confirmTitle: 'Discard capsule?', confirm: 'This removes the capsule from the list and future backups. The note stays in local event history and in any backups you already made.',
    today: 'A capsule opened', goToCapsules: 'Open Time capsules', failed: 'Could not update time capsules.',
    refusals: {
        inactiveWorkspace: 'Choose an active, non-demo workspace.', invalidLevel: 'Choose a level from 1 to 60.',
        missingCharacter: 'Choose a character in this workspace.', reachedLevel: 'That character has already reached this level.',
        futureDate: 'Choose a date after today.', capsuleLimit: 'Discard an older capsule before sealing another.',
        invalidNote: 'Enter a note of 1 to 1,000 characters.', missingCapsule: 'That capsule is no longer in this workspace.',
    },
}, {
    nb: {
        heading: 'Tidskapsler', privacy: 'Skriv et privat notat til ditt fremtidige jeg. Kapslene tas med i sikkerhetskopien av arbeidsområdet, men ikke i kopierte oppsummeringer.',
        empty: 'Ingen tidskapsler ennå.', loading: 'Laster tidskapsler …', failedToRead: 'Kunne ikke laste tidskapslene.',
        add: 'Ny kapsel', seal: 'Forsegl kapsel', cancel: 'Avbryt', discard: 'Forkast kapsel', note: 'Notat til ditt fremtidige jeg',
        when: 'Åpne når', onDate: 'På en dato', atLevel: 'En karakter når et nivå', date: 'Åpningsdato', character: 'Karakter',
        chooseCharacter: 'Velg en karakter', level: 'Målnivå', dateTarget: 'Åpnes {date}', dateOpened: 'Åpnet {date}', levelTarget: '{character} når nivå {level}',
        sealed: 'Forseglet', opened: 'Åpnet', characterRemoved: 'Karakteren er ikke lenger i arbeidsområdet',
        confirmTitle: 'Forkaste kapselen?', confirm: 'Dette fjerner kapselen fra listen og fremtidige sikkerhetskopier. Notatet blir værende i den lokale hendelseshistorikken og i sikkerhetskopier du allerede har tatt.',
        today: 'En kapsel åpnet seg', goToCapsules: 'Åpne tidskapsler', failed: 'Kunne ikke oppdatere tidskapslene.',
        refusals: {
            inactiveWorkspace: 'Velg et aktivt arbeidsområde som ikke er et demoarbeidsområde.', invalidLevel: 'Velg et nivå fra 1 til 60.',
            missingCharacter: 'Velg en karakter i dette arbeidsområdet.', reachedLevel: 'Karakteren har allerede nådd dette nivået.',
            futureDate: 'Velg en dato etter i dag.', capsuleLimit: 'Forkast en eldre kapsel før du forsegler en ny.',
            invalidNote: 'Skriv et notat på 1 til 1 000 tegn.', missingCapsule: 'Kapselen finnes ikke lenger i arbeidsområdet.',
        },
    },
});
