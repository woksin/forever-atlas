// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Autocomplete, Box, Button, MenuItem, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { professionsText } from '../../professionsText';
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
    const { manual: text } = useTranslation(professionsText);
    const [command] = RecordProfessionManually.use();
    const [characterId, setCharacterId] = useState('');
    const [professionKey, setProfessionKey] = useState('');
    const [skill, setSkill] = useState('');
    const [maxSkill, setMaxSkill] = useState('');
    const { busy, succeeded, errors, run } = useCommandRunner(text.failed);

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
                <TextField size='small' select label={text.character} value={characterId} onChange={event => setCharacterId(event.target.value)} sx={{ width: 200 }}>
                    {characters.map(candidate => <MenuItem key={candidate.characterId.toString()} value={candidate.characterId.toString()}>{candidate.characterName}</MenuItem>)}
                </TextField>
                <Autocomplete freeSolo size='small' options={professionKeys} inputValue={professionKey} onInputChange={(_, value) => setProfessionKey(value)} sx={{ width: 200 }} renderInput={params => <TextField {...params} label={text.profession} />} />
                <TextField size='small' label={text.skill} type='number' value={skill} onChange={event => setSkill(event.target.value)} error={skill !== '' && skillValue === undefined} sx={{ width: 110 }} />
                <TextField size='small' label={text.currentMaximum} type='number' value={maxSkill} onChange={event => setMaxSkill(event.target.value)} error={!maxIsValid} helperText={maxIsValid ? text.optional : text.atLeastSkill} sx={{ width: 160 }} />
                <Button variant='contained' onClick={save} disabled={busy || !isValid}>{busy ? text.saving : text.record}</Button>
            </Box>
            {succeeded && <Alert severity='success'>{text.recorded}</Alert>}
            {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        </Box>
    );
};
