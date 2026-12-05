// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type ChangeEvent, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { ImportJournalatorLog } from './Importing/Importing';
import { PreviewJournalatorLog, type JournalatorLogPreview } from './Previewing/Previewing';

type Review = { content: string; preview: JournalatorLogPreview };

export const JournalatorImport = ({ workspaceId }: { workspaceId?: string }) => {
    const [previewCommand] = PreviewJournalatorLog.use();
    const [importCommand] = ImportJournalatorLog.use();
    const [review, setReview] = useState<Review>();
    const [choices, setChoices] = useState<Record<string, string>>({});
    const [busy, setBusy] = useState(false);
    const [done, setDone] = useState(false);
    const [error, setError] = useState<string>();

    const onFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (!file || !workspaceId) return;
        if (busy) return;
        setReview(undefined);
        setDone(false);
        setError(undefined);
        if (file.size > 4 * 1024 * 1024) {
            setError('Choose a Journalator file no larger than 4 MiB.');
            return;
        }

        setBusy(true);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            previewCommand.workspaceId = Guid.parse(workspaceId);
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (!outcome.isSuccess || !outcome.response) {
                setError(outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || 'The Journalator file could not be previewed.');
                return;
            }
            const preview = outcome.response as JournalatorLogPreview;
            setChoices(Object.fromEntries(preview.characters
                .filter(character => character.suggestedCharacterId != null)
                .map(character => [character.key, character.suggestedCharacterId!.toString()])));
            setReview({ content, preview });
        } catch {
            setError('The Journalator file could not be read or previewed.');
        } finally {
            setBusy(false);
        }
    };

    const chosen = Object.entries(choices).filter(([, target]) => target);
    const duplicated = new Set(chosen.map(([, target]) => target)).size !== chosen.length;

    const canConfirm = !busy && chosen.length > 0 && !duplicated;

    const confirm = async () => {
        if (!canConfirm) return;
        if (!review || !workspaceId) return;
        setBusy(true);
        setError(undefined);
        try {
            importCommand.workspaceId = Guid.parse(workspaceId);
            importCommand.content = review.content;
            importCommand.choices = chosen.map(([sourceKey, target]) => ({ sourceKey, characterId: Guid.parse(target) }));
            const outcome = await importCommand.execute();
            if (!outcome.isSuccess) {
                setError(outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || 'The Journalator log could not be imported.');
                return;
            }
            setReview(undefined);
            setDone(true);
        } catch {
            setError('The Journalator log could not be imported.');
        } finally {
            setBusy(false);
        }
    };

    const preview = review?.preview;
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography color='text.secondary'>
                Preview a legacy Journalator.lua from WTF/Account/&lt;account&gt;/SavedVariables. Only uncompressed auction logs are supported; current compressed archives cannot be imported.
                Sales and purchases can count in the Ledger. Atlas auction mail takes precedence when the sources may overlap.
            </Typography>
            {!workspaceId && <Alert severity='info'>Select a workspace with existing characters.</Alert>}
            <Button variant='outlined' component='label' disabled={!workspaceId || busy} sx={{ alignSelf: 'flex-start' }}>
                Choose Journalator.lua
                <input type='file' accept='.lua' hidden onChange={onFile} />
            </Button>
            {busy && !review && <Typography color='text.secondary'>Reading preview…</Typography>}
            {error && <Alert severity='error'>{error}</Alert>}
            {done && <Alert severity='success'>Journalator import complete. New rows appear in the Ledger.</Alert>}
            {preview && (
                <Paper variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                    <Typography variant='subtitle1'>Uncompressed Journalator log, version 1</Typography>
                    {preview.hasArchive && <Alert severity='warning'>The compressed archive in this file will be ignored.</Alert>}
                    {preview.skippedRows > 0 && <Alert severity='warning'>{preview.skippedRows} unsupported or invalid rows will be skipped.</Alert>}
                    {preview.unsupportedSections > 0 && <Alert severity='warning'>{preview.unsupportedSections} unrecognized sections will be skipped.</Alert>}
                    {preview.characters.map(character => (
                        <Box key={character.key} sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                            <Typography sx={{ fontWeight: 700 }}>{character.name} · {character.realm}</Typography>
                            <Typography variant='body2' color='text.secondary'>
                                {character.sales} sales · {character.purchases} purchases · {character.expirations} expirations · {character.cancellations} cancellations · {character.postings} postings
                            </Typography>
                            <Typography variant='body2' color='text.secondary'>
                                {new Date(character.firstAt).toLocaleDateString()} – {new Date(character.lastAt).toLocaleDateString()}
                            </Typography>
                            <TextField select size='small' label={`Forever Atlas character for ${character.name}`} value={choices[character.key] ?? ''} disabled={busy}
                                onChange={event => setChoices(current => ({ ...current, [character.key]: event.target.value }))} sx={{ maxWidth: 420 }}>
                                <MenuItem value=''>Do not import</MenuItem>
                                {character.targets.map(target => (
                                    <MenuItem key={target.id.toString()} value={target.id.toString()}>{target.name} · {target.region} / {target.ruleset}</MenuItem>
                                ))}
                            </TextField>
                            {character.targets.length === 0 && <Typography variant='body2' color='text.secondary'>No eligible workspace character for this log.</Typography>}
                        </Box>
                    ))}
                    {duplicated && <Alert severity='warning'>Each Forever Atlas character can be chosen once.</Alert>}
                    <Box sx={{ display: 'flex', gap: 1 }}>
                        <Button variant='contained' onClick={confirm} disabled={!canConfirm}>
                            {busy ? 'Importing…' : `Confirm import for ${chosen.length} character(s)`}
                        </Button>
                        <Button onClick={() => setReview(undefined)} disabled={busy}>Cancel</Button>
                    </Box>
                </Paper>
            )}
        </Box>
    );
};
