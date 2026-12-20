// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LogFarmSession } from './Logging';
import { AllReferencePrices } from '../../Pricing/Reference/Reference';
import { RankingForWorkspace } from '../../Routes/Ranking/Ranking';
import { CharacterNames } from '../../useCharacterNames';
import { fromLocalInput, parseGoldToCopper } from '../../money';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LogSessionFormViewModel } from './LogSessionFormViewModel';
import './LogSessionForm.css';

const DateTimeField = ({ label, value, onChange, invalid }: { label: string; value: string; onChange: (value: string) => void; invalid?: boolean }) => {
    const id = useId();
    return <div className='log-session-form__field'>
        <label htmlFor={id}>{label}</label>
        <input id={id} type='datetime-local' value={value} aria-invalid={invalid || undefined} onChange={event => onChange(event.target.value)} />
    </div>;
};

interface LootDraft {
    itemId: number;
    itemName: string;
    quantity: number;
}

interface LogSessionFormProps {
    workspaceId: string;
    characters: CharacterNames;
    initialCharacterId?: string;
    formOnly?: boolean;
    /** Values to start the draft with; the user still reviews and submits. Times are datetime-local values. */
    prefill?: { startText: string; endText: string; goldText: string; note: string };
    onSaved?: () => void;
}

/** Logs a finished session after the fact. Logging the same character and times again changes nothing. */
export const LogSessionForm = withViewModel<LogSessionFormViewModel, LogSessionFormProps>(LogSessionFormViewModel, ({ viewModel: runner, props: { workspaceId, characters, initialCharacterId = '', formOnly = false, prefill, onSaved } }) => {
    const [log] = LogFarmSession.use();
    const [prices] = AllReferencePrices.use();
    const [routes] = RankingForWorkspace.use({ workspaceId: workspaceId as never });
    const { logSession: text } = useTranslation(farmingText);
    const [open, setOpen] = useState(false);
    const [saved, setSaved] = useState(false);

    const [characterId, setCharacterId] = useState(initialCharacterId);
    const [routeId, setRouteId] = useState('');
    const [startText, setStartText] = useState(prefill?.startText ?? '');
    const [endText, setEndText] = useState(prefill?.endText ?? '');
    const [inactiveMinutes, setInactiveMinutes] = useState('0');
    const [goldText, setGoldText] = useState(prefill?.goldText ?? '');
    const [repairText, setRepairText] = useState('');
    const [noteText, setNoteText] = useState(prefill?.note ?? '');
    const [loot, setLoot] = useState<LootDraft[]>([]);
    const [itemId, setItemId] = useState('');
    const [quantity, setQuantity] = useState('1');

    const startedAt = fromLocalInput(startText);
    const endedAt = fromLocalInput(endText);
    const inactive = /^\d{1,4}$/.test(inactiveMinutes) ? Number(inactiveMinutes) : undefined;
    const gold = goldText ? parseGoldToCopper(goldText) : 0;
    const repairs = repairText ? parseGoldToCopper(repairText) : 0;
    const quantityValue = /^\d{1,7}$/.test(quantity) ? Number(quantity) : 0;
    const item = prices.data.find(price => String(price.itemId) === itemId);
    const valid = !!startedAt && !!endedAt && endedAt > startedAt && inactive !== undefined && gold !== undefined && repairs !== undefined;

    const addLoot = () => {
        if (!item || quantityValue < 1) return;
        setLoot(current => [...current.filter(line => line.itemId !== item.itemId), {
            itemId: item.itemId,
            itemName: item.itemName,
            quantity: quantityValue + (current.find(line => line.itemId === item.itemId)?.quantity ?? 0),
        }]);
        setQuantity('1');
    };

    const submit = async () => {
        if (!valid) return;
        setSaved(false);
        const done = await runner.log(log, {
            workspaceId, characterId, routeId,
            startedAt: startedAt!,
            endedAt: endedAt!,
            inactiveMinutes: inactive!,
            rawGold: gold!,
            repairs: repairs!,
            note: noteText,
            loot,
        }, text.failed);
        if (done) {
            setSaved(true);
            setLoot([]);
            setGoldText('');
            setRepairText('');
            setNoteText('');
            onSaved?.();
        }
    };

    return (
        <Surface as={formOnly ? 'div' : 'section'} aria-labelledby={formOnly ? undefined : 'log-session-title'} className='log-session-form'>
            {!formOnly && (
                <div className='log-session-form__row log-session-form__row--center'>
                    <h2 id='log-session-title' className='log-session-form__title'>{text.title}</h2>
                    <Button size='small' variant='ghost' aria-expanded={open} onClick={() => setOpen(!open)}>{open ? text.hide : text.open}</Button>
                </div>
            )}
            {(formOnly || open) && (
                <>
                    <div className='log-session-form__row'>
                        <LabeledDropdown autoFocus={formOnly} label={text.character} value={characterId} onChange={setCharacterId} width='180px'
                            options={[{ value: '', label: text.notSet }, ...characters.options.map(option => ({ value: option.id, label: option.name }))]} />
                        <LabeledDropdown label={text.route} value={routeId} onChange={setRouteId} width='240px'
                            options={[{ value: '', label: text.noRoute }, ...routes.data.map(route => ({ value: route.routeId.toString(), label: route.name }))]} />
                    </div>
                    <div className='log-session-form__row'>
                        <DateTimeField label={text.started} value={startText} onChange={setStartText} />
                        <DateTimeField label={text.ended} value={endText} onChange={setEndText} invalid={!!startedAt && !!endedAt && endedAt <= startedAt} />
                        <LabeledTextInput label={text.inactive} value={inactiveMinutes} onChange={setInactiveMinutes} invalid={inactive === undefined} width='150px' inputMode='numeric' />
                    </div>
                    <div className='log-session-form__row'>
                        <LabeledTextInput label={text.rawGold} value={goldText} onChange={setGoldText} invalid={gold === undefined} width='150px' inputMode='decimal' />
                        <LabeledTextInput label={text.repairs} value={repairText} onChange={setRepairText} invalid={repairs === undefined} width='150px' inputMode='decimal' />
                        <LabeledTextInput label={text.note} value={noteText} onChange={setNoteText} className='log-session-form__note' maxLength={500} />
                    </div>
                    <div className='log-session-form__row'>
                        <LabeledDropdown label={text.lootItem} value={itemId} onChange={setItemId} width='220px' help={text.lootItemHint}
                            options={prices.data.map(price => ({ value: String(price.itemId), label: price.itemName }))} />
                        <LabeledTextInput label={text.quantity} value={quantity} onChange={setQuantity} invalid={quantityValue < 1} width='110px' inputMode='numeric' />
                        <Button variant='outline' disabled={!item || quantityValue < 1} onClick={addLoot}>{text.addLine}</Button>
                    </div>
                    {loot.length > 0 && (
                        <ul className='log-session-form__loot'>
                            {loot.map(line => (
                                <li key={line.itemId}>
                                    {line.quantity} × {line.itemName}
                                    <Button size='small' variant='ghost' onClick={() => setLoot(current => current.filter(other => other.itemId !== line.itemId))} aria-label={fillTemplate(text.removeAria, { item: line.itemName })}>{text.remove}</Button>
                                </li>
                            ))}
                        </ul>
                    )}
                    <div className='log-session-form__row'>
                        <Button disabled={runner.busy || !valid} onClick={submit}>{text.submit}</Button>
                    </div>
                    {saved && <div role='alert'><Message severity='success' text={text.saved} live={false} /></div>}
                    {runner.error && <Message severity='error' text={runner.error} />}
                </>
            )}
        </Surface>
    );
});
