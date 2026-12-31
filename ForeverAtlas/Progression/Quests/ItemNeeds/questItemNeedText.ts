import { defineTranslations } from '@cratis/arc/localization';

export const questItemNeedText = defineTranslations('en', {
    title: 'Quest objectives across alts', empty: 'No quest objectives in the last observations.',
    item: 'Item #{id}', unknown: 'Unknown', itemUnknown: 'Item not identified',
    finished: 'Finished', unfinished: 'Not finished',
    balance: 'Required: {required} · Observed in bags and bank: {held} · Shortfall: {shortfall}',
    objective: '{character} · {item} · Progress: {have}/{need} · {status} · Observed {at}',
}, {
    nb: {
        title: 'Oppdragsmål på tvers av karakterer', empty: 'Ingen oppdragsmål i de siste observasjonene.',
        item: 'Gjenstand #{id}', unknown: 'Ukjent', itemUnknown: 'Gjenstanden er ikke identifisert',
        finished: 'Fullført', unfinished: 'Ikke fullført',
        balance: 'Kreves: {required} · Observert i sekker og bank: {held} · Mangler: {shortfall}',
        objective: '{character} · {item} · Fremdrift: {have}/{need} · {status} · Observert {at}',
    },
});
