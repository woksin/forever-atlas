// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { AddonExportForm } from '../Export/AddonExportForm';
import { downloadAddonExport } from '../Export/downloadAddonExport';

const tooltipPricesText = defineTranslations('en', {
    title: 'Market price tooltip cache',
    description: 'Download the latest asks from your own scans for watchlist, held, goal and restock items in the selected character’s market. Keep this file private. Write it with Connector, then reload the game manually.',
    download: 'Download tooltip prices JSON',
    failure: 'Could not download tooltip prices. Check that the local app is running and try again.',
    refused: 'The tooltip price export was refused. Check the imported character, its market details and the local addon key.',
}, {
    nb: {
        title: 'Hurtiglager for markedspriser i verktøytips',
        description: 'Last ned de nyeste prisene fra dine egne skanninger for gjenstander på overvåkingslisten, i beholdningen, i mål og til lagerpåfylling i den valgte karakterens marked. Hold filen privat. Skriv den med Connector, og last deretter spillet på nytt manuelt.',
        download: 'Last ned priser til verktøytips som JSON',
        failure: 'Kunne ikke laste ned priser til verktøytips. Sjekk at den lokale appen kjører, og prøv igjen.',
        refused: 'Eksporten av priser til verktøytips ble avvist. Sjekk den importerte karakteren, markedsopplysningene og den lokale addonnøkkelen.',
    },
});

export const TooltipPricesDownload = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(tooltipPricesText);
    return <AddonExportForm workspaceId={workspaceId}
        title={text.title}
        description={text.description}
        downloadLabel={text.download}
        failureMessage={text.failure}
        download={(characterId, characterKey, signal) => downloadAddonExport(
            '/api/addon/tooltip-prices/export', text.title, 'tooltip-prices', text.refused,
            { workspaceId: workspaceId.toString(), characterId, characterKey }, signal
        )} />;
};
