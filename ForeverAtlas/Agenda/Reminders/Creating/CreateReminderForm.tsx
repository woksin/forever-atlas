// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { CreateReminder } from './Creating';
import { agendaText } from '../../agendaText';
import { CharacterNames } from '../../../Farming/useCharacterNames';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { fromLocalInput } from '../../../Farming/money';

interface CreateReminderFormProps {
    workspaceId: string;
    characters: CharacterNames;
    initialCharacterId?: string;
    autoFocus?: boolean;
    onSaved?: () => void;
}

export const CreateReminderForm = ({ workspaceId, characters, initialCharacterId = '', autoFocus, onSaved }: CreateReminderFormProps) => {
    const [command] = CreateReminder.use();
    const runner = useCommandRunner();
    const { reminderForm: form } = useTranslation(agendaText);
    const [characterId, setCharacterId] = useState(initialCharacterId);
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
        }, form.failed);
        if (done) {
            setText('');
            onSaved?.();
        }
    };

    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start', '& > .MuiTextField-root, & > .MuiButton-root': { width: { xs: '100%', sm: 'auto' } } }}>
            <TextField select size='small' label={form.character} value={characterId} onChange={e => setCharacterId(e.target.value)} sx={{ minWidth: 170 }}>
                <MenuItem value=''>{form.account}</MenuItem>
                {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
            </TextField>
            <TextField autoFocus={autoFocus} size='small' label={form.text} value={text} onChange={e => setText(e.target.value)} sx={{ flexGrow: 1, minWidth: 240 }} slotProps={{ htmlInput: { maxLength: 300 } }} />
            <TextField size='small' type='datetime-local' label={form.due} value={dueText} onChange={e => setDueText(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
            <Button variant='contained' disabled={runner.busy || !valid} onClick={create}>{form.add}</Button>
            {runner.error && <Alert severity='error' sx={{ width: '100%' }}>{runner.error}</Alert>}
        </Box>
    );
};
