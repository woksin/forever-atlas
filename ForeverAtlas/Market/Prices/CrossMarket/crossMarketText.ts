// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const crossMarketText = defineTranslations('en', {
    title: 'Across markets',
    basis: 'Each reference is a 7-day median of observed asks from one source in one market. An ask is not a sale.',
    market: 'Market',
    reference: 'Unit reference',
    freshness: 'Observation',
    source: 'Source and rights',
    local: 'Local research only',
    exportAllowed: 'Redistribution allowed',
    noExport: 'No redistribution',
    aiAllowed: 'AI disclosure allowed',
    noAi: 'No AI disclosure',
    hintTitle: 'Neutral AH comparison · information only',
    hint: '{from} → {to}: {spread} per unit after the destination’s {cut}% cut ({source}), before deposit loss and transfer costs.',
    deposit: 'Recorded destination deposit: {amount} per listing.',
    depositUnknown: 'Destination deposit unknown.',
    caution: 'This is a reference-price spread, not a trade recommendation. It does not verify a sale, stock, access, or a transfer between characters or realms.',
}, {
    nb: {
        title: 'På tvers av markeder',
        basis: 'Hver referanse er en 7-dagers median av observerte prisantydninger fra én kilde i ett marked. En prisantydning er ikke et salg.',
        market: 'Marked',
        reference: 'Referanse per enhet',
        freshness: 'Observasjon',
        source: 'Kilde og rettigheter',
        local: 'Kun til lokal analyse',
        exportAllowed: 'Videreformidling tillatt',
        noExport: 'Ingen videreformidling',
        aiAllowed: 'Deling med KI tillatt',
        noAi: 'Ingen deling med KI',
        hintTitle: 'Sammenligning med nøytralt AH · kun til informasjon',
        hint: '{from} → {to}: {spread} per enhet etter {cut} % gebyr i mottakermarkedet ({source}), før tap av depositum og overføringskostnader.',
        deposit: 'Registrert depositum i mottakermarkedet: {amount} per oppføring.',
        depositUnknown: 'Depositum i mottakermarkedet er ukjent.',
        caution: 'Dette er en forskjell i referansepris, ikke en handelsanbefaling. Den bekrefter ikke salg, beholdning, tilgang eller overføring mellom karakterer eller verdener.',
    },
});
