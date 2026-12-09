// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useId, useState } from 'react';
import { Button, Surface, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { CharacterOption } from '../../../Farming/useCharacterNames';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { RaidPrepOverview } from '../Readiness/Readiness';
import { raidPrepText } from '../raidPrepText';
import { RaidPrepTemplateEditorViewModel } from './RaidPrepTemplateEditorViewModel';
import { SaveRaidPrepTemplate } from './Templates';
import '../RaidPrep.css';

type RaidPrepTemplate = RaidPrepOverview['templates'][number];

interface ItemDraft {
    key: string;
    itemId: string;
    itemName: string;
    quantity: string;
    characterId: string;
    role: string;
}

interface ManualDraft { key: string; text: string; }

const newKey = () => Guid.create().toString();
const emptyItem = (): ItemDraft => ({ key: newKey(), itemId: '', itemName: '', quantity: '1', characterId: '', role: '' });

const positiveInteger = (input: string, max: number) => /^\d+$/.test(input) && Number(input) > 0 && Number(input) <= max;

const TemplateItemRow = ({ item, number, characters, onChange, onRemove }: {
    item: ItemDraft; number: number; characters: readonly CharacterOption[]; onChange: (change: Partial<ItemDraft>) => void; onRemove: () => void;
}) => {
    const { template: text } = useTranslation(raidPrepText);
    const id = useId();
    const unknownCharacter = !!item.characterId && !characters.some(character => character.id === item.characterId);
    return (
    <fieldset className='raid-prep-fieldset'>
        <legend className='raid-prep-legend'>{fillTemplate(text.itemRow, { number })}</legend>
        <div className='raid-prep-row raid-prep-row--form'>
            <div className='raid-prep-field'>
                <label htmlFor={`${id}-item`}>{text.itemId}</label>
                <TextInput id={`${id}-item`} value={item.itemId} required onChange={next => onChange({ itemId: next })}
                    invalid={!!item.itemId && !positiveInteger(item.itemId, 2_147_483_647)} inputMode='numeric' />
            </div>
            <div className='raid-prep-field'>
                <label htmlFor={`${id}-name`}>{text.displayName}</label>
                <TextInput id={`${id}-name`} value={item.itemName} onChange={next => onChange({ itemName: next })} aria-describedby={`${id}-name-help`} maxLength={120} />
                <span id={`${id}-name-help`} className='raid-prep-caption raid-prep-muted'>{text.displayHelp}</span>
            </div>
            <div className='raid-prep-field'>
                <label htmlFor={`${id}-quantity`}>{text.quantity}</label>
                <TextInput id={`${id}-quantity`} value={item.quantity} required onChange={next => onChange({ quantity: next })}
                    invalid={!!item.quantity && !positiveInteger(item.quantity, 1_000_000)} inputMode='numeric' />
            </div>
            <div className='raid-prep-field raid-prep-field--select'>
                <label id={`${id}-character-label`} htmlFor={`${id}-character`}>{text.appliesToCharacter}</label>
                <Dropdown id={`${id}-character`} aria-labelledby={`${id}-character-label`} value={item.characterId} onChange={next => onChange({ characterId: next ?? '' })}
                    options={[{ value: '', label: text.anyCharacter }, ...characters.map(character => ({ value: character.id, label: character.name })),
                        ...(unknownCharacter ? [{ value: item.characterId, label: text.unknownCharacter }] : [])]} />
            </div>
            <div className='raid-prep-field'>
                <label htmlFor={`${id}-role`}>{text.appliesToRole}</label>
                <TextInput id={`${id}-role`} value={item.role} onChange={next => onChange({ role: next })} maxLength={60} />
            </div>
            <Button type='button' onClick={onRemove} aria-label={fillTemplate(text.removeItemRow, { number })}>{text.removeItem}</Button>
        </div>
    </fieldset>
    );
};

interface TemplateEditorProps { workspaceId: Guid; template?: RaidPrepTemplate; characters: readonly CharacterOption[] }

const TemplateEditor = withViewModel<RaidPrepTemplateEditorViewModel, TemplateEditorProps>(RaidPrepTemplateEditorViewModel, ({ viewModel: editor, props: { workspaceId, template, characters } }) => {
    const { template: text } = useTranslation(raidPrepText);
    const [command, setValues] = SaveRaidPrepTemplate.use();
    const id = useId();
    const [name, setName] = useState(template?.name ?? '');
    const [items, setItems] = useState<ItemDraft[]>(() => template?.items.map(item => ({
        key: newKey(), itemId: String(item.itemId), itemName: item.itemName, quantity: String(item.requiredQuantity),
        characterId: item.characterId?.toString() ?? '', role: item.role ?? '',
    })) ?? []);
    const [manual, setManual] = useState<ManualDraft[]>(() => template?.manualItems.map(text => ({ key: newKey(), text })) ?? []);
    const valid = !!name.trim() && items.length + manual.length > 0 && manual.every(item => item.text.trim()) &&
        items.every(item => positiveInteger(item.itemId, 2_147_483_647) && positiveInteger(item.quantity, 1_000_000));

    const save = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (!valid || editor.busy) return;
        setValues({ workspaceId, templateId: template?.id ?? Guid.create(), name, manualItems: manual.map(item => item.text), items: items.map(item => ({
            itemId: Number(item.itemId), itemName: item.itemName, requiredQuantity: Number(item.quantity),
            characterId: item.characterId ? Guid.parse(item.characterId) : undefined, role: item.role,
        })) });
        const success = await editor.save(command, text.failure);
        if (success && !template) { setName(''); setItems([]); setManual([]); }
    };

    return (
        <form className='raid-prep-form' onSubmit={save}>
            <div className='raid-prep-field'>
                <label htmlFor={`${id}-name`}>{text.name}</label>
                <TextInput id={`${id}-name`} value={name} required onChange={setName} maxLength={80} />
            </div>
            {items.map((item, index) => <TemplateItemRow key={item.key} item={item} number={index + 1} characters={characters}
                onChange={change => setItems(previous => previous.map(row => row.key === item.key ? { ...row, ...change } : row))}
                onRemove={() => setItems(previous => previous.filter(row => row.key !== item.key))} />)}
            {manual.map((item, index) => (
                <div className='raid-prep-row raid-prep-row--form' key={item.key}>
                    <div className='raid-prep-field raid-prep-field--fill'>
                        <label htmlFor={`${id}-manual-${item.key}`}>{fillTemplate(text.manualCheck, { number: index + 1 })}</label>
                        <TextInput id={`${id}-manual-${item.key}`} value={item.text} required maxLength={160}
                            onChange={next => setManual(previous => previous.map(row => row.key === item.key ? { ...row, text: next } : row))} />
                    </div>
                    <Button type='button' aria-label={fillTemplate(text.removeManual, { number: index + 1 })} onClick={() => setManual(previous => previous.filter(row => row.key !== item.key))}>{text.remove}</Button>
                </div>
            ))}
            <div className='raid-prep-row'>
                <Button type='button' variant='outline' disabled={items.length >= 50 || editor.busy} onClick={() => setItems(previous => [...previous, emptyItem()])}>{text.addItem}</Button>
                <Button type='button' variant='outline' disabled={manual.length >= 50 || editor.busy} onClick={() => setManual(previous => [...previous, { key: newKey(), text: '' }])}>{text.addManual}</Button>
                <Button type='submit' disabled={!valid || editor.busy}>{text.save}</Button>
            </div>
            {editor.saved && <p className='raid-prep-text' role='status'>{text.saved}</p>}
            {editor.error && <Message severity='error' text={editor.error} />}
        </form>
    );
});

