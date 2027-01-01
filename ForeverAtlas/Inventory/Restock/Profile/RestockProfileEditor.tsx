// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, TextInput } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { CharacterRole } from '../../../Characters/Roster/Roles/CharacterRole';
import { FoldedSection } from '../../../Design/FoldedSection';
import { isUnsavedDraft, type SectionSign } from '../../../Design/fold';
import { QueryState } from '../../../Design/QueryState';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { type ItemNames, itemName } from '../../ItemCatalog/Listing/ItemLabel';
import { ItemPasteInput, type ItemPasteValue } from '../../ItemCatalog/Resolving/ItemPasteInput';
import { RestockProfilesInWorkspace, type RestockProfile } from '../Listing/Listing';
import { SaveRestockProfile } from './Profile';
import { RestockProfileEditorViewModel } from './RestockProfileEditorViewModel';
import { inventoryText } from '../../inventoryText';
import { ClassSupplySuggestions } from '../ClassSupplies/ClassSupplySuggestions';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import '../../inventory.css';

export interface RestockItemOption {
    itemId: number;
    name?: string | null;
}

interface Draft {
    key: string;
    selection: ItemPasteValue;
    itemName: string;
    quantity: string;
    note: string;
}

const maxRows = 100;
const displayName = (name: string) => name.length <= 120 ? name : '';
const newKey = () => Guid.create().toString();
const positiveInteger = (input: string, max: number) => /^\d+$/.test(input) && Number(input) > 0 && Number(input) <= max;

const draftsOf = (profile: RestockProfile | undefined): Draft[] => profile?.items.map(line => ({
    key: newKey(), selection: { text: String(line.itemId), item: { itemId: line.itemId, name: line.itemName } },
    itemName: line.itemName, quantity: String(line.targetQuantity), note: line.note ?? '',
})) ?? [];

const DraftRow = ({ workspaceId, draft, number, onChange, onRemove }: {
    workspaceId: Guid; draft: Draft; number: number; onChange: (change: Partial<Draft>) => void; onRemove: () => void;
}) => {
    const { profile: text } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const nameId = useId();
    const quantityId = useId();
    const noteId = useId();
    return (
    <fieldset className='inventory-fieldset'>
        <legend className='inventory-subtitle'>{format.fill(text.target, { number })}</legend>
        <div className='inventory-form-row'>
            <div className='inventory-field inventory-field--wide'>
                <ItemPasteInput workspaceId={workspaceId} value={draft.selection} onChange={selection => onChange({
                    selection,
                    ...(selection.item && !draft.itemName ? { itemName: displayName(selection.item.name) } : {}),
                })} />
            </div>
            <div className='inventory-field inventory-field--grow'>
                <label className='inventory-field__label' htmlFor={nameId}>{text.displayName}</label>
                <TextInput id={nameId} value={draft.itemName} onChange={itemName => onChange({ itemName })} maxLength={120}
                    aria-describedby={`${nameId}-help`} />
                <p id={`${nameId}-help`} className='inventory-field__help'>{text.displayNameHelp}</p>
            </div>
            <div className='inventory-field inventory-field--narrow'>
                <label className='inventory-field__label' htmlFor={quantityId}>{text.targetQuantity}</label>
                <TextInput id={quantityId} value={draft.quantity} required onChange={quantity => onChange({ quantity })}
                    invalid={!!draft.quantity && !positiveInteger(draft.quantity, 1_000_000)} inputMode='numeric' />
            </div>
            <div className='inventory-field inventory-field--grow'>
                <label className='inventory-field__label' htmlFor={noteId}>{text.note}</label>
                <TextInput id={noteId} value={draft.note} onChange={note => onChange({ note })} maxLength={160} />
            </div>
            <Button type='button' variant='ghost' onClick={onRemove} aria-label={format.fill(text.removeAria, { number })}>{text.remove}</Button>
        </div>
    </fieldset>
    );
};

interface EditorProps {
    workspaceId: Guid; characterId: string; characters: CharacterNames; profile?: RestockProfile; options: readonly RestockItemOption[]; names: ItemNames;
    onSign: (sign: SectionSign) => void;
}

