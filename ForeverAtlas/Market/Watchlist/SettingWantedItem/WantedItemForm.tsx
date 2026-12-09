// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { CharactersInWorkspace } from '../../../Characters/Roster/Directory/Directory';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { QueryState } from '../../../Design/QueryState';
import { ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { ItemPasteInput } from '../../../Inventory/ItemCatalog/Resolving/ItemPasteInput';
import { WantedItem } from '../ListingWantedItems/ListingWantedItems';
import { wantedText } from '../wantedText';
import { SetWantedItem } from './SettingWantedItem';
import { WantedItemFormViewModel } from './WantedItemFormViewModel';
import '../Watchlist.css';

interface WantedItemFormProps {
    workspaceId: Guid;
    names: ItemNames;
    editing?: WantedItem;
    onFinish: () => void;
    onCancel: () => void;
}

export const WantedItemForm = withViewModel<WantedItemFormViewModel, WantedItemFormProps>(WantedItemFormViewModel, ({ viewModel, props: { workspaceId, names, editing, onFinish, onCancel } }) => {
    const text = useTranslation(wantedText);
    const [roster] = CharactersInWorkspace.use({ workspaceId });
    const [command] = SetWantedItem.use();
    const ownerId = viewModel.ownerId(editing?.ownerId.toString());
    const target = viewModel.target(editing?.targetCopper?.toString());
    const note = viewModel.note(editing?.note ?? undefined);
    const runner = viewModel.feedback;
    const { busy } = runner;

    const owners = roster.data.filter(character => character.retiredAt == null && character.workspaceId.toString() === workspaceId.toString());
    const owner = owners.find(character => character.id.toString() === ownerId);
    const observedName = editing && names.get(editing.itemId)?.name;
    const item = editing ? { text: String(editing.itemId), item: observedName ? { itemId: editing.itemId, name: observedName } : undefined } : viewModel.draftItem;
    const itemId = item.item?.itemId;
    const invalidTarget = viewModel.invalidTarget(target);
    const canSave = itemId !== undefined && !invalidTarget && !busy;
    const identityLocked = busy || editing != null;

    const save = async (event: FormEvent) => {
        event.preventDefault();
        if (!canSave || !owner || itemId === undefined) return;
        const saved = await viewModel.save(command, workspaceId, owner.id, itemId, target, note, text.saveFailed);
        if (saved) onFinish();
    };

    return <QueryState isReady={roster.isReady} isPerforming={roster.isPerforming} hasData={roster.hasData} isAuthorized={roster.isAuthorized} isSuccess={roster.isSuccess}>
        <form className='watchlist-form' onSubmit={save}>
            {!!runner.errors.length && <div role='alert'><Message severity='error' text={text.saveFailed} live={false} /></div>}
            <div className='watchlist-form__fields'>
                <LabeledDropdown required label={text.owner} value={owner?.id.toString() ?? ''} disabled={identityLocked}
                    onChange={value => viewModel.setOwner(value)} options={owners.map(character => ({ value: character.id.toString(), label: character.name }))} />
                <ItemPasteInput workspaceId={workspaceId} value={item} onChange={value => viewModel.setItem(value)} disabled={identityLocked} />
                <LabeledTextInput label={text.target} value={target} invalid={invalidTarget} help={text.targetHint}
                    disabled={busy} onChange={value => viewModel.setTarget(value)} />
            </div>
            <LabeledTextInput label={text.note} value={note} disabled={busy} onChange={value => viewModel.setNote(value)} maxLength={160} />
            <div className='watchlist-form__actions'>
                <Button type='submit' disabled={!canSave || !owner}>{text.add}</Button>
                {editing && <Button variant='ghost' onClick={onCancel} disabled={busy}>{text.cancel}</Button>}
            </div>
        </form>
    </QueryState>;
});
