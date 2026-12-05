// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Box, Paper, Stack, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import { QueryState } from '../../../Design/QueryState';
import { OpportunityChecklistDownload } from '../Checklist/OpportunityChecklistDownload';
import { opportunitiesText } from '../opportunitiesText';
import { useOpportunityFormat } from '../Screener/useOpportunityFormat';
import { PlanActions } from './PlanActions';
import { PlanLedgerDetails } from './Outcomes/PlanLedgerDetails';
import { OpportunityPlanState, PlansInWorkspace } from './Plans';

export const PlanList = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(opportunitiesText);
    const { copper, label, format } = useOpportunityFormat();
    const [result] = PlansInWorkspace.use({ workspaceId });
    const [now, setNow] = useState(Date.now);
    const rows = result.data ?? [];
    useEffect(() => {
        const timer = window.setInterval(() => setNow(Date.now()), 15_000);
        return () => window.clearInterval(timer);
    }, []);

    return <Stack component='section' gap={1}>
        <Typography variant='h3'>{text.plans.title}</Typography>
        <Typography variant='body2'>{text.plans.intro}</Typography>
        <QueryState {...result} isEmpty={result.hasData && rows.length === 0} emptyMessage={text.plans.empty}>
            {rows.map(plan => {
                const stale = plan.evidenceExpired || new Date(plan.validUntil).getTime() <= now;
                const state = plan.state === OpportunityPlanState.Abandoned ? text.plans.abandoned
                    : plan.state === OpportunityPlanState.Completed ? text.plans.completed : stale ? text.plans.stale : text.plans.saved;
                return <Paper key={String(plan.id)} variant='outlined' sx={{ p: 2 }}>
                    <Typography variant='h4'>{label(text.strategies, plan.scenario.strategy)}{plan.scenario.itemNumber == null ? '' :
                        ` · ${format.fill(text.itemNumber, { id: plan.scenario.itemNumber })}`}</Typography>
                    <Typography variant='body2'>{state} · {plan.scenario.marketKey} · {format.instant(plan.adoptedAt)}</Typography>
                    <Typography variant='body2'>{format.fill(text.plans.plannedBudget, { amount: copper(String(plan.goldBudgetCopper)) })}</Typography>
                    {plan.itemClaims.length > 0 && <Box component='ul'>
                        {plan.itemClaims.map(claim => <li key={`${claim.itemId}:${claim.characterId ?? ''}`}>
                            {format.fill(text.plans.claim, { id: claim.itemId, quantity: format.number(claim.quantity) })}
                        </li>)}
                    </Box>}
                    <PlanActions workspaceId={workspaceId} plan={plan} stale={stale} />
                    <PlanLedgerDetails workspaceId={workspaceId} planId={plan.id} />
                </Paper>;
            })}
        </QueryState>
        <OpportunityChecklistDownload workspaceId={workspaceId} />
    </Stack>;
};