const Editor = withViewModel<RestockProfileEditorViewModel, EditorProps>(RestockProfileEditorViewModel, ({
    viewModel: editor, props: { workspaceId, characterId, characters, profile, options, names, onSign },
}) => {
    const { profile: text, common } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const [command, setValues] = SaveRestockProfile.use();
    const { busy, succeeded, errors } = editor;
    const [savedDrafts, setSavedDrafts] = useState<Draft[]>(() => draftsOf(profile));
    const [drafts, setDrafts] = useState(savedDrafts);
    const alsoApplyId = useId();
    const [alsoFor, setAlsoFor] = useState<string[]>([]);
    const [savedAlsoFor, setSavedAlsoFor] = useState<string[]>([]);
    const [picked, setPicked] = useState<ItemPasteValue>({ text: '' });

    const ids = drafts.flatMap(({ selection }) => selection.item ? [String(selection.item.itemId)] : []);
    const selectedIds = new Set(ids);
    const hasDuplicates = selectedIds.size !== ids.length;
    const valid = !hasDuplicates && drafts.every(draft => draft.selection.item && positiveInteger(draft.quantity, 1_000_000));
    const pickerOptions = options.filter(option => !selectedIds.has(String(option.itemId)))
        .map(option => ({ itemId: option.itemId, name: itemName(option.itemId, names, option.name ?? undefined) }));

    const add = (selection: ItemPasteValue, quantity = 1) => setDrafts(previous => [...previous, {
        key: newKey(), selection, itemName: displayName(selection.item?.name ?? ''), quantity: String(quantity), note: '',
    }]);
    const alreadyAdded = picked.item && selectedIds.has(String(picked.item.itemId));
    const addPicked = (selection: ItemPasteValue) => {
        if (!selection.item || selectedIds.has(String(selection.item.itemId))) return;
        add(selection);
        setPicked({ text: '' });
    };
    const changePick = (selection: ItemPasteValue) => {
        if (selection.item && !selection.kind) addPicked(selection);
        else setPicked(selection);
    };

    const withoutKeys = (rows: Draft[]) => rows.map(({ key: _key, ...draft }) => draft);
    const unsaved = !!picked.text || isUnsavedDraft(alsoFor, [savedAlsoFor]) || isUnsavedDraft(withoutKeys(drafts), [withoutKeys(savedDrafts)]);
    const sign = errors.length || !valid || alreadyAdded ? 'problem' : unsaved ? 'unsaved' : undefined;
    useEffect(() => {
        onSign(sign);
        return () => onSign(undefined);
    }, [sign, onSign]);

    const save = async () => {
        setValues({
            workspaceId,
            characterIds: [characterId, ...alsoFor].map(id => Guid.parse(id)),
            items: drafts.map(draft => ({ itemId: draft.selection.item!.itemId, itemName: draft.itemName, targetQuantity: Number(draft.quantity), note: draft.note })),
        });
        if (await editor.save(command, text.saveFailed)) {
            setSavedDrafts(drafts);
            setSavedAlsoFor(alsoFor);
        }
    };

    return (
        <div className='inventory-stack inventory-stack--roomy'>
            {drafts.map((draft, index) => <DraftRow key={draft.key} workspaceId={workspaceId} draft={draft} number={index + 1}
                onChange={change => setDrafts(previous => previous.map(row => row.key === draft.key ? { ...row, ...change } : row))}
                onRemove={() => setDrafts(previous => previous.filter(row => row.key !== draft.key))} />)}
            {drafts.length === 0 && <p className='inventory-body inventory-secondary'>{text.noTargets}</p>}
            <div className='inventory-form-row'>
                <div className='inventory-field inventory-field--wider'>
                    <ItemPasteInput workspaceId={workspaceId} label={text.addObserved} options={pickerOptions} value={picked} onChange={changePick}
                        disabled={busy || drafts.length >= maxRows} />
                </div>
                <Button type='button' variant='outline' disabled={busy || drafts.length >= maxRows || !picked.item || !!alreadyAdded}
                    onClick={() => addPicked(picked)}>{text.addTarget}</Button>
            </div>
            <ClassSupplySuggestions workspaceId={workspaceId} characterId={characterId} selectedIds={ids} disabled={busy || drafts.length >= maxRows}
                onAdd={(itemId, name, quantity) => add({ text: String(itemId), item: { itemId, name: itemName(itemId, names, name) } }, quantity)} />
            <div className='inventory-field inventory-field--also'>
                <label className='inventory-field__label' id={`${alsoApplyId}-label`} htmlFor={alsoApplyId}>{text.alsoApply}</label>
                <Dropdown<string[]> id={alsoApplyId} aria-labelledby={`${alsoApplyId}-label`} aria-describedby={`${alsoApplyId}-help`} multiple placeholder=''
                    disabled={busy} value={alsoFor} onChange={next => setAlsoFor(next ?? [])}
                    options={characters.options.filter(option => option.id !== characterId).map(option => ({ value: option.id, label: option.name }))} />
                <p id={`${alsoApplyId}-help`} className='inventory-field__help'>{text.alsoApplyHelp}</p>
            </div>
            {(hasDuplicates || alreadyAdded) && <div role='alert'><Message severity='warn' live={false} text={text.duplicate} /></div>}
            <div><Button onClick={save} disabled={busy || !valid}>{busy ? common.saving : alsoFor.length > 0 ? format.fill(text.saveFor, { count: alsoFor.length + 1 }) : text.save}</Button></div>
            {succeeded && <div role='alert'><Message severity='success' text={text.recorded} live={false} /></div>}
            {errors.map(error => <Message key={error} severity='error' text={error} />)}
        </div>
    );
});

