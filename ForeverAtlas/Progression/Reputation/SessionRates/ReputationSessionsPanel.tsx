// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import type { Guid } from '@cratis/fundamentals';
import { formatRange } from '../../../Design/evidence';
import { formatRelative } from '../../../Design/format';
import { SetFarmSessionReputationGoal } from '../../../Farming/Sessions/SettingReputationGoal/SettingReputationGoal';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { formatInstant, RunError, useRun } from '../../progressionShared';
import { reputationText } from '../reputationText';
import type { ReputationGoalSessionRate, ReputationSessionOption } from './SessionRates';

type Props = {
    workspaceId: Guid;
    characterId: Guid;
    rate: ReputationGoalSessionRate;
    available: ReputationSessionOption[];
    reached: boolean;
};

/** Links farm journal entries and explains which standing observations support the range. */
export const ReputationSessionsPanel = ({ workspaceId, characterId, rate, available, reached }: Props) => {
    const { sessions: text } = useTranslation(reputationText);
    const locale = useLocale()?.formatLocale;
    const number = new Intl.NumberFormat(locale, { maximumSignificantDigits: 3 });
    const [sessionId, setSessionId] = useState('');
    const [command] = SetFarmSessionReputationGoal.use();
    const { run, error, busy } = useRun();
    const selected = available.find(session => String(session.id) === sessionId);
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
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
            <Typography variant='subtitle2' component='h4'>{text.title}</Typography>
            <Typography variant='body2'>{rate.perHour ? fillTemplate(text.rate, {
                range: formatRange(number.format(rate.perHour.low), number.format(rate.perHour.high), locale), count: rate.sampleCount,
            }) : fillTemplate(text.belowMinimum, { count: rate.sampleCount, minimum: rate.minimumSamples })}</Typography>
            {!reached && <Typography variant='body2'>{rate.hoursToGoal ? fillTemplate(text.eta, {
                range: formatRange(number.format(rate.hoursToGoal.low), number.format(rate.hoursToGoal.high), locale), when: age(rate.currentObservedAt),
            }) : text.etaUnknown}</Typography>}
            <Typography variant='caption' color='text.secondary'>{text.note}</Typography>
            {rate.linkedSessions.map(({ session, before, after, netReputation }) => (
                <Box key={String(session.id)} sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
                    <Typography variant='body2'>
                        {sessionLabel(session)}{' · '}
                        {netReputation == null ? text.notCounted : fillTemplate(text.net, { amount: number.format(netReputation) })}{' · '}
                        {fillTemplate(text.observations, { before: age(before), after: age(after) })}
                    </Typography>
                    <Button size='small' disabled={busy} onClick={() => void save(session, false)}>{text.unlink}</Button>
                </Box>
            ))}
            <RunError error={error} />
            {available.length > 0 ? (
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
                    <TextField select label={text.choose} size='small' value={selected ? sessionId : ''}
                        onChange={event => setSessionId(event.target.value)} sx={{ minWidth: 220 }}>
                        {available.map(session => <MenuItem key={String(session.id)} value={String(session.id)}>{sessionLabel(session)}</MenuItem>)}
                    </TextField>
                    <Button size='small' disabled={busy || !selected} onClick={() => selected && void save(selected, true)}>{text.link}</Button>
                </Box>
            ) : <Typography variant='caption' color='text.secondary'>{text.noSessions}</Typography>}
        </Box>
    );
};
