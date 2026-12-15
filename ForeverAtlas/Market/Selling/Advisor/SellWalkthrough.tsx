// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useSellLabels } from '../useSellLabels';
import { SellAdvice } from './Advisor';
import { SellDecision } from './SellDecision';
import { lowPriceShare, skip, walkthrough, type WalkthroughStep } from './sellWalkthrough';
import '../Selling.css';

const keyOf = (row: SellAdvice) => `${row.characterId}:${row.location}:${row.stackNumber}:${row.itemId}`;

const stepOf = (row: SellAdvice): WalkthroughStep | undefined => {
    if (row.decision === SellDecision.vendor) return { key: keyOf(row), action: 'vendor', usualUnitCopper: row.auction?.referenceCopper };
    // A posting rule that holds the stack has no price to post at, so it is not a step.
    const planned = row.posting ? row.posting.unitCopper : row.auctionUnitCopper;
    if (row.decision !== SellDecision.post || planned == null) return undefined;
    return { key: keyOf(row), action: 'post', plannedUnitCopper: planned, usualUnitCopper: row.auction?.referenceCopper };
};

/** One card at a time over the advised post or vendor stacks, in the order the advisor lists them. Progress lives in this view only. */
export const SellWalkthrough = ({ rows }: { rows: SellAdvice[] }) => {
    const { text, format, copper, locationLabel } = useSellLabels();
    const copy = text.walkthrough;
    const [open, setOpen] = useState(false);
    const [done, setDone] = useState<ReadonlySet<string>>(new Set());
    const [skipped, setSkipped] = useState<string[]>([]);
    const byKey = useMemo(() => new Map(rows.map(row => [keyOf(row), row])), [rows]);
    const steps = useMemo(() => rows.flatMap(row => stepOf(row) ?? []), [rows]);
    const walk = walkthrough(steps, done, skipped);
    if (steps.length === 0) return null;

    const row = walk.current ? byKey.get(walk.current.key) : undefined;
    const finish = (key: string) => setDone(previous => new Set(previous).add(key));
    const label = (step: WalkthroughStep) => {
        const item = byKey.get(step.key);
        return `${item?.itemName} ×${item?.quantity}`;
    };

    return <section className='sell-section' aria-label={copy.title}>
        <h3 className='sell-title'>{copy.title}</h3>
        {!open && <Button variant='outline' onClick={() => setOpen(true)}>{format.fill(copy.start, { count: steps.length })}</Button>}
        {open && <>
            <p className='sell-caption' aria-live='polite'>{walk.current ? format.fill(copy.progress, { position: walk.position, total: walk.total }) : copy.finished}</p>
            {walk.current && row && <article className='sell-section'>
                <h4 className='sell-title'>{label(walk.current)}</h4>
                <span className='sell-caption'>{row.characterName} · {locationLabel(row.location)}</span>
                <p className='sell-text'><strong>{walk.current.action === 'vendor'
                    ? format.fill(copy.vendor, { price: copper(row.vendor?.unitCopper) })
                    : format.fill(copy.post, { price: copper(walk.current.plannedUnitCopper) })}</strong></p>
                {row.reasons.length > 0 && <p className='sell-text'>{row.reasons.join(' ')}</p>}
                {walk.lowPrice && <div role='alert'><Message severity='warn' live={false}
                    text={format.fill(copy.lowPrice, { planned: copper(walk.current.plannedUnitCopper), usual: copper(walk.current.usualUnitCopper), percent: Math.round(lowPriceShare * 100) })} /></div>}
                <div className='sell-form sell-form--row'>
                    <Button onClick={() => finish(walk.current!.key)}>{copy.done}</Button>
                    <Button variant='outline' disabled={walk.upcoming.length === 0} onClick={() => setSkipped(previous => skip(previous, walk.current!.key))}>{copy.skip}</Button>
                </div>
            </article>}
            {walk.upcoming.length > 0 && <details>
                <summary>{format.fill(copy.upcoming, { count: walk.upcoming.length })}</summary>
                <ol>{walk.upcoming.map(step => <li key={step.key}>{label(step)}</li>)}</ol>
            </details>}
            <p className='sell-caption'>{format.fill(copy.thresholdNote, { percent: Math.round(lowPriceShare * 100) })}</p>
            <Button variant='outline' onClick={() => { setOpen(false); setDone(new Set()); setSkipped([]); }}>{copy.close}</Button>
        </>}
    </section>;
};