/** Edits the restock targets of one character and can apply the same list to others. */
export const RestockProfileEditor = ({ workspaceId, characters, options, names, initialCharacterId, choice, onChoose }: {
    workspaceId: Guid; characters: CharacterNames; options: readonly RestockItemOption[]; names: ItemNames; initialCharacterId?: string;
    choice: boolean | undefined; onChoose: (open: boolean) => void;
}) => {
    const { profile: text } = useTranslation(inventoryText);
    const [result] = RestockProfilesInWorkspace.use({ workspaceId });
    const [editorSign, setEditorSign] = useState<SectionSign>();
    const sign = !result.isAuthorized || (result.isReady && !result.isPerforming && !result.isSuccess) ? 'problem' : editorSign;
    const noTargets = result.isReady && result.isAuthorized && result.isSuccess && !result.data.some(candidate =>
        candidate.workspaceId.toString() === workspaceId.toString() && candidate.items.length > 0);
    const [chosen, setChosen] = useState<string>();
    const [defaultCharacterId, setDefaultCharacterId] = useState<string>();
    const first = characters.options[0];
    if (!first) return null;
    // Pin the automatic choice when the roster arrives. A role change alone must not reset the draft.
    if (!characters.options.some(option => option.id === defaultCharacterId)) {
        setDefaultCharacterId(characters.options.find(option => option.roles?.includes(CharacterRole.banker))?.id ?? first.id);
    }
    const characterId = chosen ?? initialCharacterId ?? defaultCharacterId ?? first.id;
    const profile = result.data.find(candidate => candidate.workspaceId.toString() === workspaceId.toString() &&
        candidate.characterId.toString() === characterId);
    // The editor starts again from the stored targets when the character changes or its profile is stored.
    const revision = profile?.items.map(line => `${line.itemId}:${line.targetQuantity}:${line.itemName}:${line.note ?? ''}`).join('|') ?? '';

    return (
        <FoldedSection title={text.title} level='h2' hasData={noTargets} choice={choice} onChoose={onChoose} sign={sign}>
            <LabeledDropdown label={text.character} value={characterId} onChange={setChosen} width='280px'
                options={characters.options.map(option => ({ value: option.id, label: option.name }))} />
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                <Editor key={`${characterId}:${revision}`} workspaceId={workspaceId} characterId={characterId} characters={characters} profile={profile} options={options} names={names} onSign={setEditorSign} />
            </QueryState>
        </FoldedSection>
    );
};
