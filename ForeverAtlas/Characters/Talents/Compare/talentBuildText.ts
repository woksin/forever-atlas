import { defineTranslations } from '@cratis/arc/localization';

export const talentBuildText = defineTranslations('en', {
    empty: 'No characters to compare.', character: 'Character', className: 'Class', build: 'Active build',
    points: 'Points in client tree order', observed: 'Last distinct reading', change: 'Change', unknown: 'Not observed',
    changed: 'Changed since {time}', noComparison: 'No previous distinct reading',
    evidence: 'Partial client readings, not verified on Forever. Tree order is per character; numbers across classes need not refer to the same tree.',
}, {
    nb: {
        empty: 'Ingen karakterer å sammenligne.', character: 'Karakter', className: 'Klasse', build: 'Aktivt talentoppsett',
        points: 'Poeng i klientens trerekkefølge', observed: 'Siste avlesning med endring', change: 'Endring', unknown: 'Ikke observert',
        changed: 'Endret siden {time}', noComparison: 'Ingen tidligere avlesning med endring',
        evidence: 'Delvise klientavlesninger, ikke bekreftet på Forever. Hver karakter har sin trerekkefølge; tall fra ulike klasser viser ikke nødvendigvis til samme tre.',
    },
});
