// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const dateGameText = defineTranslations('en', {
    title: 'Guess the date',
    play: 'Play Guess the date',
    back: 'Back to the timeline',
    intro: 'Two moments from this journey: which came first? Five rounds. The timeline is hidden while you play.',
    tooFew: 'Not enough moments to play yet. {missing} more needed. Deaths are left out, and at most five levels count.',
    tooClose: 'Too many of these moments happened within a day of each other to make five rounds.',
    round: 'Round {round} of {rounds}',
    question: 'Which came first?',
    right: 'Right. First: {first}.',
    wrong: 'Not this time. First: {first}.',
    first: 'Came first',
    chosen: 'Your choice',
    next: 'Next',
    seeScore: 'See score',
    score: 'You got {score} of {rounds}.',
    again: 'Play again',
}, {
    nb: {
        title: 'Gjett datoen',
        play: 'Spill Gjett datoen',
        back: 'Tilbake til tidslinjen',
        intro: 'To øyeblikk fra denne reisen: Hva skjedde først? Fem runder. Tidslinjen er skjult mens du spiller.',
        tooFew: 'Ikke nok øyeblikk til å spille ennå. Det mangler {missing}. Dødsfall er ikke med, og høyst fem nivåer teller.',
        tooClose: 'For mange av disse øyeblikkene skjedde innen et døgn fra hverandre til å lage fem runder.',
        round: 'Runde {round} av {rounds}',
        question: 'Hva skjedde først?',
        right: 'Riktig. Først: {first}.',
        wrong: 'Ikke denne gangen. Først: {first}.',
        first: 'Skjedde først',
        chosen: 'Ditt valg',
        next: 'Neste',
        seeScore: 'Se resultatet',
        score: 'Du fikk {score} av {rounds}.',
        again: 'Spill igjen',
    },
});
