// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useRef } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Guid } from '@cratis/fundamentals';
import { Message } from '@cratis/components/Display';
import { LootAddonItemsInWorkspace } from '../../Accounts/Import/LootAddons/Reading/Reading';
import { useBulkSelection } from '../../Design/BulkEdit/bulkEdit';
import { EmptyState } from '../../Design/EmptyState';
import { QueryState } from '../../Design/QueryState';
import { useItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { RecentChangeKind } from '../../Workspaces/Changes/RecentChangeKind';
import { useUndoToast } from '../../Workspaces/Changes/UndoToast';
import { RemoveWantedItem } from './RemovingWantedItem/RemovingWantedItem';
import { WantedBulkEdit } from './WantedBulkEdit';
import { WantedItemForm } from './SettingWantedItem/WantedItemForm';
import { wantedText } from './wantedText';
import { WantedPanelViewModel } from './WantedPanelViewModel';
import { WantedItemStatus } from './ListingWantedItems/ListingWantedItems';
import { WantedMarketRows } from './ListingWantedItems/WantedMarketRows';
import { useWantedItems } from './ListingWantedItems/useWantedItems';
import './Watchlist.css';

const WantedPanel = withViewModel<WantedPanelViewModel, { workspaceId: Guid; isDemo: boolean }>(WantedPanelViewModel, ({ viewModel, props: { workspaceId, isDemo } }) => {
    const text = useTranslation(wantedText);
    const names = useItemNames(workspaceId);
    const { result, rows } = useWantedItems(workspaceId);
    const [loot] = LootAddonItemsInWorkspace.use({ workspaceId });
    const received = new Map(loot.data.filter(row => row.workspaceId.toString() === workspaceId.toString())
        .map(row => [row.characterId.toString(), new Set(row.itemIds)]));
    const [remove] = RemoveWantedItem.use();
    const [confirm] = useConfirmationDialog();
    const undoToast = useUndoToast(workspaceId);
    const selection = useBulkSelection();
    const { editing, formRevision, saved, busy, removeFailed } = viewModel;
    const form = useRef<HTMLDivElement>(null);

    const markets = new Map<string | undefined, WantedItemStatus[]>();
    for (const row of rows) {
        const group = markets.get(row.ownerMarket);
        if (group) group.push(row);
        else markets.set(row.ownerMarket, [row]);
    }

    const edit = (row: WantedItemStatus) => {
        viewModel.edit(row);
        form.current?.focus();
    };

    const removeItem = (row: WantedItemStatus) => viewModel.remove(row, {
        workspaceId, command: remove,
        undoToast: {
            expectRemoval: (ownerId, itemId) => undoToast.expect({ kind: RecentChangeKind.wantedItemRemoved, ownerId, itemId }),
            cancel: undoToast.cancel,
        },
        confirmed: async () => await confirm(text.removeTitle, text.removeBody, DialogButtons.YesNo) === DialogResult.Yes,
    });

    return <section aria-labelledby='wanted-items-title' className='watchlist-panel'>
        <h2 id='wanted-items-title' className='watchlist-title'>{text.title}</h2>
        <p className='watchlist-note'>{text.explanation}</p>
        <div ref={form} tabIndex={-1}>
            {saved && <div role='alert'><Message severity='success' text={text.saved} live={false} /></div>}
            <WantedItemForm key={editing?.id ?? formRevision} workspaceId={workspaceId} names={names} editing={editing?.wanted}
                onFinish={() => viewModel.finishEditing()} onCancel={() => viewModel.stopEditing()} />
        </div>
        {removeFailed && <div role='alert'><Message severity='error' text={text.removeFailed} live={false} /></div>}
        <WantedBulkEdit workspaceId={workspaceId} rows={rows} names={names} selection={selection} onApplied={() => viewModel.stopEditing()} />
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
            isEmpty={!rows.length} emptyMessage={text.empty}>
            {[...markets].map(([marketKey, rows]) => <WantedMarketRows workspaceId={workspaceId} key={marketKey ?? ''} marketKey={marketKey} rows={rows} names={names}
                isDemo={isDemo} busy={busy} received={received} onEdit={edit} onRemove={removeItem} selection={selection} />)}
        </QueryState>
        {undoToast.element}
    </section>;
});

export const WorkspaceWantedPanel = ({ workspace }: { workspace?: { id: Guid; isDemo: boolean } | null }) => {
    const text = useTranslation(wantedText);
    return workspace
        ? <WantedPanel key={workspace.id.toString()} workspaceId={workspace.id} isDemo={workspace.isDemo} />
        : <EmptyState reason='noImport' section='market' message={text.selectWorkspace} />;
};
