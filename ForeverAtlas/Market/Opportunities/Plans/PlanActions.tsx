// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { opportunitiesText } from '../opportunitiesText';
import { AbandonOpportunityPlan } from './Abandoning/Abandoning';
import { CompleteOpportunityPlan } from './Completing/Completing';
import { MarkOpportunityPlanStale } from './Expiring/Expiring';
import { OpportunityPlanState } from './OpportunityPlanState';
import type { OpportunityPlans } from './Plans';
import { PlanActionsViewModel } from './PlanActionsViewModel';
import '../opportunities.css';

export const PlanActions = withViewModel<PlanActionsViewModel, { workspaceId: Guid; plan: OpportunityPlans; stale: boolean }>(
    PlanActionsViewModel, ({ viewModel, props: { workspaceId, plan, stale } }) => {
        const { plans } = useTranslation(opportunitiesText);
        const [abandon] = AbandonOpportunityPlan.use();
        const [complete] = CompleteOpportunityPlan.use();
        const [expire] = MarkOpportunityPlanStale.use();
        const busy = viewModel.busy;
        const error = viewModel.error;

        if (plan.state !== OpportunityPlanState.saved) return null;
        const transition = (command: AbandonOpportunityPlan | CompleteOpportunityPlan | MarkOpportunityPlanStale) =>
            void viewModel.transition(command, workspaceId, plan.id, plans.failed);
        return <div className='opportunities-stack'>
            <div className='opportunities-row'>
                <Button disabled={busy} onClick={() => transition(abandon)}>{plans.abandon}</Button>
                <Button disabled={busy} onClick={() => transition(complete)}>{plans.complete}</Button>
                {stale && !plan.evidenceExpired && <Button disabled={busy} onClick={() => transition(expire)}>
                    {plans.expire}
                </Button>}
            </div>
            {error && <div role='alert'><Message severity='warn' text={error} live={false} /></div>}
        </div>;
    });
