// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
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
import '../../inventory.css';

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
        {observedDeficit > 0 && <span className='inventory-caption inventory-caption--block inventory-warning'>
            {format.fill(position.isEstimate ? text.observedShortfall : text.overClaimed, { quantity: observedDeficit })}
        </span>}
        {position.isEstimate && freshDeficit > observedDeficit &&
            <span className='inventory-caption inventory-caption--block inventory-warning'>
                {format.fill(text.freshShortfall, { quantity: freshDeficit })}
            </span>}
    </>;
};

const saleWarning = (position: StockPosition, sellQuantity: number | undefined, text: ReturnType<typeof stockText.forLocale>) => {
    if (position.isKeepListed) return text.neverSell;
    if (sellQuantity != null && position.countedClaims > 0 && sellQuantity > (position.freeMinimum ?? 0)) return text.stackWarning;
    return text.checkBeforeSelling;
};

/** The free-stock sentence, with its glossary hint when the number is an estimate. */
export const StockFree = ({ position }: { position: StockPosition }) => {
    const text = useTranslation(stockText);
    const format = useMessageFormat();
    const quantity = freeLabel(position, text, format);
    const summary = <span className='inventory-body'>{format.fill(text.free, { quantity })}</span>;
    return position.isEstimate && position.freeMinimum != null ? <WithGlossary term='estimate'>{summary}</WithGlossary> : summary;
};

/** Over-claim and claimed-stock warnings, for places that show the free-stock sentence elsewhere. */
export const StockWarnings = ({ position, sellQuantity }: { position: StockPosition; sellQuantity?: number }) => {
    const text = useTranslation(stockText);
    return <>
        <Shortfall position={position} />
        {position.hasClaims && <span className='inventory-caption inventory-caption--block inventory-warning'>
            {saleWarning(position, sellQuantity, text)}
        </span>}
    </>;
};

export const StockSummary = ({ position, sellQuantity }: { position: StockPosition; sellQuantity?: number }) => <div>
    <StockFree position={position} />
    <StockWarnings position={position} sellQuantity={sellQuantity} />
</div>;

export const ClaimList = ({ claims }: { claims: ItemStock['claims'] }) => {
    const text = useTranslation(stockText);
    const format = useMessageFormat();
    if (!claims.length) return <p className='inventory-body'>{text.noClaims}</p>;
    return <ul className='inventory-list'>
        {claims.map((claim, index) => <li key={index} className='inventory-body'>
            {[label(text.sources, claim.source), claim.name, claim.owners.join(', ')].filter(Boolean).join(' · ')}{' — '}
            {claim.quantity == null ? text.noQuantity : format.fill(text.quantity, { quantity: claim.quantity, counted: claim.countedQuantity })}
        </li>)}
    </ul>;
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
    if (!holdings.length) return <p className='inventory-body'>{text.noHoldings}</p>;
    return <ul className='inventory-list'>
        {holdings.map(holding => <li key={`${holding.characterId}:${holding.location}`} className='inventory-list__item'>
            <span className='inventory-body'>
                {holding.characterName} · {label(text.locations, holding.location)} · {holding.quantity == null ? evidence.unknown : format.number(holding.quantity)}
                {' · '}{observationAge(holding, evidence, format)}
                {holding.knowledge === 'stale' && ` · ${evidence.stale}`}
                {holding.knowledge === 'unknown' && holding.observedAt && ` · ${evidence.unknown}`}
                {!holding.countsTowardsStock && ` · ${text.excluded}`}{' '}
            </span>
            <CompletenessChip completeness={holding.completeness} />
        </li>)}
    </ul>;
};

interface StockRequest { workspaceId: Guid; itemId: number }

const LoadedStock = ({ workspaceId, itemId }: StockRequest) => {
    const text = useTranslation(stockText);
    const { evidence } = useTranslation(designText);
    const format = useMessageFormat();
    const [result] = StockForItem.use({ workspaceId, itemId });
    const stock = result.isReady && result.hasData ? result.data : undefined;
    return <QueryState {...result} hasData={result.hasData}>
        {stock?.itemId === itemId && stock.workspaceId?.toString() === workspaceId.toString() ? <>
            {stock.isDemo && <span className='inventory-caption inventory-caption--plain'>{evidence.demo}</span>}
            <p className='inventory-body'>{format.fill(text.totals, {
                held: stock.position.observedHeld == null ? evidence.unknown : format.number(stock.position.observedHeld),
                claimed: stock.position.countedClaims,
            })}</p>
            <h6 className='inventory-subtitle'>{text.claims}</h6>
            <ClaimList claims={stock.claims} />
            <h6 className='inventory-subtitle'>{text.holdings}</h6>
            <HoldingList holdings={stock.holdings} />
        </> : <p className='inventory-body'>{text.unavailable}</p>}
    </QueryState>;
};

export const StockDetails = ({ workspaceId, itemId, itemName }: StockRequest & { itemName: string }) => {
    const text = useTranslation(stockText);
    const format = useMessageFormat();
    const id = useId();
    const [open, setOpen] = useState(false);
    return <div>
        <Button size='small' variant='ghost' aria-expanded={open} aria-controls={id} onClick={() => setOpen(!open)}>
            {format.fill(open ? text.hideDetails : text.showDetails, { item: itemName })}
        </Button>
        <div id={id} hidden={!open}>
            {open && <LoadedStock key={`${workspaceId}:${itemId}`} workspaceId={workspaceId} itemId={itemId} />}
        </div>
    </div>;
};
