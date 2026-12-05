// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, MenuItem, Paper, Stack, Tab, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Tabs, TextField, Typography } from '@mui/material';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { QueryState } from '../../../Design/QueryState';
import { scrollTableSx } from '../../../Design/responsive';
import { priceGapLabPath } from '../Lab/PriceGapLab';
import { GenericOpportunitiesInMarket } from '../Candidates/Candidates';
import { PlanList } from '../Plans/PlanList';
import { opportunitiesText } from '../opportunitiesText';
import { OpportunityEvidenceDrawer } from './OpportunityEvidenceDrawer';
import { PersonalOpportunitySection } from './PersonalOpportunitySection';
import { useOpportunityFormat } from './useOpportunityFormat';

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
    const request = { workspaceId, marketKey, page, strategy: strategy || undefined, sort };
    const [result, refresh] = GenericOpportunitiesInMarket.when(!candidateId && !personal).use(candidateId || personal ? undefined : request);
    const data = result.data;
    const rows = data?.rows ?? [];
    const priceColumns = [text.ask, text.reference, text.buyout, text.depth, text.discount, text.gap];
    const columns = [text.item, text.strategy, ...priceColumns, text.observed, text.evidence];

    return <Box component='section' sx={{ display: 'grid', gap: 2, minWidth: 0 }}>
        <Stack direction='row' justifyContent='space-between' alignItems='center' gap={1} flexWrap='wrap'>
            <Typography variant='h2'>{text.title}</Typography>
            <Button component={Link} to={priceGapLabPath}>{text.lab}</Button>
        </Stack>
        <Alert severity='info'>{text.intro}</Alert>
        {!candidateId && <Tabs value={personal ? 1 : 0} onChange={(_, value: number) => setPersonal(value === 1)} aria-label={text.title}>
            <Tab label={text.personal.generic} id='opportunities-generic-tab' aria-controls='opportunities-panel' />
            <Tab label={text.personal.title} id='opportunities-personal-tab' aria-controls='opportunities-panel' />
        </Tabs>}
        {candidateId ? <OpportunityEvidenceDrawer workspaceId={workspaceId} marketKey={marketKey} candidateId={candidateId} expectedVersion={expectedVersion} /> :
            <Box role='tabpanel' id='opportunities-panel' aria-labelledby={personal ? 'opportunities-personal-tab' : 'opportunities-generic-tab'}
                sx={{ display: 'grid', gap: 2, minWidth: 0 }}>
                {personal ? <PersonalOpportunitySection key={`${workspaceId}/${marketKey}`} workspaceId={workspaceId} marketKey={marketKey} /> : <>
                    <Stack direction={{ xs: 'column', sm: 'row' }} alignItems={{ sm: 'center' }} gap={1}>
                        <TextField select size='small' label={text.strategy} value={strategy} disabled={result.isPerforming}
                            onChange={event => { setStrategy(event.target.value); setPage(0); }} sx={{ minWidth: 200 }}>
                            <MenuItem value=''>{text.all}</MenuItem>
                            {Object.entries(text.strategies).map(([value, name]) => <MenuItem key={value} value={value}>{name}</MenuItem>)}
                        </TextField>
                        <TextField select size='small' label={text.order} value={sort} disabled={result.isPerforming}
                            onChange={event => { setSort(event.target.value); setPage(0); }} sx={{ minWidth: 160 }}>
                            <MenuItem value='Newest'>{text.newest}</MenuItem>
                            <MenuItem value='Discount'>{text.discountOrder}</MenuItem>
                            <MenuItem value='Gap'>{text.gapOrder}</MenuItem>
                        </TextField>
                        <Button disabled={result.isPerforming} onClick={() => refresh(request)}>{text.refresh}</Button>
                    </Stack>
                    <QueryState {...result} isEmpty={result.hasData && !data?.reason && rows.length === 0} emptyMessage={text.empty}>
                        {data?.reason && <Alert severity='warning'>{label(text.reasons, data.reason)}</Alert>}
                        {rows.some(row => row.isFixture) && <Alert severity='warning'>{text.fixture}</Alert>}
                        {!!rows.length && <TableContainer component={Paper} variant='outlined' tabIndex={0} aria-label={text.title} sx={{ maxHeight: 640 }}>
                            <Table stickyHeader size='small' sx={scrollTableSx}>
                                <TableHead><TableRow>{columns.map((column, index) =>
                                    <TableCell key={column} align={index >= 2 && index < 2 + priceColumns.length ? 'right' : 'left'}>{column}</TableCell>)}</TableRow></TableHead>
                                <TableBody>{rows.map(row => <TableRow key={row.id}>
                                    <TableCell component='th' scope='row'>{itemLabel(row)}</TableCell>
                                    <TableCell>{label(text.strategies, row.strategy)}
                                        <Typography variant='caption' display='block' color='text.secondary'>{label(text.statuses, row.status)} · {label(text.reasons, row.reason)}</Typography>
                                    </TableCell>
                                    <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{ask(row.observedAsk)}</TableCell>
                                    <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{copper(row.referenceCopper)}</TableCell>
                                    <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{copper(row.acquisition?.buyoutCopper)}</TableCell>
                                    <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>
                                        {row.acquisition ? format.number(row.acquisition.units) : text.unknown}
                                    </TableCell>
                                    <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{percent(row.discountPercent)}</TableCell>
                                    <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{percent(row.acquisition?.gapPercent)}</TableCell>
                                    <TableCell>{format.instant(row.evidence.observedAt)}
                                        <Typography variant='caption' display='block' color='text.secondary'>{row.evidence.source}</Typography>
                                    </TableCell>
                                    <TableCell><Button component={Link} size='small' color='warning' disabled={result.isPerforming}
                                        to={`${opportunitiesPath}/${encodeURIComponent(row.id)}?v=${encodeURIComponent(row.version)}`}>{text.evidence}</Button></TableCell>
                                </TableRow>)}</TableBody>
                            </Table>
                        </TableContainer>}
                    </QueryState>
                    {(page > 0 || data?.hasMore) && <Stack direction='row' gap={1} alignItems='center' flexWrap='wrap'>
                        <Button disabled={result.isPerforming || page === 0} onClick={() => setPage(page - 1)}>{text.previous}</Button>
                        <Typography variant='body2' aria-live='polite'>{format.fill(text.page, { page: page + 1 })}</Typography>
                        <Button disabled={result.isPerforming || !data?.hasMore} onClick={() => setPage(page + 1)}>{text.next}</Button>
                    </Stack>}
                </>}
            </Box>}
        {!candidateId && <PlanList key={String(workspaceId)} workspaceId={workspaceId} />}
    </Box>;
};
