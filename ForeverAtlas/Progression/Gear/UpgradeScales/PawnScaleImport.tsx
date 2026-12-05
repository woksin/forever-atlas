// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, Stack, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { maximumPawnTagLength, parsePawnScaleTag, type PawnPreview } from './pawnScaleTag';
import { SaveUpgradeScale } from './Saving/Saving';

interface Props {
    workspaceId: Guid;
    onSaved: (id: string) => void;
    onCancel: () => void;
}

const TagPreview = ({ name, mapped, ignored }: PawnPreview) => (
    <>
        <Typography variant='subtitle2'>Mapped weights for {name}</Typography>
        {mapped.length > 0 ? <Box component='ul' sx={{ my: 0, overflowWrap: 'anywhere' }}>
            {mapped.map(({ stat, token, weight }) => <li key={stat}>{stat} → {token} = {weight}</li>)}
        </Box> : <Typography variant='body2'>There are no mapped weights to save.</Typography>}
        {ignored.length > 0 && <Alert severity='warning' sx={{ overflowWrap: 'anywhere' }}>
            These entries will not be saved:
            <Box component='ul' sx={{ my: 0 }}>
                {ignored.map(({ stat, value, reason }) => <li key={stat}>{stat} = {value} ({reason})</li>)}
            </Box>
        </Alert>}
    </>
);

export const PawnScaleImport = ({ workspaceId, onSaved, onCancel }: Props) => {
    const [text, setText] = useState('');
    const [save, setValues] = SaveUpgradeScale.use();
    const runner = useCommandRunner('The Pawn scale could not be saved.');
    const result = text ? parsePawnScaleTag(text) : undefined;
    const preview = result?.kind === 'preview' ? result : undefined;
    const error = result?.kind === 'invalid' ? result.error : undefined;
    const canSave = !runner.busy && !!preview?.mapped.length;
    const submit = async () => {
        if (!canSave || !preview) return;
        const scaleId = Guid.create();
        const weights = preview.mapped.map(({ token, weight }) => ({ token, weight }));
        setValues({ workspaceId, scaleId, name: preview.name, weights });
        if (await runner.run(() => save.execute())) onSaved(scaleId.toString());
    };

    return (
        <Stack component='form' spacing={1} onSubmit={event => { event.preventDefault(); void submit(); }}>
            <TextField label='Pawn scale tag' multiline minRows={3} maxRows={8} value={text} disabled={runner.busy}
                onChange={event => setText(event.target.value.slice(0, maximumPawnTagLength + 1))}
                error={!!error} helperText={error ?? 'Paste one Pawn v1 tag to preview its weights.'} />
            {preview && <TagPreview {...preview} />}
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                <Button type='submit' variant='contained' disabled={!canSave}>Create workspace scale</Button>
                <Button onClick={onCancel} disabled={runner.busy}>Cancel Pawn import</Button>
            </Box>
            {runner.errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        </Stack>
    );
};
