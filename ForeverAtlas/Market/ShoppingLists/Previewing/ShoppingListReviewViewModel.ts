// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { SetCommandValues } from '@cratis/arc.react/commands';
import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import type { ApplyRestockBulkEdit, IApplyRestockBulkEdit } from '../../../Inventory/Restock/BulkEditing/BulkEditing';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { AddWatchlistItem, IAddWatchlistItem } from '../../Watchlist/Adding/Adding';
import type { IOrganizeWatchlistItem, OrganizeWatchlistItem } from '../../Watchlist/OrganizingItem/OrganizingItem';
import type { ISetWantedItem, SetWantedItem } from '../../Watchlist/SettingWantedItem/SettingWantedItem';
import type { ShoppingListPreviewItem } from './Previewing';
import type { Destination } from './ShoppingListRow';

interface Restock { itemId: number; itemName?: string; targetQuantity: number; note?: string | null }

/** Where one confirmed item may go right now, from what the review currently has selected. */
export interface ConfirmationContext {
    workspaceId: Guid;
    owner?: { id: Guid };
    market?: { key: string };
    /** The chosen watchlist group, when one was picked and still exists. */
    group?: { id: Guid };
    /** Whether a group was picked at all (a picked group that no longer exists refuses the watch). */
    groupPicked: boolean;
    canRestock: boolean;
    targets: readonly Restock[];
    commands: {
        wanted: SetWantedItem; setWanted: SetCommandValues<ISetWantedItem>;
        watch: AddWatchlistItem; setWatch: SetCommandValues<IAddWatchlistItem>;
        organize: OrganizeWatchlistItem; setOrganization: SetCommandValues<IOrganizeWatchlistItem>;
        restock: ApplyRestockBulkEdit; setRestock: SetCommandValues<IApplyRestockBulkEdit>;
    };
}

/** Confirms parsed shopping-list items one at a time into wanted items, the watchlist or restock targets. */
@injectable()
export class ShoppingListReviewViewModel {
    readonly feedback: CommandFeedback = idleFeedback();
    confirmed: string[] = [];
    attempted: string | undefined = undefined;

    get busy() {
        return this.feedback.busy;
    }

    isConfirmed(key: string) {
        return this.confirmed.includes(key);
    }

    async confirm(key: string, item: ShoppingListPreviewItem, destination: Destination, quantity: number, context: ConfirmationContext, failure: string) {
        const { itemId } = item;
        if (itemId == null || this.busy || this.isConfirmed(key)) return;
        this.attempted = key;
        const { workspaceId, owner, market, group, groupPicked, canRestock, targets, commands } = context;
        const saved = await performCommand(this.feedback, async () => {
            if (destination === 'wanted' && owner && item.observed) {
                commands.setWanted({ workspaceId, ownerId: owner.id, itemId, mustBeNew: true });
                return commands.wanted.execute();
            }
            if (destination === 'watch' && market && (!groupPicked || group)) {
                const scope = { workspaceId, marketKey: market.key, itemId };
                if (group) {
                    commands.setOrganization({ ...scope, organization: { groupIds: [group.id], tags: [] }, confirmSuggestion: true });
                    return commands.organize.execute();
                }
                commands.setWatch(scope);
                return commands.watch.execute();
            }
            if (destination === 'restock' && owner && canRestock && targets.every(target => target.itemId !== itemId)) {
                const before = targets.map(target => ({ ...target, note: target.note ?? undefined }));
                const itemName = item.itemName && item.itemName.length <= 120 ? item.itemName : undefined;
                commands.setRestock({ workspaceId,
                    profiles: [{ characterId: owner.id, before, after: [...before, { itemId, itemName, targetQuantity: quantity }] }] });
                return commands.restock.execute();
            }
            return { isSuccess: false };
        }, failure);
        if (saved) this.confirmed = [...this.confirmed, key];
    }
}
