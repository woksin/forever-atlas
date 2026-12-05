// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';

const alsoOnText = defineTranslations('en', {
    title: 'Also on tooltip cache',
    description: 'Download recent observations from other characters on the selected character’s account. Keep this file private. Write it with Connector, then reload the game manually.',
    label: 'Download alt holdings JSON',
    failure: 'Could not download alt holdings. Check that the local app is running and try again.',
    refused: 'The alt holdings export was refused. Check the character and local addon key.',
}, {
    nb: {
        title: 'Hurtiglager for «Også hos» i verktøytips',
        description: 'Last ned nyere observasjoner fra andre karakterer på samme konto som den valgte karakteren. Hold filen privat. Skriv den med Connector, og last deretter spillet på nytt manuelt.',
        label: 'Last ned beholdning hos andre karakterer som JSON',
        failure: 'Kunne ikke laste ned beholdningen. Sjekk at den lokale appen kjører, og prøv igjen.',
        refused: 'Eksporten ble avvist. Sjekk karakteren og den lokale addonnøkkelen.',
    },
});

export const AlsoOnDownload = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(alsoOnText);
    return <AddonExportForm workspaceId={workspaceId}
        title={text.title}
        description={text.description}
        downloadLabel={text.label}
        failureMessage={text.failure}
        download={(characterId, characterKey, signal) => downloadAddonExport(
            '/api/inventory/also-on/export', text.title, 'also-on', text.refused,
            { workspaceId: workspaceId.toString(), characterId, characterKey }, signal
        )} />;
};
