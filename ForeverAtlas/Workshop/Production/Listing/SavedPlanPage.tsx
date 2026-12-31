// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Message, ProgressBar } from '@cratis/components/Display';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workshopText } from '../../workshopText';
import { useProductionPlanNote } from '../useProductionPlanNote';
import { useParams } from 'react-router-dom';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { FixtureNotice, Money, NoteList, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { RecomputePlanPanel } from '../Recomputing/RecomputePlanPanel';
import { OutputVendorFloor } from '../ValuingOutput/OutputVendorFloor';
import { ShoppingListExport } from '../Plan/ShoppingListExport';
import { SavedPlanInWorkspace, SavedPlan } from './Listing';
import { CraftQueuePanel } from '../Queue/CraftQueuePanel';
import { PlanChecklist } from './PlanChecklist';
import { SavedPlanActions } from './SavedPlanActions';
import { planProgress } from './planProgress';
import '../../workshop.css';

const PlanDetail = ({ saved, workspaceId }: { saved: SavedPlan; workspaceId: Guid }) => {
    const { saved: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    const note = useProductionPlanNote();
    const { plan, inputs, outputItemId, outputName, outputQuantity, catalogVersion } = saved.snapshot;
    const { total, checked, percent } = planProgress(saved);
    const transferChecks = plan.transfers.filter(line => !line.isSameFaction)
        .map(line => format.fill(text.transferCheck, { name: line.name, from: line.fromName, to: line.toName, note: note(line.note) }));
    const recipe = plan.recipeName || format.fill(text.recipeFallback, { id: inputs.recipeId });
    return (
        <>
            <h1 className='workshop-title'>{saved.name}</h1>
            <FixtureNotice version={catalogVersion} />
            <Panel title={text.snapshotTitle}>
                <p className='workshop-text'>{format.fill(text.requested, { recipe, quantity: inputs.quantity })}{outputQuantity == null ? '' : format.fill(text.plansFor, { quantity: outputQuantity.toLocaleString(format.locale), output: outputName })}</p>
                <p className='workshop-text workshop-text--secondary'>{format.fill(text.crafterLine, { crafter: plan.producerName || text.unknown, mode: inputs.crafterId ? text.selected : text.automatic, market: inputs.marketKey, time: format.dateTime(saved.snapshotAt) })}</p>
                {saved.isRestored && <div role='alert'><Message severity='warn' text={format.fill(text.restoredNotice, { time: format.dateTime(saved.snapshotAt) })} live={false} /></div>}
                <p className='workshop-text workshop-text--secondary'>{format.parts(text.spendLine, { newSpend: <Money copper={plan.newSpendCopper} />, economic: <Money copper={plan.economicCostCopper} /> })}</p>
                <p className='workshop-text' role='status'>{format.fill(text.progressStatus, { percent, checked, total })}</p>
                <ProgressBar mode='determinate' showValue={false} value={percent} aria-label={text.progressAria} />
                <NoteList title={text.blockersRecorded} notes={plan.blockers.map(note)} severity='error' />
                <NoteList title={text.transfersToVerify} notes={transferChecks} severity='warning' />
                {saved.isArchived ? <div role='alert'><Message severity='info' text={text.archivedNotice} live={false} /></div> : <SavedPlanActions saved={saved} />}
            </Panel>
            {outputItemId != null && outputQuantity != null && <OutputVendorFloor workspaceId={workspaceId} itemId={outputItemId} quantity={outputQuantity} />}
            <CraftQueuePanel key={`queue:${saved.revision}`} saved={saved} />
            <PlanChecklist key={String(saved.revision)} saved={saved} />
            {plan.shopping.length > 0 && <div id='saved-plan-shopping' tabIndex={-1}><Panel title={text.savedShopping}><ShoppingListExport lines={plan.shopping} workspaceId={saved.workspaceId} saved /></Panel></div>}
            {!saved.isArchived && <RecomputePlanPanel key={String(saved.revision)} saved={saved} />}
            <NoteList title={text.snapshotAssumptions} notes={plan.assumptions.map(note)} />
        </>
    );
};

const SavedPlanView = ({ workspaceId, planId }: { workspaceId: Guid; planId: Guid }) => {
    const { saved: text } = useTranslation(workshopText);
    const [result] = SavedPlanInWorkspace.use({ workspaceId, planId });
    const saved = result.data[0];
    return <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && !saved} emptyMessage={text.notFound}>
        {saved && <PlanDetail saved={saved} workspaceId={workspaceId} />}
    </QueryState>;
};

export const SavedPlanPage = () => {
    const { saved: text } = useTranslation(workshopText);
    const { page } = useTranslation(workshopText);
    const { planId } = useParams();
    const { selected, isLoading } = useSelectedWorkspace();
    const validId = planId && /^[\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12}$/i.test(planId) ? Guid.parse(planId) : undefined;
    return (
        <section className='workshop-stack workshop-stack--page'>
            <div><AtlasLinkButton variant='ghost' to={selected ? `/workshop?workspace=${selected.id}` : '/workshop'}>{text.back}</AtlasLinkButton></div>
            {!validId ? <div role='alert'><Message severity='warn' text={text.invalidId} live={false} /></div> : selected
                ? <SavedPlanView key={`${selected.id}:${validId}`} workspaceId={selected.id} planId={validId} />
                : <p className='workshop-text workshop-text--secondary'>{isLoading ? page.loading : text.noWorkspaceSelected}</p>}
        </section>
    );
};
