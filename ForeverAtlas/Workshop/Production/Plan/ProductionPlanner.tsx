// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Button, NumberInput } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { Message } from '@cratis/components/Display';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workshopText } from '../../workshopText';
import { useProductionPlanNote } from '../useProductionPlanNote';
import { ProductionPlan } from './Plan';
import { RecipeProducer } from '../../Comparison/Compare/Compare';
import { PreviewProductionPlan, PreviewProductionPlanParameters } from '../Previewing/Previewing';
import { SavePlanForm } from '../Saving/SavePlanForm';
import { OutputVendorFloor } from '../ValuingOutput/OutputVendorFloor';
import { EstimateChip, KnowledgeChip, Metric, Money, NoteList, basisLabel, observedLabel } from '../../../Design/Planning';
import { ShoppingListExport } from './ShoppingListExport';
import { ShoppingDownload } from './ShoppingDownload';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import '../../workshop.css';
import './ProductionPlanner.css';
import { EntityCardTrigger } from '../../../Layout/Cards/EntityCard';

export interface ProductionPlannerProps {
    workspaceId: Guid;
    recipeId: number;
    recipeName: string;
    marketKey: string;
    producers: readonly RecipeProducer[];
    initialCrafter?: string;
    /** Changes when holdings, professions or reserves change, so a shown plan is recomputed. */
    revision: string;
}

// Dropdown options need a non-empty key, so the automatic choice is a sentinel mapped back to the empty crafter.
const anyCrafter = 'any';

const statusSeverities: Record<string, 'success' | 'info' | 'error'> = {
    'ready': 'success',
    'needs-action': 'info',
    'blocked': 'error',
};

const PlanResult = ({ plan, workspaceId }: { plan: ProductionPlan; workspaceId: Guid }) => {
    const { planner: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    const note = useProductionPlanNote();
    const statusKey = plan.status in statusSeverities ? plan.status : 'blocked';
    const status = { severity: statusSeverities[statusKey], text: text.status[statusKey] };
    const statusText = `${status.text} ${plan.producerName ? format.fill(text.summary, { quantity: plan.quantity, recipe: plan.recipeName, crafter: plan.producerName, reason: note(plan.producerReason) }) : ''}`;
    const count = (value: number) => value.toLocaleString(format.locale ?? 'en-US');
    return (
        <div className='workshop-stack'>
            {status.severity === 'error'
                ? <Message severity='error' text={statusText} />
                : <div role='alert'><Message severity={status.severity} text={statusText} live={false} /></div>}
            <NoteList title={text.blockers} notes={plan.blockers.map(note)} severity='error' />
            {plan.producerName && (
                <div className='workshop-row'>
                    <Metric label={text.newSpend} value={<Money copper={plan.newSpendCopper} />} hint={plan.newSpendCopper === undefined || plan.newSpendCopper === null ? text.newSpendUnknown : text.newSpendEstimate} />
                    <Metric label={text.knownSpend} value={<Money copper={plan.knownSpendCopper} />} hint={text.knownSpendHint} />
                    <Metric label={text.economicCost} value={<Money copper={plan.economicCostCopper} />} hint={text.economicCostHint} />
                </div>
            )}
            {plan.craftSteps.length > 0 && (
                <NativeCardTable regionClassName='workshop-table-region' aria-label={text.stepsAria}>
                    <thead>
                        <tr>{text.stepHeadings.map(heading => <th scope='col' key={heading}>{heading}</th>)}</tr>
                    </thead>
                    <tbody>
                        {plan.craftSteps.map(step => (
                            <tr key={step.order}>
                                <td>{step.order}</td>
                                <td>{step.recipeName}{step.catalogSource ? ` · ${step.catalogSource}` : ''}</td>
                                <td>{count(step.crafts)}</td>
                                <td>{step.crafterName || text.unknown}{step.crafterName && step.crafterId && <EntityCardTrigger entity={{ kind: 'character', id: step.crafterId.toString() }} name={step.crafterName} />}</td>
                                <td>{step.isIntermediate ? text.intermediate : text.final}</td>
                                <td>{step.note ? note(step.note) : '—'}</td>
                            </tr>
                        ))}
                    </tbody>
                </NativeCardTable>
            )}
            {plan.transfers.length > 0 && (
                <NativeCardTable regionClassName='workshop-table-region' aria-label={text.transfersAria}>
                    <thead>
                        <tr>{text.transferHeadings.map(heading => <th scope='col' key={heading}>{heading}</th>)}</tr>
                    </thead>
                    <tbody>
                        {plan.transfers.map(transfer => (
                            <tr key={`${transfer.fromCharacterId}:${transfer.itemId}`}>
                                <td>{transfer.name}<EntityCardTrigger entity={{ kind: 'item', id: String(transfer.itemId) }} name={transfer.name} /></td>
                                <td>{count(transfer.quantity)}</td>
                                <td>{transfer.fromName}<EntityCardTrigger entity={{ kind: 'character', id: transfer.fromCharacterId.toString() }} name={transfer.fromName} /></td>
                                <td>{transfer.toName}</td>
                                <td><KnowledgeChip knowledge={transfer.knowledge} /></td>
                                <td>{transfer.isSameFaction ? text.sameFaction : text.needsChecking}</td>
                                <td>{transfer.note ? note(transfer.note) : '—'}</td>
                            </tr>
                        ))}
                    </tbody>
                </NativeCardTable>
            )}
            {plan.shopping.length > 0 && (
                <NativeCardTable regionClassName='workshop-table-region' aria-label={text.shoppingAria}>
                    <thead>
                        <tr>{text.shoppingHeadings.map(heading => <th scope='col' key={heading}>{heading}</th>)}</tr>
                    </thead>
                    <tbody>
                        {plan.shopping.map(line => (
                            <tr key={line.itemId}>
                                <td>{line.name}<EntityCardTrigger entity={{ kind: 'item', id: String(line.itemId) }} name={line.name} /></td>
                                <td>{count(line.quantity)}</td>
                                <td>{basisLabel(line.source, format.locale)}</td>
                                <td className='workshop-table__gold'><Money copper={line.unitCopper} /></td>
                                <td className='workshop-table__gold'><Money copper={line.totalCopper} /></td>
                                <td>{line.availableQuantity ?? '—'}</td>
                                <td>{line.unknownRemainder > 0 ? count(line.unknownRemainder) : '—'}</td>
                                <td>{line.source === 'auction' ? observedLabel(line.observedAt, format.locale) : '—'}</td>
                                <td>{line.note ? note(line.note) : '—'}</td>
                            </tr>
                        ))}
                    </tbody>
                </NativeCardTable>
            )}
            {plan.shopping.length > 0 && <ShoppingListExport lines={plan.shopping} workspaceId={workspaceId} />}
            <span className='workshop-text workshop-text--caption workshop-text--secondary'>{text.byHand}</span>
            <NoteList title={text.assumptions} notes={plan.assumptions.map(note)} />
        </div>
    );
};

const PlanQuery = ({ request, revision }: { request: PreviewProductionPlanParameters; revision: string }) => {
    const { planner: text } = useTranslation(workshopText);
    const [result, refresh] = PreviewProductionPlan.use(request);
    useRefreshOn(revision, () => { refresh(request); });
    const preview = result.data[0];
    const output = preview?.snapshot;
    return (
        <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && !preview} emptyMessage={text.noPlan}>
            {preview && <>
                <PlanResult plan={preview.snapshot.plan} workspaceId={request.workspaceId} />
                {output?.outputItemId != null && output.outputQuantity != null && (
                    <OutputVendorFloor workspaceId={request.workspaceId} itemId={output.outputItemId} quantity={output.outputQuantity} />
                )}
                <ShoppingDownload request={request} />
            </>}
            {preview?.snapshot.plan.producerId && (
                <SavePlanForm request={request} fingerprint={preview.fingerprint} disabled={result.isPerforming} />
            )}
        </QueryState>
    );
};

