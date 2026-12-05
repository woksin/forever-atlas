// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useId, useState } from 'react';
import { Alert, Button, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useAccessibility } from '../../../Design/AccessibilityContext';
import { formatDateTime } from '../../../Design/DisplayPreferences';
import { CharacterOption } from '../../../Farming/useCharacterNames';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { RaidPlan } from '../../Raids/Plans/Plans';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { RaidPrepOverview } from '../Readiness/Readiness';
import { raidPrepText } from '../raidPrepText';
import { AssignRaidPrep } from './Assigning';
import { panelPadding } from '../../../Design/responsive';

type RaidPrepTemplate = RaidPrepOverview['templates'][number];

export const RaidPrepAssignmentForm = ({ workspaceId, templates, characters, raids }: {
    workspaceId: Guid; templates: readonly RaidPrepTemplate[]; characters: readonly CharacterOption[]; raids: readonly RaidPlan[];
}) => {
    const { assign: text } = useTranslation(raidPrepText);
    const titleId = useId();
    const { preferences } = useAccessibility();
    const locale = useLocale()?.formatLocale;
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
        }, text.failure);
        if (success) setSaved(true);
    };

    return (
        <Paper component='section' aria-labelledby={titleId} variant='outlined' sx={{ p: panelPadding }}>
            <Stack component='form' onSubmit={assign} spacing={1.5}>
                <Typography component='h2' variant='h2' id={titleId}>{text.title}</Typography>
                {!templates.length && <Typography color='text.secondary'>{text.createFirst}</Typography>}
                {!characters.length && <Typography color='text.secondary'>{text.importFirst}</Typography>}
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'flex-start' }}>
                    <TextField select size='small' label={text.template} value={templates.some(template => template.id.toString() === templateId) ? templateId : ''}
                        onChange={e => setTemplateId(e.target.value)} required sx={{ minWidth: 180 }}>
                        <MenuItem value='' disabled>{text.chooseTemplate}</MenuItem>
                        {templates.map(template => <MenuItem key={template.id.toString()} value={template.id.toString()}>{template.name}</MenuItem>)}
                    </TextField>
                    <TextField select size='small' label={text.character} value={characters.some(character => character.id === characterId) ? characterId : ''}
                        onChange={e => { setCharacterId(e.target.value); setRaidId(''); }} required sx={{ minWidth: 180 }}>
                        <MenuItem value='' disabled>{text.chooseCharacter}</MenuItem>
                        {characters.map(character => <MenuItem key={character.id} value={character.id}>{character.name}</MenuItem>)}
                    </TextField>
                    <TextField size='small' label={text.role} value={role} onChange={e => setRole(e.target.value)}
                        helperText={text.roleHelp} slotProps={{ htmlInput: { maxLength: 60 } }} />
                    <TextField select size='small' label={text.raidPlan} value={selectedRaid} onChange={e => setRaidId(e.target.value)}
                        disabled={!characterId} error={raidId !== selectedRaid} helperText={raidId !== selectedRaid ? text.raidUnavailable : undefined}
                        sx={{ minWidth: 180 }}>
                        <MenuItem value=''>{text.noRaid}</MenuItem>
                        {eligibleRaids.map(raid => <MenuItem key={raid.id.toString()} value={raid.id.toString()}>
                            {fillTemplate(text.raidLine, { content: raid.contentName, when: formatDateTime(raid.plannedAt, preferences.timeFormat, locale) })}
                        </MenuItem>)}
                    </TextField>
                    <Button type='submit' variant='contained' disabled={!valid || runner.busy}>{text.submit}</Button>
                </Stack>
                {saved && <Typography role='status'>{text.saved}</Typography>}
                {runner.error && <Alert severity='error'>{runner.error}</Alert>}
            </Stack>
        </Paper>
    );
};
