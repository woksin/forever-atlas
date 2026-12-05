// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, MenuItem, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { MailRoutingMatch } from './MailRoutingMatch';
import { CharacterRole } from '../../Characters/Roster/Roles/CharacterRole';
import { characterRolesText } from '../../Characters/Roster/Roles/characterRolesText';
import { SavedPlansInWorkspace } from '../../Workshop/Production/Listing/Listing';
import type { CharacterNames, CharacterOption } from '../../Farming/useCharacterNames';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { inventoryText } from '../inventoryText';
import { stackedFormSx } from '../../Design/responsive';

const row = { display: 'flex', gap: 1.5, flexWrap: 'wrap', alignItems: 'flex-start', ...stackedFormSx } as const;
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

const wholeNumber = (text: string, max: number): number | undefined => {
    const value = Number(text);
    return text.trim() !== '' && Number.isInteger(value) && value >= 0 && value <= max ? value : undefined;
};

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
    const [plans] = SavedPlansInWorkspace.use({ workspaceId });
    const [name, setName] = useState(initial?.name ?? '');
    const [match, setMatch] = useState<MailRoutingMatch>(initial?.match ?? MailRoutingMatch.item);
    const [itemsText, setItemsText] = useState(initial?.itemIds.join(', ') ?? '');
    const [planId, setPlanId] = useState(initial?.planId ?? '');
    const [destinationId, setDestinationId] = useState(initial?.destinationId ?? '');
    const [keepText, setKeepText] = useState(String(initial?.keepOnSource ?? 0));
    const [priorityText, setPriorityText] = useState(String(initial?.priority ?? 0));

    const openPlans = plans.data.filter(plan => !plan.isArchived);
    const itemIds = parseItemIds(itemsText);
    const keep = wholeNumber(keepText, 1000000);
    const priority = wholeNumber(priorityText, 1000);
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
            <Box sx={row}>
                <TextField select label={text.matches} size='small' value={match} sx={{ minWidth: { sm: 260 } }}
                    onChange={event => setMatch(Number(event.target.value) as MailRoutingMatch)}>
                    <MenuItem value={MailRoutingMatch.item}>{text.matchItem}</MenuItem>
                    <MenuItem value={MailRoutingMatch.itemList}>{text.matchList}</MenuItem>
                    <MenuItem value={MailRoutingMatch.savedPlanInputs}>{text.matchPlan}</MenuItem>
                </TextField>
                {byPlan ? (
                    <TextField select label={text.plan} size='small' value={planReady ? planId : ''} sx={{ minWidth: { sm: 260 } }}
                        onChange={event => setPlanId(event.target.value)}
                        helperText={openPlans.length === 0 ? text.noPlans : text.planHelp}>
                        {openPlans.map(plan => <MenuItem key={plan.id.toString()} value={plan.id.toString()}>{plan.name}</MenuItem>)}
                    </TextField>
                ) : (
                    <TextField label={match === MailRoutingMatch.item ? text.itemId : text.itemIds} size='small' value={itemsText}
                        multiline={match === MailRoutingMatch.itemList} sx={{ flex: '1 1 260px' }}
                        onChange={event => setItemsText(event.target.value)} error={itemsText.trim() !== '' && !itemsReady}
                        helperText={match === MailRoutingMatch.item ? text.itemIdHelp : format.fill(text.itemIdsHelp, { max: maxItems })} />
                )}
            </Box>
            <Box sx={row}>
                <TextField select label={text.mailTo} size='small' value={destinationReady ? destinationId : ''} sx={{ minWidth: { sm: 220 } }}
                    onChange={event => setDestinationId(event.target.value)}>
                    {destinations.map(option => <MenuItem key={option.id} value={option.id}>
                        {option.name} · {option.id.slice(0, 8)}{option.suggested ? ` · ${preferredLabel}` : ''}
                    </MenuItem>)}
                </TextField>
                <TextField label={text.keep} size='small' type='number' value={keepText} error={keep === undefined} sx={{ width: { xs: '100%', sm: 190 } }}
                    onChange={event => setKeepText(event.target.value)} helperText={text.keepHelp}
                    slotProps={{ htmlInput: { min: 0, max: 1000000, step: 1 } }} />
                <TextField label={text.priority} size='small' type='number' value={priorityText} error={priority === undefined} sx={{ width: { xs: '100%', sm: 190 } }}
                    onChange={event => setPriorityText(event.target.value)} helperText={text.priorityHelp}
                    slotProps={{ htmlInput: { min: 0, max: 1000, step: 1 } }} />
                <TextField label={text.label} size='small' value={name} onChange={event => setName(event.target.value)}
                    slotProps={{ htmlInput: { maxLength: 120 } }} sx={{ flex: '1 1 200px' }} />
            </Box>
        </>
    );

    /** Clears what identifies the rule just added, keeping the destination and amounts for the next one. */
    const clearItems = () => {
        setName('');
        setItemsText('');
    };

    return { fields, input, clearItems };
};
