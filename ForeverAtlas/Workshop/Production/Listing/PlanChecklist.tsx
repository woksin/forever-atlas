// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useSearchParams } from 'react-router-dom';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { useRevealLinkedRow } from '../../../Design/useRevealLinkedRow';
import { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workshopText } from '../../workshopText';
import { useProductionPlanNote } from '../useProductionPlanNote';
import { Checkbox } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Panel, basisLabel, Money } from '../../../Design/Planning';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useAccountRevision } from '../../../Inventory/Holdings/useAccountRevision';
import { HoldingsForSavedPlan } from '../Observing/Observing';
import { SetProductionPlanStep } from '../Tracking/Tracking';
import { productionStepUpdate } from '../Tracking/productionStepUpdate';
import { PlanChecklistViewModel } from './PlanChecklistViewModel';
import { SavedPlan } from './Listing';
import '../../workshop.css';

export const PlanChecklist = withViewModel<PlanChecklistViewModel, { saved: SavedPlan }>(PlanChecklistViewModel, ({ viewModel: runner, props: { saved } }) => {
    const [params] = useSearchParams();
    const linkedStep = params.get('revision') === saved.revision.toString() ? params.get('step') : null;
    const reveal = useRevealLinkedRow();
    const { checklist: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    const note = useProductionPlanNote();
    const count = (value: number) => value.toLocaleString(format.locale);
    const { plan, reagents } = saved.snapshot;
    const request = { workspaceId: saved.workspaceId, planId: saved.id, revision: saved.revision };
    const [holdings, refresh] = HoldingsForSavedPlan.use(request);
    const { revision } = useAccountRevision(saved.workspaceId);
    useRefreshOn(revision, () => { refresh(request); });
    const [setStep, setStepValues] = SetProductionPlanStep.use();
    const update = productionStepUpdate(setStep, setStepValues, { workspaceId: saved.workspaceId, planId: saved.id, revision: saved.revision });
    const tick = (stepIndex: number, completed: boolean) => runner.tick(update, stepIndex, completed, text.stepFailure);

    const hint = (itemId: number) => {
        if (holdings.isPerforming) return text.refreshing;
        if (!holdings.isSuccess || !holdings.hasData) return text.unavailable;
        const row = holdings.data.find(entry => entry.itemId === itemId);
        if (!row) return text.noMatch;
        return format.fill(text.observedHolding, { quantity: count(row.observedQuantity), stale: row.staleQuantity ? format.fill(text.stale, { quantity: count(row.staleQuantity) }) : '' });
    };

    const row = (index: number, label: string, evidence?: ReactNode) => {
        const linked = String(index) === linkedStep;
        return <li key={index} tabIndex={linked ? -1 : undefined} ref={linked ? reveal : undefined}
            className={linked ? 'workshop-list__item workshop-list__item--linked' : 'workshop-list__item'}>
                <Checkbox label={label} checked={saved.completedSteps.includes(index)} disabled={saved.isArchived || runner.busy} onChange={completed => { void tick(index, completed); }} />
                {evidence && <div className='workshop-list__detail'>{evidence}</div>}
            </li>;
    };

    return (
        <Panel title={text.title}>
            <p className='workshop-text workshop-text--secondary'>{text.intro}</p>
            {runner.command.errors.length > 0 && <Message severity='error' text={runner.command.errors.join(' ')} />}
            <ul className='workshop-list'>
                {plan.shopping.map((line, index) => row(index, format.fill(text.buy, { quantity: count(line.quantity), name: line.name }), <>
                    {basisLabel(line.source, format.locale)} · {text.savedEstimate}<Money copper={line.totalCopper} />{line.note ? ` · ${note(line.note)}` : ''}
                    <div>{hint(line.itemId)}</div>
                </>))}
                {plan.transfers.map((line, index) => row(plan.shopping.length + index,
                    format.fill(text.transfer, { quantity: count(line.quantity), name: line.name, from: line.fromName, to: line.toName }), note(line.note)))}
                {plan.craftSteps.map((step, index) => row(plan.shopping.length + plan.transfers.length + index,
                    format.fill(text.craft, { crafts: count(step.crafts), recipe: step.recipeName, crafter: step.crafterName || text.unknownCrafter }), note(step.note)))}
            </ul>
            {reagents.length > 0 && <>
                <p className='workshop-subheading'>{text.reagents}</p>
                <p className='workshop-text workshop-text--secondary'>{text.reagentsNote}</p>
                <ul className='workshop-list'>
                    {reagents.map(line => <li key={line.itemId} className='workshop-list__item'>
                        {count(line.quantity)} × {line.name}
                        <p className='workshop-text workshop-text--secondary'>{hint(line.itemId)}</p>
                    </li>)}
                </ul>
            </>}
        </Panel>
    );
});
