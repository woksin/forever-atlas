// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, Tabs } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { QueryState } from '../../../Design/QueryState';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { priceGapLabPath } from '../Lab/PriceGapLab';
import { GenericOpportunitiesInMarket } from '../Candidates/Candidates';
import { PlanList } from '../Plans/PlanList';
import { opportunitiesText } from '../opportunitiesText';
import { OpportunityEvidenceDrawer } from './OpportunityEvidenceDrawer';
import { PersonalOpportunitySection } from './PersonalOpportunitySection';
import { useOpportunityFormat } from './useOpportunityFormat';
import '../opportunities.css';

export const opportunitiesPath = '/market/opportunities';

interface OpportunityScreenerProps {
    workspaceId: Guid;
    marketKey: string;
    candidateId?: string;
    expectedVersion?: string;
}

export const OpportunityScreener = ({ workspaceId, marketKey, candidateId, expectedVersion }: OpportunityScreenerProps) => {
    const text = useTranslation(opportunitiesText);
    const { ask, copper, itemLabel, label, percent, format } = useOpportunityFormat();
    const [personal, setPersonal] = useState(false);
    const [page, setPage] = useState(0);
    const [strategy, setStrategy] = useState('');
    const [sort, setSort] = useState('Newest');
    const request = { workspaceId, marketKey, pageIndex: page, strategy: strategy || undefined, sort };
    const [result, refresh] = GenericOpportunitiesInMarket.when(!candidateId && !personal).use(candidateId || personal ? undefined : request);
    const data = result.data;
    const rows = data?.rows ?? [];
    const priceColumns = [text.ask, text.reference, text.buyout, text.depth, text.discount, text.gap];
    const columns = [text.item, text.strategy, ...priceColumns, text.observed, text.evidence];

    const strategyOptions = [{ value: '', label: text.all },
        ...Object.entries(text.strategies).map(([value, name]) => ({ value, label: name }))];
    const orderOptions = [
        { value: 'Newest', label: text.newest }, { value: 'Discount', label: text.discountOrder }, { value: 'Gap', label: text.gapOrder },
    ];
    const generic = <>
        <div className='opportunities-row opportunities-row--fields'>
            <LabeledDropdown label={text.strategy} value={strategy} disabled={result.isPerforming} options={strategyOptions} width='200px'
                onChange={value => { setStrategy(value); setPage(0); }} />
            <LabeledDropdown label={text.order} value={sort} disabled={result.isPerforming} options={orderOptions} width='160px'
                onChange={value => { setSort(value); setPage(0); }} />
            <Button disabled={result.isPerforming} onClick={() => refresh(request)}>{text.refresh}</Button>
        </div>
        <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && !data?.reason && rows.length === 0} emptyMessage={text.empty}>
            {data?.reason && <div role='alert'><Message severity='warn' text={label(text.reasons, data.reason)} live={false} /></div>}
            {rows.some(row => row.isFixture) && <div role='alert'><Message severity='warn' text={text.fixture} live={false} /></div>}
            {!!rows.length && <NativeCardTable aria-label={text.title} layout='scroll' regionClassName='opportunities-region--bounded'>
                <thead><tr>{columns.map((column, index) =>
                    <th key={column} scope='col' className={index >= 2 && index < 2 + priceColumns.length ? 'opportunities-align-end' : undefined}>{column}</th>)}</tr></thead>
                <tbody>{rows.map(row => <tr key={row.id}>
                    <th scope='row'>{itemLabel(row)}</th>
                    <td>{label(text.strategies, row.strategy)}
                        <span className='opportunities-caption opportunities-muted'>{label(text.statuses, row.status)} · {label(text.reasons, row.reason)}</span>
                    </td>
                    <td className='opportunities-align-end opportunities-number'>{ask(row.observedAsk)}</td>
                    <td className='opportunities-align-end opportunities-number'>{copper(row.referenceCopper)}</td>
                    <td className='opportunities-align-end opportunities-number'>{copper(row.acquisition?.buyoutCopper)}</td>
                    <td className='opportunities-align-end opportunities-number'>
                        {row.acquisition ? format.number(row.acquisition.units) : text.unknown}
                    </td>
                    <td className='opportunities-align-end opportunities-number'>{percent(row.discountPercent)}</td>
                    <td className='opportunities-align-end opportunities-number'>{percent(row.acquisition?.gapPercent)}</td>
                    <td>{format.instant(row.evidence.observedAt)}
                        <span className='opportunities-caption opportunities-muted'>{row.evidence.source}</span>
                    </td>
                    <td><Link aria-disabled={result.isPerforming || undefined} onClick={event => { if (result.isPerforming) event.preventDefault(); }}
                        to={`${opportunitiesPath}/${encodeURIComponent(row.id)}?v=${encodeURIComponent(row.version)}`}>{text.evidence}</Link></td>
                </tr>)}</tbody>
            </NativeCardTable>}
        </QueryState>
        {(page > 0 || data?.hasMore) && <div className='opportunities-row'>
            <Button disabled={result.isPerforming || page === 0} onClick={() => setPage(page - 1)}>{text.previous}</Button>
            <span aria-live='polite'>{format.fill(text.page, { page: page + 1 })}</span>
            <Button disabled={result.isPerforming || !data?.hasMore} onClick={() => setPage(page + 1)}>{text.next}</Button>
        </div>}
    </>;
    const tabs = [
        { id: 'generic', label: text.personal.generic, content: personal ? null : <div className='opportunities-section'>{generic}</div> },
        { id: 'personal', label: text.personal.title, content: personal
            ? <div className='opportunities-section'><PersonalOpportunitySection key={`${workspaceId}/${marketKey}`} workspaceId={workspaceId} marketKey={marketKey} /></div>
            : null },
    ];

    return <section className='opportunities-section'>
        <div className='opportunities-row opportunities-row--between'>
            <h2 className='opportunities-heading opportunities-heading--2'>{text.title}</h2>
            <Link to={priceGapLabPath}>{text.lab}</Link>
        </div>
        <div role='alert'><Message severity='info' text={text.intro} live={false} /></div>
        {candidateId
            ? <OpportunityEvidenceDrawer workspaceId={workspaceId} marketKey={marketKey} candidateId={candidateId} expectedVersion={expectedVersion} />
            : <Tabs aria-label={text.title} tabs={tabs} value={personal ? 'personal' : 'generic'} onChange={value => setPersonal(value === 'personal')} />}
        {!candidateId && <PlanList key={String(workspaceId)} workspaceId={workspaceId} />}
    </section>;
};
