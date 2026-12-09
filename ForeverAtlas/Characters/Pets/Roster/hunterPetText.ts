import { defineTranslations } from '@cratis/arc/localization';

export const hunterPetText = defineTranslations('en', {
    empty: 'No hunter pets observed yet.', unknown: 'Not observed', stableEmpty: 'No pets reported in that stable reading.',
    active: 'Last observed active pet', stable: 'Last observed stable roster', at: 'Observed {time}',
    family: 'Family: {family}', level: 'Level: {level}', loyalty: 'Loyalty: {loyalty}', happiness: 'Happiness: {happiness}',
    unhappy: 'Unhappy', content: 'Content', happy: 'Happy',
}, {
    nb: {
        empty: 'Ingen jegerkjæledyr er observert ennå.', unknown: 'Ikke observert', stableEmpty: 'Ingen kjæledyr ble rapportert ved denne avlesningen.',
        active: 'Sist observerte aktive kjæledyr', stable: 'Sist observerte stalloversikt', at: 'Observert {time}',
        family: 'Familie: {family}', level: 'Nivå: {level}', loyalty: 'Lojalitet: {loyalty}', happiness: 'Lykke: {happiness}',
        unhappy: 'Ulykkelig', content: 'Tilfreds', happy: 'Lykkelig',
    },
});
