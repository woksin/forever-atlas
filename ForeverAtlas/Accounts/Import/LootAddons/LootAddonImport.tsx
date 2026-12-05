// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ChangeEvent, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useAdapterDriftCheck } from '../AdapterDrift/AdapterDriftNotice';
import { ImportDriftNotices } from '../ImportDriftNotices';
import { ImportLootAddon, LootAddonImportSummary } from './Importing/Importing';
import { LootAddonPreview, PreviewLootAddon } from './Previewing/Previewing';
import { lootAddonText } from './lootAddonText';

export const lootAddonNames: Readonly<Record<string, string>> = { gargul: 'Gargul', rclootcouncil: 'RCLootCouncil Classic' };

export const LootAddonImport = ({ workspaceId }: { workspaceId?: string }) => {
    const text = useTranslation(lootAddonText);
    const format = useMessageFormat();
    const drift = useAdapterDriftCheck();
    const [preview] = PreviewLootAddon.use();
    const [record] = ImportLootAddon.use();
    const [adapter, setAdapter] = useState('gargul');
    const [review, setReview] = useState<{ content: string; result: LootAddonPreview }>();
    const [busy, setBusy] = useState(false);
    const [done, setDone] = useState<LootAddonImportSummary>();
    const [error, setError] = useState<string>();

    const clear = () => {
        setReview(undefined);
        setError(undefined);
        setDone(undefined);
        drift.clear();
    };

    const read = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (!file || !workspaceId || busy) return;
        clear();
        if (file.size > 12 * 1024 * 1024) { setError(text.tooLarge); return; }
        setBusy(true);
        try {
            let content: string;
            try { content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer()); }
            catch { setError(text.unreadable); return; }
            if (await drift.refuses(workspaceId, adapter, [content])) return;
            preview.workspaceId = Guid.parse(workspaceId);
            preview.adapterId = adapter;
            preview.content = content;
            const outcome = await preview.execute();
            if (!outcome.isSuccess || !outcome.response) { setError(text.previewFailed); return; }
            setReview({ content, result: outcome.response });
        } catch {
            setError(text.previewFailed);
        } finally {
            setBusy(false);
        }
    };

    const confirm = async () => {
        if (!review?.result.characters.length || !workspaceId || busy) return;
        setBusy(true);
        setError(undefined);
        try {
            record.workspaceId = Guid.parse(workspaceId);
            record.adapterId = adapter;
            record.content = review.content;
            const outcome = await record.execute();
            if (!outcome.isSuccess || !outcome.response) { setError(text.importFailed); return; }
            setReview(undefined);
            setDone(outcome.response);
        } catch {
            setError(text.importFailed);
        } finally {
            setBusy(false);
        }
    };

    const unmatched = done?.unmatchedReserveRows ?? review?.result.unmatchedReserveRows ?? 0;
    return <Stack spacing={1.5}>
        <Typography color='text.secondary'>{text.help}</Typography>
        <TextField label={text.adapter} select size='small' value={adapter} disabled={busy}
            onChange={event => { setAdapter(event.target.value); clear(); }} sx={{ maxWidth: 320 }}>
            {Object.entries(lootAddonNames).map(([id, name]) => <MenuItem key={id} value={id}>{name}</MenuItem>)}
        </TextField>
        <Button component='label' variant='outlined' disabled={!workspaceId || busy} sx={{ alignSelf: 'flex-start' }}>
            {text.choose}<input hidden type='file' accept='.lua' onChange={event => { void read(event); }} />
        </Button>
        <ImportDriftNotices finding={drift.finding} workspaceId={workspaceId} />
        {error && <Alert severity='error'>{error}</Alert>}
        {done && <Alert severity='success'>{text.accepted}</Alert>}
        {unmatched > 0 && <Typography>{format.fill(text.unmatchedReserves, { count: format.number(unmatched) })}</Typography>}
        {review && <Stack spacing={0.5}>
            <Typography>{format.fill(text.preview, { version: review.result.schemaVersion, bytes: format.number(review.result.fileBytes) })}</Typography>
            {review.result.characters.map((character, index) => <Typography key={`${character.name}-${index}`}>
                {format.fill(text.counts, { name: character.name, awards: character.awards, reserves: character.softReserves })}
            </Typography>)}
            {review.result.characters.length === 0 ? <Typography>{text.noMatches}</Typography> : <>
                <Typography variant='body2'>{text.retention}</Typography>
                <Button variant='contained' disabled={busy} onClick={() => { void confirm(); }} sx={{ alignSelf: 'flex-start' }}>{text.confirm}</Button>
            </>}
        </Stack>}
    </Stack>;
};
