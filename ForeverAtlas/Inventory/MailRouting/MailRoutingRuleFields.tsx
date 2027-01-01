// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { NumberInput, TextArea, TextInput } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { Guid } from '@cratis/fundamentals';
import { isUnsavedDraft } from '../../Design/fold';
import { MailRoutingMatch } from './MailRoutingMatch';
import { CharacterRole } from '../../Characters/Roster/Roles/CharacterRole';
import { characterRolesText } from '../../Characters/Roster/Roles/characterRolesText';
import { SavedPlansInWorkspace } from '../../Workshop/Production/Listing/Listing';
import type { CharacterNames, CharacterOption } from '../../Farming/useCharacterNames';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { inventoryText } from '../inventoryText';
import '../inventory.css';

const maxItems = 200;

/** A routing rule as entered, ready to send. */
export interface RuleInput {
    name: string;
    match: MailRoutingMatch;
    itemIds: number[];
    planId?: string;
    destinationId: string;
    keepOnSource: number;
    priority: number;
}

/** The fields the add and edit commands share. */
interface RuleCommand {
    name: string;
    match: MailRoutingMatch;
    itemIds: number[];
    planId: Guid;
    destinationId: Guid;
    keepOnSource: number;
    priority: number;
}

/** Copies an entered rule onto the command that adds or changes it. */
export const applyRuleInput = (command: RuleCommand, input: RuleInput) => {
    command.name = input.name;
    command.match = input.match;
    command.itemIds = input.itemIds;
    command.planId = (input.planId ? Guid.parse(input.planId) : undefined) as never;
    command.destinationId = Guid.parse(input.destinationId);
    command.keepOnSource = input.keepOnSource;
    command.priority = input.priority;
};

/** Item IDs separated by commas, spaces or new lines. Undefined when any entry is not a positive whole number. */
const parseItemIds = (text: string): number[] | undefined => {
    const parts = text.split(/[\s,;]+/).filter(Boolean);
    if (parts.length === 0 || !parts.every(part => /^\d{1,10}$/.test(part))) return undefined;
    const ids = [...new Set(parts.map(Number))];
    return ids.every(id => id > 0 && id <= 2147483647) ? ids : undefined;
};

const wholeNumber = (value: number | null, max: number): number | undefined =>
    value !== null && Number.isInteger(value) && value >= 0 && value <= max ? value : undefined;

const suggestDestinations = (options: readonly CharacterOption[], preferred: CharacterRole) => options
    .map(option => ({ ...option, suggested: !!option.roles?.includes(preferred) }))
    .sort((left, right) => Number(right.suggested) - Number(left.suggested));

/**
 * The entry state of one routing rule, for adding (no initial value) or editing. `input` is undefined until
 * every field is valid. Nothing is pre-filled with item ids: Atlas ships no item categories.
 */
