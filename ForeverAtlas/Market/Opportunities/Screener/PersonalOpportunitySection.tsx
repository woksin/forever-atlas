// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, Paper, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import { QueryState } from '../../../Design/QueryState';
import { scrollTableSx } from '../../../Design/responsive';
import { auctionAssumptionText } from '../../Selling/Assumptions/auctionAssumptionText';
import { PersonalOpportunities } from '../Ranking/Ranking';
import { opportunitiesText } from '../opportunitiesText';
import { OpportunityEvidenceDrawer } from './OpportunityEvidenceDrawer';
import { useOpportunityFormat } from './useOpportunityFormat';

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

    return <Stack spacing={2} sx={{ minWidth: 0 }}>
        <Typography variant='body2'>{personal.objective}</Typography>
        {rows.some(row => row.scenarios && !row.candidate.isFixture) && <Typography variant='caption'>{feeAssumption}</Typography>}
        <Stack direction='row' alignItems='center' gap={1} flexWrap='wrap'>
            <Typography>{personal.spendable}: {copper(result.data?.spendableCopper)}</Typography>
            <Button disabled={result.isPerforming} onClick={() => { setOpened(undefined); refresh(request); }}>{text.refresh}</Button>
        </Stack>
        <QueryState {...result}>
            {reason ? <Alert severity='warning'>{label(text.reasons, reason)}</Alert> : <>
                {result.data?.truncated && <Alert severity='info'>{personal.truncated}</Alert>}
                {stale ? <Alert severity='warning'>{text.reasons.ExpiredEvidence}</Alert> :
                    !rows.some(row => row.selection != null) && <Alert severity='info'>{personal.noAction}</Alert>}
            </>}
            {!!rows.length && <TableContainer component={Paper} variant='outlined' tabIndex={0} aria-label={personal.title} sx={{ maxHeight: 640 }}>
                <Table stickyHeader size='small' sx={scrollTableSx}>
                    <TableHead><TableRow>{[text.item, text.strategy, personal.required, personal.rank, personal.portfolio, text.evidence].map(column =>
                        <TableCell key={column}>{column}</TableCell>)}</TableRow></TableHead>
                    <TableBody>{rows.map(row => <TableRow key={row.id}>
                        <TableCell component='th' scope='row'>{itemLabel(row.candidate)}</TableCell>
                        <TableCell>{label(personal.strategies, row.strategy)}
                            {row.characterName && <Typography variant='caption' display='block'>{row.characterName}</Typography>}
                            {row.units != null && <Typography variant='caption' display='block'>{personal.units}: {format.number(row.units)}</Typography>}
                        </TableCell>
                        <TableCell>{copper(row.requiredCopper)}</TableCell>
                        <TableCell>{stale || row.rank == null ? text.unknown : `${format.number(row.rank)} · ${copper(row.scoreCopper)}`}</TableCell>
                        <TableCell>{stale ? text.statuses.Stale : row.selection != null
                            ? format.fill(personal.selected, { number: row.selection }) : label(personal.exclusions, row.exclusion)}</TableCell>
                        <TableCell><Button size='small' disabled={result.isPerforming} onClick={() => setOpened(row.id)}>{text.evidence}</Button></TableCell>
                    </TableRow>)}</TableBody>
                </Table>
            </TableContainer>}
        </QueryState>
        {current && <OpportunityEvidenceDrawer workspaceId={workspaceId} marketKey={marketKey} candidateId={current.candidate.id}
            personalResult={current} portfolioStale={stale} onClose={() => setOpened(undefined)} />}
    </Stack>;
};
