import { defineTranslations } from '@cratis/arc/localization';

export const onThisDayText = defineTranslations('en', {
    title: 'On this day',
    dismiss: 'Dismiss for today',
    demo: 'Demo data',
    retained: 'Based on retained evidence.',
    month: '1 month ago',
    months: '{count} months ago',
    year: '1 year ago',
    years: '{count} years ago',
    level: '{character} reached level {level}',
    zone: '{character} first visited {subject}',
    boss: '{character} defeated {subject}',
    feat: 'Feat earned: {medal} · {feat}',
    best: '{character} set a personal best for fastest level {level}',
}, {
    nb: {
        title: 'På denne dagen',
        dismiss: 'Skjul for i dag',
        demo: 'Demodata',
        retained: 'Basert på bevarte observasjoner.',
        month: 'For 1 måned siden',
        months: 'For {count} måneder siden',
        year: 'For 1 år siden',
        years: 'For {count} år siden',
        level: '{character} nådde nivå {level}',
        zone: '{character} besøkte {subject} for første gang',
        boss: '{character} beseiret {subject}',
        feat: 'Bragd oppnådd: {medal} · {feat}',
        best: '{character} satte personlig rekord i tid brukt på nivå {level}',
    },
});
