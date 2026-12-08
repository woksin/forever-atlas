// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, NumberInput, Surface, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import { DefineDropTarget } from './Defining';
import { AttemptBasis } from '../AttemptBasis';
import { DefineDropTargetFormViewModel } from './DefineDropTargetFormViewModel';
import { RankingForWorkspace } from '../../Routes/Ranking/Ranking';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import './DefineDropTargetForm.css';

const instanceListId = 'drop-target-observed-instances';

/** Adds an item to hunt. The drop chance is optional and always the player's own estimate. */
const DefineDropTargetFormView = ({ viewModel, props: { workspaceId, observedInstances } }:
    IViewContext<DefineDropTargetFormViewModel, { workspaceId: Guid; observedInstances: readonly string[] }>) => {
    const [define] = DefineDropTarget.use();
    const [routes] = RankingForWorkspace.use({ workspaceId: workspaceId as never });
    const id = useId();
    const { form } = useTranslation(farmingText).drop;
    const { itemId, name, basis, instanceName, sessionTag, estimateText, countFromText, estimate, valid, busy, error } = viewModel;
    const areas = [...new Set(routes.data.map(route => route.area))].sort();

    return (
        <Surface as='section' className='define-drop-target'>
            <h2 className='define-drop-target__title'>{form.title}</h2>
            <div className='define-drop-target__row'>
                <div className='define-drop-target__field'>
                    <label htmlFor={`${id}-item`}>{form.itemId}</label>
                    <NumberInput id={`${id}-item`} value={itemId} onChange={value => { viewModel.itemId = value; }}
                        maximumFractionDigits={20} useGrouping={false} />
                </div>
                <div className='define-drop-target__field'>
                    <label htmlFor={`${id}-name`}>{form.name}</label>
                    <TextInput id={`${id}-name`} aria-describedby={`${id}-name-help`} value={name} onChange={value => { viewModel.name = value; }} maxLength={120} />
                    <small id={`${id}-name-help`}>{form.nameHint}</small>
                </div>
            </div>
            <div className='define-drop-target__row'>
                <LabeledDropdown label={form.basis} value={basis} onChange={value => { viewModel.basis = value; }} width='260px'
                    options={[{ value: AttemptBasis.instanceEntry, label: form.basisInstance }, { value: AttemptBasis.farmSession, label: form.basisSession },
                        { value: AttemptBasis.manual, label: form.basisManual }]} />
                {basis === AttemptBasis.instanceEntry && <>
                    <div className='define-drop-target__field'>
                        <label htmlFor={`${id}-instance`}>{form.instanceName}</label>
                        <TextInput id={`${id}-instance`} aria-describedby={`${id}-instance-help`} value={instanceName} onChange={value => { viewModel.instanceName = value; }}
                            list={instanceListId} maxLength={120} />
                        <small id={`${id}-instance-help`}>{form.instanceHint}</small>
                    </div>
                    <datalist id={instanceListId}>{observedInstances.map(instance => <option key={instance} value={instance} />)}</datalist>
                </>}
                {basis === AttemptBasis.farmSession && (
                    <LabeledDropdown label={form.routeOrArea} value={sessionTag} onChange={value => { viewModel.sessionTag = value; }} width='260px' help={form.routeHint}
                        options={[
                            ...routes.data.map(route => ({ value: `route:${route.routeId}`, label: fillTemplate(form.routeOption, { name: route.name }) })),
                            ...areas.map(area => ({ value: `area:${area}`, label: fillTemplate(form.areaOption, { area }) })),
                        ]} />
                )}
            </div>
            <div className='define-drop-target__row'>
                <div className='define-drop-target__field define-drop-target__field--wide'>
                    <label htmlFor={`${id}-estimate`}>{form.estimate}</label>
                    <TextInput id={`${id}-estimate`} aria-describedby={`${id}-estimate-help`} value={estimateText} onChange={value => { viewModel.estimateText = value; }} invalid={estimate === undefined} />
                    <small id={`${id}-estimate-help`} className={estimate === undefined ? 'define-drop-target__invalid' : undefined}>{estimate === undefined ? form.estimateInvalid : form.estimateHint}</small>
                </div>
                <div className='define-drop-target__field'>
                    <label htmlFor={`${id}-count-from`}>{form.countFrom}</label>
                    <input id={`${id}-count-from`} type='datetime-local' value={countFromText} aria-describedby={`${id}-count-from-help`}
                        onChange={event => { viewModel.countFromText = event.target.value; }} />
                    <small id={`${id}-count-from-help`}>{form.countFromHint}</small>
                </div>
            </div>
            <div className='define-drop-target__row'>
                <Button disabled={busy || !valid} onClick={() => void viewModel.submit(workspaceId, define, form.failed)}>{form.submit}</Button>
            </div>
            {error && <Message severity='error' text={error} />}
        </Surface>
    );
};

export const DefineDropTargetForm = withViewModel(DefineDropTargetFormViewModel, DefineDropTargetFormView);
