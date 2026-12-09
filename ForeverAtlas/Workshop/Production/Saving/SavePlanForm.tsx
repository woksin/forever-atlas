// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { PreviewProductionPlanParameters } from '../Previewing/Previewing';
import { SaveProductionPlan } from './Saving';
import { SavePlanFormViewModel } from './SavePlanFormViewModel';
import { workshopText } from '../../workshopText';
import '../../workshop.css';

type SavePlanFormProps = {
    request: PreviewProductionPlanParameters;
    fingerprint: string;
    disabled: boolean;
};

export const SavePlanForm = withViewModel<SavePlanFormViewModel, SavePlanFormProps>(
    SavePlanFormViewModel, ({ viewModel, props: { request, fingerprint, disabled } }) => {
        const { save: text } = useTranslation(workshopText);
        const nameId = useId();
        const [save, setSave] = SaveProductionPlan.use();
        const navigate = useNavigate();
        const submit = async () => {
            const saved = await viewModel.submit(disabled, request, fingerprint, save, setSave, text.failure);
            if (saved) navigate(`${saved.planId ? `/workshop/plans/${saved.planId}` : '/workshop'}?workspace=${request.workspaceId}`);
        };

        return (
            <form className='workshop-form' onSubmit={event => { event.preventDefault(); void submit(); }}>
                <div className='workshop-field'>
                    <label className='workshop-field__label' htmlFor={nameId}>{text.planName}</label>
                    <TextInput id={nameId} value={viewModel.name} onChange={value => viewModel.setName(value)} maxLength={120} />
                </div>
                <Button type='submit' variant='outline' disabled={disabled || viewModel.busy || !viewModel.name.trim()}>{text.submit}</Button>
                {viewModel.command.errors.length > 0 && <Message severity='error' text={viewModel.command.errors.join(' ')} />}
            </form>
        );
    });
