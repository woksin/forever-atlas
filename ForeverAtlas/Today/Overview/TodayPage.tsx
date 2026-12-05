// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { Alert, Box, Button, Paper, Typography } from '@mui/material';
import { SummaryForWorkspace } from './Overview';
import { TodayAdvisor } from '../Advice/Current/TodayAdvisor';
import { RaidPrepTodaySignal } from '../../Progression/RaidPrep/Summary/RaidPrepTodaySignal';
import { DropAttemptsTodaySignal } from '../../Farming/DropAttempts/Tracking/DropAttemptsTodaySignal';
import { RestockTodaySignal } from '../../Inventory/Restock/Shortfall/RestockTodaySignal';
import { MailRoutingTodaySignal } from '../../Inventory/MailRouting/WaitingPlans/MailRoutingTodaySignal';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { QueryState } from '../../Design/QueryState';
import { formatCopper } from '../../Design/format';

const MetricCard = ({ label, value, subtitle }: { label: string; value: ReactNode; subtitle: string }) => (
    <Paper variant='outlined' sx={{ p: 2, flex: '1 1 220px' }}>
        <Typography variant='overline' color='text.secondary'>{label}</Typography>
        <Typography variant='h4' component='div' sx={{ my: 0.5 }}>{value}</Typography>
        <Typography variant='body2' color='text.secondary'>{subtitle}</Typography>
    </Paper>
);

const EmptyState = () => (
    <Paper variant='outlined' sx={{ p: 3 }}>
        <Typography sx={{ mb: 2 }}>No characters have been observed yet. Load the demo workspace or import a SavedVariables export.</Typography>
        <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
            <Button variant='contained' component={RouterLink} to='/welcome?source=demo'>Load demo workspace</Button>
            <Button variant='outlined' component={RouterLink} to='/welcome'>Import SavedVariables</Button>
        </Box>
    </Paper>
);

export const TodayPage = () => {
    const { selected, isLoading } = useSelectedWorkspace();
    const [summary] = SummaryForWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const data = summary.data;

    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2.5 }}>
            <Typography variant='h1' component='h1'>Your command center</Typography>
            {!selected ? (isLoading ? <Typography color='text.secondary'>Loading…</Typography> : <EmptyState />) : (
                <QueryState isPerforming={summary.isPerforming} hasData={summary.hasData} isAuthorized={summary.isAuthorized} isSuccess={summary.isSuccess} isEmpty={!data || data.characterCount === 0} emptyMessage={<EmptyState />}>
                    {data && (
                        <>
                            <Box sx={{ display: 'flex', gap: 2, flexWrap: 'wrap' }}>
                                <MetricCard
                                    label='Observed liquid gold'
                                    value={data.observedLiquidCopper == null ? 'Unknown' : formatCopper(data.observedLiquidCopper)}
                                    subtitle={data.observedLiquidCopper == null ? 'Unknown — no complete currency section' : `${data.characterCount} characters · ${data.staleCount} stale`}
                                />
                                <MetricCard label='Characters' value={data.characterCount} subtitle='Observed in this workspace' />
                                <MetricCard label='Stale characters' value={data.staleCount} subtitle='Last observed more than 7 days ago' />
                                <MetricCard label='Unknown banks' value={data.charactersWithUnknownBank} subtitle='Bank never observed' />
                            </Box>
                            <Alert severity='info' action={<Button size='small' color='inherit' component={RouterLink} to='/settings/coverage'>Data coverage</Button>}>Unopened banks and unknown sections stay unknown.</Alert>
                        </>
                    )}
                </QueryState>
            )}
            {selected && <RaidPrepTodaySignal key={selected.id.toString()} workspaceId={selected.id} />}
            {selected && <DropAttemptsTodaySignal key={`drops:${selected.id.toString()}`} workspaceId={selected.id} />}
            {selected && <RestockTodaySignal key={`restock:${selected.id.toString()}`} workspaceId={selected.id} />}
            {selected && <MailRoutingTodaySignal key={`mail-routing:${selected.id.toString()}`} workspaceId={selected.id} />}
            {selected && <TodayAdvisor workspaceId={selected.id} />}
        </Box>
    );
};
