// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { useNow } from '../../../Agenda/useNow';
import { DemoChip, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { CharacterRole } from '../../Roster/Roles/CharacterRole';
import { characterRolesText } from '../../Roster/Roles/characterRolesText';
import { roleOptions } from '../../Roster/Roles/roleOptions';
import { RosterPlanEditor } from '../Setting/RosterPlanEditor';
import { rosterPlanText } from '../rosterPlanText';
import { RosterCoverageInWorkspace, type AltRosterCoverage } from './Comparison';
import { RosterCoverageStatus } from './RosterCoverageStatus';
import { PlannedSkill, SkillReading } from './RosterSkillComparison';
import './rosterPlan.css';

const lacksCoverage = ({ plan, skills, currentRoles }: AltRosterCoverage) =>
    skills.some(skill => skill.status !== RosterCoverageStatus.known) || plan.roles.some(role => !currentRoles?.includes(role));

const RolesComparison = ({ plan, currentRoles }: AltRosterCoverage) => {
    const text = useTranslation(rosterPlanText);
    const roleText = useTranslation(characterRolesText);
    const format = useMessageFormat();
    const roleLabels = (roles: CharacterRole[]) => roleOptions.filter(role => roles.includes(role.value)).map(role => roleText[role.label]).join(', ');
    const missing = currentRoles && plan.roles.filter(role => !currentRoles.includes(role));
    return <div>
        <h4 className='roster-plan__subtitle'>{text.roles}</h4>
        <p className='roster-plan__text'>{roleLabels(plan.roles) || text.noPlan}</p>
        <p className='roster-plan__text roster-plan__text--secondary'>
            {format.fill(text.currentRoles, { roles: currentRoles == null ? text.unknownRoles : roleLabels(currentRoles) || text.noRoles })}
        </p>
        {missing && missing.length > 0 && <p className='roster-plan__text roster-plan__text--secondary'>
            {format.fill(text.missingRoles, { roles: roleLabels(missing) })}
        </p>}
    </div>;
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
    return <div className='roster-plan__stack'>
        <div className='roster-plan__heading'>
            <h3 className='roster-plan__title'>{name}</h3>
            {character.isDemo && <DemoChip />}
            <Button size='small' variant='ghost' onClick={() => setEditorOpen(true)} label={text.edit} />
        </div>
        {lacksCoverage(character) && <p className='roster-plan__text roster-plan__text--secondary'>{text.incomplete}</p>}
        {groups.map(group => <div key={group.title}>
            <h4 className='roster-plan__subtitle'>{group.title}</h4>
            {group.keys.length === 0 ? <p className='roster-plan__text roster-plan__text--secondary'>{text.noPlan}</p> :
                <div className='roster-plan__skills'>
                    {skills.filter(skill => group.keys.includes(skill.key)).map(skill => <PlannedSkill key={skill.key} coverage={skill} now={now} workspaceId={workspaceId} />)}
                </div>}
        </div>)}
        <RolesComparison {...character} />
        <div>
            <h4 className='roster-plan__subtitle'>{text.otherSkills}</h4>
            {unplanned.length === 0 ? <p className='roster-plan__text roster-plan__text--secondary'>{text.noOtherSkills}</p> :
                unplanned.map(evidence => <div key={evidence.key} className='roster-plan__other'>
                    <h5 className='roster-plan__subtitle'>{evidence.key}</h5>
                    <SkillReading evidence={evidence} now={now} workspaceId={workspaceId} />
                </div>)}
        </div>
        {editorOpen && <RosterPlanEditor character={character} workspaceId={workspaceId} close={() => setEditorOpen(false)} />}
    </div>;
};

export const RosterPlanPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(rosterPlanText);
    const format = useMessageFormat();
    const selectId = useId();
    const [result] = RosterCoverageInWorkspace.use({ workspaceId });
    const [selectedId, setSelectedId] = useState('');
    const roster = result.data ?? [];
    const selected = roster.find(character => String(character.id) === selectedId) ?? roster[0];
    const gaps = roster.filter(lacksCoverage);
    return <Panel title={text.title}>
        <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && roster.length === 0} emptyMessage={text.empty}>
            {selected && <div className='roster-plan__stack roster-plan__stack--wide'>
                <p className='roster-plan__text roster-plan__text--secondary'>{text.intro}</p>
                {gaps.length > 0 && <p className='roster-plan__text'>{format.fill(text.unchecked, { names: gaps.map(alt => alt.name).join(', ') })}</p>}
                <div className='roster-plan__select'>
                    <label id={`${selectId}-label`} htmlFor={selectId}>{text.character}</label>
                    <Dropdown<string | null> id={selectId} aria-labelledby={`${selectId}-label`} placeholder='' value={String(selected.id)}
                        onChange={value => { if (value != null) setSelectedId(value); }}
                        options={roster.map(character => ({ value: String(character.id), label: character.name }))} />
                </div>
                <hr className='roster-plan__divider' />
                <CharacterComparison key={String(selected.id)} character={selected} workspaceId={workspaceId} />
            </div>}
        </QueryState>
    </Panel>;
};
