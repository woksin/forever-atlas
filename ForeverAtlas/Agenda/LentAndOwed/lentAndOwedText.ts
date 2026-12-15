import { defineTranslations } from '@cratis/arc/localization';

export const lentAndOwedText = defineTranslations('en', {
    heading: 'Lent and owed',
    privacy: 'Only visible to the Atlas owner here. The log is not included in workspace exports or support bundles. Closed entries disappear after 90 days.',
    add: 'Record an entry', edit: 'Revise entry', save: 'Save entry', cancel: 'Cancel', close: 'Close entry', reopen: 'Reopen', remove: 'Remove',
    empty: 'No open entries.', closed: 'Recently closed', failed: 'Could not update the lent and owed log.',
    confirmRemove: 'Remove this entry from the log?', confirmRemoveTitle: 'Remove entry',
    direction: 'Direction', lent: 'Lent to', borrowed: 'Borrowed from', counterparty: 'Counterparty',
    kind: 'What', gold: 'Gold', item: 'Item', favour: 'Favour', copper: 'Gold amount (whole copper)',
    itemSource: 'Identify the item by', itemId: 'Item ID', itemName: 'Item name', quantity: 'Quantity',
    returnBy: 'Return by (UTC date)', returnByValue: 'Return by {date} (UTC)', note: 'Note',
    copperValue: '{amount} copper', itemIdValue: 'Item #{id}', itemValue: '{quantity} × {item}',
    row: '{direction} {name}: {subject}', age: 'Recorded {age}', dueSoon: 'Due soon', overdue: 'Overdue',
    resolution: 'How did it end?', returned: 'Returned', forgiven: 'Forgiven', writtenOff: 'Written off',
}, {
    nb: {
        heading: 'Utlån og lån',
        privacy: 'Bare Atlas-eieren kan se loggen her. Den tas ikke med i arbeidsområdeeksporter eller støttepakker. Avsluttede oppføringer forsvinner etter 90 dager.',
        add: 'Registrer en oppføring', edit: 'Endre oppføring', save: 'Lagre oppføring', cancel: 'Avbryt', close: 'Avslutt oppføring', reopen: 'Gjenåpne', remove: 'Fjern',
        empty: 'Ingen åpne oppføringer.', closed: 'Nylig avsluttet', failed: 'Kunne ikke oppdatere låneloggen.',
        confirmRemove: 'Fjerne denne oppføringen fra loggen?', confirmRemoveTitle: 'Fjern oppføring',
        direction: 'Retning', lent: 'Lånt ut til', borrowed: 'Lånt av', counterparty: 'Motpart',
        kind: 'Hva', gold: 'Gull', item: 'Gjenstand', favour: 'Tjeneste', copper: 'Gullbeløp (hele kobber)',
        itemSource: 'Identifiser gjenstanden med', itemId: 'Gjenstands-ID', itemName: 'Gjenstandsnavn', quantity: 'Antall',
        returnBy: 'Returneres innen (UTC-dato)', returnByValue: 'Returneres innen {date} (UTC)', note: 'Merknad',
        copperValue: '{amount} kobber', itemIdValue: 'Gjenstand #{id}', itemValue: '{quantity} × {item}',
        row: '{direction} {name}: {subject}', age: 'Registrert {age}', dueSoon: 'Forfaller snart', overdue: 'Forfalt',
        resolution: 'Hvordan ble det avsluttet?', returned: 'Returnert', forgiven: 'Ettergitt', writtenOff: 'Avskrevet',
    },
});