export const useRuleFields = (workspaceId: Guid, characters: CharacterNames, initial?: RuleInput) => {
    const { fields: text } = useTranslation(inventoryText).mail;
    const format = useMessageFormat();
    const roleText = useTranslation(characterRolesText);
    const itemsId = useId();
    const labelId = useId();
    const keepId = useId();
    const priorityId = useId();
    const matchId = useId();
    const planFieldId = useId();
    const destinationFieldId = useId();
    const [plans] = SavedPlansInWorkspace.use({ workspaceId });
    const [name, setName] = useState(initial?.name ?? '');
    const [match, setMatch] = useState<MailRoutingMatch>(initial?.match ?? MailRoutingMatch.item);
    const [itemsText, setItemsText] = useState(initial?.itemIds.join(', ') ?? '');
    const [planId, setPlanId] = useState(initial?.planId ?? '');
    const [destinationId, setDestinationId] = useState(initial?.destinationId ?? '');
    const [keepValue, setKeepValue] = useState<number | null>(initial?.keepOnSource ?? 0);
    const [priorityValue, setPriorityValue] = useState<number | null>(initial?.priority ?? 0);

    const draft = { name, match, itemsText, planId, destinationId, keepValue, priorityValue };
    const [clean, setClean] = useState(draft);
    const dirty = isUnsavedDraft(draft, [clean]);

    const openPlans = plans.data.filter(plan => !plan.isArchived);
    const itemIds = parseItemIds(itemsText);
    const keep = wholeNumber(keepValue, 1000000);
    const priority = wholeNumber(priorityValue, 1000);
    const byPlan = match === MailRoutingMatch.savedPlanInputs;
    const preferred = byPlan ? CharacterRole.crafter : CharacterRole.banker;
    const preferredLabel = byPlan ? roleText.crafter : roleText.banker;
    const destinations = suggestDestinations(characters.options, preferred);
    const planReady = openPlans.some(plan => plan.id.toString() === planId);
    const itemsReady = byPlan
        ? planReady
        : !!itemIds && (match === MailRoutingMatch.item ? itemIds.length === 1 : itemIds.length <= maxItems);
    const destinationReady = characters.options.some(option => option.id === destinationId);
    const input: RuleInput | undefined = itemsReady && destinationReady && keep !== undefined && priority !== undefined
        ? { name: name.trim(), match, itemIds: byPlan ? [] : itemIds ?? [], planId: byPlan ? planId : undefined, destinationId, keepOnSource: keep, priority }
        : undefined;

    const fields = (
        <>
            <div className='inventory-form-actions inventory-form-actions--start'>
                <div className='inventory-field inventory-field--select'>
                    <label className='inventory-field__label' id={`${matchId}-label`} htmlFor={matchId}>{text.matches}</label>
                    <Dropdown<MailRoutingMatch | null> id={matchId} aria-labelledby={`${matchId}-label`} placeholder=''
                        value={match} onChange={value => { if (value != null) setMatch(value); }}
                        options={[
                            { value: MailRoutingMatch.item, label: text.matchItem },
                            { value: MailRoutingMatch.itemList, label: text.matchList },
                            { value: MailRoutingMatch.savedPlanInputs, label: text.matchPlan },
                        ]} />
                </div>
                {byPlan ? (
                    <div className='inventory-field inventory-field--select'>
                        <label className='inventory-field__label' id={`${planFieldId}-label`} htmlFor={planFieldId}>{text.plan}</label>
                        <Dropdown<string | null> id={planFieldId} aria-labelledby={`${planFieldId}-label`} aria-describedby={`${planFieldId}-help`} placeholder=''
                            value={planReady ? planId : null} onChange={value => { if (value != null) setPlanId(value); }}
                            options={openPlans.map(plan => ({ value: plan.id.toString(), label: plan.name }))} />
                        <p id={`${planFieldId}-help`} className='inventory-field__help'>{openPlans.length === 0 ? text.noPlans : text.planHelp}</p>
                    </div>
                ) : (
                    <div className='inventory-field inventory-field--grow'>
                        <label className='inventory-field__label' htmlFor={itemsId}>{match === MailRoutingMatch.item ? text.itemId : text.itemIds}</label>
                        {match === MailRoutingMatch.itemList
                            ? <TextArea id={itemsId} rows={3} value={itemsText} onChange={setItemsText}
                                invalid={itemsText.trim() !== '' && !itemsReady} aria-describedby={`${itemsId}-help`} />
                            : <TextInput id={itemsId} value={itemsText} onChange={setItemsText}
                                invalid={itemsText.trim() !== '' && !itemsReady} aria-describedby={`${itemsId}-help`} />}
                        <p id={`${itemsId}-help`} className='inventory-field__help'>
                            {match === MailRoutingMatch.item ? text.itemIdHelp : format.fill(text.itemIdsHelp, { max: maxItems })}
                        </p>
                    </div>
                )}
            </div>
            <div className='inventory-form-actions inventory-form-actions--start'>
                <div className='inventory-field inventory-field--select'>
                    <label className='inventory-field__label' id={`${destinationFieldId}-label`} htmlFor={destinationFieldId}>{text.mailTo}</label>
                    <Dropdown<string | null> id={destinationFieldId} aria-labelledby={`${destinationFieldId}-label`} placeholder=''
                        value={destinationReady ? destinationId : null} onChange={value => { if (value != null) setDestinationId(value); }}
                        options={destinations.map(option => ({
                            value: option.id,
                            label: `${option.name} · ${option.id.slice(0, 8)}${option.suggested ? ` · ${preferredLabel}` : ''}`,
                        }))} />
                </div>
                <div className='inventory-field inventory-field--number'>
                    <label className='inventory-field__label' htmlFor={keepId}>{text.keep}</label>
                    <NumberInput id={keepId} value={keepValue} onChange={setKeepValue} maximumFractionDigits={20}
                        invalid={keep === undefined} description={text.keepHelp} />
                </div>
                <div className='inventory-field inventory-field--number'>
                    <label className='inventory-field__label' htmlFor={priorityId}>{text.priority}</label>
                    <NumberInput id={priorityId} value={priorityValue} onChange={setPriorityValue} maximumFractionDigits={20}
                        invalid={priority === undefined} description={text.priorityHelp} />
                </div>
                <div className='inventory-field inventory-field--grow'>
                    <label className='inventory-field__label' htmlFor={labelId}>{text.label}</label>
                    <TextInput id={labelId} value={name} onChange={setName} maxLength={120} />
                </div>
            </div>
        </>
    );

    /** Clears what identifies the rule just added, keeping the destination and amounts for the next one. */
    const clearItems = () => {
        setName('');
        setItemsText('');
        setClean({ ...draft, name: '', itemsText: '' });
    };

    return { fields, input, clearItems, dirty };
};