export const RaidPrepTemplateForm = ({ workspaceId, templates, characters }: { workspaceId: Guid; templates: readonly RaidPrepTemplate[]; characters: readonly CharacterOption[] }) => {
    const { template: text } = useTranslation(raidPrepText);
    const titleId = useId();
    const [selectedId, setSelectedId] = useState('');
    const selected = templates.find(template => template.id.toString() === selectedId);
    return (
        <Surface as='section' aria-labelledby={titleId} className='raid-prep-card'>
            <div className='raid-prep-form'>
                <h2 className='raid-prep-heading' id={titleId}>{text.title}</h2>
                <p className='raid-prep-body raid-prep-muted'>{text.intro}</p>
                <div className='raid-prep-field'>
                    <label id={`${titleId}-edit-label`} htmlFor={`${titleId}-edit`}>{text.edit}</label>
                    <Dropdown id={`${titleId}-edit`} aria-labelledby={`${titleId}-edit-label`} value={selected ? selectedId : ''} onChange={next => setSelectedId(next ?? '')}
                        options={[{ value: '', label: text.newTemplate }, ...templates.map(template => ({ value: template.id.toString(), label: template.name }))]} />
                </div>
                <TemplateEditor key={selected?.id.toString() ?? 'new'} workspaceId={workspaceId} template={selected} characters={characters} />
            </div>
        </Surface>
    );
};
