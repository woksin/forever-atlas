import { defineTranslations } from '@cratis/arc/localization';

export const questRewardText = defineTranslations('en', {
    title: 'Observed quest reward choices', empty: 'No reward choices observed yet.',
    caveat: 'Past offers, not a list of unclaimed rewards. Values are alternatives, not added together. Market prices are gross references; disenchant value prices a past sample, not an expected result.',
    offer: '{quest} · Observed {age}', choice: 'Choice {index}: {item} × {count}',
    unknown: 'Unknown', item: 'Item #{id}', unknownItem: 'Item not identified',
    vendor: 'Vendor: {value}', market: 'Auction: {value}', disenchant: 'Disenchant sample: {value}',
    priceAge: '{value} (price {age})', disenchantAge: '{value} (receipt {receipt}; oldest price {price})',
}, {
    nb: {
        title: 'Observerte valg av oppdragsbelønning', empty: 'Ingen belønningsvalg er observert ennå.',
        caveat: 'Tidligere tilbud, ikke en liste over uavhentede belønninger. Verdiene er alternativer og skal ikke summeres. Auksjonspriser er bruttoreferanser; verdien ved avfortrylling gjelder ett tidligere utbytte, ikke et forventet resultat.',
        offer: '{quest} · Observert {age}', choice: 'Valg {index}: {item} × {count}',
        unknown: 'Ukjent', item: 'Gjenstand #{id}', unknownItem: 'Gjenstanden er ikke identifisert',
        vendor: 'Salg til kjøpmann: {value}', market: 'Auksjon: {value}', disenchant: 'Eksempel fra avfortrylling: {value}',
        priceAge: '{value} (pris {age})', disenchantAge: '{value} (utbytte {receipt}; eldste pris {price})',
    },
});
