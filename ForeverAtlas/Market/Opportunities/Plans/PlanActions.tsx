// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Button, Stack } from '@mui/material';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { opportunitiesText } from '../opportunitiesText';
import { AbandonOpportunityPlan } from './Abandoning/Abandoning';
import { CompleteOpportunityPlan } from './Completing/Completing';
import { MarkOpportunityPlanStale } from './Expiring/Expiring';
import { OpportunityPlanState, type OpportunityPlans } from './Plans';

export const PlanActions = ({ workspaceId, plan, stale }: { workspaceId: Guid; plan: OpportunityPlans; stale: boolean }) => {
    const { plans } = useTranslation(opportunitiesText);
    const [abandon] = AbandonOpportunityPlan.use();
    const [complete] = CompleteOpportunityPlan.use();
    const [expire] = MarkOpportunityPlanStale.use();
    const { busy, error, run } = useCommandRunner();

    if (plan.state !== OpportunityPlanState.Saved) return null;
    const execute = (command: AbandonOpportunityPlan | CompleteOpportunityPlan | MarkOpportunityPlanStale) => {
        command.workspaceId = workspaceId;
        command.planId = plan.id;
        return command.execute();
    };
    return <Stack gap={1}>
        <Stack direction='row' gap={1} flexWrap='wrap'>
            <Button disabled={busy} onClick={() => void run(() => execute(abandon), plans.failed)}>{plans.abandon}</Button>
            <Button disabled={busy} onClick={() => void run(() => execute(complete), plans.failed)}>{plans.complete}</Button>
            {stale && !plan.evidenceExpired && <Button disabled={busy} onClick={() => void run(() => execute(expire), plans.failed)}>
                {plans.expire}
            </Button>}
        </Stack>
        {error && <Alert severity='warning'>{error}</Alert>}
    </Stack>;
};
