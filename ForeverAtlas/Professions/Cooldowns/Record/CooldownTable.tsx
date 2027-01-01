// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { professionsText } from '../../professionsText';
import { RecordProfessionCooldown } from './Record';
import { CooldownTableViewModel } from './CooldownTableViewModel';
import { MatrixCooldown } from '../../Matrix/Overview/Overview';
import { formatRelative } from '../../../Design/format';
import { ProfessionsTable } from '../../ProfessionsTable';
import '../../professionsLayout.css';

const StatusChip = ({ status }: { status: string }) => {
    const { cooldowns: text } = useTranslation(professionsText);
    switch (status) {
        case 'ready': return <Tag severity='success' value={text.ready} />;
        case 'waiting': return <Tag severity='warn' value={text.waiting} />;
        default: return <Tag severity='secondary' value={text.unknown} />;
    }
};

const rowKey = (cooldown: MatrixCooldown) => `${cooldown.characterId}:${cooldown.cooldownGroup}`;

/** Cooldown groups of known recipes. Readiness uses the latest addon observation or manual record. */
export const CooldownTable = withViewModel<CooldownTableViewModel, { cooldowns: MatrixCooldown[] }>(CooldownTableViewModel, ({ viewModel: table, props: { cooldowns } }) => {
    const { aria, cooldowns: text } = useTranslation(professionsText);
    const format = useMessageFormat();
    const [command] = RecordProfessionCooldown.use();
    const readyAtId = useId();
    const { busy, errors } = table.feedback;

    const labels = (cooldown: MatrixCooldown) => ({ group: cooldown.cooldownGroup.startsWith('recipe:') ? cooldown.recipes.join(', ') : cooldown.cooldownGroup, character: cooldown.characterName });

    if (cooldowns.length === 0) {
        return <p className='professions-text professions-text--secondary'>{text.empty}</p>;
    }

    return (
        <div className='professions-stack'>
            <ProfessionsTable label={text.label} brief>
                <thead>
                    <tr>
                        {[text.headings.character, text.headings.group, text.headings.sharedBy, text.headings.length, text.headings.readiness, text.headings.readyAt, text.headings.recorded, ''].map((heading, index) => <th key={index} scope='col'>{heading}</th>)}
                    </tr>
                </thead>
                <tbody>
                    {cooldowns.map(cooldown => (
                        <tr key={rowKey(cooldown)}>
                            <th scope='row'>{cooldown.characterName}</th>
                            <td>{cooldown.cooldownGroup.startsWith('recipe:') ? text.perRecipe : cooldown.cooldownGroup}</td>
                            <td>{cooldown.recipes.join(', ')}</td>
                            <td>{cooldown.cooldownHours !== undefined && cooldown.cooldownHours !== null ? format.fill(text.fixtureHours, { hours: cooldown.cooldownHours }) : text.unknown}</td>
                            <td><StatusChip status={cooldown.status} /></td>
                            <td>{cooldown.readyAt ? format.dateTime(cooldown.readyAt) : text.neverRecorded}</td>
                            <td>{cooldown.recordedAt ? format.fill(text.recordedBy, { when: formatRelative(cooldown.recordedAt, undefined, format.locale), source: cooldown.source === 'addon' ? text.addon : text.manual }) : '—'}</td>
                            <td>
                                {table.editing === rowKey(cooldown) ? (
                                    <div className='professions-row'>
                                        <div className='professions-field'>
                                            <label htmlFor={readyAtId}>{text.readyAtField}</label>
                                            <input id={readyAtId} type='datetime-local' value={table.readyAt} onChange={event => { table.readyAt = event.target.value; }} />
                                        </div>
                                        <Button size='small' aria-label={format.fill(aria.saveCooldown, labels(cooldown))} onClick={() => table.save(command, cooldown, text.failed)} disabled={busy || !table.isValid}>{text.save}</Button>
                                        <Button size='small' variant='ghost' aria-label={format.fill(aria.cancelCooldown, labels(cooldown))} onClick={() => table.cancel()} disabled={busy}>{text.cancel}</Button>
                                    </div>
                                ) : (
                                    <Button size='small' variant='ghost' aria-label={format.fill(aria.recordCooldown, labels(cooldown))} onClick={() => table.edit(rowKey(cooldown))}>{text.record}</Button>
                                )}
                            </td>
                        </tr>
                    ))}
                </tbody>
            </ProfessionsTable>
            <span className='professions-text professions-text--caption professions-text--secondary'>{text.hint}</span>
            {errors.map(error => <Message key={error} severity='error' text={error} />)}
        </div>
    );
});
