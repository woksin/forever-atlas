// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Button, Stack, Typography } from '@mui/material';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { ItemPasteInput, type ItemPasteValue } from '../../../Inventory/ItemCatalog/Resolving/ItemPasteInput';
import { watchlistText } from '../watchlistText';
import { AddWatchlistItem } from './Adding';

export const AddWatchlistEntry = ({ workspaceId, marketKey, watchedIds }: {
    workspaceId: Guid; marketKey: string; watchedIds: ReadonlySet<number>;
}) => {
    const text = useTranslation(watchlistText);
    const [entry, setEntry] = useState<ItemPasteValue>({ text: '' });
    const [command, setValues] = AddWatchlistItem.use();
    const { busy, run, succeeded, errors } = useCommandRunner(text.toggle.failedHint);
    const itemId = entry.item?.itemId;
    const alreadyWatched = itemId !== undefined && watchedIds.has(itemId);

    const add = async (event: FormEvent) => {
        event.preventDefault();
        if (itemId === undefined || alreadyWatched || busy) return;
        if (await run(() => {
            setValues({ workspaceId, marketKey, itemId });
            return command.execute();
        })) setEntry({ text: '' });
    };

    return <Stack component='form' onSubmit={add} spacing={1}>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} alignItems='flex-start'>
            <ItemPasteInput workspaceId={workspaceId} value={entry} onChange={setEntry} disabled={busy} />
            <Button type='submit' variant='outlined' disabled={busy || itemId === undefined || alreadyWatched} sx={{ flexShrink: 0 }}>{text.toggle.add}</Button>
        </Stack>
        {alreadyWatched && <Typography variant='body2' color='text.secondary'>{text.entry.alreadyWatched}</Typography>}
        {succeeded && !entry.text && <Alert severity='success'>{text.entry.added}</Alert>}
        {!!errors.length && <Alert severity='error'>{text.toggle.failedHint}</Alert>}
    </Stack>;
};
