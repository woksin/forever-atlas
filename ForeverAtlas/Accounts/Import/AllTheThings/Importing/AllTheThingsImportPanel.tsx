// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useAdapterDriftCheck } from '../../AdapterDrift/AdapterDriftNotice';
import { ImportDriftNotices } from '../../ImportDriftNotices';
import { type ChangeEvent, useId, useState } from 'react';
import { type ICommandResult } from '@cratis/arc/commands';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../../Localization/useMessageFormat';
import { accountsText } from '../../../accountsText';
import { Alert, Button, Paper, Stack, TextField, Typography } from '@mui/material';
import { PreviewAllTheThings, type AttCategoryCount, type AttPreview } from '../Previewing/Previewing';
import { ImportAllTheThings } from './Importing';

type Review = { fileName: string; content: string; preview: AttPreview };

const failureMessage = (outcome: ICommandResult, fallback: string, unauthorized: string) => {
    if (!outcome.isAuthorized) return unauthorized;
    return outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback;
};

const counts = (categories: readonly AttCategoryCount[], empty: string) =>
    categories.map(category => `${category.category}: ${category.collectedCount}`).join(' · ') || empty;

export const AllTheThingsImportPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const { att: text } = useTranslation(accountsText);
    const format = useMessageFormat();
    const drift = useAdapterDriftCheck();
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
        drift.clear();
        if (file.size > 16 * 1024 * 1024) {
            setError(text.tooLarge);
            return;
        }

        let failure = text.unreadable;
        setBusy(true);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            if (await drift.refuses(workspaceId, 'allthethings', [content])) return;
            failure = text.previewFailed;
            previewCommand.workspaceId = workspaceId;
            previewCommand.account = account.trim();
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (outcome.isSuccess && outcome.response) {
                setReview({ fileName: file.name, content, preview: outcome.response });
            } else {
                setError(failureMessage(outcome, failure, text.unauthorized));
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

        const failure = text.importFailed;
        setError(undefined);
        setBusy(true);
        try {
            importCommand.workspaceId = workspaceId;
            importCommand.account = review.preview.account;
            importCommand.content = review.content;
            const outcome = await importCommand.execute();
            if (outcome.isSuccess) {
                setReview(undefined);
                setNotice(text.accepted);
            } else {
                setError(failureMessage(outcome, failure, text.unauthorized));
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
            <ImportDriftNotices finding={drift.finding} workspaceId={workspaceId} />
            <Typography variant='h3' component='h3'>{text.title}</Typography>
            <Typography>{text.intro}</Typography>
            <TextField label={text.alias} value={account} disabled={busy} slotProps={{ htmlInput: { maxLength: 80 } }} onChange={event => {
                setAccount(event.target.value);
                setReview(undefined);
                setError(undefined);
                setNotice(undefined);
            }} />
            <Typography component='label' htmlFor={inputId}>{text.choose}</Typography>
            <input id={inputId} type='file' accept='.lua' onChange={onFile} disabled={busy || !account.trim()} />
            {notice && <Alert severity='success'>{notice}</Alert>}
            {error && <Alert severity='error'>{error}</Alert>}
            {review && <Stack spacing={1}>
                <Typography variant='subtitle1'>{format.fill(text.preview, { file: review.fileName, account: review.preview.account })}</Typography>
                <Typography>{format.fill(text.accountCache, { counts: counts(review.preview.accountCategories, text.noTables) })}</Typography>
                {review.preview.characters.map(character => <Typography key={character.characterKey}>
                    {format.fill(text.characterLine, { name: character.name ?? character.characterKey, realm: character.realm ? format.fill(text.realm, { realm: character.realm }) : '', counts: counts(character.categories, text.noTables) })}
                </Typography>)}
                {review.preview.alreadyImported ? <Typography>{text.alreadyImported}</Typography> : <>
                    <Typography>{text.replaces}</Typography>
                    <Button onClick={accept} disabled={busy} sx={{ alignSelf: 'start' }}>{text.import}</Button>
                </>}
            </Stack>}
        </Stack>
    </Paper>;
};
