import { useState } from 'react';
import { FoldedSection } from '../../../Design/FoldedSection';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { GatheringNodesInWorkspace } from './GatheringNodes';
import { gatheringNodeText } from './gatheringNodeText';
import './GatheringNodePanel.css';

export const GatheringNodePanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = GatheringNodesInWorkspace.use({ workspaceId });
    const text = useTranslation(gatheringNodeText);
    const format = useMessageFormat();
    const item = ({ itemId, quantity }: { itemId: number; quantity: number }) => format.fill(text.item, { id: itemId, count: quantity });
    const [choice, setChoice] = useState<boolean>();
    const problem = !query.isAuthorized || (query.isReady && !query.isPerforming && !query.isSuccess);
    return <FoldedSection title={text.title} level='h2' choice={choice} onChoose={setChoice} sign={problem ? 'problem' : undefined}>
        <p className='gathering-node__text'>{text.caveat}</p>
        <QueryState {...query} hasData={query.hasData} isEmpty={!query.data.length} emptyMessage={text.empty}>
            {query.data.map(zone => <details key={zone.zone} className='gathering-node__zone'>
                <summary className='gathering-node__summary'>{zone.zone} · {format.fill(text.density, { receipts: zone.receipts, spots: zone.spots.length })}</summary>
                <div className='gathering-node__details'>
                    <p className='gathering-node__text'>{zone.yield.map(item).join(' · ')}</p>
                    <p className='gathering-node__text'>{zone.spots.map(spot => format.fill(text.spot, {
                        map: spot.mapId, x: spot.x / 2, y: spot.y / 2, receipts: spot.receipts,
                    })).join(' · ') || text.noSpot}</p>
                    {zone.recent.map(({ receipt, characterName, sessionStartedAt }) => <p className='gathering-node__text' key={receipt.id}>
                        {characterName} · {receipt.nodeName ?? text.unknownNode} · {receipt.kind === 'herb' || receipt.kind === 'ore' || receipt.kind === 'skinning' ? text[receipt.kind] : receipt.kind} · {format.instant(receipt.at)}
                        {' · '}{receipt.items.map(item).join(' · ')}
                        {' · '}{sessionStartedAt ? format.fill(text.session, { at: format.instant(sessionStartedAt) }) : text.noSession}
                    </p>)}
                </div>
            </details>)}
        </QueryState>
    </FoldedSection>;
};
