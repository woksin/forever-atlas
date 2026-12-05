// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Button, Checkbox, FormControlLabel, FormGroup, MenuItem, Stack, TextField } from '@mui/material';
import { Panel } from '../../../Design/Planning';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import type { CharacterDirectoryEntry } from '../Directory/Directory';
import type { CharacterRole } from './CharacterRole';
import { SetCharacterRoles } from './Roles';
import { characterRolesText } from './characterRolesText';
import { roleOptions } from './roleOptions';

const RoleForm = ({ character }: { character: CharacterDirectoryEntry }) => {
    const text = useTranslation(characterRolesText);
    const [command, setValues] = SetCharacterRoles.use();
    const { run, busy, errors, succeeded } = useCommandRunner(text.failed);
    const stored = character.roles ?? [];
    const [draft, setDraft] = useState<CharacterRole[]>();
    const roles = draft ?? stored;
    const changed = roles.length !== stored.length || roles.some(role => !stored.includes(role));

    const save = async () => {
        const saved = await run(async () => {
            setValues({ workspaceId: character.workspaceId, characterId: character.id, roles });
            return { isSuccess: (await command.execute()).isSuccess };
        });
        if (saved) setDraft(undefined);
    };

    return <Stack spacing={1}>
        <FormGroup row aria-label={text.title}>
            {roleOptions.map(({ value, label }) => <FormControlLabel key={value} label={text[label]}
                control={<Checkbox checked={roles.includes(value)} disabled={busy}
                    onChange={(_, checked) => setDraft(checked ? [...roles, value] : roles.filter(role => role !== value))} />} />)}
        </FormGroup>
        <Button variant='contained' sx={{ alignSelf: 'start' }} disabled={busy || !changed} onClick={() => void save()}>{text.save}</Button>
        {succeeded && !changed && <Alert severity='success'>{text.saved}</Alert>}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Stack>;
};

/** Edits roles on an active roster entry, independently of the roster's current role filter. */
export const CharacterRolesEditor = ({ roster }: { roster: readonly CharacterDirectoryEntry[] }) => {
    const text = useTranslation(characterRolesText);
    const [selectedId, setSelectedId] = useState('');
    const selected = roster.find(character => character.id.toString() === selectedId);
    return <Panel title={text.title}>
        <TextField select size='small' label={text.character} value={selected ? selectedId : ''}
            onChange={event => setSelectedId(event.target.value)} sx={{ maxWidth: 280 }}>
            {roster.map(character => <MenuItem key={character.id.toString()} value={character.id.toString()}>{character.name.toString()} · {character.id.toString().slice(0, 8)}</MenuItem>)}
        </TextField>
        {selected && <RoleForm key={selectedId} character={selected} />}
    </Panel>;
};
