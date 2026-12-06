// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Stack, Typography } from '@mui/material';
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
import { WantedItemStatus } from './ListingWantedItems/ListingWantedItems';
import { WantedMarketRows } from './ListingWantedItems/WantedMarketRows';
import { useWantedItems } from './ListingWantedItems/useWantedItems';

const WantedPanel = ({ workspaceId, isDemo }: { workspaceId: Guid; isDemo: boolean }) => {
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
    const [editing, setEditing] = useState<WantedItemStatus>();
    const [formRevision, setFormRevision] = useState(0);
    const [saved, setSaved] = useState(false);
    const [busy, setBusy] = useState(false);
    const [removeFailed, setRemoveFailed] = useState(false);
    const form = useRef<HTMLDivElement>(null);

    const markets = new Map<string | undefined, WantedItemStatus[]>();
    for (const row of rows) {
        const group = markets.get(row.ownerMarket);
        if (group) group.push(row);
        else markets.set(row.ownerMarket, [row]);
    }

    const edit = (row: WantedItemStatus) => {
        setSaved(false);
        setEditing(row);
        form.current?.focus();
    };

    const removeItem = async (row: WantedItemStatus) => {
        if (busy) return;
        setBusy(true);
        setRemoveFailed(false);
        try {
            if (await confirm(text.removeTitle, text.removeBody, DialogButtons.YesNo) !== DialogResult.Yes) return;
            remove.workspaceId = workspaceId;
            remove.ownerId = row.wanted.ownerId;
            remove.itemId = row.wanted.itemId;
            undoToast.expect({ kind: RecentChangeKind.wantedItemRemoved, ownerId: row.wanted.ownerId, itemId: row.wanted.itemId });
            const result = await remove.execute();
            if (!result.isSuccess) {
                undoToast.cancel();
                setRemoveFailed(true);
            } else if (editing?.id === row.id) setEditing(undefined);
        } catch {
            undoToast.cancel();
            setRemoveFailed(true);
        } finally {
            setBusy(false);
        }
    };

    return <Stack component='section' aria-labelledby='wanted-items-title' spacing={2}>
        <Typography id='wanted-items-title' component='h2' variant='h6'>{text.title}</Typography>
        <Typography color='text.secondary'>{text.explanation}</Typography>
        <Box ref={form} tabIndex={-1}>
            {saved && <Alert severity='success' sx={{ mb: 1 }}>{text.saved}</Alert>}
            <WantedItemForm key={editing?.id ?? formRevision} workspaceId={workspaceId} names={names} editing={editing?.wanted}
                onFinish={() => { setEditing(undefined); setFormRevision(value => value + 1); setSaved(true); }} onCancel={() => setEditing(undefined)} />
        </Box>
        {removeFailed && <Alert severity='error'>{text.removeFailed}</Alert>}
        <WantedBulkEdit workspaceId={workspaceId} rows={rows} names={names} selection={selection} onApplied={() => setEditing(undefined)} />
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
            isEmpty={!rows.length} emptyMessage={text.empty}>
            {[...markets].map(([marketKey, rows]) => <WantedMarketRows workspaceId={workspaceId} key={marketKey ?? ''} marketKey={marketKey} rows={rows} names={names}
                isDemo={isDemo} busy={busy} received={received} onEdit={edit} onRemove={removeItem} selection={selection} />)}
        </QueryState>
        {undoToast.element}
    </Stack>;
};

export const WorkspaceWantedPanel = ({ workspace }: { workspace?: { id: Guid; isDemo: boolean } | null }) => {
    const text = useTranslation(wantedText);
    return workspace
        ? <WantedPanel key={workspace.id.toString()} workspaceId={workspace.id} isDemo={workspace.isDemo} />
        : <EmptyState reason='noImport' section='market' message={text.selectWorkspace} />;
};
