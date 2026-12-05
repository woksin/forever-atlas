// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Button, Stack } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import type { PlaceNoteRow } from '../Listing/Listing';
import { placeNotesText } from '../placeNotesText';
import { RemovePlaceNote } from './Removing';

export const RemovePlaceNoteButton = ({ workspaceId, row }: { workspaceId: Guid; row: PlaceNoteRow }) => {
    const text = useTranslation(placeNotesText);
    const [confirm, setConfirm] = useState(false);
    const [remove] = RemovePlaceNote.use();
    const runner = useCommandRunner(text.removeFailed);
    const submit = () => runner.run(() => {
        remove.workspaceId = workspaceId;
        remove.noteId = row.id;
        return remove.execute();
    });
    return confirm ? (
        <Stack spacing={0.5} alignItems='flex-start'>
            <Alert severity='warning'>{text.confirmRemove}</Alert>
            {runner.errors.map((error, index) => <Alert key={index} severity='error'>{error}</Alert>)}
            <Stack direction='row' spacing={1}>
                <Button size='small' color='error' disabled={runner.busy || runner.succeeded} onClick={() => void submit()}>{text.remove}</Button>
                <Button size='small' disabled={runner.busy || runner.succeeded} onClick={() => setConfirm(false)}>{text.cancel}</Button>
            </Stack>
        </Stack>
    ) : <Button size='small' color='error' onClick={() => setConfirm(true)}>{text.remove}</Button>;
};
