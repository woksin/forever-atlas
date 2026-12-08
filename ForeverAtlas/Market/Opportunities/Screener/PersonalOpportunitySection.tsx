// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useEffect, useState } from 'react';
import { QueryState } from '../../../Design/QueryState';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { auctionAssumptionText } from '../../Selling/Assumptions/auctionAssumptionText';
import { PersonalOpportunities } from '../Ranking/Ranking';
import { opportunitiesText } from '../opportunitiesText';
import { OpportunityEvidenceDrawer } from './OpportunityEvidenceDrawer';
import { useOpportunityFormat } from './useOpportunityFormat';
import '../opportunities.css';

export const PersonalOpportunitySection = ({ workspaceId, marketKey }: { workspaceId: Guid; marketKey: string }) => {
    const text = useTranslation(opportunitiesText);
    const personal = text.personal;
    const { label: feeAssumption } = useTranslation(auctionAssumptionText);
    const { copper, format, itemLabel, label } = useOpportunityFormat();
    const request = { workspaceId, marketKey };
    const [result, refresh] = PersonalOpportunities.use(request);
    const [opened, setOpened] = useState<string>();
    const [now, setNow] = useState(Date.now);
    const rows = result.data?.rows ?? [];
    const current = rows.find(row => row.id === opened);
    const expires = rows.reduce((earliest, row) => row.candidate.isFixture ? earliest :
        Math.min(earliest, new Date(row.candidate.evidence.validUntil).getTime()), Infinity);
    useEffect(() => {
        setNow(Date.now());
        if (!Number.isFinite(expires)) return;
        const timer = window.setTimeout(() => setNow(Date.now()), Math.max(0, expires - Date.now()));
        return () => window.clearTimeout(timer);
    }, [expires]);
    const stale = now >= expires;
    const reason = result.data?.reason;

    return <div className='opportunities-stack opportunities-stack--loose'>
        <p className='opportunities-text'>{personal.objective}</p>
        {rows.some(row => row.scenarios && !row.candidate.isFixture) && <span className='opportunities-caption'>{feeAssumption}</span>}
        <div className='opportunities-row'>
            <p className='opportunities-text'>{personal.spendable}: {copper(result.data?.spendableCopper)}</p>
            <Button disabled={result.isPerforming} onClick={() => { setOpened(undefined); refresh(request); }}>{text.refresh}</Button>
        </div>
        <QueryState {...result} hasData={result.hasData}>
            {reason ? <div role='alert'><Message severity='warn' text={label(text.reasons, reason)} live={false} /></div> : <>
                {result.data?.truncated && <div role='alert'><Message severity='info' text={personal.truncated} live={false} /></div>}
                {stale ? <div role='alert'><Message severity='warn' text={text.reasons.ExpiredEvidence} live={false} /></div> :
                    !rows.some(row => row.selection != null) && <div role='alert'><Message severity='info' text={personal.noAction} live={false} /></div>}
            </>}
            {!!rows.length && <NativeCardTable aria-label={personal.title} layout='scroll' regionClassName='opportunities-region--bounded'>
                <thead><tr>{[text.item, text.strategy, personal.required, personal.rank, personal.portfolio, text.evidence].map(column =>
                    <th key={column} scope='col'>{column}</th>)}</tr></thead>
                <tbody>{rows.map(row => <tr key={row.id}>
                    <th scope='row'>{itemLabel(row.candidate)}</th>
                    <td>{label(personal.strategies, row.strategy)}
                        {row.characterName && <span className='opportunities-caption'>{row.characterName}</span>}
                        {row.units != null && <span className='opportunities-caption'>{personal.units}: {format.number(row.units)}</span>}
                    </td>
                    <td className='opportunities-number'>{copper(row.requiredCopper)}</td>
                    <td className='opportunities-number'>{stale || row.rank == null ? text.unknown : `${format.number(row.rank)} · ${copper(row.scoreCopper)}`}</td>
                    <td>{stale ? text.statuses.Stale : row.selection != null
                        ? format.fill(personal.selected, { number: row.selection }) : label(personal.exclusions, row.exclusion)}</td>
                    <td><Button size='small' disabled={result.isPerforming} onClick={() => setOpened(row.id)}>{text.evidence}</Button></td>
                </tr>)}</tbody>
            </NativeCardTable>}
        </QueryState>
        {current && <OpportunityEvidenceDrawer workspaceId={workspaceId} marketKey={marketKey} candidateId={current.candidate.id}
            personalResult={current} portfolioStale={stale} onClose={() => setOpened(undefined)} />}
    </div>;
};
