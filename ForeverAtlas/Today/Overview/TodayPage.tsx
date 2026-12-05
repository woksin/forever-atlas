// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Paper, Typography } from '@mui/material';
import { SummaryForWorkspace } from './Overview';
import { TodayAdvisor } from '../Advice/Current/TodayAdvisor';
import { RaidPrepTodaySignal } from '../../Progression/RaidPrep/Summary/RaidPrepTodaySignal';
import { DropAttemptsTodaySignal } from '../../Farming/DropAttempts/Tracking/DropAttemptsTodaySignal';
import { RestockTodaySignal } from '../../Inventory/Restock/Shortfall/RestockTodaySignal';
import { GoalTreeTodaySignal } from '../../Goals/Tree/GoalTreeTodaySignal';
import { GoalReachedRecorder } from '../../Goals/Milestones/Observing/GoalReachedRecorder';
import { MailRoutingTodaySignal } from '../../Inventory/MailRouting/WaitingPlans/MailRoutingTodaySignal';
import { StorageTodaySignal } from '../../Inventory/Storage/TodaySignal/StorageTodaySignal';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { QueryState } from '../../Design/QueryState';
import { formatCopper } from '../../Design/format';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { todayText } from '../todayText';

const MetricCard = ({ label, value, subtitle }: { label: string; value: ReactNode; subtitle: string }) => (
    <Paper variant='outlined' sx={{ p: { xs: 1.5, sm: 2 }, flex: '1 1 220px', minWidth: 0 }}>
        <Typography variant='overline' color='text.secondary'>{label}</Typography>
        <Typography variant='h4' component='div' sx={{ my: 0.5 }}>{value}</Typography>
        <Typography variant='body2' color='text.secondary'>{subtitle}</Typography>
    </Paper>
);

const EmptyState = () => {
    const { page } = useTranslation(todayText);
    return (
        <Paper variant='outlined' sx={{ p: 3 }}>
            <Typography sx={{ mb: 2 }}>{page.emptyMessage}</Typography>
            <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', '& > *': { flex: { xs: '1 1 100%', sm: '0 0 auto' } } }}>
                <Button variant='contained' component={RouterLink} to='/welcome?source=demo'>{page.loadDemo}</Button>
                <Button variant='outlined' component={RouterLink} to='/welcome'>{page.importExport}</Button>
            </Box>
        </Paper>
    );
};

export const TodayPage = () => {
    const { page, overview } = useTranslation(todayText);
    const format = useMessageFormat();
    const { selected, isLoading } = useSelectedWorkspace();
    const [summary] = SummaryForWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const data = summary.data;

    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2.5 }}>
            <Typography variant='h1' component='h1'>{page.title}</Typography>
            {!selected ? (isLoading ? <Typography color='text.secondary'>{page.loading}</Typography> : <EmptyState />) : (
                <QueryState isPerforming={summary.isPerforming} hasData={summary.hasData} isAuthorized={summary.isAuthorized} isSuccess={summary.isSuccess} isEmpty={!data || data.characterCount === 0} emptyMessage={<EmptyState />}>
                    {data && (
                        <>
                            <Box sx={{ display: 'flex', gap: { xs: 1.5, sm: 2 }, flexWrap: 'wrap' }}>
                                <MetricCard
                                    label={overview.liquidGold}
                                    value={data.observedLiquidCopper == null ? overview.unknown : formatCopper(data.observedLiquidCopper, format.locale)}
                                    subtitle={data.observedLiquidCopper == null ? overview.liquidUnknown : format.fill(overview.liquidSubtitle, { characters: data.characterCount, stale: data.staleCount })}
                                />
                                <MetricCard label={overview.characters} value={format.number(data.characterCount)} subtitle={overview.charactersSubtitle} />
                                <MetricCard label={overview.stale} value={format.number(data.staleCount)} subtitle={overview.staleSubtitle} />
                                <MetricCard label={overview.unknownBanks} value={format.number(data.charactersWithUnknownBank)} subtitle={overview.unknownBanksSubtitle} />
                            </Box>
                            <Alert severity='info' action={<Button size='small' color='inherit' component={RouterLink} to='/settings/coverage'>{page.coverageAction}</Button>}>{page.coverageNotice}</Alert>
                        </>
                    )}
                </QueryState>
            )}
            {selected && <RaidPrepTodaySignal key={selected.id.toString()} workspaceId={selected.id} />}
            {selected && <DropAttemptsTodaySignal key={`drops:${selected.id.toString()}`} workspaceId={selected.id} />}
            {selected && <RestockTodaySignal key={`restock:${selected.id.toString()}`} workspaceId={selected.id} />}
            {selected && <MailRoutingTodaySignal key={`mail-routing:${selected.id.toString()}`} workspaceId={selected.id} />}
            {selected && <StorageTodaySignal key={`storage:${selected.id.toString()}`} workspaceId={selected.id} />}
            {selected && <GoalTreeTodaySignal key={`goals:${selected.id.toString()}`} workspaceId={selected.id} />}
            {selected && <GoalReachedRecorder key={`goals-reached:${selected.id.toString()}`} workspaceId={selected.id} isDemo={selected.isDemo} />}
            {selected && <TodayAdvisor workspaceId={selected.id} />}
        </Box>
    );
};
