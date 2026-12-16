import { defineTranslations } from '@cratis/arc/localization';

export const runRosterText = defineTranslations('en', {
    heading: 'Run roster',
    privacy: 'Only the Atlas owner can see these sheets here. Names are typed by you and are never matched against game data. Sheets are not included in exports or support bundles.',
    plan: 'Plan a run', revise: 'Edit run details', saveRun: 'Save run', closeSheet: 'Close sheet',
    empty: 'No upcoming runs.', recent: 'Past runs still kept', failed: 'Could not update the run roster.',
    date: 'Run date', instance: 'Dungeon or raid', note: 'Sheet note', retention: 'Days to keep after the run',
    retentionHelp: 'Up to 365 days. The sheet disappears after this many days, counted from the run date in UTC.',
    addSlot: 'Add a slot', editSlot: 'Edit slot', saveSlot: 'Save slot', emptySlots: 'No slots yet.',
    role: 'Role', name: 'Name', status: 'Status', bring: 'What to bring',
    tank: 'Tank', healer: 'Healer', damage: 'Damage', asked: 'Asked', confirmed: 'Confirmed', backup: 'Backup',
    cancel: 'Cancel', removeRun: 'Remove run', removeSlot: 'Remove slot',
    confirmRemoveRun: 'Remove this run sheet and all of its slots?', confirmRemoveSlot: 'Remove this slot from the run sheet?',
}, {
    nb: {
        heading: 'Gruppeliste for turer',
        privacy: 'Bare Atlas-eieren kan se listene her. Du skriver inn navnene selv, og de kobles aldri til spilldata. Listene tas ikke med i eksporter eller støttepakker.',
        plan: 'Planlegg en tur', revise: 'Endre turdetaljer', saveRun: 'Lagre tur', closeSheet: 'Lukk liste',
        empty: 'Ingen kommende turer.', recent: 'Tidligere turer som fortsatt vises', failed: 'Kunne ikke oppdatere gruppelisten.',
        date: 'Dato for turen', instance: 'Fangehull eller raid', note: 'Merknad til listen', retention: 'Dager listen beholdes etter turen',
        retentionHelp: 'Opptil 365 dager. Listen forsvinner etter dette antallet dager, regnet fra turdatoen i UTC.',
        addSlot: 'Legg til plass', editSlot: 'Endre plass', saveSlot: 'Lagre plass', emptySlots: 'Ingen plasser ennå.',
        role: 'Rolle', name: 'Navn', status: 'Status', bring: 'Hva skal tas med',
        tank: 'Tank', healer: 'Helbreder', damage: 'Skade', asked: 'Spurt', confirmed: 'Bekreftet', backup: 'Reserve',
        cancel: 'Avbryt', removeRun: 'Fjern tur', removeSlot: 'Fjern plass',
        confirmRemoveRun: 'Fjerne denne gruppelisten og alle plassene?', confirmRemoveSlot: 'Fjerne denne plassen fra gruppelisten?',
    },
});
