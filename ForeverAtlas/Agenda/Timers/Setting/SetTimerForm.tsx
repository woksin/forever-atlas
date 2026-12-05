// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { SetCharacterTimer } from './Setting';
import { TimerKind } from '../TimerKind';
import { timerKindOptions } from '../../agendaItems';
import { agendaText } from '../../agendaText';
import { CharacterNames } from '../../../Farming/useCharacterNames';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { fromLocalInput } from '../../../Farming/money';

/** Manual entry of a cooldown or lockout. Setting the same character, kind and name again updates it. */
export const SetTimerForm = ({ workspaceId, characters }: { workspaceId: string; characters: CharacterNames }) => {
    const [command] = SetCharacterTimer.use();
    const runner = useCommandRunner();
    const text = useTranslation(agendaText);
    const form = text.timerForm;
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
        }, form.failed);
        if (done) {
            setLabel('');
            setReadyText('');
        }
    };

    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start', '& > .MuiTextField-root, & > .MuiButton-root': { width: { xs: '100%', sm: 'auto' } } }}>
            <TextField select size='small' label={form.character} value={characterId} onChange={e => setCharacterId(e.target.value)} sx={{ minWidth: 170 }}>
                {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
            </TextField>
            <TextField select size='small' label={form.kind} value={kind} onChange={e => setKind(Number(e.target.value) as TimerKind)} sx={{ minWidth: 190 }}>
                {timerKindOptions(text).map(([value, label]) => <MenuItem key={value} value={value}>{label}</MenuItem>)}
            </TextField>
            <TextField size='small' label={form.name} value={label} onChange={e => setLabel(e.target.value)} sx={{ minWidth: 200 }} slotProps={{ htmlInput: { maxLength: 120 } }} />
            <TextField size='small' label={form.sharedGroup} value={sharedGroup} onChange={e => setSharedGroup(e.target.value)} sx={{ minWidth: 190 }} helperText={form.sharedGroupHint} slotProps={{ htmlInput: { maxLength: 120 } }} />
            <TextField size='small' type='datetime-local' label={form.readyAt} value={readyText} onChange={e => setReadyText(e.target.value)} helperText={form.readyAtHint} slotProps={{ inputLabel: { shrink: true } }} />
            <Button variant='contained' disabled={runner.busy || !valid} onClick={save}>{form.save}</Button>
            {runner.error && <Alert severity='error' sx={{ width: '100%' }}>{runner.error}</Alert>}
        </Box>
    );
};
