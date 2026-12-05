// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Autocomplete, Box, Button, MenuItem, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { RecordProfessionManually } from './ManualEntry';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { stackedFormSx } from '../../../Design/responsive';

export interface ManualProfessionFormProps {
    characters: { characterId: Guid; characterName: string }[];
    professionKeys: string[];
}

const wholeNumber = (text: string, max: number) => {
    const value = Number(text);
    return text.trim() !== '' && Number.isInteger(value) && value >= 0 && value <= max ? value : undefined;
};

/** Records a profession skill by hand, for a character whose professions were not imported or are out of date. */
export const ManualProfessionForm = ({ characters, professionKeys }: ManualProfessionFormProps) => {
    const [command] = RecordProfessionManually.use();
    const [characterId, setCharacterId] = useState('');
    const [professionKey, setProfessionKey] = useState('');
    const [skill, setSkill] = useState('');
    const [maxSkill, setMaxSkill] = useState('');
    const { busy, succeeded, errors, run } = useCommandRunner('The profession could not be recorded.');

    const character = characters.find(candidate => candidate.characterId.toString() === characterId);
    const skillValue = wholeNumber(skill, 10000);
    const maxValue = maxSkill.trim() === '' ? undefined : wholeNumber(maxSkill, 10000);
    const maxIsValid = maxSkill.trim() === '' || (maxValue !== undefined && skillValue !== undefined && maxValue >= skillValue);
    const isValid = !!character && professionKey.trim() !== '' && skillValue !== undefined && maxIsValid;

    const save = () => run(() => {
        command.characterId = character!.characterId;
        command.professionKey = professionKey.trim().toLowerCase();
        command.skill = skillValue!;
        command.maxSkill = maxValue;
        return command.execute();
    });

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'flex-start', ...stackedFormSx }}>
                <TextField size='small' select label='Character' value={characterId} onChange={event => setCharacterId(event.target.value)} sx={{ width: 200 }}>
                    {characters.map(candidate => <MenuItem key={candidate.characterId.toString()} value={candidate.characterId.toString()}>{candidate.characterName}</MenuItem>)}
                </TextField>
                <Autocomplete freeSolo size='small' options={professionKeys} inputValue={professionKey} onInputChange={(_, value) => setProfessionKey(value)} sx={{ width: 200 }} renderInput={params => <TextField {...params} label='Profession' />} />
                <TextField size='small' label='Skill' type='number' value={skill} onChange={event => setSkill(event.target.value)} error={skill !== '' && skillValue === undefined} sx={{ width: 110 }} />
                <TextField size='small' label='Current maximum' type='number' value={maxSkill} onChange={event => setMaxSkill(event.target.value)} error={!maxIsValid} helperText={maxIsValid ? 'Optional' : 'At least the skill'} sx={{ width: 160 }} />
                <Button variant='contained' onClick={save} disabled={busy || !isValid}>{busy ? 'Saving…' : 'Record manually'}</Button>
            </Box>
            {succeeded && <Alert severity='success'>Recorded as a manual entry. It is shown as manual, not as an observation, and is used while it is newer than the imported value.</Alert>}
            {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        </Box>
    );
};
