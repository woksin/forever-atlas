// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import { Checkbox } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { Message, Tag } from '@cratis/components/Display';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';
import { AtlasLink } from '../../../Design/AtlasLink';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useAccountRevision } from '../../../Inventory/Holdings/useAccountRevision';
import { ItemLabel, useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { SavedPlan } from '../Listing/Listing';
import { SetProductionPlanStep } from '../Tracking/Tracking';
import { productionStepUpdate } from '../Tracking/productionStepUpdate';
import { CraftQueueForSavedPlan } from './Queue';
import { CraftQueueViewModel } from './CraftQueueViewModel';
import { craftQueueText } from './craftQueueText';
import '../../workshop.css';

// Dropdown options need a non-empty key, so "all crafters" is a sentinel mapped back to the view model's empty filter.
const allCrafters = 'all';

type CraftQueuePanelProps = { saved: SavedPlan };

const CraftQueueView = ({ viewModel, props: { saved } }: IViewContext<CraftQueueViewModel, CraftQueuePanelProps>) => {
    const text = useTranslation(craftQueueText);
    const format = useMessageFormat();
    const crafterFieldId = useId();
    const { plan, reagents } = saved.snapshot;
    const { crafters, hasSteps, visibleSteps } = viewModel.queueFor(plan, saved.completedSteps);
    const characterIds = [...crafters.keys()].filter(id => id !== 'unknown');
    const canSetCompletion = viewModel.canSetCompletion(saved.isArchived);
    const names = useItemNames(saved.workspaceId);
    const [setStep, setStepValues] = SetProductionPlanStep.use();
    const request = { workspaceId: saved.workspaceId, planId: saved.id, revision: saved.revision };
    const [materials, refresh] = CraftQueueForSavedPlan.use(request);
    const { revision } = useAccountRevision(saved.workspaceId);
    useRefreshOn(`${revision}/${saved.completedSteps.join(',')}`, () => { refresh(request); });
    const byStep = new Map(materials.data.map(step => [step.stepIndex, step.materials]));
    const labelById = new Map(reagents.map(item => [item.itemId, item.name]));

    const updateStep = productionStepUpdate(setStep, setStepValues, request);

    return <>
        <Panel title={text.title}>
            {!hasSteps ? <p className='workshop-text workshop-text--secondary'>{text.empty}</p> : <>
                <p className='workshop-text workshop-text--secondary'>{text.intro}</p>
                {plan.shopping.length > 0 && <AtlasLink href='#saved-plan-shopping'>{text.shopping}</AtlasLink>}
                <p className='workshop-text workshop-text--secondary'>{text.materialNote}</p>
                {crafters.size > 1 && <div className='workshop-field'>
                    <label id={`${crafterFieldId}-label`} htmlFor={crafterFieldId} className='workshop-field__label'>{text.filter}</label>
                    <Dropdown<string | null> id={crafterFieldId} aria-labelledby={`${crafterFieldId}-label`} className='workshop-dropdown' placeholder=''
                        value={viewModel.crafter || allCrafters} onChange={next => viewModel.chooseCrafter(next == null || next === allCrafters ? '' : next)}
                        options={[{ value: allCrafters, label: text.allCrafters }, ...[...crafters].map(([id, name]) => ({ value: id, label: name || text.unknownCrafter }))]} />
                </div>}
                {viewModel.hasProgressFailure && <Message severity='error' text={text.progressFailure} />}
                <ul className='workshop-list'>
                    {visibleSteps.map(({ step, index, order, checked }) => {
                        const inputs = byStep.get(index);
                        const label = format.fill(text.step, {
                            order, kind: step.isIntermediate ? text.intermediate : text.final,
                            crafts: step.crafts, recipe: step.recipeName, crafter: step.crafterName || text.unknownCrafter,
                        });
                        return <li key={index} className='workshop-list__item'>
                            <Checkbox label={label} checked={checked} disabled={!canSetCompletion}
                                onChange={isCompleted => { void viewModel.setCompletion(saved.isArchived, index, isCompleted, updateStep); }} />
                            {step.catalogSource !== 'observed' && <Tag severity='secondary' value={text.fixture} />}
                            {!checked && <QueryState {...materials} hasData={materials.hasData} isEmpty={!inputs?.length} emptyMessage={inputs ? text.noReagents : text.materialUnknown}>
                                <ul className='workshop-list workshop-list--nested'>
                                    {inputs?.map(input => <li key={input.itemId}>
                                        <p className='workshop-text'>{format.parts(text.material, {
                                            item: <ItemLabel itemId={input.itemId} names={names} fallback={labelById.get(input.itemId)} />,
                                            inBags: format.number(input.inBags), required: format.number(input.required), gap: format.number(input.notSeenInBags),
                                        })}</p>
                                        {input.notSeenInBags > 0 && input.elsewhere.map((holding, hint) =>
                                            <p key={hint} className='workshop-text workshop-text--secondary'>
                                                {format.fill(text.elsewhere, {
                                                    quantity: holding.quantity, character: holding.characterName,
                                                    location: text.locations[holding.location as keyof typeof text.locations] ?? holding.location,
                                                    stale: holding.knowledge === 'stale' ? text.stale : '',
                                                })}
                                            </p>)}
                                    </li>)}
                                </ul>
                            </QueryState>}
                        </li>;
                    })}
                </ul>
            </>}
        </Panel>
        {!saved.isArchived && characterIds.length > 0 && <AddonExportForm workspaceId={saved.workspaceId}
            initialCharacterId={characterIds.length === 1 ? characterIds[0] : undefined} characterIds={characterIds}
            title={text.exportTitle} description={text.exportDescription} downloadLabel={text.download} failureMessage={text.exportFailure}
            download={(characterId, characterKey, signal) => downloadAddonExport(
                '/api/workshop/production/craft-queue/export', text.exportTitle, 'craft-queue', text.refused,
                { workspaceId: saved.workspaceId.toString(), planId: saved.id.toString(), revision: saved.revision.toString(), characterId, characterKey }, signal
            )} />}
    </>;
};

export const CraftQueuePanel = withViewModel(CraftQueueViewModel, CraftQueueView);
