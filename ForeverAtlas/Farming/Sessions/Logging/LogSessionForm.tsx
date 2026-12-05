// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { LogFarmSession, LoggedCost, LoggedFarmSession, LoggedLoot } from './Logging';
import { FarmCostCategory } from '../FarmCostCategory';
import { AllReferencePrices } from '../../Pricing/Reference/Reference';
import { RankingForWorkspace } from '../../Routes/Ranking/Ranking';
import { CharacterNames } from '../../useCharacterNames';
import { useCommandRunner } from '../../useCommandRunner';
import { fromLocalInput, parseGoldToCopper } from '../../money';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { panelPadding, stackedFormSx } from '../../../Design/responsive';

interface LootDraft {
    itemId: number;
    itemName: string;
    quantity: number;
}

const row = { display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start', ...stackedFormSx } as const;

interface LogSessionFormProps {
    workspaceId: string;
    characters: CharacterNames;
    initialCharacterId?: string;
    formOnly?: boolean;
    onSaved?: () => void;
}

/** Logs a finished session after the fact. Logging the same character and times again changes nothing. */
export const LogSessionForm = ({ workspaceId, characters, initialCharacterId = '', formOnly = false, onSaved }: LogSessionFormProps) => {
    const [log] = LogFarmSession.use();
    const [prices] = AllReferencePrices.use();
    const [routes] = RankingForWorkspace.use({ workspaceId: workspaceId as never });
    const runner = useCommandRunner();
    const { logSession: text } = useTranslation(farmingText);
    const [open, setOpen] = useState(false);
    const [saved, setSaved] = useState(false);

    const [characterId, setCharacterId] = useState(initialCharacterId);
    const [routeId, setRouteId] = useState('');
    const [startText, setStartText] = useState('');
    const [endText, setEndText] = useState('');
    const [inactiveMinutes, setInactiveMinutes] = useState('0');
    const [goldText, setGoldText] = useState('');
    const [repairText, setRepairText] = useState('');
    const [noteText, setNoteText] = useState('');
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
        const done = await runner.run(() => {
            const session = new LoggedFarmSession();
            session.characterId = (characterId ? Guid.parse(characterId) : undefined) as never;
            session.routeId = (routeId || undefined) as never;
            session.startedAt = startedAt!;
            session.endedAt = endedAt!;
            session.inactiveSeconds = inactive! * 60;
            session.rawGold = (gold || undefined) as never;
            session.loot = loot.map(line => Object.assign(new LoggedLoot(), line));
            session.costs = repairs ? [Object.assign(new LoggedCost(), { category: FarmCostCategory.repairs, amount: repairs })] : [];
            session.note = (noteText.trim() || undefined) as never;
            log.workspaceId = Guid.parse(workspaceId) as never;
            log.session = session;
            return log.execute();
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
        <Paper variant='outlined' component={formOnly ? 'div' : 'section'} aria-labelledby={formOnly ? undefined : 'log-session-title'} sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            {!formOnly && (
                <Box sx={{ ...row, alignItems: 'center' }}>
                    <Typography id='log-session-title' variant='h2' component='h2'>{text.title}</Typography>
                    <Button size='small' aria-expanded={open} onClick={() => setOpen(!open)}>{open ? text.hide : text.open}</Button>
                </Box>
            )}
            {(formOnly || open) && (
                <>
                    <Box sx={row}>
                        <TextField autoFocus={formOnly} select size='small' label={text.character} value={characterId} onChange={e => setCharacterId(e.target.value)} sx={{ minWidth: 180 }}>
                            <MenuItem value=''>{text.notSet}</MenuItem>
                            {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
                        </TextField>
                        <TextField select size='small' label={text.route} value={routeId} onChange={e => setRouteId(e.target.value)} sx={{ minWidth: 240 }}>
                            <MenuItem value=''>{text.noRoute}</MenuItem>
                            {routes.data.map(route => <MenuItem key={route.routeId.toString()} value={route.routeId.toString()}>{route.name}</MenuItem>)}
                        </TextField>
                    </Box>
                    <Box sx={row}>
                        <TextField size='small' type='datetime-local' label={text.started} value={startText} onChange={e => setStartText(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
                        <TextField size='small' type='datetime-local' label={text.ended} value={endText} onChange={e => setEndText(e.target.value)} error={!!startedAt && !!endedAt && endedAt <= startedAt} slotProps={{ inputLabel: { shrink: true } }} />
                        <TextField size='small' label={text.inactive} value={inactiveMinutes} onChange={e => setInactiveMinutes(e.target.value)} error={inactive === undefined} sx={{ width: 150 }} slotProps={{ htmlInput: { inputMode: 'numeric' } }} />
                    </Box>
                    <Box sx={row}>
                        <TextField size='small' label={text.rawGold} value={goldText} onChange={e => setGoldText(e.target.value)} error={gold === undefined} sx={{ width: 150 }} slotProps={{ htmlInput: { inputMode: 'decimal' } }} />
                        <TextField size='small' label={text.repairs} value={repairText} onChange={e => setRepairText(e.target.value)} error={repairs === undefined} sx={{ width: 150 }} slotProps={{ htmlInput: { inputMode: 'decimal' } }} />
                        <TextField size='small' label={text.note} value={noteText} onChange={e => setNoteText(e.target.value)} sx={{ flexGrow: 1, minWidth: 220 }} slotProps={{ htmlInput: { maxLength: 500 } }} />
                    </Box>
                    <Box sx={row}>
                        <TextField select size='small' label={text.lootItem} value={itemId} onChange={e => setItemId(e.target.value)} sx={{ minWidth: 220 }} helperText={text.lootItemHint}>
                            {prices.data.map(price => <MenuItem key={price.itemId} value={String(price.itemId)}>{price.itemName}</MenuItem>)}
                        </TextField>
                        <TextField size='small' label={text.quantity} value={quantity} onChange={e => setQuantity(e.target.value)} error={quantityValue < 1} sx={{ width: 110 }} slotProps={{ htmlInput: { inputMode: 'numeric' } }} />
                        <Button variant='outlined' disabled={!item || quantityValue < 1} onClick={addLoot}>{text.addLine}</Button>
                    </Box>
                    {loot.length > 0 && (
                        <Box component='ul' sx={{ m: 0, pl: 3 }}>
                            {loot.map(line => (
                                <Typography key={line.itemId} component='li' variant='body2'>
                                    {line.quantity} × {line.itemName}
                                    <Button size='small' onClick={() => setLoot(current => current.filter(other => other.itemId !== line.itemId))} aria-label={fillTemplate(text.removeAria, { item: line.itemName })}>{text.remove}</Button>
                                </Typography>
                            ))}
                        </Box>
                    )}
                    <Box sx={row}>
                        <Button variant='contained' disabled={runner.busy || !valid} onClick={submit}>{text.submit}</Button>
                    </Box>
                    {saved && <Alert severity='success'>{text.saved}</Alert>}
                    {runner.error && <Alert severity='error'>{runner.error}</Alert>}
                </>
            )}
        </Paper>
    );
};
