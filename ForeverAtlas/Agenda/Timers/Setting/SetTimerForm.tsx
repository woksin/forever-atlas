// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { SetCharacterTimer } from './Setting';
import { TimerKind } from '../TimerKind';
import { timerKindLabels } from '../../agendaItems';
import { CharacterNames } from '../../../Farming/useCharacterNames';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { fromLocalInput } from '../../../Farming/money';

/** Manual entry of a cooldown or lockout. Setting the same character, kind and name again updates it. */
export const SetTimerForm = ({ workspaceId, characters }: { workspaceId: string; characters: CharacterNames }) => {
    const [command] = SetCharacterTimer.use();
    const runner = useCommandRunner();
    const [characterId, setCharacterId] = useState('');
    const [kind, setKind] = useState<TimerKind>(TimerKind.professionCooldown);
    const [label, setLabel] = useState('');
    const [sharedGroup, setSharedGroup] = useState('');
    const [readyText, setReadyText] = useState('');
    const valid = !!characterId && !!label.trim();

    const save = async () => {
        if (!valid) return;
        const done = await runner.run(() => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.characterId = Guid.parse(characterId) as never;
            command.kind = kind;
            command.label = label.trim();
            command.sharedGroup = (sharedGroup.trim() || undefined) as never;
            command.readyAt = fromLocalInput(readyText) as never;
            return command.execute();
        }, 'The timer could not be saved.');
        if (done) {
            setLabel('');
            setReadyText('');
        }
    };

    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start' }}>
            <TextField select size='small' label='Character' value={characterId} onChange={e => setCharacterId(e.target.value)} sx={{ minWidth: 170 }}>
                {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
            </TextField>
            <TextField select size='small' label='Kind' value={kind} onChange={e => setKind(Number(e.target.value) as TimerKind)} sx={{ minWidth: 190 }}>
                {Object.entries(timerKindLabels).map(([value, text]) => <MenuItem key={value} value={Number(value)}>{text}</MenuItem>)}
            </TextField>
            <TextField size='small' label='Name' value={label} onChange={e => setLabel(e.target.value)} sx={{ minWidth: 200 }} slotProps={{ htmlInput: { maxLength: 120 } }} />
            <TextField size='small' label='Shared cooldown group' value={sharedGroup} onChange={e => setSharedGroup(e.target.value)} sx={{ minWidth: 190 }} helperText='Optional. Same group cools down together.' slotProps={{ htmlInput: { maxLength: 120 } }} />
            <TextField size='small' type='datetime-local' label='Ready at (local time)' value={readyText} onChange={e => setReadyText(e.target.value)} helperText='Leave empty when unknown.' slotProps={{ inputLabel: { shrink: true } }} />
            <Button variant='contained' disabled={runner.busy || !valid} onClick={save}>Save timer</Button>
            {runner.error && <Alert severity='error' sx={{ width: '100%' }}>{runner.error}</Alert>}
        </Box>
    );
};
