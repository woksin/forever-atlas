// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, TextField, Typography } from '@mui/material';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { agendaText } from '../../agendaText';
import { playWindowsProblem, WeeklyWindow } from '../../Week/goalSchedule';
import { inputToMinute, minuteToInput } from '../../Week/weekPlan';
import { SetPlayWindows } from './Setting';

interface DraftWindow {
    weekday: number;
    start: string;
    minutes: string;
}

// Monday first, as the week view lists days; the stored weekday keeps Sunday as 0.
const weekdays = [1, 2, 3, 4, 5, 6, 0];
const weekdayName = (weekday: number, locale: string): string =>
    new Intl.DateTimeFormat(locale, { weekday: 'long', timeZone: 'UTC' }).format(new Date(Date.UTC(2023, 0, 1 + weekday)));

const toDraft = (windows: readonly WeeklyWindow[]): DraftWindow[] =>
    windows.map(window => ({ weekday: window.weekday, start: minuteToInput(window.startMinute), minutes: String(window.minutes) }));
const toWindows = (draft: readonly DraftWindow[]): WeeklyWindow[] => draft.map(row => ({
    weekday: row.weekday,
    startMinute: inputToMinute(row.start) ?? Number.NaN,
    minutes: /^\d+$/.test(row.minutes) ? Number(row.minutes) : Number.NaN,
}));

/**
 * The player's own statement of when they can usually play, per weekday in local clock time (ADR 0262). The whole
 * week is saved at once; nothing here is observed or checked against the game.
 */
export const PlayWindowsEditor = ({ workspaceId, saved }: { workspaceId: Guid; saved: readonly WeeklyWindow[] }) => {
    const { week: { schedule: { windows: text } } } = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [command] = SetPlayWindows.use();
    const runner = useCommandRunner();
    const [draft, setDraft] = useState<DraftWindow[]>();
    const rows = draft ?? toDraft(saved);
    const problem = playWindowsProblem(toWindows(rows));

    const change = (row: DraftWindow, next: Partial<DraftWindow>) => setDraft(rows.map(entry => entry === row ? { ...entry, ...next } : entry));
    const save = async () => {
        if (!draft || problem) return;
        const done = await runner.run(() => {
            command.workspaceId = workspaceId;
            command.windows = toWindows(draft);
            return command.execute();
        }, text.saveFailed);
        if (done) setDraft(undefined);
    };

    return (
        <Box component='section' aria-labelledby='play-windows-title' sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography id='play-windows-title' variant='subtitle2' component='h4'>{text.title}</Typography>
            <Typography variant='caption' color='text.secondary'>{text.note}</Typography>
            {rows.length === 0 && <Typography variant='body2' color='text.secondary'>{text.empty}</Typography>}
            {weekdays.map(weekday => (
                <Box key={weekday} role='group' aria-label={weekdayName(weekday, locale)} sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
                    <Typography sx={{ minWidth: { sm: 110 } }}>{weekdayName(weekday, locale)}</Typography>
                    {rows.filter(row => row.weekday === weekday).map((row, index) => (
                        <Box key={index} sx={{ display: 'flex', gap: 0.5, alignItems: 'center' }}>
                            <TextField size='small' type='time' label={text.start} value={row.start} onChange={event => change(row, { start: event.target.value })}
                                error={inputToMinute(row.start) === undefined} slotProps={{ inputLabel: { shrink: true } }} />
                            <TextField size='small' label={text.minutes} value={row.minutes} onChange={event => change(row, { minutes: event.target.value.trim() })}
                                slotProps={{ htmlInput: { inputMode: 'numeric' } }} sx={{ width: 100 }} />
                            <Button size='small' color='inherit' disabled={runner.busy} onClick={() => setDraft(rows.filter(entry => entry !== row))}>{text.remove}</Button>
                        </Box>
                    ))}
                    <Button size='small' disabled={runner.busy} onClick={() => setDraft([...rows, { weekday, start: '19:00', minutes: '120' }])}>{text.add}</Button>
                </Box>
            ))}
            {draft && problem && <Alert severity='warning'>{text.problems[problem]}</Alert>}
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
                <Button variant='contained' size='small' disabled={runner.busy || !draft || !!problem} onClick={save}>{text.save}</Button>
                {draft && <Button size='small' disabled={runner.busy} onClick={() => setDraft(undefined)}>{text.discard}</Button>}
                {draft && <Typography variant='caption' color='text.secondary' role='status'>{text.unsaved}</Typography>}
            </Box>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Box>
    );
};
