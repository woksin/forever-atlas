// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import type { Guid } from '@cratis/fundamentals';
import { formatRange } from '../../../Design/evidence';
import type { BuildMarker } from '../../../Accounts/Import/BuildMarkers/BuildMarkers';
import { BuildMarkerNotes } from '../../../Accounts/Import/BuildMarkers/BuildMarkerNotes';
import { formatRelative } from '../../../Design/format';
import { SetFarmSessionReputationGoal } from '../../../Farming/Sessions/SettingReputationGoal/SettingReputationGoal';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { formatInstant, RunError, useRunner } from '../../progressionShared';
import { CommandRunViewModel } from '../../CommandRunViewModel';
import { reputationText } from '../reputationText';
import type { ReputationGoalSessionRate, ReputationSessionOption } from './SessionRates';
import '../Reputation.css';

type Props = {
    workspaceId: Guid;
    characterId: Guid;
    rate: ReputationGoalSessionRate;
    available: ReputationSessionOption[];
    reached: boolean;
    markers: readonly BuildMarker[];
};

const evidenceWindow = (sessions: ReputationGoalSessionRate['linkedSessions']) => {
    let from = Infinity;
    let through = -Infinity;
    for (const { before, after, netReputation } of sessions) {
        if (netReputation == null || !before || !after) continue;
        from = Math.min(from, new Date(before).getTime());
        through = Math.max(through, new Date(after).getTime());
    }
    return from <= through ? { from, through } : undefined;
};

/** Links farm journal entries and explains which standing observations support the range. */
export const ReputationSessionsPanel = withViewModel<CommandRunViewModel, Props>(CommandRunViewModel, ({ viewModel, props: { workspaceId, characterId, rate, available, reached, markers } }) => {
    const { sessions: text } = useTranslation(reputationText);
    const locale = useLocale()?.formatLocale;
    const number = new Intl.NumberFormat(locale, { maximumSignificantDigits: 3 });
    const pickerId = useId();
    const [sessionId, setSessionId] = useState('');
    const [command] = SetFarmSessionReputationGoal.use();
    const { run, error, busy } = useRunner(viewModel);
    const selected = available.find(session => String(session.id) === sessionId);
    const window = evidenceWindow(rate.linkedSessions);
    const age = (when?: Date | null) => when ? formatRelative(when, new Date(), locale) : text.noObservation;
    const sessionLabel = (session: ReputationSessionOption) => fillTemplate(text.sessionLabel, {
        when: formatInstant(session.startedAt, undefined, locale),
        minutes: number.format(session.activeSeconds / 60),
    });
    const save = async (session: ReputationSessionOption, link: boolean) => {
        command.workspaceId = workspaceId as never;
        command.characterId = characterId as never;
        command.sessionId = session.id as never;
        command.faction = (link ? rate.faction : null) as never;
        if (await run(command)) setSessionId('');
    };

    return (
        <div className='reputation-stack reputation-stack--tight'>
            <h4 className='reputation-subheading'>{text.title}</h4>
            <p className='reputation-body'>{rate.perHour ? fillTemplate(text.rate, {
                range: formatRange(number.format(rate.perHour.low), number.format(rate.perHour.high), locale), count: rate.sampleCount,
            }) : fillTemplate(text.belowMinimum, { count: rate.sampleCount, minimum: rate.minimumSamples })}</p>
            {!reached && <p className='reputation-body'>{rate.hoursToGoal ? fillTemplate(text.eta, {
                range: formatRange(number.format(rate.hoursToGoal.low), number.format(rate.hoursToGoal.high), locale), when: age(rate.currentObservedAt),
            }) : text.etaUnknown}</p>}
            <span className='reputation-caption reputation-muted'>{text.note}</span>
            {window && <BuildMarkerNotes markers={markers} {...window} />}
            {rate.linkedSessions.map(({ session, before, after, netReputation }) => (
                <div key={String(session.id)} className='reputation-row'>
                    <p className='reputation-body'>
                        {sessionLabel(session)}{' · '}
                        {netReputation == null ? text.notCounted : fillTemplate(text.net, { amount: number.format(netReputation) })}{' · '}
                        {fillTemplate(text.observations, { before: age(before), after: age(after) })}
                    </p>
                    <Button size='small' variant='ghost' disabled={busy} onClick={() => void save(session, false)}>{text.unlink}</Button>
                </div>
            ))}
            <RunError error={error} />
            {available.length > 0 ? (
                <div className='reputation-row'>
                    <div className='reputation-field reputation-field--wide'>
                        <label id={`${pickerId}-label`} htmlFor={pickerId}>{text.choose}</label>
                        <Dropdown id={pickerId} aria-labelledby={`${pickerId}-label`} value={selected ? sessionId : ''} onChange={next => setSessionId(next ?? '')}
                            options={available.map(session => ({ value: String(session.id), label: sessionLabel(session) }))} />
                    </div>
                    <Button size='small' variant='ghost' disabled={busy || !selected} onClick={() => selected && void save(selected, true)}>{text.link}</Button>
                </div>
            ) : <span className='reputation-caption reputation-muted'>{text.noSessions}</span>}
        </div>
    );
});
