import { defineTranslations } from '@cratis/arc/localization';

export const recapText = defineTranslations('en', {
    empty: 'No instance runs observed yet.', unknown: 'Unknown', instance: 'Instance',
    evidence: 'Partial observations; not verified on Forever.', entered: 'Entered', exited: 'Exited', duration: 'Duration',
    seconds: '{seconds} s', deaths: 'Observed deaths', repair: 'Repair quote, not a payment', quote: '{cost} at {time}',
    gold: 'Observed loot coin', loot: 'Observed items', item: 'Item #{id} × {quantity}',
    encounters: 'Encounters observed out of combat', start: '{name} started at {time}', end: '{name} ended at {time}',
}, {
    nb: {
        empty: 'Ingen instansrunder er observert ennå.', unknown: 'Ukjent', instance: 'Instans',
        evidence: 'Delvise observasjoner, ikke bekreftet på Forever.', entered: 'Gikk inn', exited: 'Gikk ut', duration: 'Varighet',
        seconds: '{seconds} s', deaths: 'Observerte dødsfall', repair: 'Reparasjonspris, ikke en betaling', quote: '{cost} kl. {time}',
        gold: 'Observerte byttemynter', loot: 'Observerte gjenstander', item: 'Gjenstand #{id} × {quantity}',
        encounters: 'Kamper observert utenfor kamp', start: '{name} startet kl. {time}', end: '{name} sluttet kl. {time}',
    },
});
