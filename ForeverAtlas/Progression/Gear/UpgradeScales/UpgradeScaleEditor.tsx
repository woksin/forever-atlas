// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { UpgradeScalesInWorkspace } from './UpgradeScaleBook';
import { SaveUpgradeScale } from './Saving/Saving';
import { PawnScaleImport } from './PawnScaleImport';
import { PawnScaleExport } from './PawnScaleExport';

type Scale = ReturnType<typeof UpgradeScalesInWorkspace.use>[0]['data'][number]['scales'][number];

const example = 'ITEM_MOD_STAMINA_SHORT = 1\nITEM_MOD_STRENGTH_SHORT = 0.5';

const parseWeights = (text: string) => {
    const tokens = new Set<string>();
    const weights: { token: string; weight: number }[] = [];
    for (const line of text.split('\n')) {
        if (!line.trim()) continue;
        const match = /^([A-Za-z0-9_]{1,64})\s*=\s*([+-]?(?:\d+(?:\.\d+)?|\.\d+)(?:[eE][+-]?\d+)?)$/.exec(line.trim());
        if (!match) return undefined;
        const [, token, raw] = match;
        const weight = Number(raw);
        if (tokens.has(token) || Math.abs(weight) > 1000 || weights.length >= 32) return undefined;
        tokens.add(token);
        weights.push({ token, weight });
    }
    return weights;
};

const ScaleForm = ({ workspaceId, scale, onSaved }: { workspaceId: Guid; scale?: Scale; onSaved: (id: string) => void }) => {
    const [name, setName] = useState(scale?.name ?? '');
    const [text, setText] = useState(scale?.weights.map(row => `${row.token} = ${row.weight}`).join('\n') ?? '');
    const [save, setValues] = SaveUpgradeScale.use();
    const runner = useCommandRunner('The upgrade scale could not be saved.');
    const weights = parseWeights(text);
    const submit = async () => {
        if (!weights || !name.trim()) return;
        const scaleId = scale ? Guid.parse(String(scale.id)) : Guid.create();
        setValues({ workspaceId, scaleId, name, weights });
        if (await runner.run(() => save.execute())) onSaved(scaleId.toString());
    };

    return (
        <Box component='form' onSubmit={event => { event.preventDefault(); void submit(); }} sx={{ display: 'grid', gap: 1 }}>
            <TextField label='Scale name' size='small' value={name} onChange={event => setName(event.target.value)} slotProps={{ htmlInput: { maxLength: 80 } }} />
            <TextField label='Stat weights' multiline minRows={3} value={text} onChange={event => setText(event.target.value)} error={!weights}
                helperText={weights ? 'Use the exact client stat tokens from the export’s items → stats rows, one TOKEN = weight per line. A blank scale does not score items.'
                    : 'Enter up to 32 distinct client tokens with decimal weights between −1000 and 1000.'} />
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                <Button type='submit' variant='contained' disabled={!weights || !name.trim() || runner.busy}>Save scale</Button>
                {!scale && <Button onClick={() => { setText(example); setName('Example scale'); }}>Load example (not a recommendation)</Button>}
            </Box>
            {runner.errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
            {runner.succeeded && <Typography role='status' variant='body2'>Scale saved.</Typography>}
        </Box>
    );
};

export const UpgradeScaleEditor = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = UpgradeScalesInWorkspace.use({ workspaceId });
    const [editing, setEditing] = useState('');
    const [pastingPawn, setPastingPawn] = useState(false);
    const scales = query.data[0]?.scales ?? [];
    const scale = scales.find(candidate => String(candidate.id) === editing);
    return (
        <Box component='section' sx={{ display: 'grid', gap: 1 }}>
            <Typography variant='h6' component='h2'>Workspace stat scales</Typography>
            <Typography variant='body2' color='text.secondary'>Choose what matters to you. These weights are not class or spec recommendations.</Typography>
            <QueryState {...query}>
                {pastingPawn
                    ? <PawnScaleImport key={workspaceId.toString()} workspaceId={workspaceId} onCancel={() => setPastingPawn(false)}
                        onSaved={id => { setEditing(id); setPastingPawn(false); }} />
                    : <Box><Button onClick={() => setPastingPawn(true)}>Paste Pawn scale</Button></Box>}
                <TextField select label='Scale to edit' size='small' value={scale ? editing : ''} onChange={event => setEditing(event.target.value)}>
                    <MenuItem value=''>New empty scale</MenuItem>
                    {scales.map(row => <MenuItem key={String(row.id)} value={String(row.id)}>{row.name}</MenuItem>)}
                </TextField>
                {editing && !scale ? <Typography color='text.secondary' role='status'>Waiting for the saved scale…</Typography>
                    : <ScaleForm key={editing} workspaceId={workspaceId} scale={scale} onSaved={setEditing} />}
                {scale && <PawnScaleExport key={String(scale.id)} name={scale.name} weights={scale.weights} />}
            </QueryState>
        </Box>
    );
};
