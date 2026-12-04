// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ChangeEvent, useState } from 'react';
import { Alert, Box, Button, Chip, Paper, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { ImportPreview, PreviewSavedVariables } from './Upload';
import { ImportAccountExport } from '../Importing/Importing';
import { CompletenessChip } from '../../../Design/CompletenessChip';

type Phase = 'idle' | 'previewing' | 'previewed' | 'importing' | 'done' | 'failed';

const readText = (file: File) => new Promise<string>((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(String(reader.result));
    reader.onerror = () => reject(reader.error);
    reader.readAsText(file);
});

export const UploadImport = ({ workspaceId }: { workspaceId?: string }) => {
    const [preview] = PreviewSavedVariables.use();
    const [importExport] = ImportAccountExport.use();
    const [phase, setPhase] = useState<Phase>('idle');
    const [result, setResult] = useState<ImportPreview>();
    const [message, setMessage] = useState<string>();

    const fail = (text: string) => { setMessage(text); setPhase('failed'); };

    const onFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.target.files?.[0];
        event.target.value = '';
        if (!file || !workspaceId) return;
        setPhase('previewing');
        setMessage(undefined);
        try {
            preview.content = await readText(file);
            preview.workspaceId = Guid.parse(workspaceId);
            const outcome = await preview.execute();
            if (outcome.isSuccess && outcome.response) {
                setResult(outcome.response as ImportPreview);
                setPhase('previewed');
            } else {
                fail(outcome.isValid ? 'The file could not be previewed.' : 'The file is not a valid ForeverAtlas SavedVariables export.');
            }
        } catch {
            fail('The file could not be read.');
        }
    };

    const confirm = async () => {
        if (!result || !workspaceId) return;
        setPhase('importing');
        try {
            importExport.export = result.export;
            importExport.workspaceId = Guid.parse(workspaceId);
            const outcome = await importExport.execute();
            if (outcome.isSuccess) setPhase('done');
            else fail('The import failed.');
        } catch {
            fail('The import failed.');
        }
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Button variant='outlined' component='label' disabled={!workspaceId || phase === 'previewing' || phase === 'importing'} sx={{ alignSelf: 'flex-start' }}>
                Choose ForeverAtlas.lua
                <input type='file' accept='.lua' hidden onChange={onFile} />
            </Button>
            {!workspaceId && <Typography color='text.secondary'>Waiting for a workspace…</Typography>}
            {phase === 'previewing' && <Typography color='text.secondary'>Reading preview…</Typography>}
            {phase === 'failed' && <Alert severity='error'>{message}</Alert>}
            {phase === 'done' && <Alert severity='success'>Import recorded.</Alert>}
            {(phase === 'previewed' || phase === 'importing') && result && (
                <Paper variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                    {result.alreadyImported && <Alert severity='info'>Already imported — nothing new will be recorded</Alert>}
                    {result.warnings.map(w => <Alert key={w} severity='warning'>{w}</Alert>)}
                    {result.characters.length === 0 && <Typography color='text.secondary'>This export contains no characters.</Typography>}
                    {result.characters.map(c => (
                        <Box key={c.name}>
                            <Typography sx={{ fontWeight: 700 }}>{c.name} {c.level != null && `· level ${c.level}`} {!c.isKnown && <Chip size='small' label='New' sx={{ ml: 1 }} />}</Typography>
                            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', mt: 0.5 }}>
                                {c.sections.map(s => <Box key={s.name} sx={{ display: 'flex', gap: 0.5, alignItems: 'center' }}><Typography variant='body2'>{s.name}</Typography><CompletenessChip completeness={s.completeness} /></Box>)}
                            </Box>
                        </Box>
                    ))}
                    <Box sx={{ display: 'flex', gap: 1 }}>
                        <Button variant='contained' onClick={confirm} disabled={phase === 'importing'}>{phase === 'importing' ? 'Importing…' : 'Confirm import'}</Button>
                        <Button onClick={() => { setPhase('idle'); setResult(undefined); }} disabled={phase === 'importing'}>Cancel</Button>
                    </Box>
                </Paper>
            )}
        </Box>
    );
};
