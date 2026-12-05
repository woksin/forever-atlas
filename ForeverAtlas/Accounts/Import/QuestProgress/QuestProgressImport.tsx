// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type ChangeEvent, useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { CharactersInWorkspace } from '../../../Characters/Roster/Directory/Directory';
import { ImportQuestProgress } from './Importing/Importing';
import { PreviewQuestProgress, type QuestProgressPreview } from './Previewing/Previewing';

export const QuestProgressImport = ({ workspaceId }: { workspaceId?: string }) => {
    const [characters] = CharactersInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const [previewCommand] = PreviewQuestProgress.use();
    const [importCommand] = ImportQuestProgress.use();
    const [review, setReview] = useState<{ content: string; preview: QuestProgressPreview }>();
    const [sourceCharacter, setSourceCharacter] = useState('');
    const [target, setTarget] = useState('');
    const [busy, setBusy] = useState(false);
    const [done, setDone] = useState(false);
    const [error, setError] = useState<string>();
    const targets = characters.data.filter(character => !character.isDemo);

    const chooseFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (!file || !workspaceId || busy) return;
        setReview(undefined);
        setSourceCharacter('');
        setTarget('');
        setDone(false);
        setError(undefined);
        if (file.size > 16 * 1024 * 1024) {
            setError('Choose a SavedVariables file no larger than 16 MiB.');
            return;
        }

        setBusy(true);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (!outcome.isSuccess || !outcome.response) {
                setError(outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || 'The quest file could not be previewed.');
                return;
            }
            const preview = outcome.response as QuestProgressPreview;
            setReview({ content, preview });
            if (preview.characters.length === 1) setSourceCharacter(preview.characters[0].key);
        } catch {
            setError('The quest file could not be read or previewed.');
        } finally {
            setBusy(false);
        }
    };

    const confirm = async () => {
        if (!workspaceId || !review || !sourceCharacter || !target || busy) return;
        setBusy(true);
        setError(undefined);
        setDone(false);
        try {
            importCommand.workspaceId = Guid.parse(workspaceId);
            importCommand.characterId = Guid.parse(target);
            importCommand.sourceCharacter = sourceCharacter;
            importCommand.content = review.content;
            const outcome = await importCommand.execute();
            if (outcome.isSuccess) {
                setDone(true);
                setSourceCharacter('');
                setTarget('');
            } else {
                setError(outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || 'Quest progress could not be imported.');
            }
        } catch {
            setError('Quest progress could not be imported.');
        } finally {
            setBusy(false);
        }
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography color='text.secondary'>
                Import the Questie .lua file from account SavedVariables, or RXPGuides.lua from a character's SavedVariables folder.
                Choose the matching Atlas character. These files provide some completed quest IDs but no observation time or active quest log.
            </Typography>
            <Button variant='outlined' component='label' disabled={!workspaceId || busy} sx={{ alignSelf: 'flex-start' }}>
                Choose quest SavedVariables
                <input type='file' accept='.lua' hidden onChange={chooseFile} />
            </Button>
            {error && <Alert severity='error'>{error}</Alert>}
            {done && <Alert severity='success'>Quest progress recorded. See the character's Quest progress in Progression.</Alert>}
            {review && <>
                <Typography variant='subtitle1'>Detected source: {review.preview.source}</Typography>
                <TextField select label='Character in the file' value={sourceCharacter} disabled={busy}
                    onChange={event => { setSourceCharacter(event.target.value); setDone(false); }}>
                    {review.preview.characters.map(character => <MenuItem key={character.key} value={character.key}>
                        {character.key} · {character.completedCount} completed
                    </MenuItem>)}
                </TextField>
                {targets.length === 0 && <Alert severity='info'>Import a character into this workspace before adding quest progress.</Alert>}
                <TextField select label='Atlas character' value={target} disabled={busy || targets.length === 0}
                    onChange={event => { setTarget(event.target.value); setDone(false); }}>
                    {targets.map(character => <MenuItem key={character.id.toString()} value={character.id.toString()}>
                        {character.name} · {character.region} / {character.ruleset}
                    </MenuItem>)}
                </TextField>
                <Button variant='contained' disabled={busy || !sourceCharacter || !target} sx={{ alignSelf: 'flex-start' }} onClick={confirm}>
                    Confirm quest progress import
                </Button>
            </>}
        </Box>
    );
};
