// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { farmingText } from '../../../Farming/farmingText';
import { CollectionGoalFormViewModel } from './CollectionGoalFormViewModel';
import { SetCollectionGoal } from './Setting';
import { CollectionKind } from '../CollectionKind';
import { useCollectionKindLabels } from '../collectionKindLabels';
import { collectionsText } from '../../collectionsText';
import './CollectionGoalForm.css';

export const CollectionGoalForm = withViewModel<CollectionGoalFormViewModel, { workspaceId: Guid }>(CollectionGoalFormViewModel, ({ viewModel: runner, props: { workspaceId } }) => {
    const [command] = SetCollectionGoal.use();
    const { form } = useTranslation(collectionsText);
    const { common } = useTranslation(farmingText);
    const collectionKindLabels = useCollectionKindLabels();
    const sharedRunHintId = useId();
    const [id, setId] = useState('');
    const submit = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        const fields = new FormData(event.currentTarget);
        command.workspaceId = workspaceId;
        command.kind = Number(fields.get('kind'));
        command.collectibleId = Number(id);
        command.blockMinutes = Number(fields.get('minutes'));
        command.sharedRun = fields.get('sharedRun') ? Number(fields.get('sharedRun')) : undefined;
        if (await runner.run(() => command, common.saveFailed)) setId('');
    };
    return (
        <form className='collection-goal-form' onSubmit={submit}>
            <h2 className='collection-goal-form__title'>{form.title}</h2>
            <label>{form.collection} <select name='kind' defaultValue={CollectionKind.mount}>
                {Object.entries(collectionKindLabels).map(([key, label]) => <option key={key} value={key}>{label}</option>)}
            </select></label>
            <label>{form.collectibleId} <input type='number' min={1} max={2147483647} required value={id} onChange={event => setId(event.target.value)} /></label>
            <label>{form.minutes} <input type='number' name='minutes' min={1} max={480} required defaultValue={30} /></label>
            <label>{form.sharedRun} <input type='number' name='sharedRun' min={1} max={2147483647} aria-describedby={sharedRunHintId} /></label>
            <p id={sharedRunHintId} className='collection-goal-form__hint'>{form.sharedRunHint}</p>
            <Button type='submit' disabled={runner.busy}>{form.submit}</Button>
            {runner.error && <Message severity='error' text={runner.error} />}
        </form>
    );
});
