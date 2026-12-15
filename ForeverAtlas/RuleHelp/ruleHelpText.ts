// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const ruleHelpText = defineTranslations('en', {
    helpLabel: 'What does Atlas assume about {rule}?',
    unverified: 'Unverified on this server. No confirmed fact backs this assumption yet.',
    checked: 'Last checked {date}.',
    build: 'The Forever build checked against is not recorded on the fact.',
    openFacts: 'Open the verified facts',
    rules: {
        'instance-entry-cap': {
            name: 'Instance entry cap',
            assumes: 'Atlas assumes a limit on how many new instances one account can enter per hour. Next-slot figures are estimates from the entries it has seen, not a promise.',
        },
        'mail-return-time': {
            name: 'Mail return time',
            assumes: 'Atlas assumes unclaimed mail is returned or lost a fixed number of days after it arrived. Expiry times are worked out from the mailbox as last seen.',
        },
        'cooldown-types': {
            name: 'Cooldown types',
            assumes: 'Atlas assumes a cooldown either counts down on its own timer or resets at a fixed time. Ready times follow from the cooldown as last observed.',
        },
        'auction-duration-deposit': {
            name: 'Auction duration and deposit',
            assumes: 'Atlas assumes a listing runs for one of a few set durations and that its deposit depends on the item and the duration. Your own typed values and recorded sales take precedence.',
        },
        resets: {
            name: 'Resets',
            assumes: 'Atlas assumes weekly and daily resets happen at a fixed time for your region. Dates shown for them are projections from that assumption.',
        },
    },
}, {
    nb: {
        helpLabel: 'Hva antar Atlas om {rule}?',
        unverified: 'Ikke bekreftet på denne serveren. Ingen bekreftet fakta støtter denne antakelsen ennå.',
        checked: 'Sist kontrollert {date}.',
        build: 'Forever-versjonen det ble kontrollert mot er ikke registrert på faktaen.',
        openFacts: 'Åpne de bekreftede faktaene',
        rules: {
            'instance-entry-cap': {
                name: 'Grense for innganger til instanser',
                assumes: 'Atlas antar at en konto har en grense for hvor mange nye instanser den kan gå inn i per time. Tall for neste ledige plass er anslag fra innganger Atlas har sett, ikke en garanti.',
            },
            'mail-return-time': {
                name: 'Tid før post returneres',
                assumes: 'Atlas antar at upåhentet post returneres eller går tapt et fast antall dager etter at den kom. Utløpstider regnes ut fra postkassen slik den sist ble sett.',
            },
            'cooldown-types': {
                name: 'Typer nedkjøling',
                assumes: 'Atlas antar at en nedkjøling enten teller ned på egen timer eller nullstilles på et fast tidspunkt. Klartidspunkt følger av nedkjølingen slik den sist ble observert.',
            },
            'auction-duration-deposit': {
                name: 'Auksjonsvarighet og depositum',
                assumes: 'Atlas antar at en oppføring varer i én av noen få faste varigheter og at depositumet avhenger av gjenstanden og varigheten. Verdiene du selv skriver inn og registrerte salg har forrang.',
            },
            resets: {
                name: 'Nullstillinger',
                assumes: 'Atlas antar at ukentlige og daglige nullstillinger skjer på et fast tidspunkt for din region. Datoene som vises er framskrivninger fra denne antakelsen.',
            },
        },
    },
});
