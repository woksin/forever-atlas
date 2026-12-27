// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const sendToGameText = defineTranslations('en', {
    title: 'Send to game',
    writes: 'Run this in a terminal in the folder where Connector is. Connector writes goals, targets, tooltip prices, farm pace and level splits for {name} to the addon.',
    replaces: 'It replaces the advice for the character you sent before.',
    reload: 'Log in or type /reload afterwards.',
    command: 'Command',
    copy: 'Copy command',
    copied: 'Copied.',
    copyFailed: 'Could not copy. Select the command and copy it yourself.',
    needs: 'Needs Connector and the Forever Atlas addon, both set up for this workspace.',
}, {
    nb: {
        title: 'Send til spillet',
        writes: 'Kjør dette i en terminal i mappen der Connector ligger. Connector skriver mål, gjenstander å skaffe, priser i verktøytips, farmetempo og nivåtider for {name} til addonen.',
        replaces: 'Rådene for karakteren du sendte sist, blir erstattet.',
        reload: 'Logg inn eller skriv /reload etterpå.',
        command: 'Kommando',
        copy: 'Kopier kommandoen',
        copied: 'Kopiert.',
        copyFailed: 'Kunne ikke kopiere. Merk kommandoen og kopier den selv.',
        needs: 'Krever Connector og Forever Atlas-addonen, begge satt opp for dette arbeidsområdet.',
    },
});
