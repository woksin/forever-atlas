// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { CreateReminder } from './Creating';
import { CharacterNames } from '../../../Farming/useCharacterNames';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { fromLocalInput } from '../../../Farming/money';

export const CreateReminderForm = ({ workspaceId, characters }: { workspaceId: string; characters: CharacterNames }) => {
    const [command] = CreateReminder.use();
    const runner = useCommandRunner();
    const [characterId, setCharacterId] = useState('');
    const [text, setText] = useState('');
    const [dueText, setDueText] = useState('');
    const dueAt = fromLocalInput(dueText);
    const valid = !!text.trim() && !!dueAt;

    const create = async () => {
        if (!valid) return;
        const done = await runner.run(() => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.characterId = (characterId ? Guid.parse(characterId) : undefined) as never;
            command.text = text.trim();
            command.dueAt = dueAt!;
            return command.execute();
        }, 'The reminder could not be created.');
        if (done) setText('');
    };

    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start' }}>
            <TextField select size='small' label='Character' value={characterId} onChange={e => setCharacterId(e.target.value)} sx={{ minWidth: 170 }}>
                <MenuItem value=''>Account</MenuItem>
                {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
            </TextField>
            <TextField size='small' label='Remind me to' value={text} onChange={e => setText(e.target.value)} sx={{ flexGrow: 1, minWidth: 240 }} slotProps={{ htmlInput: { maxLength: 300 } }} />
            <TextField size='small' type='datetime-local' label='Due (local time)' value={dueText} onChange={e => setDueText(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
            <Button variant='contained' disabled={runner.busy || !valid} onClick={create}>Add reminder</Button>
            {runner.error && <Alert severity='error' sx={{ width: '100%' }}>{runner.error}</Alert>}
        </Box>
    );
};
