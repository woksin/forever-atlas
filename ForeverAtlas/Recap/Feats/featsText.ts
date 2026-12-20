// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const featsText = defineTranslations('en', {
    title: 'Feats',
    intro: 'Milestones based on retained evidence. They may change if observations are removed or new ones are imported.',
    demo: 'Demo data',
    newFeats: '{count} new since last visit',
    unknown: 'Not enough evidence yet',
    evidence: 'View evidence',
    earned: '{medal} earned · {date}',
    progress: '{medal}: {value} / {target}',
    playWeeks: 'Play weeks',
    playHint: 'A play week starts on Monday and counts when it has at least one play receipt.',
    current: 'Current streak (weeks): {count}',
    best: 'Best streak (weeks): {count}',
    multiplier: '{value}×',
    gold: '{value} g',
    draftReset: 'Raid weeks use the app’s unverified regional reset schedule.',
    medals: { bronze: 'Bronze', silver: 'Silver', gold: 'Gold' },
    groups: {
        progression: 'Progression', explorer: 'Explorer', survivor: 'Survivor', planner: 'Planner',
        grinder: 'Grinder', merchant: 'Merchant', raider: 'Raider',
    },
    feats: {
        levels: 'Character level', profession: 'Profession skill', legacy: 'Legacy challenges completed',
        zones: 'Zones first visited', survivor: 'Level reached with no retained deaths', planner: 'Goals completed before their deadline',
        grinder: 'Ended farm sessions', strongSession: 'Farm session rate compared with your median',
        weekGold: 'Net gold in a completed week', sale: 'Single sale', sellThrough: 'Sell-through (at least 20 recent outcomes)',
        raider: 'Reset weeks with a recorded raid entry', challenger: 'Challenger — weekly challenges completed',
    },
}, {
    nb: {
        title: 'Bragder',
        intro: 'Milepæler basert på bevarte observasjoner. De kan endre seg hvis observasjoner fjernes eller nye importeres.',
        demo: 'Demodata',
        newFeats: '{count} nye siden forrige besøk',
        unknown: 'Ikke nok grunnlag ennå',
        evidence: 'Se grunnlaget',
        earned: '{medal} oppnådd · {date}',
        progress: '{medal}: {value} / {target}',
        playWeeks: 'Spilluker',
        playHint: 'En spilluke starter på mandag og teller når minst én spilløkt er registrert.',
        current: 'Nåværende rekke (uker): {count}',
        best: 'Lengste rekke (uker): {count}',
        multiplier: '{value}×',
        gold: '{value} g',
        draftReset: 'Raiduker følger appens ubekreftede regionale tilbakestillingstider.',
        medals: { bronze: 'Bronse', silver: 'Sølv', gold: 'Gull' },
        groups: {
            progression: 'Progresjon', explorer: 'Utforsker', survivor: 'Overlever', planner: 'Planlegger',
            grinder: 'Sanker', merchant: 'Handel', raider: 'Raid',
        },
        feats: {
            levels: 'Karakternivå', profession: 'Yrkesferdighet', legacy: 'Fullførte Legacy-utfordringer',
            zones: 'Soner besøkt for første gang', survivor: 'Nivå nådd uten bevarte dødsfall', planner: 'Mål fullført før fristen',
            grinder: 'Avsluttede farmøkter', strongSession: 'Farmøktens rate sammenlignet med medianen din',
            weekGold: 'Netto gull i en avsluttet uke', sale: 'Enkeltsalg', sellThrough: 'Salgsandel (minst 20 nylige utfall)',
            raider: 'Tilbakestillingsuker med registrert raidinngang', challenger: 'Utfordrer — fullførte ukentlige utfordringer',
        },
    },
});
