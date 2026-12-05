import { defineTranslations } from '@cratis/arc/localization';

export const skillLinesText = defineTranslations('en', {
    title: 'Observed professions',
    empty: 'No profession skill lines were observed.',
    rank: '{name}: {skill} / {max}',
    rankWithoutMax: '{name}: {skill}',
    noCatalog: 'No recipe catalog for this line.',
}, {
    nb: {
        title: 'Observerte yrker',
        empty: 'Ingen yrkesferdigheter ble observert.',
        rank: '{name}: {skill} / {max}',
        rankWithoutMax: '{name}: {skill}',
        noCatalog: 'Ingen oppskriftskatalog for denne ferdigheten.',
    },
});
