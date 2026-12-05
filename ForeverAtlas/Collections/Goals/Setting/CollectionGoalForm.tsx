// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, Stack, Typography } from '@mui/material';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { SetCollectionGoal } from './Setting';
import { CollectionKind } from '../CollectionKind';
import { useCollectionKindLabels } from '../collectionKindLabels';
import { collectionsText } from '../../collectionsText';

export const CollectionGoalForm = ({ workspaceId }: { workspaceId: Guid }) => {
    const [command] = SetCollectionGoal.use();
    const runner = useCommandRunner();
    const { form } = useTranslation(collectionsText);
    const collectionKindLabels = useCollectionKindLabels();
    const [id, setId] = useState('');
    const submit = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        const fields = new FormData(event.currentTarget);
        command.workspaceId = workspaceId;
        command.kind = Number(fields.get('kind'));
        command.collectibleId = Number(id);
        command.blockMinutes = Number(fields.get('minutes'));
        command.sharedRun = fields.get('sharedRun') ? Number(fields.get('sharedRun')) : undefined;
        if (await runner.run(() => command.execute())) setId('');
    };
    return (
        <Stack component='form' spacing={1} alignItems='flex-start' onSubmit={submit}>
            <Typography component='h2' variant='h2'>{form.title}</Typography>
            <label>{form.collection} <select name='kind' defaultValue={CollectionKind.mount}>
                {Object.entries(collectionKindLabels).map(([key, label]) => <option key={key} value={key}>{label}</option>)}
            </select></label>
            <label>{form.collectibleId} <input type='number' min={1} max={2147483647} required value={id} onChange={event => setId(event.target.value)} /></label>
            <label>{form.minutes} <input type='number' name='minutes' min={1} max={480} required defaultValue={30} /></label>
            <label>{form.sharedRun} <input type='number' name='sharedRun' min={1} max={2147483647} /></label>
            <Typography variant='body2'>{form.sharedRunHint}</Typography>
            <Button type='submit' variant='contained' disabled={runner.busy}>{form.submit}</Button>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Stack>
    );
};
