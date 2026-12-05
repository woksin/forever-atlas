// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useAdapterDriftCheck } from '../AdapterDrift/AdapterDriftNotice';
import { ImportDriftNotices } from '../ImportDriftNotices';
import { type ChangeEvent, useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { accountsText } from '../../accountsText';
import { CharactersInWorkspace } from '../../../Characters/Roster/Directory/Directory';
import { ImportQuestProgress } from './Importing/Importing';
import { PreviewQuestProgress, type QuestProgressPreview } from './Previewing/Previewing';

export const QuestProgressImport = ({ workspaceId }: { workspaceId?: string }) => {
    const { quest: text } = useTranslation(accountsText);
    const format = useMessageFormat();
    const [characters] = CharactersInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const drift = useAdapterDriftCheck();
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
        drift.clear();
        if (file.size > 16 * 1024 * 1024) {
            setError(text.tooLarge);
            return;
        }

        setBusy(true);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            if (await drift.refuses(workspaceId, 'quest', [content], file.name)) return;
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (!outcome.isSuccess || !outcome.response) {
                setError(outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || text.previewFailed);
                return;
            }
            const preview = outcome.response as QuestProgressPreview;
            setReview({ content, preview });
            if (preview.characters.length === 1) setSourceCharacter(preview.characters[0].key);
        } catch {
            setError(text.unreadable);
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
                setError(outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || text.importFailed);
            }
        } catch {
            setError(text.importFailed);
        } finally {
            setBusy(false);
        }
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <ImportDriftNotices finding={drift.finding} workspaceId={workspaceId} />
            <Typography color='text.secondary'>
                {text.intro}
            </Typography>
            <Button variant='outlined' component='label' disabled={!workspaceId || busy} sx={{ alignSelf: 'flex-start' }}>
                {text.choose}
                <input type='file' accept='.lua' hidden onChange={chooseFile} />
            </Button>
            {error && <Alert severity='error'>{error}</Alert>}
            {done && <Alert severity='success'>{text.recorded}</Alert>}
            {review && <>
                <Typography variant='subtitle1'>{format.fill(text.source, { source: review.preview.source })}</Typography>
                <TextField select label={text.fileCharacter} value={sourceCharacter} disabled={busy}
                    onChange={event => { setSourceCharacter(event.target.value); setDone(false); }}>
                    {review.preview.characters.map(character => <MenuItem key={character.key} value={character.key}>
                        {format.fill(text.completed, { key: character.key, count: character.completedCount })}
                    </MenuItem>)}
                </TextField>
                {targets.length === 0 && <Alert severity='info'>{text.noTargets}</Alert>}
                <TextField select label={text.atlasCharacter} value={target} disabled={busy || targets.length === 0}
                    onChange={event => { setTarget(event.target.value); setDone(false); }}>
                    {targets.map(character => <MenuItem key={character.id.toString()} value={character.id.toString()}>
                        {character.name} · {character.region} / {character.ruleset}
                    </MenuItem>)}
                </TextField>
                <Button variant='contained' disabled={busy || !sourceCharacter || !target} sx={{ alignSelf: 'flex-start' }} onClick={confirm}>
                    {text.confirm}
                </Button>
            </>}
        </Box>
    );
};
