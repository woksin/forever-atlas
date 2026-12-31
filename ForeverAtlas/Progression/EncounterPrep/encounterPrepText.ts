import { defineTranslations } from '@cratis/arc/localization';

export const encounterPrepText = defineTranslations('en', {
    title: 'Encounter prep notes',
    guidance: 'Private, plain-text notes for a raid or dungeon boss. Use the raid or dungeon name as it appears on your plan or lockout. Saving the same encounter for a different game build keeps both versions.',
    savedNote: 'Saved note', newNote: 'New note', unavailable: 'This note is no longer available.',
    instance: 'Raid or dungeon', boss: 'Boss', build: 'Game build', note: 'Note',
    entry: '{instance} · {boss} · build {build}', heading: '{boss} · build {build}',
    save: 'Save note', remove: 'Remove note', saved: 'Note saved.', removed: 'Note removed.',
    failed: 'Could not save or remove the note. Check the fields and the workspace note limit.',
    noMatch: 'No encounter notes match this run and build.',
    unknownBuild: 'No build is known for this run. Check the build on each note before using it.',
    exportOption: 'Encounter note for the compact panel', omit: 'Do not include a note',
    exportHelp: 'Optional. Exports one short excerpt. The note must match the selected character’s latest imported game build.',
}, {
    nb: {
        title: 'Forberedelsesnotater for bosser',
        guidance: 'Private notater i ren tekst om bosser i raid eller fangehull. Bruk navnet som vises i planen eller instanslåsen. Lagrer du samme boss for en annen spillversjon, beholdes begge versjonene.',
        savedNote: 'Lagret notat', newNote: 'Nytt notat', unavailable: 'Dette notatet er ikke lenger tilgjengelig.',
        instance: 'Raid eller fangehull', boss: 'Boss', build: 'Spillversjon', note: 'Notat',
        entry: '{instance} · {boss} · versjon {build}', heading: '{boss} · versjon {build}',
        save: 'Lagre notat', remove: 'Fjern notat', saved: 'Notatet ble lagret.', removed: 'Notatet ble fjernet.',
        failed: 'Kunne ikke lagre eller fjerne notatet. Sjekk feltene og notatgrensen for arbeidsområdet.',
        noMatch: 'Ingen notater matcher denne turen og spillversjonen.',
        unknownBuild: 'Spillversjonen for denne turen er ukjent. Sjekk versjonen på hvert notat før du bruker det.',
        exportOption: 'Bossnotat til kompaktpanelet', omit: 'Ikke inkluder et notat',
        exportHelp: 'Valgfritt. Eksporterer ett kort utdrag. Notatet må matche sist importerte spillversjon for den valgte karakteren.',
    },
});
