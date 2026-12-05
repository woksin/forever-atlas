import { defineTranslations } from '@cratis/arc/localization';

export const guildPointsText = defineTranslations('en', {
    title: 'Guild points (player-entered)',
    history: 'Guild points history',
    help: 'Type your own balance for a guild. Atlas does not verify or sync it. Entries stay in history and stop appearing in summaries after 14 days.',
    guild: 'Guild name',
    kind: 'Point type',
    value: 'Balance',
    save: 'Record balance',
    failed: 'Could not record the balance. Check that this character is active and the guild points history is not full.',
    balance: '{guild} · {kind}: {value} · entered {age}',
    expired: 'Expired',
    futureDated: 'Date in the future',
    empty: 'No guild points have been recorded for this character.',
    kinds: { dkp: 'DKP', epgp: 'EPGP', priority: 'Priority points' },
}, {
    nb: {
        title: 'Laugspoeng (skrevet inn av spilleren)',
        history: 'Historikk for laugspoeng',
        help: 'Skriv inn din egen saldo for et laug. Atlas bekrefter eller synkroniserer den ikke. Oppføringene beholdes i historikken og vises ikke i sammendrag etter 14 dager.',
        guild: 'Laugsnavn',
        kind: 'Poengtype',
        value: 'Saldo',
        save: 'Registrer saldo',
        failed: 'Kunne ikke registrere saldoen. Sjekk at karakteren er aktiv og at historikken for laugspoeng ikke er full.',
        balance: '{guild} · {kind}: {value} · skrevet inn {age}',
        expired: 'Utløpt',
        futureDated: 'Datoen ligger i fremtiden',
        empty: 'Det er ikke registrert laugspoeng for denne karakteren.',
        kinds: { dkp: 'DKP', epgp: 'EPGP', priority: 'Prioritetspoeng' },
    },
});
