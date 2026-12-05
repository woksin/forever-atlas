// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { DefineMailRoutingRule } from './Defining';
import { MailRoutingMatch } from '../MailRoutingMatch';
import { SavedPlansInWorkspace } from '../../../Workshop/Production/Listing/Listing';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import type { CharacterNames } from '../../../Farming/useCharacterNames';

const row = { display: 'flex', gap: 1.5, flexWrap: 'wrap', alignItems: 'flex-start' } as const;
const maxItems = 200;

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

/** Adds one routing rule. Nothing is pre-filled with item ids: Atlas ships no item categories. */
export const DefineMailRoutingRuleForm = ({ workspaceId, characters }: { workspaceId: Guid; characters: CharacterNames }) => {
    const [define] = DefineMailRoutingRule.use();
    const [plans] = SavedPlansInWorkspace.use({ workspaceId });
    const runner = useCommandRunner();
    const [name, setName] = useState('');
    const [match, setMatch] = useState<MailRoutingMatch>(MailRoutingMatch.item);
    const [itemsText, setItemsText] = useState('');
    const [planId, setPlanId] = useState('');
    const [destinationId, setDestinationId] = useState('');
    const [keepText, setKeepText] = useState('0');
    const [priorityText, setPriorityText] = useState('0');

    const openPlans = plans.data.filter(plan => !plan.isArchived);
    const itemIds = parseItemIds(itemsText);
    const keep = wholeNumber(keepText, 1000000);
    const priority = wholeNumber(priorityText, 1000);
    const byPlan = match === MailRoutingMatch.savedPlanInputs;
    const itemsReady = byPlan
        ? openPlans.some(plan => plan.id.toString() === planId)
        : !!itemIds && (match === MailRoutingMatch.item ? itemIds.length === 1 : itemIds.length <= maxItems);
    const destinationReady = characters.options.some(option => option.id === destinationId);
    const valid = itemsReady && destinationReady && keep !== undefined && priority !== undefined;

    const submit = async () => {
        if (!valid) return;
        const done = await runner.run(() => {
            define.workspaceId = workspaceId as never;
            define.name = name.trim();
            define.match = match;
            define.itemIds = (byPlan ? [] : itemIds) as never;
            define.planId = (byPlan ? Guid.parse(planId) : undefined) as never;
            define.destinationId = Guid.parse(destinationId) as never;
            define.keepOnSource = keep;
            define.priority = priority;
            return define.execute();
        }, 'The routing rule could not be added.');
        if (done) {
            setName('');
            setItemsText('');
        }
    };

    return (
        <Box component='form' onSubmit={event => { event.preventDefault(); void submit(); }} sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography variant='subtitle2' component='h3'>Add a routing rule</Typography>
            <Box sx={row}>
                <TextField select label='Matches' size='small' value={match} sx={{ minWidth: 260 }}
                    onChange={event => setMatch(Number(event.target.value) as MailRoutingMatch)}>
                    <MenuItem value={MailRoutingMatch.item}>One item ID</MenuItem>
                    <MenuItem value={MailRoutingMatch.itemList}>A list of item IDs</MenuItem>
                    <MenuItem value={MailRoutingMatch.savedPlanInputs}>Reagents of a saved production plan</MenuItem>
                </TextField>
                {byPlan ? (
                    <TextField select label='Saved production plan' size='small' value={openPlans.some(plan => plan.id.toString() === planId) ? planId : ''} sx={{ minWidth: 260 }}
                        onChange={event => setPlanId(event.target.value)}
                        helperText={openPlans.length === 0 ? 'No saved plans yet. Save one in Workshop.' : 'Follows the plan when it is recomputed'}>
                        {openPlans.map(plan => <MenuItem key={plan.id.toString()} value={plan.id.toString()}>{plan.name}</MenuItem>)}
                    </TextField>
                ) : (
                    <TextField label={match === MailRoutingMatch.item ? 'Item ID' : 'Item IDs'} size='small' value={itemsText}
                        multiline={match === MailRoutingMatch.itemList} sx={{ flex: '1 1 260px' }}
                        onChange={event => setItemsText(event.target.value)} error={itemsText.trim() !== '' && !itemsReady}
                        helperText={match === MailRoutingMatch.item ? 'The numeric item ID' : `Up to ${maxItems} IDs, separated by commas, spaces or new lines`} />
                )}
            </Box>
            <Box sx={row}>
                <TextField select label='Mail to' size='small' value={destinationReady ? destinationId : ''} sx={{ minWidth: 220 }}
                    onChange={event => setDestinationId(event.target.value)}>
                    {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name} · {option.id.slice(0, 8)}</MenuItem>)}
                </TextField>
                <TextField label='Keep on each source' size='small' type='number' value={keepText} error={keep === undefined} sx={{ width: 190 }}
                    onChange={event => setKeepText(event.target.value)} helperText='Units per item, 0 to 1,000,000'
                    slotProps={{ htmlInput: { min: 0, max: 1000000, step: 1 } }} />
                <TextField label='Priority' size='small' type='number' value={priorityText} error={priority === undefined} sx={{ width: 190 }}
                    onChange={event => setPriorityText(event.target.value)} helperText='0 to 1,000; the highest wins'
                    slotProps={{ htmlInput: { min: 0, max: 1000, step: 1 } }} />
                <TextField label='Label (optional)' size='small' value={name} onChange={event => setName(event.target.value)}
                    slotProps={{ htmlInput: { maxLength: 120 } }} sx={{ flex: '1 1 200px' }} />
            </Box>
            <Box sx={row}>
                <Button type='submit' variant='contained' disabled={runner.busy || !valid}>Add rule</Button>
            </Box>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Box>
    );
};
