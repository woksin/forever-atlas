// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useId, useState } from 'react';
import { Button, Surface, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { useAccessibility } from '../../../Design/AccessibilityContext';
import { formatDateTime } from '../../../Design/DisplayPreferences';
import { CharacterOption } from '../../../Farming/useCharacterNames';
import { RaidPlan } from '../../Raids/Plans/Plans';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { RaidPrepOverview } from '../Readiness/Readiness';
import { raidPrepText } from '../raidPrepText';
import { AssignRaidPrep } from './Assigning';
import { RaidPrepAssignmentFormViewModel } from './RaidPrepAssignmentFormViewModel';
import '../RaidPrep.css';

type RaidPrepTemplate = RaidPrepOverview['templates'][number];

interface Props {
    workspaceId: Guid; templates: readonly RaidPrepTemplate[]; characters: readonly CharacterOption[]; raids: readonly RaidPlan[];
}

export const RaidPrepAssignmentForm = withViewModel<RaidPrepAssignmentFormViewModel, Props>(RaidPrepAssignmentFormViewModel, ({ viewModel: assignment, props: { workspaceId, templates, characters, raids } }) => {
    const { assign: text } = useTranslation(raidPrepText);
    const titleId = useId();
    const { preferences } = useAccessibility();
    const locale = useLocale()?.formatLocale;
    const [command, setValues] = AssignRaidPrep.use();
    const [templateId, setTemplateId] = useState('');
    const [characterId, setCharacterId] = useState('');
    const [raidId, setRaidId] = useState('');
    const [role, setRole] = useState('');
    const eligibleRaids = raids.filter(raid => !raid.cancelled &&
        (raid.characters.length === 0 || raid.characters.some(character => character.toString() === characterId)));
    const selectedRaid = eligibleRaids.some(raid => raid.id.toString() === raidId) ? raidId : '';
    const valid = templates.some(template => template.id.toString() === templateId) && characters.some(character => character.id === characterId) &&
        raidId === selectedRaid;

    const assign = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (!valid || assignment.busy) return;
        setValues({ workspaceId, assignmentId: Guid.create(), templateId: Guid.parse(templateId), characterId: Guid.parse(characterId),
            role, raidPlanId: selectedRaid ? Guid.parse(selectedRaid) : undefined });
        await assignment.assign(command, text.failure);
    };

    return (
        <Surface as='section' aria-labelledby={titleId} className='raid-prep-card'>
            <form className='raid-prep-form' onSubmit={assign}>
                <h2 className='raid-prep-heading' id={titleId}>{text.title}</h2>
                {!templates.length && <p className='raid-prep-text raid-prep-muted'>{text.createFirst}</p>}
                {!characters.length && <p className='raid-prep-text raid-prep-muted'>{text.importFirst}</p>}
                <div className='raid-prep-row raid-prep-row--form'>
                    <div className='raid-prep-field raid-prep-field--select'>
                        <label id={`${titleId}-template-label`} htmlFor={`${titleId}-template`}>{text.template}</label>
                        <Dropdown id={`${titleId}-template`} aria-labelledby={`${titleId}-template-label`} placeholder={text.chooseTemplate}
                            value={templates.some(template => template.id.toString() === templateId) ? templateId : ''} onChange={next => setTemplateId(next ?? '')}
                            options={templates.map(template => ({ value: template.id.toString(), label: template.name }))} />
                    </div>
                    <div className='raid-prep-field raid-prep-field--select'>
                        <label id={`${titleId}-character-label`} htmlFor={`${titleId}-character`}>{text.character}</label>
                        <Dropdown id={`${titleId}-character`} aria-labelledby={`${titleId}-character-label`} placeholder={text.chooseCharacter}
                            value={characters.some(character => character.id === characterId) ? characterId : ''} onChange={next => { setCharacterId(next ?? ''); setRaidId(''); }}
                            options={characters.map(character => ({ value: character.id, label: character.name }))} />
                    </div>
                    <div className='raid-prep-field'>
                        <label htmlFor={`${titleId}-role`}>{text.role}</label>
                        <TextInput id={`${titleId}-role`} value={role} onChange={setRole} aria-describedby={`${titleId}-role-help`} maxLength={60} />
                        <span id={`${titleId}-role-help`} className='raid-prep-caption raid-prep-muted'>{text.roleHelp}</span>
                    </div>
                    <div className='raid-prep-field raid-prep-field--select'>
                        <label id={`${titleId}-raid-label`} htmlFor={`${titleId}-raid`}>{text.raidPlan}</label>
                        <Dropdown id={`${titleId}-raid`} aria-labelledby={`${titleId}-raid-label`} value={selectedRaid} onChange={next => setRaidId(next ?? '')}
                            disabled={!characterId} invalid={raidId !== selectedRaid} aria-describedby={raidId !== selectedRaid ? `${titleId}-raid-help` : undefined}
                            options={[{ value: '', label: text.noRaid }, ...eligibleRaids.map(raid => ({ value: raid.id.toString(),
                                label: fillTemplate(text.raidLine, { content: raid.contentName, when: formatDateTime(raid.plannedAt, preferences.timeFormat, locale) }) }))]} />
                        {raidId !== selectedRaid && <span id={`${titleId}-raid-help`} className='raid-prep-caption raid-prep-error'>{text.raidUnavailable}</span>}
                    </div>
                    <Button type='submit' disabled={!valid || assignment.busy}>{text.submit}</Button>
                </div>
                {assignment.saved && <p className='raid-prep-text' role='status'>{text.saved}</p>}
                {assignment.error && <Message severity='error' text={assignment.error} />}
            </form>
        </Surface>
    );
});
