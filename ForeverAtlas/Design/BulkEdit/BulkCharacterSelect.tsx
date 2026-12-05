// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import type { CharacterRole } from '../../Characters/Roster/Roles/CharacterRole';
import { characterRolesText } from '../../Characters/Roster/Roles/characterRolesText';
import { roleOptions } from '../../Characters/Roster/Roles/roleOptions';
import type { CharacterNames } from '../../Farming/useCharacterNames';
import { bulkEditText } from './bulkEditText';

interface BulkCharacterSelectProps {
    characters: CharacterNames;
    /** The chosen character IDs; one at most unless `multiple`. */
    value: readonly string[];
    onChange: (value: string[]) => void;
    multiple?: boolean;
    helperText?: string;
}

/**
 * Picks the character (or characters) a bulk change points the rows at. The role filter narrows the list to the
 * characters the player tagged with that role (B-362), and each name carries its roles.
 */
export const BulkCharacterSelect = ({ characters, value, onChange, multiple = false, helperText }: BulkCharacterSelectProps) => {
    const text = useTranslation(bulkEditText);
    const roles = useTranslation(characterRolesText);
    const [role, setRole] = useState<CharacterRole | ''>('');
    const shown = characters.options.filter(option => role === '' || option.roles?.includes(role) || value.includes(option.id));
    const matching = characters.options.filter(option => role === '' || option.roles?.includes(role));
    const rolesOf = (option: CharacterNames['options'][number]) =>
        roleOptions.filter(candidate => option.roles?.includes(candidate.value)).map(candidate => roles[candidate.label]).join(', ');

    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start' }}>
            <TextField select size='small' label={text.roleFilter} value={role === '' ? '' : String(role)} sx={{ minWidth: 200 }}
                onChange={event => setRole(event.target.value === '' ? '' : Number(event.target.value) as CharacterRole)}>
                <MenuItem value=''>{text.allRoles}</MenuItem>
                {roleOptions.map(option => <MenuItem key={option.value} value={String(option.value)}>{roles[option.label]}</MenuItem>)}
            </TextField>
            <TextField select size='small' label={multiple ? text.characters : text.character} sx={{ minWidth: 240 }} helperText={helperText}
                value={multiple ? value : value[0] ?? ''} slotProps={{ select: { multiple } }}
                onChange={event => {
                    const next = event.target.value as unknown as string | string[];
                    onChange(Array.isArray(next) ? next : next ? [next] : []);
                }}>
                {shown.map(option => {
                    const tagged = rolesOf(option);
                    return <MenuItem key={option.id} value={option.id}>{tagged ? `${option.name} (${tagged})` : option.name}</MenuItem>;
                })}
            </TextField>
            {multiple && role !== '' && matching.length > 0 && (
                <Button size='small' onClick={() => onChange(matching.map(option => option.id))}>{text.chooseAllShown}</Button>
            )}
            {role !== '' && matching.length === 0 && <Typography variant='body2' color='text.secondary'>{text.noCharactersWithRole}</Typography>}
        </Box>
    );
};
