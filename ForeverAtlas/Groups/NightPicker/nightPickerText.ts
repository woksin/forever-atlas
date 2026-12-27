// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const nightPickerText = defineTranslations('en', {
    title: 'Pick a night', workspace: 'Choose a real workspace to pick a raid night.',
    empty: 'Suggest a few dates, note what each group member answers, and choose the night that works for the most people.',
    failed: 'The poll could not be updated. Try again.',
    newPoll: 'New poll', date: 'Date {number}', addDate: 'Add a date', removeDate: 'Remove date {number}', propose: 'Create poll', repeated: 'The same date is there twice. Choose different dates.',
    full: 'You have 50 polls, which is the most there is room for. Remove an old one to make a new one.',
    pollTitle: 'Poll: {from} – {to}',
    best: '{night} works for the most people: {yes} yes, {maybe} maybe', bestTie: '{nights} work for the most people: {yes} yes, {maybe} maybe each',
    needAnswers: 'Nobody has said yes or maybe yet. Answers are needed.',
    member: 'Group member', answerFor: '{member}, {night}', noAnswer: 'No answer', yes: 'Yes', maybe: 'Maybe', no: 'No',
    counts: 'Answers', count: '{yes} yes, {maybe} maybe, {no} no, {open} not answered', table: 'Answers per group member and date',
    choose: 'Choose', chooseNight: 'Choose {night}', chosen: 'Chosen', chosenNight: 'Chosen night: {night}', planRun: 'Plan this run', startSupplyDrive: 'Start a supply drive',
    noMembers: 'There are no group members yet.', addMembers: 'Add group members',
    question: 'Question for the group', copy: 'Copy question', copied: 'Question copied.',
    copyFailed: 'Could not copy. Select the text in the preview to copy it.',
    questionTitle: 'Which raid night suits you?', questionEnd: 'Answer yes, maybe or no for each night.',
    remove: 'Remove poll', confirmRemoveTitle: 'Remove this poll?', confirmRemove: 'The answers are removed with the poll.',
}, {
    nb: {
        title: 'Velg raidkveld', workspace: 'Velg et ekte arbeidsområde for å velge en raidkveld.',
        empty: 'Foreslå noen datoer, noter hva hvert gruppemedlem svarer, og velg kvelden som passer for flest.',
        failed: 'Avstemningen kunne ikke oppdateres. Prøv igjen.',
        newPoll: 'Ny avstemning', date: 'Dato {number}', addDate: 'Legg til en dato', removeDate: 'Fjern dato {number}', propose: 'Lag avstemning', repeated: 'Samme dato står to ganger. Velg forskjellige datoer.',
        full: 'Du har 50 avstemninger, og det er ikke plass til flere. Fjern en gammel for å lage en ny.',
        pollTitle: 'Avstemning: {from} – {to}',
        best: '{night} passer for flest: {yes} ja, {maybe} kanskje', bestTie: '{nights} passer for flest: {yes} ja, {maybe} kanskje på hver',
        needAnswers: 'Ingen har svart ja eller kanskje ennå. Det trengs svar.',
        member: 'Gruppemedlem', answerFor: '{member}, {night}', noAnswer: 'Ikke svart', yes: 'Ja', maybe: 'Kanskje', no: 'Nei',
        counts: 'Svar', count: '{yes} ja, {maybe} kanskje, {no} nei, {open} har ikke svart', table: 'Svar per gruppemedlem og dato',
        choose: 'Velg', chooseNight: 'Velg {night}', chosen: 'Valgt', chosenNight: 'Valgt kveld: {night}', planRun: 'Planlegg denne turen', startSupplyDrive: 'Start en innsamling',
        noMembers: 'Det er ingen gruppemedlemmer ennå.', addMembers: 'Legg til gruppemedlemmer',
        question: 'Spørsmål til gruppen', copy: 'Kopier spørsmålet', copied: 'Spørsmålet er kopiert.',
        copyFailed: 'Kunne ikke kopiere. Marker teksten i forhåndsvisningen for å kopiere den.',
        questionTitle: 'Hvilken raidkveld passer for deg?', questionEnd: 'Svar ja, kanskje eller nei for hver kveld.',
        remove: 'Fjern avstemningen', confirmRemoveTitle: 'Fjerne denne avstemningen?', confirmRemove: 'Svarene fjernes sammen med avstemningen.',
    },
});
