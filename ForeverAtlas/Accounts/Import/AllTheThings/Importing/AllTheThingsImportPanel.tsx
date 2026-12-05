// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type ChangeEvent, useId, useState } from 'react';
import { type ICommandResult } from '@cratis/arc/commands';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, Paper, Stack, TextField, Typography } from '@mui/material';
import { PreviewAllTheThings, type AttCategoryCount, type AttPreview } from '../Previewing/Previewing';
import { ImportAllTheThings } from './Importing';

type Review = { fileName: string; content: string; preview: AttPreview };

const failureMessage = (outcome: ICommandResult, fallback: string) => {
    if (!outcome.isAuthorized) return 'You are not authorized to import collections in this workspace.';
    return outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback;
};

const counts = (categories: readonly AttCategoryCount[]) =>
    categories.map(category => `${category.category}: ${category.collectedCount}`).join(' · ') || 'No supported tables in this file';

export const AllTheThingsImportPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [previewCommand, , clearPreview] = PreviewAllTheThings.use();
    const [importCommand, , clearImport] = ImportAllTheThings.use();
    const [account, setAccount] = useState('');
    const [review, setReview] = useState<Review>();
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();
    const [notice, setNotice] = useState<string>();
    const inputId = useId();

    const onFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (!file || busy) return;

        setReview(undefined);
        setError(undefined);
        setNotice(undefined);
        if (file.size > 16 * 1024 * 1024) {
            setError('Choose a SavedVariables file no larger than 16 MiB.');
            return;
        }

        let failure = 'The file could not be read as UTF-8 Lua.';
        setBusy(true);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            failure = 'The AllTheThings preview could not be loaded.';
            previewCommand.workspaceId = workspaceId;
            previewCommand.account = account.trim();
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (outcome.isSuccess && outcome.response) {
                setReview({ fileName: file.name, content, preview: outcome.response });
            } else {
                setError(failureMessage(outcome, failure));
            }
        } catch {
            setError(failure);
        } finally {
            clearPreview();
            setBusy(false);
        }
    };

    const accept = async () => {
        if (!review || review.preview.alreadyImported || busy) return;

        const failure = 'The AllTheThings file could not be imported. Preview it again before retrying.';
        setError(undefined);
        setBusy(true);
        try {
            importCommand.workspaceId = workspaceId;
            importCommand.account = review.preview.account;
            importCommand.content = review.content;
            const outcome = await importCommand.execute();
            if (outcome.isSuccess) {
                setReview(undefined);
                setNotice('AllTheThings import accepted.');
            } else {
                setError(failureMessage(outcome, failure));
            }
        } catch {
            setError(failure);
        } finally {
            clearImport();
            setBusy(false);
        }
    };

    return <Paper variant='outlined' sx={{ p: 2 }}>
        <Stack spacing={1.5} aria-busy={busy}>
            <Typography variant='h3' component='h3'>Import AllTheThings collections</Typography>
            <Typography>After the game writes the account-level file, choose it and review the saved category counts before importing. Use the same alias for subsequent files from this game account. Do not enter your account credentials.</Typography>
            <TextField label='Account alias' value={account} disabled={busy} slotProps={{ htmlInput: { maxLength: 80 } }} onChange={event => {
                setAccount(event.target.value);
                setReview(undefined);
                setError(undefined);
                setNotice(undefined);
            }} />
            <Typography component='label' htmlFor={inputId}>Choose AllTheThings.lua</Typography>
            <input id={inputId} type='file' accept='.lua' onChange={onFile} disabled={busy || !account.trim()} />
            {notice && <Alert severity='success'>{notice}</Alert>}
            {error && <Alert severity='error'>{error}</Alert>}
            {review && <Stack spacing={1}>
                <Typography variant='subtitle1'>Preview: {review.fileName} · {review.preview.account}</Typography>
                <Typography>Account cache: {counts(review.preview.accountCategories)}</Typography>
                {review.preview.characters.map(character => <Typography key={character.characterKey}>
                    {character.name ?? character.characterKey}{character.realm && ` — ${character.realm}`}: {counts(character.categories)}
                </Typography>)}
                {review.preview.alreadyImported ? <Typography>This file was already imported for this alias.</Typography> : <>
                    <Typography>Importing replaces the displayed ATT snapshot for this alias. It does not change roster or goal progress.</Typography>
                    <Button onClick={accept} disabled={busy} sx={{ alignSelf: 'start' }}>Import AllTheThings snapshot</Button>
                </>}
            </Stack>}
        </Stack>
    </Paper>;
};
