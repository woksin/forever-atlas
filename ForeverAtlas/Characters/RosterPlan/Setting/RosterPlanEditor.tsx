// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Button, Checkbox, Dialog, DialogActions, DialogContent, DialogTitle, FormControl, FormControlLabel, FormGroup, FormLabel, Stack, TextField } from '@mui/material';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { CharacterRole } from '../../Roster/Roles/CharacterRole';
import { characterRolesText } from '../../Roster/Roles/characterRolesText';
import { roleOptions } from '../../Roster/Roles/roleOptions';
import type { AltRosterCoverage } from '../Comparison/Comparison';
import { rosterPlanText } from '../rosterPlanText';
import { SetRosterPlan } from './Setting';

const skillLines = (value: string) => value.split('\n').map(line => line.trim()).filter(Boolean);

export const RosterPlanEditor = ({ character, workspaceId, close }: { character: AltRosterCoverage; workspaceId: Guid; close: () => void }) => {
    const text = useTranslation(rosterPlanText);
    const roleText = useTranslation(characterRolesText);
    const format = useMessageFormat();
    const [command, setValues] = SetRosterPlan.use();
    const { busy, errors, run } = useCommandRunner(text.failed);
    const [professions, setProfessions] = useState(character.plan.professions.join('\n'));
    const [secondarySkills, setSecondarySkills] = useState(character.plan.secondarySkills.join('\n'));
    const [roles, setRoles] = useState(character.plan.roles);
    const toggle = (role: CharacterRole) => setRoles(current => current.includes(role) ? current.filter(value => value !== role) : [...current, role]);
    const save = async () => {
        setValues({ workspaceId, characterId: character.id, plan: { professions: skillLines(professions), secondarySkills: skillLines(secondarySkills), roles } });
        if (await run(() => command.execute())) close();
    };
    return <Dialog open fullWidth maxWidth='sm' onClose={() => { if (!busy) close(); }} aria-labelledby='roster-plan-title'>
        <DialogTitle id='roster-plan-title'>{format.fill(text.editorTitle, { name: character.name })}</DialogTitle>
        <DialogContent>
            <Stack spacing={2} sx={{ mt: 1 }}>
                <TextField label={text.professions} multiline minRows={2} maxRows={8} disabled={busy} helperText={text.skillsHint}
                    value={professions} onChange={event => setProfessions(event.target.value)} />
                <TextField label={text.secondary} multiline minRows={2} maxRows={8} disabled={busy} helperText={text.skillsHint}
                    value={secondarySkills} onChange={event => setSecondarySkills(event.target.value)} />
                <FormControl component='fieldset' disabled={busy}>
                    <FormLabel component='legend'>{text.roles}</FormLabel>
                    <FormGroup row>
                        {roleOptions.map(role => <FormControlLabel key={role.value} label={roleText[role.label]}
                            control={<Checkbox checked={roles.includes(role.value)} onChange={() => toggle(role.value)} />} />)}
                    </FormGroup>
                </FormControl>
                {errors.length > 0 && <Alert severity='error'>{errors.join(' ')}</Alert>}
            </Stack>
        </DialogContent>
        <DialogActions>
            <Button disabled={busy} onClick={close}>{text.cancel}</Button>
            <Button variant='contained' disabled={busy} onClick={() => void save()}>{text.save}</Button>
        </DialogActions>
    </Dialog>;
};
