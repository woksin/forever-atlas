// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useAdapterDriftCheck } from '../AdapterDrift/AdapterDriftNotice';
import { ImportDriftNotices } from '../ImportDriftNotices';
import { type ChangeEvent, useState } from 'react';
import { Alert, Box, Button, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { accountsText } from '../../accountsText';
import { formatCopper } from '../../../Design/format';
import { ImportDataStoreInventory } from './Importing/Importing';
import { PreviewDataStoreInventory, type DataStoreInventoryPreview, type DataStorePreviewCharacter, type DataStoreTarget } from './Previewing/Previewing';

const maxBytes = 8 * 1024 * 1024;
type Review = { files: string[]; preview: DataStoreInventoryPreview };

const withinLimits = (files: File[]) =>
    files.length >= 2 && files.length <= 6 && files.reduce((size, file) => size + file.size, 0) <= maxBytes;

type DataStoreText = Record<string, string>;
type Format = ReturnType<typeof useMessageFormat>;

const holdings = (character: DataStorePreviewCharacter, text: DataStoreText, format: Format) => [
    character.bagStacks != null && format.fill(text.bags, { count: character.bagStacks }),
    character.bankStacks != null && format.fill(text.bank, { count: character.bankStacks }),
    character.mailStacks != null && format.fill(text.mail, { count: character.mailStacks }),
    character.auctionListings != null && format.fill(text.auctions, { count: character.auctionListings }),
    character.money != null && formatCopper(Number(character.money)),
    character.currencies != null && format.fill(text.currencies, { count: character.currencies }),
].filter(Boolean).join(' · ');

const nameFor = (character: DataStorePreviewCharacter, text: DataStoreText, format: Format) =>
    format.fill(text.record, { name: character.name, realm: character.realm || text.blankRealm, id: character.dataStoreId });

const targetLabel = (target: DataStoreTarget, text: DataStoreText, format: Format) =>
    format.fill(text.target, {
        name: target.name, class: target.class ? ` · ${target.class}` : '',
        level: target.level != null ? format.fill(text.levelPart, { level: target.level }) : '', region: target.region, ruleset: target.ruleset,
    });

export const DataStoreImport = ({ workspaceId }: { workspaceId?: string }) => {
    const accounts = useTranslation(accountsText);
    const text = accounts.dataStore;
    const format = useMessageFormat();
    const drift = useAdapterDriftCheck();
    const [previewCommand] = PreviewDataStoreInventory.use();
    const [importCommand] = ImportDataStoreInventory.use();
    const [review, setReview] = useState<Review>();
    const [choices, setChoices] = useState<Record<number, string>>({});
    const [busy, setBusy] = useState(false);
    const [done, setDone] = useState(false);
    const [error, setError] = useState<string>();

    const onFiles = async (event: ChangeEvent<HTMLInputElement>) => {
        const selected = Array.from(event.currentTarget.files ?? []);
        event.currentTarget.value = '';
        drift.clear();
        if (selected.length === 0 || !workspaceId || busy) return;
        setReview(undefined);
        setChoices({});
        setDone(false);
        setError(undefined);
        if (!withinLimits(selected)) {
            setError(text.tooLarge);
            return;
        }

        setBusy(true);
        try {
            const files = await Promise.all(selected.map(async file => new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer())));
            if (await drift.refuses(workspaceId, 'datastore', files)) return;
            previewCommand.workspaceId = Guid.parse(workspaceId);
            previewCommand.files = files;
            const outcome = await previewCommand.execute();
            if (!outcome.isSuccess || !outcome.response) {
                setError(outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || text.previewFailed);
                return;
            }
            setReview({ files, preview: outcome.response as DataStoreInventoryPreview });
        } catch {
            setError(text.unreadable);
        } finally {
            setBusy(false);
        }
    };

    const chosen = Object.entries(choices).filter(([, target]) => target);
    const duplicated = new Set(chosen.map(([, target]) => target)).size !== chosen.length;

    const confirm = async () => {
        if (!review || !workspaceId || busy || !chosen.length || duplicated) return;
        setBusy(true);
        setError(undefined);
        try {
            importCommand.workspaceId = Guid.parse(workspaceId);
            importCommand.files = review.files;
            importCommand.choices = chosen.map(([id, target]) => ({ dataStoreId: Number(id), characterId: Guid.parse(target) }));
            const outcome = await importCommand.execute();
            if (!outcome.isSuccess) {
                setError(outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || text.importFailed);
                return;
            }
            setDone(true);
            setReview(undefined);
        } catch {
            setError(text.importFailed);
        } finally {
            setBusy(false);
        }
    };

    const preview = review?.preview;
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <ImportDriftNotices finding={drift.finding} workspaceId={workspaceId} />
            <Typography color='text.secondary'>
                {text.intro}
            </Typography>
            <Button variant='outlined' component='label' disabled={!workspaceId || busy} sx={{ alignSelf: 'flex-start' }}>
                {text.choose}
                <input type='file' accept='.lua' multiple hidden onChange={onFiles} />
            </Button>
            {busy && !review && <Typography color='text.secondary'>{accounts.upload.reading}</Typography>}
            {error && <Alert severity='error'>{error}</Alert>}
            {done && <Alert severity='success'>{text.recorded}</Alert>}
            {preview && (
                <Paper variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                    <Alert severity='info'>
                        {text.guidance}
                    </Alert>
                    {!preview.characters.some(character => character.hasInventory) && <Typography>{text.noInventory}</Typography>}
                    {preview.targets.length === 0 && <Typography>{text.noTargets}</Typography>}
                    {preview.characters.map(character => (
                        <Box key={character.dataStoreId} sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                            <Typography sx={{ fontWeight: 700 }}>{nameFor(character, text, format)}</Typography>
                            <Typography variant='body2' color='text.secondary'>{holdings(character, text, format) || text.noSupported}</Typography>
                            {character.hasInventory && preview.targets.length > 0 && (
                                <TextField select size='small' label={format.fill(text.characterFor, { name: nameFor(character, text, format) })}
                                    value={choices[character.dataStoreId] ?? ''} disabled={busy} sx={{ maxWidth: 520 }}
                                    onChange={event => setChoices(current => ({ ...current, [character.dataStoreId]: event.target.value }))}>
                                    <MenuItem value=''>{text.skip}</MenuItem>
                                    {preview.targets.map(target => <MenuItem key={target.id.toString()} value={target.id.toString()}>{targetLabel(target, text, format)}</MenuItem>)}
                                </TextField>
                            )}
                        </Box>
                    ))}
                    {duplicated && <Alert severity='warning'>{text.duplicated}</Alert>}
                    <Box sx={{ display: 'flex', gap: 1 }}>
                        <Button variant='contained' onClick={confirm} disabled={busy || !chosen.length || duplicated}>
                            {busy ? accounts.upload.importing : format.fill(text.confirm, { count: chosen.length })}
                        </Button>
                        <Button onClick={() => setReview(undefined)} disabled={busy}>{accounts.upload.cancel}</Button>
                    </Box>
                </Paper>
            )}
        </Box>
    );
};
