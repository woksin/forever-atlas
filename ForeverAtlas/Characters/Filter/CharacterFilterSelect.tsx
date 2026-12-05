// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Chip, MenuItem, TextField } from '@mui/material';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { CharacterFilter } from './useCharacterFilter';

/** A character select with a removable chip for the active `?character=` filter. Renders nothing when the workspace has no characters. */
export const CharacterFilterSelect = ({ characters, filter }: { characters: CharacterNames; filter: CharacterFilter }) => {
    if (characters.options.length === 0) return null;
    return (
        <Box sx={{ display: 'flex', gap: 1.5, alignItems: 'center', flexWrap: 'wrap' }}>
            <TextField select size='small' label='Character' value={filter.characterId ?? 'all'} onChange={event => filter.set(event.target.value === 'all' ? undefined : event.target.value)} sx={{ minWidth: 200 }}>
                <MenuItem value='all'>All characters</MenuItem>
                {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
            </TextField>
            {filter.characterId && <Chip size='small' label={`Showing ${characters.nameOf(filter.characterId)}`} onDelete={() => filter.set(undefined)} />}
        </Box>
    );
};
