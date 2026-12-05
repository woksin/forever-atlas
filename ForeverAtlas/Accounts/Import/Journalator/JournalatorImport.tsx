// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useAdapterDriftCheck } from '../AdapterDrift/AdapterDriftNotice';
import { ImportDriftNotices } from '../ImportDriftNotices';
import { type ChangeEvent, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { accountsText } from '../../accountsText';
import { Alert, Box, Button, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { ImportJournalatorLog } from './Importing/Importing';
import { PreviewJournalatorLog, type JournalatorLogPreview } from './Previewing/Previewing';

type Review = { content: string; preview: JournalatorLogPreview };

export const JournalatorImport = ({ workspaceId }: { workspaceId?: string }) => {
    const accounts = useTranslation(accountsText);
    const { shared, journalator: text } = accounts;
    const format = useMessageFormat();
    const drift = useAdapterDriftCheck();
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
        drift.clear();
        if (file.size > 4 * 1024 * 1024) {
            setError(format.fill(shared.tooLarge, { source: text.name, size: 4 }));
            return;
        }

        setBusy(true);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            previewCommand.workspaceId = Guid.parse(workspaceId);
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (!outcome.isSuccess || !outcome.response) {
                if (await drift.refuses(workspaceId, 'journalator', [content])) return;
                setError(outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || format.fill(shared.previewFailed, { source: text.name }));
                return;
            }
            const preview = outcome.response as JournalatorLogPreview;
            setChoices(Object.fromEntries(preview.characters
                .filter(character => character.suggestedCharacterId != null)
                .map(character => [character.key, character.suggestedCharacterId!.toString()])));
            setReview({ content, preview });
        } catch {
            setError(text.previewFailed);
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
                setError(outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || text.importFailed);
                return;
            }
            setReview(undefined);
            setDone(true);
        } catch {
            setError(text.importFailed);
        } finally {
            setBusy(false);
        }
    };

    const preview = review?.preview;
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography color='text.secondary'>{text.intro}</Typography>
            {!workspaceId && <Alert severity='info'>{text.noWorkspace}</Alert>}
            <Button variant='outlined' component='label' disabled={!workspaceId || busy} sx={{ alignSelf: 'flex-start' }}>
                {text.choose}
                <input type='file' accept='.lua' hidden onChange={onFile} />
            </Button>
            {busy && !review && <Typography color='text.secondary'>{accounts.upload.reading}</Typography>}
            <ImportDriftNotices finding={drift.finding} workspaceId={workspaceId} />
            {error && <Alert severity='error'>{error}</Alert>}
            {done && <Alert severity='success'>{text.complete}</Alert>}
            {preview && (
                <Paper variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                    <Typography variant='subtitle1'>{text.heading}</Typography>
                    {preview.skippedRows > 0 && <Alert severity='warning'>{format.fill(text.skippedRows, { count: preview.skippedRows })}</Alert>}
                    {preview.unsupportedSections > 0 && <Alert severity='warning'>{format.fill(text.unsupportedSections, { count: preview.unsupportedSections })}</Alert>}
                    {preview.characters.map(character => (
                        <Box key={character.key} sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                            <Typography sx={{ fontWeight: 700 }}>{character.name} · {character.realm}</Typography>
                            <Typography variant='body2' color='text.secondary'>
                                {format.fill(text.activity, { sales: character.sales, purchases: character.purchases,
                                    expirations: character.expirations, cancellations: character.cancellations, postings: character.postings,
                                    vendorSales: character.vendorSales, vendorPurchases: character.vendorPurchases })}
                            </Typography>
                            <Typography variant='body2' color='text.secondary'>
                                {new Date(character.firstAt).toLocaleDateString(format.locale)} – {new Date(character.lastAt).toLocaleDateString(format.locale)}
                            </Typography>
                            <TextField select size='small' label={format.fill(shared.characterFor, { name: character.name })} value={choices[character.key] ?? ''} disabled={busy}
                                onChange={event => setChoices(current => ({ ...current, [character.key]: event.target.value }))} sx={{ maxWidth: 420 }}>
                                <MenuItem value=''>{shared.skip}</MenuItem>
                                {character.targets.map(target => (
                                    <MenuItem key={target.id.toString()} value={target.id.toString()}>{target.name} · {target.region} / {target.ruleset}</MenuItem>
                                ))}
                            </TextField>
                            {character.targets.length === 0 && <Typography variant='body2' color='text.secondary'>{text.noEligible}</Typography>}
                        </Box>
                    ))}
                    {duplicated && <Alert severity='warning'>{shared.duplicated}</Alert>}
                    <Box sx={{ display: 'flex', gap: 1 }}>
                        <Button variant='contained' onClick={confirm} disabled={!canConfirm}>
                            {busy ? accounts.upload.importing : format.fill(shared.confirm, { count: chosen.length })}
                        </Button>
                        <Button onClick={() => setReview(undefined)} disabled={busy}>{accounts.upload.cancel}</Button>
                    </Box>
                </Paper>
            )}
        </Box>
    );
};
