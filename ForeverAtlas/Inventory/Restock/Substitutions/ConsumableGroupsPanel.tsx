import { useEffect, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { FoldedSection } from '../../../Design/FoldedSection';
import { isUnsavedDraft, type SectionSign } from '../../../Design/fold';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { itemName, type ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { ConsumableGroupsInWorkspace } from './Listing/Listing';
import { RemoveConsumableGroup } from './Removing/Removing';
import { ConsumableGroupEditorViewModel } from './ConsumableGroupEditorViewModel';
import { SaveConsumableGroup } from './Saving/Saving';
import { substitutionsText } from './substitutionsText';
import '../../inventory.css';

type Group = { id: Guid; name: string; itemIds: readonly number[] };

const GroupEditor = withViewModel<ConsumableGroupEditorViewModel, { workspaceId: Guid; group?: Group; close: () => void; onSign: (sign: SectionSign) => void }>(ConsumableGroupEditorViewModel, ({
    viewModel: editor, props: { workspaceId, group, close, onSign },
}) => {
    const text = useTranslation(substitutionsText);
    const nameId = useId();
    const itemsId = useId();
    const [name, setName] = useState(group?.name ?? '');
    const [items, setItems] = useState(group?.itemIds.join(', ') ?? '');
    const [save, setSave] = SaveConsumableGroup.use();
    const [remove, setRemove] = RemoveConsumableGroup.use();
    const ids = items.split(',').map(item => item.trim());
    const itemIds = ids.map(Number);
    const valid = name.trim() && ids.length >= 2 && ids.length <= 12 && new Set(itemIds).size === ids.length &&
        ids.every((id, index) => /^\d{1,10}$/.test(id) && itemIds[index] > 0 && itemIds[index] <= 2147483647);
    const { busy, confirming } = editor;
    const sign = editor.error ? 'problem' : isUnsavedDraft({ name, items }, [{ name: group?.name ?? '', items: group?.itemIds.join(', ') ?? '' }]) ? 'unsaved' : undefined;
    useEffect(() => {
        onSign(sign);
        return () => onSign(undefined);
    }, [onSign, sign]);
    const submit = async () => {
        setSave({ workspaceId, groupId: group?.id ?? Guid.create(), name, itemIds });
        if (await editor.save(save, text.saveFailed)) close();
    };
    const deleteGroup = async () => {
        if (!group) return;
        setRemove({ workspaceId, groupId: group.id });
        if (await editor.remove(remove, text.removeFailed)) close();
    };

    return <div className='inventory-stack inventory-stack--tight'>
        <div className='inventory-field'>
            <label className='inventory-field__label' htmlFor={nameId}>{text.name}</label>
            <TextInput id={nameId} value={name} disabled={busy} maxLength={80} onChange={setName} />
        </div>
        <div className='inventory-field'>
            <label className='inventory-field__label' htmlFor={itemsId}>{text.itemIds}</label>
            <TextInput id={itemsId} value={items} disabled={busy} maxLength={154} aria-describedby={`${itemsId}-help`} onChange={setItems} />
            <p id={`${itemsId}-help`} className='inventory-field__help'>{text.itemIdsHint}</p>
        </div>
        {confirming && <div role='alert'><Message severity='warn' live={false} text={text.removePrompt} /></div>}
        {editor.error && <Message severity='error' text={editor.error} />}
        <div className='inventory-form-actions'>
            {!confirming && <Button disabled={!valid || busy} onClick={submit}>{text.save}</Button>}
            {group && <Button variant='ghost' severity='danger' disabled={busy} onClick={confirming ? deleteGroup : () => editor.askToRemove()}>{text.remove}</Button>}
            <Button variant='ghost' disabled={busy} onClick={confirming ? () => editor.cancelRemoval() : close}>{text.cancel}</Button>
        </div>
    </div>;
});

export const ConsumableGroupsPanel = ({ workspaceId, names, choice, onChoose }: {
    workspaceId: Guid; names: ItemNames; choice: boolean | undefined; onChoose: (open: boolean) => void;
}) => {
    const text = useTranslation(substitutionsText);
    const format = useMessageFormat();
    const [management, setManagement] = useState<boolean>();
    const isOpen = management ?? false;
    const [editorSign, setEditorSign] = useState<SectionSign>();
    const [editing, setEditing] = useState<Group | 'new'>();
    const started = management !== undefined;
    const [result] = ConsumableGroupsInWorkspace.when(started).use(started ? { workspaceId } : undefined);
    const sign = started && (!result.isAuthorized || (result.isReady && !result.isPerforming && !result.isSuccess)) ? 'problem' : editorSign;
    const groups = result.data?.[0]?.groups ?? [];
    return <FoldedSection title={text.title} level='h2' choice={choice} onChoose={onChoose} sign={sign}>
        <div><Button size='small' variant='ghost' aria-expanded={isOpen} onClick={() => setManagement(!isOpen)}>{text.management}</Button></div>
        <p className='inventory-body inventory-secondary'>{text.intro}</p>
        {started && <div hidden={!isOpen}>
            <QueryState {...result} hasData={result.hasData}>
                <div className='inventory-stack inventory-stack--start'>
                    <Button variant='ghost' disabled={groups.length >= 30} onClick={() => setEditing('new')}>{text.add}</Button>
                    {[...groups].sort((a, b) => a.name.localeCompare(b.name, format.locale)).map(group =>
                        <div key={group.id.toString()} className='inventory-stack inventory-stack--tight inventory-stack--start'>
                            <Button size='small' variant='ghost' onClick={() => setEditing(group)}>{format.fill(text.edit, { group: group.name })}</Button>
                            <p className='inventory-body'>{group.itemIds.map(id => `${itemName(id, names, text.unknown)} (#${id})`).join(', ')}</p>
                        </div>)}
                    {editing && <GroupEditor key={editing === 'new' ? editing : editing.id.toString()} workspaceId={workspaceId}
                        group={editing === 'new' ? undefined : editing} onSign={setEditorSign} close={() => setEditing(undefined)} />}
                </div>
            </QueryState>
        </div>}
    </FoldedSection>;
};
