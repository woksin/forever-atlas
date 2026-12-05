import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Accordion, AccordionDetails, AccordionSummary, Stack, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { GatheringNodesInWorkspace } from './GatheringNodeQuery';
import { gatheringNodeText } from './gatheringNodeText';

export const GatheringNodePanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = GatheringNodesInWorkspace.use({ workspaceId });
    const text = useTranslation(gatheringNodeText);
    const format = useMessageFormat();
    const item = ({ itemId, quantity }: { itemId: number; quantity: number }) => format.fill(text.item, { id: itemId, count: quantity });
    return <section>
        <Typography variant='h6'>{text.title}</Typography>
        <Typography variant='body2'>{text.caveat}</Typography>
        <QueryState {...query} isEmpty={!query.data.length} emptyMessage={text.empty}>
            {query.data.map(zone => <Accordion key={zone.zone}>
                <AccordionSummary>{zone.zone} · {format.fill(text.density, { receipts: zone.receipts, spots: zone.spots.length })}</AccordionSummary>
                <AccordionDetails>
                    <Stack spacing={1}>
                        <Typography variant='body2'>{zone.yield.map(item).join(' · ')}</Typography>
                        <Typography variant='body2'>{zone.spots.map(spot => format.fill(text.spot, {
                            map: spot.mapId, x: spot.x / 2, y: spot.y / 2, receipts: spot.receipts,
                        })).join(' · ') || text.noSpot}</Typography>
                        {zone.recent.map(({ receipt, characterName, sessionStartedAt }) => <Typography variant='body2' key={receipt.id}>
                            {characterName} · {receipt.nodeName ?? text.unknownNode} · {text[receipt.kind]} · {format.instant(receipt.at)}
                            {' · '}{receipt.items.map(item).join(' · ')}
                            {' · '}{sessionStartedAt ? format.fill(text.session, { at: format.instant(sessionStartedAt) }) : text.noSession}
                        </Typography>)}
                    </Stack>
                </AccordionDetails>
            </Accordion>)}
        </QueryState>
    </section>;
};
