import { defineTranslations } from '@cratis/arc/localization';

export const disenchantYieldText = defineTranslations('en', {
    title: 'Observed disenchant yields', empty: 'No attributable disenchant receipts observed yet.',
    evidence: 'Partial, unverified client receipts. Totals describe only the retained observations, not expected yields.',
    character: 'Enchanter', source: 'Disenchanted item', count: 'Observed receipts', materials: 'Materials received', last: 'Last observed',
    item: 'Item #{id}', quantity: '{item} × {quantity}',
}, {
    nb: {
        title: 'Observert utbytte fra disenchant', empty: 'Ingen mottatte materialer er knyttet til en disenchant ennå.',
        evidence: 'Delvise, ubekreftede klientobservasjoner. Summene gjelder bare de beholdte observasjonene, ikke forventet utbytte.',
        character: 'Fortryller', source: 'Disenchanted gjenstand', count: 'Observerte mottak', materials: 'Mottatte materialer', last: 'Sist observert',
        item: 'Gjenstand #{id}', quantity: '{item} × {quantity}',
    },
});
