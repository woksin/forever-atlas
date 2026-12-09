// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { Button, Surface, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { SetTrackedWeaponType, WeaponSkillsForCharacter } from './Tracking';
import { TrackingFormViewModel } from './TrackingFormViewModel';
import { weaponSkillsText } from './weaponSkillsText';
import './weaponSkills.css';

type Character = { workspaceId: Guid; characterId: Guid };

const TrackingForm = withViewModel<TrackingFormViewModel, Character & { tracked: string }>(TrackingFormViewModel, ({ viewModel: form, props: { workspaceId, characterId, tracked } }) => {
    const text = useTranslation(weaponSkillsText);
    const ids = useId();
    const trackCommand = SetTrackedWeaponType.use();
    const { busy, errors } = form;
    const name = form.draft ?? tracked;
    const save = () => form.save(workspaceId, characterId, tracked, trackCommand, text.failed);

    return <form className='weapon-skills__form' onSubmit={event => { event.preventDefault(); void save(); }}>
        <div className='weapon-skills__field'>
            <label htmlFor={`${ids}-track`}>{text.track}</label>
            <TextInput id={`${ids}-track`} value={name} disabled={busy} maxLength={96} aria-describedby={`${ids}-track-hint`} onChange={value => form.edit(value)} />
            <p id={`${ids}-track-hint`} className='weapon-skills__caption'>{text.trackHelp}</p>
        </div>
        <Button className='weapon-skills__save' type='submit' variant='outline' disabled={busy || name.trim() === tracked} label={text.save} />
        {errors.map(error => <div key={error} role='alert'><Message severity='error' text={error} live={false} /></div>)}
    </form>;
});

export const WeaponSkillsPanel = ({ workspaceId, characterId, isDemo, canEdit }: Character & { isDemo: boolean; canEdit: boolean }) => {
    const text = useTranslation(weaponSkillsText);
    const format = useMessageFormat();
    const [result] = WeaponSkillsForCharacter.use({ workspaceId, characterId });
    const row = result.data[0];
    const skills = row?.skills;
    const name = row?.trackedWeaponType;
    const visit = row?.untrainedAt;

    return <Surface as='section' className='weapon-skills'>
        <div className='weapon-skills__stack'>
            <h2 className='weapon-skills__title'>{text.title}</h2>
            <p className='weapon-skills__text weapon-skills__text--secondary'>{text.method}</p>
            {isDemo && skills && <span className='weapon-skills__caption weapon-skills__caption--plain'>{text.synthetic}</span>}
            <QueryState {...result} hasData={result.hasData} isEmpty={!row}>
                {skills ? <>
                    <span className='weapon-skills__caption'>{format.fill(text.age, { age: formatRelative(skills.observedAt, undefined, format.locale) })}</span>
                    <ul className='weapon-skills__lines'>
                        {skills.lines.map(line => <li key={JSON.stringify([line.header, line.name])} className='weapon-skills__text'>
                            {format.fill(text.line, {
                                name: line.name, header: line.header,
                                rank: line.maxRank == null ? format.number(line.rank) : `${format.number(line.rank)} / ${format.number(line.maxRank)}`,
                            })}
                        </li>)}
                    </ul>
                </> : <p className='weapon-skills__text'>{text.noSkills}</p>}
                {name && (visit ? <div role='alert'><Message severity='info' live={false} text={format.fill(text.untrained, {
                    name, trainer: visit.trainer, age: formatRelative(visit.at, undefined, format.locale),
                })} /></div> : <p className='weapon-skills__text'>{format.fill(text.unknown, { name })}</p>)}
                {canEdit && <TrackingForm workspaceId={workspaceId} characterId={characterId} tracked={name ?? ''} />}
            </QueryState>
        </div>
    </Surface>;
};
