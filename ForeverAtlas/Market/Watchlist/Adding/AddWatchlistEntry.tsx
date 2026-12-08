// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { ItemPasteInput } from '../../../Inventory/ItemCatalog/Resolving/ItemPasteInput';
import { watchlistText } from '../watchlistText';
import { AddWatchlistItem } from './Adding';
import { AddWatchlistEntryViewModel } from './AddWatchlistEntryViewModel';
import './AddWatchlistEntry.css';

interface Props {
    workspaceId: Guid; marketKey: string; watchedIds: ReadonlySet<number>;
}

export const AddWatchlistEntry = withViewModel<AddWatchlistEntryViewModel, Props>(AddWatchlistEntryViewModel, ({ viewModel, props: { workspaceId, marketKey, watchedIds } }) => {
    const text = useTranslation(watchlistText);
    const [command, setValues] = AddWatchlistItem.use();
    const { entry } = viewModel;
    const { busy, succeeded, errors } = viewModel.feedback;
    const itemId = entry.item?.itemId;
    const alreadyWatched = viewModel.alreadyWatched(watchedIds);

    const add = (event: FormEvent) => {
        event.preventDefault();
        return viewModel.add(command, setValues, workspaceId, marketKey, watchedIds, text.toggle.failedHint);
    };

    return <form onSubmit={add} className='add-watchlist-entry'>
        <div className='add-watchlist-entry__row'>
            <ItemPasteInput workspaceId={workspaceId} value={entry} onChange={value => viewModel.setEntry(value)} disabled={busy} />
            <Button type='submit' variant='outline' disabled={busy || itemId === undefined || alreadyWatched} className='add-watchlist-entry__submit'>{text.toggle.add}</Button>
        </div>
        {alreadyWatched && <p className='add-watchlist-entry__note'>{text.entry.alreadyWatched}</p>}
        {succeeded && !entry.text && <div role='alert'><Message severity='success' text={text.entry.added} live={false} /></div>}
        {!!errors.length && <div role='alert'><Message severity='error' text={text.toggle.failedHint} live={false} /></div>}
    </form>;
});