/** Asks for a production plan for a quantity of the selected recipe. */
export const ProductionPlanner = ({ workspaceId, recipeId, recipeName, marketKey, producers, revision, initialCrafter }: ProductionPlannerProps) => {
    const { planner: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    const crafterFieldId = useId();
    const quantityFieldId = useId();
    const [quantity, setQuantity] = useState('1');
    const [crafterId, setCrafterId] = useState(initialCrafter ?? '');
    const [request, setRequest] = useState<PreviewProductionPlanParameters>();
    const [requestVersion, setRequestVersion] = useState(0);
    const eligible = producers.filter(producer => producer.knowsRecipe && producer.meetsSkill);
    const selectedCrafter = eligible.find(producer => String(producer.characterId) === crafterId);
    const value = Number(quantity);
    const isValid = quantity.trim() !== '' && Number.isInteger(value) && value >= 1 && value <= 10000;

    const plan = () => {
        setRequest({ workspaceId, recipeId, quantity: value, marketKey, crafterId: selectedCrafter?.characterId });
        setRequestVersion(version => version + 1);
    };

    return (
        <div className='workshop-stack'>
            <div className='workshop-form workshop-form--start'>
                <div className='workshop-field production-planner__quantity'>
                    <label htmlFor={quantityFieldId} className='workshop-field__label'>{format.fill(text.howMany, { recipe: recipeName })}</label>
                    <NumberInput id={quantityFieldId} value={quantity.trim() === '' ? null : value} invalid={!isValid} showSteppers={false} useGrouping={false} maximumFractionDigits={20}
                        description={isValid ? text.craftsHelper : undefined} errorMessage={isValid ? undefined : text.quantityInvalid}
                        onChange={next => setQuantity(next === null ? '' : String(next))} />
                </div>
                <div className='workshop-field'>
                    <label id={`${crafterFieldId}-label`} htmlFor={crafterFieldId} className='workshop-field__label'>{text.crafter}</label>
                    <Dropdown<string | null> id={crafterFieldId} aria-labelledby={`${crafterFieldId}-label`} className='workshop-dropdown' placeholder=''
                        value={selectedCrafter ? crafterId : anyCrafter} onChange={next => setCrafterId(next == null || next === anyCrafter ? '' : next)}
                        options={[{ value: anyCrafter, label: text.chooseAuto }, ...eligible.map(producer => ({ value: String(producer.characterId), label: producer.characterName }))]} />
                </div>
                <Button type='button' onClick={plan} disabled={!isValid}>{text.plan}</Button>
                <EstimateChip label={text.estimate} />
            </div>
            {request && <PlanQuery key={requestVersion} request={request} revision={revision} />}
        </div>
    );
};
