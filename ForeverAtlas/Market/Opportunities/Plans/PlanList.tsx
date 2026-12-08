// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { useEffect, useState } from 'react';
import { QueryState } from '../../../Design/QueryState';
import { OpportunityChecklistDownload } from '../Checklist/OpportunityChecklistDownload';
import { opportunitiesText } from '../opportunitiesText';
import { useOpportunityFormat } from '../Screener/useOpportunityFormat';
import { PlanActions } from './PlanActions';
import { PlanLedgerDetails } from './Outcomes/PlanLedgerDetails';
import { OpportunityPlanState } from './OpportunityPlanState';
import { PlansInWorkspace } from './Plans';
import '../opportunities.css';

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

    return <section className='opportunities-stack'>
        <h3 className='opportunities-heading opportunities-heading--3'>{text.plans.title}</h3>
        <p className='opportunities-text'>{text.plans.intro}</p>
        <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && rows.length === 0} emptyMessage={text.plans.empty}>
            {rows.map(plan => {
                const stale = plan.evidenceExpired || new Date(plan.validUntil).getTime() <= now;
                const state = plan.state === OpportunityPlanState.abandoned ? text.plans.abandoned
                    : plan.state === OpportunityPlanState.completed ? text.plans.completed : stale ? text.plans.stale : text.plans.saved;
                return <Surface as='article' key={String(plan.id)} className='opportunities-card opportunities-card--plan'>
                    <h4 className='opportunities-heading opportunities-heading--4'>{label(text.strategies, plan.scenario.strategy)}{plan.scenario.itemNumber == null ? '' :
                        ` · ${format.fill(text.itemNumber, { id: plan.scenario.itemNumber })}`}</h4>
                    <p className='opportunities-text'>{state} · {plan.scenario.marketKey} · {format.instant(plan.adoptedAt)}</p>
                    <p className='opportunities-text'>{format.fill(text.plans.plannedBudget, { amount: copper(String(plan.goldBudgetCopper)) })}</p>
                    {plan.itemClaims.length > 0 && <ul className='opportunities-list'>
                        {plan.itemClaims.map(claim => <li key={`${claim.itemId}:${claim.characterId ?? ''}`}>
                            {format.fill(text.plans.claim, { id: claim.itemId, quantity: format.number(claim.quantity) })}
                        </li>)}
                    </ul>}
                    <PlanActions workspaceId={workspaceId} plan={plan} stale={stale} />
                    <PlanLedgerDetails workspaceId={workspaceId} planId={plan.id} />
                </Surface>;
            })}
        </QueryState>
        <OpportunityChecklistDownload workspaceId={workspaceId} />
    </section>;
};
