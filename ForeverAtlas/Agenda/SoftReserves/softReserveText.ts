import { defineTranslations } from '@cratis/arc/localization';

export const softReserveText = defineTranslations('en', {
    title: 'Soft reserves',
    guidance: 'Private notes for this character. Enter the first date of your raid week (UTC). Atlas cannot verify a reserve in game; only a later receipt with the same item ID can be marked as seen.',
    raid: 'Raid', week: 'Raid week starts (UTC)', date: 'Raid date (UTC)', itemId: 'Observed catalog item ID',
    idHint: 'Enter a catalog ID, or enter an item name instead.', itemName: 'Item name instead of ID', tool: 'Loot tool (optional)',
    note: 'Note (optional)', save: 'Save reserve', clear: 'Clear', saved: 'Soft reserve saved.', empty: 'No soft reserves for this character.',
    unverified: 'Noted, not verified', seen: 'Seen in own loot', entryDate: 'Raid: {date} · week of {week}',
    invalidDate: 'Choose a raid date within seven days of the start of this raid week.',
    failed: 'Could not save or clear the reserve. Check the details and try again.',
}, {
    nb: {
        title: 'Myke reserveringer',
        guidance: 'Private notater for denne karakteren. Skriv inn første dato i raiduken (UTC). Atlas kan ikke bekrefte en reservering i spillet; bare en senere mottaksobservasjon med samme gjenstands-ID kan merkes som sett.',
        raid: 'Raid', week: 'Raiduken starter (UTC)', date: 'Raiddato (UTC)', itemId: 'Observert gjenstands-ID',
        idHint: 'Skriv inn en ID fra katalogen, eller skriv inn et navn i stedet.', itemName: 'Gjenstandsnavn i stedet for ID', tool: 'Bytteverktøy (valgfritt)',
        note: 'Notat (valgfritt)', save: 'Lagre reservering', clear: 'Fjern', saved: 'Reservering lagret.', empty: 'Ingen reserveringer for denne karakteren.',
        unverified: 'Notert, ikke bekreftet', seen: 'Sett i eget bytte', entryDate: 'Raid: {date} · uken fra {week}',
        invalidDate: 'Velg en raiddato innen sju dager fra starten av raiduken.',
        failed: 'Kunne ikke lagre eller fjerne reserveringen. Sjekk opplysningene og prøv igjen.',
    },
});
