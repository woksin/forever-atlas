import { defineTranslations } from '@cratis/arc/localization';

export const challengesText = defineTranslations('en', {
    title: 'Weekly challenges',
    intro: 'Choose up to three. Challenges expire at the end of the week.',
    accept: 'Accept',
    abandon: 'Abandon',
    complete: 'Complete',
    progress: '{value} of {target}',
    sellThrough: '{rate}% sell-through',
    unknownRate: 'No recorded auction outcomes this week',
    failed: 'The challenge could not be updated. Refresh and try again.',
    kinds: {
        'farm-rate': 'Reach {target} per hour on {route}',
        levels: 'Gain {target} levels on {character}',
        auctions: 'Post {target} auctions with at least 50% sell-through',
        goals: 'Complete {target} goals',
        'play-days': 'Play on {target} different days',
    },
    unknownCharacter: 'the selected character',
}, {
    nb: {
        title: 'Ukentlige utfordringer',
        intro: 'Velg opptil tre. Utfordringene utløper ved ukeslutt.',
        accept: 'Godta',
        abandon: 'Gi opp',
        complete: 'Fullført',
        progress: '{value} av {target}',
        sellThrough: '{rate} % solgt',
        unknownRate: 'Ingen registrerte auksjonsutfall denne uken',
        failed: 'Utfordringen kunne ikke oppdateres. Last inn siden på nytt og prøv igjen.',
        kinds: {
            'farm-rate': 'Nå {target} i timen på {route}',
            levels: 'Gå opp {target} nivåer med {character}',
            auctions: 'Legg ut {target} auksjoner og selg minst 50 %',
            goals: 'Fullfør {target} mål',
            'play-days': 'Spill på {target} ulike dager',
        },
        unknownCharacter: 'den valgte karakteren',
    },
});
