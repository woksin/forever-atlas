// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Box, Button, Divider, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useNow } from '../../../Agenda/useNow';
import { DemoChip, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { CharacterRole } from '../../Roster/Roles/CharacterRole';
import { characterRolesText } from '../../Roster/Roles/characterRolesText';
import { roleOptions } from '../../Roster/Roles/roleOptions';
import { RosterPlanEditor } from '../Setting/RosterPlanEditor';
import { rosterPlanText } from '../rosterPlanText';
import { RosterCoverageInWorkspace, RosterCoverageStatus, type AltRosterCoverage } from './Comparison';
import { PlannedSkill, SkillReading } from './RosterSkillComparison';

const lacksCoverage = ({ plan, skills, currentRoles }: AltRosterCoverage) =>
    skills.some(skill => skill.status !== RosterCoverageStatus.known) || plan.roles.some(role => !currentRoles?.includes(role));

const RolesComparison = ({ plan, currentRoles }: AltRosterCoverage) => {
    const text = useTranslation(rosterPlanText);
    const roleText = useTranslation(characterRolesText);
    const format = useMessageFormat();
    const roleLabels = (roles: CharacterRole[]) => roleOptions.filter(role => roles.includes(role.value)).map(role => roleText[role.label]).join(', ');
    const missing = currentRoles && plan.roles.filter(role => !currentRoles.includes(role));
    return <Box>
        <Typography component='h4' variant='subtitle2'>{text.roles}</Typography>
        <Typography variant='body2'>{roleLabels(plan.roles) || text.noPlan}</Typography>
        <Typography variant='body2' color='text.secondary'>
            {format.fill(text.currentRoles, { roles: currentRoles == null ? text.unknownRoles : roleLabels(currentRoles) || text.noRoles })}
        </Typography>
        {missing && missing.length > 0 && <Typography variant='body2' color='text.secondary'>
            {format.fill(text.missingRoles, { roles: roleLabels(missing) })}
        </Typography>}
    </Box>;
};

const CharacterComparison = ({ character, workspaceId }: { character: AltRosterCoverage; workspaceId: Guid }) => {
    const text = useTranslation(rosterPlanText);
    const [editorOpen, setEditorOpen] = useState(false);
    const now = useNow();
    const { name, plan, skills, currentSkills } = character;
    const groups = [
        { title: text.professions, keys: plan.professions },
        { title: text.secondary, keys: plan.secondarySkills },
    ];
    const unplanned = currentSkills.filter(skill => !skills.some(planned => planned.key === skill.key));
    return <Stack spacing={1.5}>
        <Stack direction='row' spacing={1} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
            <Typography component='h3' variant='h6'>{name}</Typography>
            {character.isDemo && <DemoChip />}
            <Button size='small' onClick={() => setEditorOpen(true)}>{text.edit}</Button>
        </Stack>
        {lacksCoverage(character) && <Typography variant='body2' color='text.secondary'>{text.incomplete}</Typography>}
        {groups.map(group => <Box key={group.title}>
            <Typography component='h4' variant='subtitle2'>{group.title}</Typography>
            {group.keys.length === 0 ? <Typography variant='body2' color='text.secondary'>{text.noPlan}</Typography> :
                <Stack spacing={1} sx={{ mt: 1, pl: 2 }}>
                    {skills.filter(skill => group.keys.includes(skill.key)).map(skill => <PlannedSkill key={skill.key} coverage={skill} now={now} workspaceId={workspaceId} />)}
                </Stack>}
        </Box>)}
        <RolesComparison {...character} />
        <Box>
            <Typography component='h4' variant='subtitle2'>{text.otherSkills}</Typography>
            {unplanned.length === 0 ? <Typography variant='body2' color='text.secondary'>{text.noOtherSkills}</Typography> :
                unplanned.map(evidence => <Box key={evidence.key} sx={{ mt: 1, pl: 2 }}>
                    <Typography component='h5' variant='subtitle2'>{evidence.key}</Typography>
                    <SkillReading evidence={evidence} now={now} workspaceId={workspaceId} />
                </Box>)}
        </Box>
        {editorOpen && <RosterPlanEditor character={character} workspaceId={workspaceId} close={() => setEditorOpen(false)} />}
    </Stack>;
};

export const RosterPlanPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(rosterPlanText);
    const format = useMessageFormat();
    const [result] = RosterCoverageInWorkspace.use({ workspaceId });
    const [selectedId, setSelectedId] = useState('');
    const roster = result.data ?? [];
    const selected = roster.find(character => String(character.id) === selectedId) ?? roster[0];
    const gaps = roster.filter(lacksCoverage);
    return <Panel title={text.title}>
        <QueryState {...result} isEmpty={result.hasData && roster.length === 0} emptyMessage={text.empty}>
            {selected && <Stack spacing={2}>
                <Typography variant='body2' color='text.secondary'>{text.intro}</Typography>
                {gaps.length > 0 && <Typography variant='body2'>{format.fill(text.unchecked, { names: gaps.map(alt => alt.name).join(', ') })}</Typography>}
                <TextField select size='small' label={text.character} value={String(selected.id)} onChange={event => setSelectedId(event.target.value)} sx={{ alignSelf: 'flex-start', minWidth: 220 }}>
                    {roster.map(character => <MenuItem key={String(character.id)} value={String(character.id)}>{character.name}</MenuItem>)}
                </TextField>
                <Divider />
                <CharacterComparison key={String(selected.id)} character={selected} workspaceId={workspaceId} />
            </Stack>}
        </QueryState>
    </Panel>;
};
