// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Box, Button, Typography } from '@mui/material';
import { useId, useState } from 'react';
import { CompletenessChip } from '../../../Design/CompletenessChip';
import { designText } from '../../../Design/designText';
import { formatRange } from '../../../Design/evidence';
import { formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { WithGlossary } from '../../../Glossary/GlossaryHint';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { type ItemStock, type StockObservation, type StockPosition, StockForItem } from './Claims';
import { stockText } from './stockText';

const label = (labels: Record<string, string>, key: string) => Object.prototype.hasOwnProperty.call(labels, key) ? labels[key] : key;

// A stale high endpoint is a last-seen estimate, not a bound on physical stock.
export const freeLabel = (position: StockPosition, text: ReturnType<typeof stockText.forLocale>, format: ReturnType<typeof useMessageFormat>) => {
    if (position.freeMinimum == null) return text.unknown;
    const low = format.number(position.freeMinimum);
    if (position.freeMaximum == null) return format.fill(text.openRange, { low });
    const range = formatRange(low, format.number(position.freeMaximum), format.locale);
    return position.isEstimate ? format.fill(text.estimate, { range }) : range;
};

const Shortfall = ({ position }: { position: StockPosition }) => {
    const text = useTranslation(stockText);
    const format = useMessageFormat();
    const observedDeficit = position.observedDeficit ?? 0;
    const freshDeficit = position.freshDeficit ?? 0;
    return <>
        {observedDeficit > 0 && <Typography variant='caption' color='warning.main' display='block'>
            {format.fill(position.isEstimate ? text.observedShortfall : text.overClaimed, { quantity: observedDeficit })}
        </Typography>}
        {position.isEstimate && freshDeficit > observedDeficit &&
            <Typography variant='caption' color='warning.main' display='block'>
                {format.fill(text.freshShortfall, { quantity: freshDeficit })}
            </Typography>}
    </>;
};

const saleWarning = (position: StockPosition, sellQuantity: number | undefined, text: ReturnType<typeof stockText.forLocale>) => {
    if (position.isKeepListed) return text.neverSell;
    if (sellQuantity != null && position.countedClaims > 0 && sellQuantity > (position.freeMinimum ?? 0)) return text.stackWarning;
    return text.checkBeforeSelling;
};

export const StockSummary = ({ position, sellQuantity }: { position: StockPosition; sellQuantity?: number }) => {
    const text = useTranslation(stockText);
    const format = useMessageFormat();
    const quantity = freeLabel(position, text, format);
    const summary = <Typography variant='body2' component='span'>{format.fill(text.free, { quantity })}</Typography>;
    return <Box>
        {position.isEstimate && position.freeMinimum != null ? <WithGlossary term='estimate'>{summary}</WithGlossary> : summary}
        <Shortfall position={position} />
        {position.hasClaims && <Typography variant='caption' color='warning.main' display='block'>
            {saleWarning(position, sellQuantity, text)}
        </Typography>}
    </Box>;
};

export const ClaimList = ({ claims }: { claims: ItemStock['claims'] }) => {
    const text = useTranslation(stockText);
    const format = useMessageFormat();
    if (!claims.length) return <Typography variant='body2'>{text.noClaims}</Typography>;
    return <Box component='ul' sx={{ m: 0, pl: 2.5 }}>
        {claims.map((claim, index) => <Typography key={index} component='li' variant='body2'>
            {[label(text.sources, claim.source), claim.name, claim.owners.join(', ')].filter(Boolean).join(' · ')}{' — '}
            {claim.quantity == null ? text.noQuantity : format.fill(text.quantity, { quantity: claim.quantity, counted: claim.countedQuantity })}
        </Typography>)}
    </Box>;
};

const observationAge = (holding: StockObservation, evidence: ReturnType<typeof designText.forLocale>['evidence'],
    format: ReturnType<typeof useMessageFormat>) => {
    if (!holding.observedAt) return evidence.neverObserved;
    return format.fill(evidence.observed, { time: formatRelative(holding.observedAt, new Date(), format.locale) });
};

export const HoldingList = ({ holdings }: { holdings: ItemStock['holdings'] }) => {
    const text = useTranslation(stockText);
    const { evidence } = useTranslation(designText);
    const format = useMessageFormat();
    if (!holdings.length) return <Typography variant='body2'>{text.noHoldings}</Typography>;
    return <Box component='ul' sx={{ m: 0, pl: 2.5 }}>
        {holdings.map(holding => <Box key={`${holding.characterId}:${holding.location}`} component='li' sx={{ my: 0.5 }}>
            <Typography variant='body2' component='span'>
                {holding.characterName} · {label(text.locations, holding.location)} · {holding.quantity == null ? evidence.unknown : format.number(holding.quantity)}
                {' · '}{observationAge(holding, evidence, format)}
                {holding.knowledge === 'stale' && ` · ${evidence.stale}`}
                {holding.knowledge === 'unknown' && holding.observedAt && ` · ${evidence.unknown}`}
                {!holding.countsTowardsStock && ` · ${text.excluded}`}{' '}
            </Typography>
            <CompletenessChip completeness={holding.completeness} />
        </Box>)}
    </Box>;
};

interface StockRequest { workspaceId: Guid; itemId: number }

const LoadedStock = ({ workspaceId, itemId }: StockRequest) => {
    const text = useTranslation(stockText);
    const { evidence } = useTranslation(designText);
    const format = useMessageFormat();
    const [result] = StockForItem.use({ workspaceId, itemId });
    const stock = result.data;
    return <QueryState {...result}>
        {stock?.itemId === itemId && stock.workspaceId?.toString() === workspaceId.toString() ? <>
            {stock.isDemo && <Typography variant='caption'>{evidence.demo}</Typography>}
            <Typography variant='body2'>{format.fill(text.totals, {
                held: stock.position.observedHeld == null ? evidence.unknown : format.number(stock.position.observedHeld),
                claimed: stock.position.countedClaims,
            })}</Typography>
            <Typography variant='subtitle2'>{text.claims}</Typography>
            <ClaimList claims={stock.claims} />
            <Typography variant='subtitle2'>{text.holdings}</Typography>
            <HoldingList holdings={stock.holdings} />
        </> : <Typography variant='body2'>{text.unavailable}</Typography>}
    </QueryState>;
};

export const StockDetails = ({ workspaceId, itemId, itemName }: StockRequest & { itemName: string }) => {
    const text = useTranslation(stockText);
    const format = useMessageFormat();
    const id = useId();
    const [open, setOpen] = useState(false);
    return <Box>
        <Button size='small' aria-expanded={open} aria-controls={id} onClick={() => setOpen(!open)}>
            {format.fill(open ? text.hideDetails : text.showDetails, { item: itemName })}
        </Button>
        <Box id={id} hidden={!open}>
            {open && <LoadedStock key={`${workspaceId}:${itemId}`} workspaceId={workspaceId} itemId={itemId} />}
        </Box>
    </Box>;
};
EOF