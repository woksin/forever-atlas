// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type ChangeEvent, useState } from 'react';
import { Alert, Box, Button, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { formatCopper } from '../../../Design/format';
import { ImportDataStoreInventory } from './Importing/Importing';
import { PreviewDataStoreInventory, type DataStoreInventoryPreview, type DataStorePreviewCharacter, type DataStoreTarget } from './Previewing/Previewing';

const maxBytes = 8 * 1024 * 1024;
type Review = { files: string[]; preview: DataStoreInventoryPreview };

const withinLimits = (files: File[]) =>
    files.length >= 2 && files.length <= 6 && files.reduce((size, file) => size + file.size, 0) <= maxBytes;

const holdings = (character: DataStorePreviewCharacter) => [
    character.bagStacks != null && `bags: ${character.bagStacks} stacks`,
    character.bankStacks != null && `bank: ${character.bankStacks} stacks`,
    character.mailStacks != null && `mail: ${character.mailStacks} stacks`,
    character.auctionListings != null && `auctions: ${character.auctionListings} listings`,
    character.money != null && formatCopper(Number(character.money)),
    character.currencies != null && `currencies: ${character.currencies}`,
].filter(Boolean).join(' · ');

const nameFor = (character: DataStorePreviewCharacter) =>
    `${character.name} · ${character.realm || 'blank realm'} · record ${character.dataStoreId}`;

const targetLabel = (target: DataStoreTarget) =>
    `${target.name}${target.class ? ` · ${target.class}` : ''}${target.level != null ? ` · level ${target.level}` : ''} · ${target.region} / ${target.ruleset}`;

export const DataStoreImport = ({ workspaceId }: { workspaceId?: string }) => {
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
        if (selected.length === 0 || !workspaceId || busy) return;
        setReview(undefined);
        setChoices({});
        setDone(false);
        setError(undefined);
        if (!withinLimits(selected)) {
            setError('Choose DataStore.lua and one to five supported module files (8 MiB total).');
            return;
        }

        setBusy(true);
        try {
            const files = await Promise.all(selected.map(async file => new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer())));
            previewCommand.workspaceId = Guid.parse(workspaceId);
            previewCommand.files = files;
            const outcome = await previewCommand.execute();
            if (!outcome.isSuccess || !outcome.response) {
                setError(outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || 'The DataStore files could not be previewed.');
                return;
            }
            setReview({ files, preview: outcome.response as DataStoreInventoryPreview });
        } catch {
            setError('Could not read or preview the selected UTF-8 Lua files.');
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
                setError(outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || 'The DataStore inventory could not be imported.');
                return;
            }
            setDone(true);
            setReview(undefined);
        } catch {
            setError('The DataStore inventory could not be imported.');
        } finally {
            setBusy(false);
        }
    };

    const preview = review?.preview;
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography color='text.secondary'>
                Select DataStore.lua and any of DataStore_Containers.lua, DataStore_Mails.lua, DataStore_Auctions.lua,
                DataStore_Characters.lua and DataStore_Currencies.lua together from the same WTF/Account/&lt;account&gt;/SavedVariables folder.
            </Typography>
            <Button variant='outlined' component='label' disabled={!workspaceId || busy} sx={{ alignSelf: 'flex-start' }}>
                Choose DataStore files
                <input type='file' accept='.lua' multiple hidden onChange={onFiles} />
            </Button>
            {busy && !review && <Typography color='text.secondary'>Reading preview…</Typography>}
            {error && <Alert severity='error'>{error}</Alert>}
            {done && <Alert severity='success'>DataStore inventory recorded.</Alert>}
            {preview && (
                <Paper variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                    <Alert severity='info'>
                        Choose one DataStore record per workspace character. A blank-realm record and a named-realm record may belong to the same character.
                        Nothing is matched automatically. These partial observations do not replace dated data or undated data from another source.
                    </Alert>
                    {!preview.characters.some(character => character.hasInventory) && <Typography>No supported inventory was found in these files.</Typography>}
                    {preview.targets.length === 0 && <Typography>Add characters to this workspace before importing DataStore inventory.</Typography>}
                    {preview.characters.map(character => (
                        <Box key={character.dataStoreId} sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                            <Typography sx={{ fontWeight: 700 }}>{nameFor(character)}</Typography>
                            <Typography variant='body2' color='text.secondary'>{holdings(character) || 'No supported inventory in the selected modules'}</Typography>
                            {character.hasInventory && preview.targets.length > 0 && (
                                <TextField select size='small' label={`Workspace character for ${nameFor(character)}`}
                                    value={choices[character.dataStoreId] ?? ''} disabled={busy} sx={{ maxWidth: 520 }}
                                    onChange={event => setChoices(current => ({ ...current, [character.dataStoreId]: event.target.value }))}>
                                    <MenuItem value=''>Do not import</MenuItem>
                                    {preview.targets.map(target => <MenuItem key={target.id.toString()} value={target.id.toString()}>{targetLabel(target)}</MenuItem>)}
                                </TextField>
                            )}
                        </Box>
                    ))}
                    {duplicated && <Alert severity='warning'>Choose only one DataStore record for each workspace character.</Alert>}
                    <Box sx={{ display: 'flex', gap: 1 }}>
                        <Button variant='contained' onClick={confirm} disabled={busy || !chosen.length || duplicated}>
                            {busy ? 'Importing…' : `Confirm import (${chosen.length})`}
                        </Button>
                        <Button onClick={() => setReview(undefined)} disabled={busy}>Cancel</Button>
                    </Box>
                </Paper>
            )}
        </Box>
    );
};
