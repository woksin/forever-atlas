// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, Chip, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { FarmSessionView } from './Journal';
import { FarmSessionState } from '../FarmSessionState';
import { FarmCostCategory } from '../FarmCostCategory';
import { StartFarmSession } from '../Starting/Starting';
import { PauseFarmSession } from '../Pausing/Pausing';
import { ResumeFarmSession } from '../Resuming/Resuming';
import { EndFarmSession } from '../Ending/Ending';
import { RecordFarmLoot } from '../RecordingLoot/RecordingLoot';
import { RecordFarmRawGold } from '../RecordingGold/RecordingGold';
import { RecordFarmCost } from '../RecordingCost/RecordingCost';
import { AddFarmSessionNote } from '../Noting/Noting';
import { AllReferencePrices } from '../../Pricing/Reference/Reference';
import { RankingForWorkspace } from '../../Routes/Ranking/Ranking';
import { CharacterNames } from '../../useCharacterNames';
import { useCommandRunner } from '../../useCommandRunner';
import { formatInstant, formatSignedCopper, parseGoldToCopper } from '../../money';
import { costCategoryLabels } from './labels';

export interface ActiveSessionPanelProps {
    workspaceId: string;
    sessions: FarmSessionView[];
    characters: CharacterNames;
}

const row = { display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start' } as const;

const StartSession = ({ workspaceId, characters }: { workspaceId: string; characters: CharacterNames }) => {
    const [start] = StartFarmSession.use();
    const [routes] = RankingForWorkspace.use({ workspaceId: workspaceId as never });
    const [characterId, setCharacterId] = useState('');
    const [routeId, setRouteId] = useState('');
    const runner = useCommandRunner();

    const begin = () => runner.run(() => {
        start.workspaceId = Guid.parse(workspaceId) as never;
        start.characterId = (characterId ? Guid.parse(characterId) : undefined) as never;
        start.routeId = (routeId || undefined) as never;
        return start.execute();
    }, 'The session could not be started.');

    return (
        <Box sx={row}>
            <TextField select size='small' label='Character' value={characterId} onChange={e => setCharacterId(e.target.value)} sx={{ minWidth: 180 }}>
                <MenuItem value=''>Not set</MenuItem>
                {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
            </TextField>
            <TextField select size='small' label='Route' value={routeId} onChange={e => setRouteId(e.target.value)} sx={{ minWidth: 240 }} helperText='Sessions without a route do not feed the ranking.'>
                <MenuItem value=''>No route</MenuItem>
                {routes.data.map(route => <MenuItem key={route.routeId.toString()} value={route.routeId.toString()}>{route.name}</MenuItem>)}
            </TextField>
            <Button variant='contained' onClick={begin} disabled={runner.busy}>Start session</Button>
            {runner.error && <Alert severity='error' sx={{ width: '100%' }}>{runner.error}</Alert>}
        </Box>
    );
};

const OpenSession = ({ session, characters }: { session: FarmSessionView; characters: CharacterNames }) => {
    const [pause] = PauseFarmSession.use();
    const [resume] = ResumeFarmSession.use();
    const [end] = EndFarmSession.use();
    const [loot] = RecordFarmLoot.use();
    const [gold] = RecordFarmRawGold.use();
    const [cost] = RecordFarmCost.use();
    const [note] = AddFarmSessionNote.use();
    const [prices] = AllReferencePrices.use();
    const runner = useCommandRunner();

    const [itemId, setItemId] = useState('');
    const [quantity, setQuantity] = useState('1');
    const [goldText, setGoldText] = useState('');
    const [costText, setCostText] = useState('');
    const [costCategory, setCostCategory] = useState<FarmCostCategory>(FarmCostCategory.repairs);
    const [noteText, setNoteText] = useState('');

    const sessionId = session.id as never;
    const paused = session.state === FarmSessionState.paused;
    const item = prices.data.find(price => String(price.itemId) === itemId);
    const quantityValue = /^\d{1,7}$/.test(quantity) ? Number(quantity) : 0;
    const goldCopper = parseGoldToCopper(goldText);
    const costCopper = parseGoldToCopper(costText);

    const addLoot = async () => {
        if (!item || quantityValue < 1) return;
        const done = await runner.run(() => {
            loot.sessionId = sessionId;
            loot.itemId = item.itemId;
            loot.itemName = item.itemName;
            loot.quantity = quantityValue;
            return loot.execute();
        });
        if (done) setQuantity('1');
    };

    const addGold = async () => {
        if (!goldCopper) return;
        const done = await runner.run(() => {
            gold.sessionId = sessionId;
            gold.amount = goldCopper as never;
            return gold.execute();
        });
        if (done) setGoldText('');
    };

    const addCost = async () => {
        if (!costCopper) return;
        const done = await runner.run(() => {
            cost.sessionId = sessionId;
            cost.category = costCategory;
            cost.amount = costCopper as never;
            cost.description = undefined as never;
            return cost.execute();
        });
        if (done) setCostText('');
    };

    const addNote = async () => {
        if (!noteText.trim()) return;
        const done = await runner.run(() => {
            note.sessionId = sessionId;
            note.text = noteText.trim();
            return note.execute();
        });
        if (done) setNoteText('');
    };

    const transition = (command: { sessionId: unknown; execute: () => Promise<{ isSuccess: boolean }> }) => runner.run(() => {
        command.sessionId = sessionId;
        return command.execute();
    });

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, borderTop: 1, borderColor: 'divider', pt: 1.5 }}>
            <Box sx={{ ...row, alignItems: 'center' }}>
                <Chip size='small' color={paused ? 'warning' : 'success'} label={paused ? 'Paused' : 'Running'} />
                <Typography>{characters.nameOf(session.characterId)} · {session.routeName ?? 'No route'}</Typography>
                <Typography variant='body2' color='text.secondary'>Started {formatInstant(session.startedAt)}</Typography>
                <Box sx={{ flexGrow: 1 }} />
                {paused
                    ? <Button size='small' variant='outlined' disabled={runner.busy} onClick={() => transition(resume)}>Resume</Button>
                    : <Button size='small' variant='outlined' disabled={runner.busy} onClick={() => transition(pause)}>Pause</Button>}
                <Button size='small' variant='contained' disabled={runner.busy} onClick={() => transition(end)}>End session</Button>
            </Box>

            <Typography variant='body2'>
                Realized so far: <strong>{formatSignedCopper(session.realizedNetCopper)}</strong> (raw gold {formatSignedCopper(session.rawGoldCopper)}, costs {formatSignedCopper(session.costsCopper)}).
                {' '}Loot is valued when the session ends.
            </Typography>
            {session.loot.length > 0 && (
                <Box sx={row}>
                    {session.loot.map(line => <Chip key={line.itemId} size='small' variant='outlined' label={`${line.quantity} × ${line.itemName}`} />)}
                </Box>
            )}

            <Box sx={row}>
                <TextField select size='small' label='Loot item' value={itemId} onChange={e => setItemId(e.target.value)} sx={{ minWidth: 220 }} helperText='Synthetic sample items'>
                    {prices.data.map(price => <MenuItem key={price.itemId} value={String(price.itemId)}>{price.itemName}</MenuItem>)}
                </TextField>
                <TextField size='small' label='Quantity' value={quantity} onChange={e => setQuantity(e.target.value)} error={quantityValue < 1} sx={{ width: 110 }} slotProps={{ htmlInput: { inputMode: 'numeric' } }} />
                <Button variant='outlined' disabled={runner.busy || !item || quantityValue < 1} onClick={addLoot}>Add loot</Button>
            </Box>
            <Box sx={row}>
                <TextField size='small' label='Raw gold (g)' value={goldText} onChange={e => setGoldText(e.target.value)} error={!!goldText && !goldCopper} sx={{ width: 150 }} slotProps={{ htmlInput: { inputMode: 'decimal' } }} />
                <Button variant='outlined' disabled={runner.busy || !goldCopper} onClick={addGold}>Add raw gold</Button>
                <TextField select size='small' label='Cost' value={costCategory} onChange={e => setCostCategory(Number(e.target.value) as FarmCostCategory)} sx={{ minWidth: 150 }}>
                    {Object.entries(costCategoryLabels).map(([value, label]) => <MenuItem key={value} value={Number(value)}>{label}</MenuItem>)}
                </TextField>
                <TextField size='small' label='Cost (g)' value={costText} onChange={e => setCostText(e.target.value)} error={!!costText && !costCopper} sx={{ width: 130 }} slotProps={{ htmlInput: { inputMode: 'decimal' } }} />
                <Button variant='outlined' disabled={runner.busy || !costCopper} onClick={addCost}>Add cost</Button>
            </Box>
            <Box sx={row}>
                <TextField size='small' label='Note' value={noteText} onChange={e => setNoteText(e.target.value)} sx={{ flexGrow: 1, minWidth: 240 }} slotProps={{ htmlInput: { maxLength: 500 } }} />
                <Button variant='outlined' disabled={runner.busy || !noteText.trim()} onClick={addNote}>Add note</Button>
            </Box>
            {session.notes.length > 0 && (
                <Box component='ul' sx={{ m: 0, pl: 3 }}>
                    {session.notes.map((entry, index) => <Typography key={index} component='li' variant='body2' color='text.secondary'>{entry.text}</Typography>)}
                </Box>
            )}
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Box>
    );
};

/** Start a session, and record what happens in the sessions that are still open. */
export const ActiveSessionPanel = ({ workspaceId, sessions, characters }: ActiveSessionPanelProps) => {
    const open = sessions.filter(session => session.state !== FarmSessionState.ended);

    return (
        <Paper variant='outlined' component='section' aria-labelledby='active-session-title' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography id='active-session-title' variant='h2' component='h2'>Active session</Typography>
            <StartSession workspaceId={workspaceId} characters={characters} />
            {open.length === 0
                ? <Typography color='text.secondary'>No session is running.</Typography>
                : open.map(session => <OpenSession key={session.id.toString()} session={session} characters={characters} />)}
        </Paper>
    );
};
