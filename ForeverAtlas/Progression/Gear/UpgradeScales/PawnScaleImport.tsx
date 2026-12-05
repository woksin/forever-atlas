// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Stack, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { gearText, GearText } from '../gearText';
import { maximumPawnTagLength, parsePawnScaleTag, type PawnPreview } from './pawnScaleTag';
import { SaveUpgradeScale } from './Saving/Saving';

interface Props {
    workspaceId: Guid;
    onSaved: (id: string) => void;
    onCancel: () => void;
}

const TagPreview = ({ name, mapped, ignored, text }: PawnPreview & { text: GearText['pawn'] }) => (
    <>
        <Typography variant='subtitle2'>{fillTemplate(text.mappedFor, { name })}</Typography>
        {mapped.length > 0 ? <Box component='ul' sx={{ my: 0, overflowWrap: 'anywhere' }}>
            {mapped.map(({ stat, token, weight }) => <li key={stat}>{stat} → {token} = {weight}</li>)}
        </Box> : <Typography variant='body2'>{text.noMapped}</Typography>}
        {ignored.length > 0 && <Alert severity='warning' sx={{ overflowWrap: 'anywhere' }}>
            {text.notSaved}
            <Box component='ul' sx={{ my: 0 }}>
                {ignored.map(({ stat, value, reason }) => <li key={stat}>{stat} = {value} ({reason})</li>)}
            </Box>
        </Alert>}
    </>
);

export const PawnScaleImport = ({ workspaceId, onSaved, onCancel }: Props) => {
    const { pawn } = useTranslation(gearText);
    const [text, setText] = useState('');
    const [save, setValues] = SaveUpgradeScale.use();
    const runner = useCommandRunner(pawn.saveFailed);
    const result = text ? parsePawnScaleTag(text, pawn) : undefined;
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
            <TextField label={pawn.tagLabel} multiline minRows={3} maxRows={8} value={text} disabled={runner.busy}
                onChange={event => setText(event.target.value.slice(0, maximumPawnTagLength + 1))}
                error={!!error} helperText={error ?? pawn.tagHelp} />
            {preview && <TagPreview {...preview} text={pawn} />}
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                <Button type='submit' variant='contained' disabled={!canSave}>{pawn.create}</Button>
                <Button onClick={onCancel} disabled={runner.busy}>{pawn.cancel}</Button>
            </Box>
            {runner.errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        </Stack>
    );
};
