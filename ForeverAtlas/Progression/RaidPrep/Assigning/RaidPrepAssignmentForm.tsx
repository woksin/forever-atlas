// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useId, useState } from 'react';
import { Alert, Button, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useAccessibility } from '../../../Design/AccessibilityContext';
import { formatDateTime } from '../../../Design/DisplayPreferences';
import { CharacterOption } from '../../../Farming/useCharacterNames';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { RaidPlan } from '../../Raids/Plans/Plans';
import { RaidPrepOverview } from '../Readiness/Readiness';
import { AssignRaidPrep } from './Assigning';

type RaidPrepTemplate = RaidPrepOverview['templates'][number];

export const RaidPrepAssignmentForm = ({ workspaceId, templates, characters, raids }: {
    workspaceId: Guid; templates: readonly RaidPrepTemplate[]; characters: readonly CharacterOption[]; raids: readonly RaidPlan[];
}) => {
    const titleId = useId();
    const { preferences } = useAccessibility();
    const [command, setValues] = AssignRaidPrep.use();
    const runner = useCommandRunner();
    const [templateId, setTemplateId] = useState('');
    const [characterId, setCharacterId] = useState('');
    const [raidId, setRaidId] = useState('');
    const [role, setRole] = useState('');
    const [saved, setSaved] = useState(false);
    const eligibleRaids = raids.filter(raid => !raid.cancelled &&
        (raid.characters.length === 0 || raid.characters.some(character => character.toString() === characterId)));
    const selectedRaid = eligibleRaids.some(raid => raid.id.toString() === raidId) ? raidId : '';
    const valid = templates.some(template => template.id.toString() === templateId) && characters.some(character => character.id === characterId) &&
        raidId === selectedRaid;

    const assign = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (!valid || runner.busy) return;
        setSaved(false);
        const success = await runner.run(() => {
            setValues({ workspaceId, assignmentId: Guid.create(), templateId: Guid.parse(templateId), characterId: Guid.parse(characterId),
                role, raidPlanId: selectedRaid ? Guid.parse(selectedRaid) : undefined });
            return command.execute();
        }, 'The checklist could not be assigned.');
        if (success) setSaved(true);
    };

    return (
        <Paper component='section' aria-labelledby={titleId} variant='outlined' sx={{ p: 2 }}>
            <Stack component='form' onSubmit={assign} spacing={1.5}>
                <Typography component='h2' variant='h2' id={titleId}>Assign a checklist</Typography>
                {!templates.length && <Typography color='text.secondary'>Create a template before assigning it.</Typography>}
                {!characters.length && <Typography color='text.secondary'>Import a character into this workspace to assign a checklist.</Typography>}
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'flex-start' }}>
                    <TextField select size='small' label='Template' value={templates.some(template => template.id.toString() === templateId) ? templateId : ''}
                        onChange={e => setTemplateId(e.target.value)} required sx={{ minWidth: 180 }}>
                        <MenuItem value='' disabled>Choose template</MenuItem>
                        {templates.map(template => <MenuItem key={template.id.toString()} value={template.id.toString()}>{template.name}</MenuItem>)}
                    </TextField>
                    <TextField select size='small' label='Character' value={characters.some(character => character.id === characterId) ? characterId : ''}
                        onChange={e => { setCharacterId(e.target.value); setRaidId(''); }} required sx={{ minWidth: 180 }}>
                        <MenuItem value='' disabled>Choose character</MenuItem>
                        {characters.map(character => <MenuItem key={character.id} value={character.id}>{character.name}</MenuItem>)}
                    </TextField>
                    <TextField size='small' label='Role (optional)' value={role} onChange={e => setRole(e.target.value)}
                        helperText='Match the role label on template rows.' slotProps={{ htmlInput: { maxLength: 60 } }} />
                    <TextField select size='small' label='Raid plan (optional)' value={selectedRaid} onChange={e => setRaidId(e.target.value)}
                        disabled={!characterId} error={raidId !== selectedRaid} helperText={raidId !== selectedRaid ? 'This plan is no longer available. Choose another or select No raid plan.' : undefined}
                        sx={{ minWidth: 180 }}>
                        <MenuItem value=''>No raid plan</MenuItem>
                        {eligibleRaids.map(raid => <MenuItem key={raid.id.toString()} value={raid.id.toString()}>
                            {raid.contentName} · {formatDateTime(raid.plannedAt, preferences.timeFormat)}
                        </MenuItem>)}
                    </TextField>
                    <Button type='submit' variant='contained' disabled={!valid || runner.busy}>Assign checklist</Button>
                </Stack>
                {saved && <Typography role='status'>Checklist assigned.</Typography>}
                {runner.error && <Alert severity='error'>{runner.error}</Alert>}
            </Stack>
        </Paper>
    );
};
