import { defineTranslations } from '@cratis/arc/localization';

export const recapText = defineTranslations('en', {
    empty: 'No instance runs observed yet.', unknown: 'Unknown', instance: 'Instance',
    evidence: 'Partial observations; not verified on Forever.', entered: 'Entered', exited: 'Exited', duration: 'Duration',
    deaths: 'Observed deaths', repair: 'Repair quote, not a payment', quote: '{cost} at {time}',
    gold: 'Observed loot coin', loot: 'Observed items', item: 'Item #{id} × {quantity}',
    encounters: 'Boss fights', fight: '{name} · {from} to {to} · {duration}', start: '{name} · started at {time}, end unknown', end: '{name} · ended at {time}, start unknown',
    notObserved: 'Not observed: {facts}',
    missing: { exited: 'exit', duration: 'duration', deaths: 'deaths', repair: 'repair quote', gold: 'loot coin', loot: 'items', encounters: 'boss fights' },
}, {
    nb: {
        empty: 'Ingen instansrunder er observert ennå.', unknown: 'Ukjent', instance: 'Instans',
        evidence: 'Delvise observasjoner, ikke bekreftet på Forever.', entered: 'Gikk inn', exited: 'Gikk ut', duration: 'Varighet',
        deaths: 'Observerte dødsfall', repair: 'Reparasjonspris, ikke en betaling', quote: '{cost} kl. {time}',
        gold: 'Observerte byttemynter', loot: 'Observerte gjenstander', item: 'Gjenstand #{id} × {quantity}',
        encounters: 'Bosskamper', fight: '{name} · {from} til {to} · {duration}', start: '{name} · startet kl. {time}, slutt ukjent', end: '{name} · sluttet kl. {time}, start ukjent',
        notObserved: 'Ikke observert: {facts}',
        missing: { exited: 'utgang', duration: 'varighet', deaths: 'dødsfall', repair: 'reparasjonspris', gold: 'mynter', loot: 'gjenstander', encounters: 'bosskamper' },
    },
});
