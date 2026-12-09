// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import '../../../Design/LabeledField.css';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { agendaText } from '../../agendaText';
import { playWindowsProblem, WeeklyWindow } from '../../Week/goalSchedule';
import { inputToMinute, minuteToInput } from '../../Week/weekPlan';
import { SetPlayWindows } from './Setting';
import { PlayWindowsEditorViewModel } from './PlayWindowsEditorViewModel';
import '../../agenda.css';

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
export const PlayWindowsEditor = withViewModel<PlayWindowsEditorViewModel, { workspaceId: Guid; saved: readonly WeeklyWindow[] }>(PlayWindowsEditorViewModel, ({ viewModel: runner, props: { workspaceId, saved } }) => {
    const { week: { schedule: { windows: text } } } = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [command] = SetPlayWindows.use();
    const fieldId = useId();
    const [draft, setDraft] = useState<DraftWindow[]>();
    const rows = draft ?? toDraft(saved);
    const problem = playWindowsProblem(toWindows(rows));

    const change = (row: DraftWindow, next: Partial<DraftWindow>) => setDraft(rows.map(entry => entry === row ? { ...entry, ...next } : entry));
    const save = async () => {
        if (!draft || problem) return;
        const done = await runner.save(command, workspaceId, toWindows(draft), text.saveFailed);
        if (done) setDraft(undefined);
    };

    return (
        <section aria-labelledby='play-windows-title' className='agenda-stack agenda-stack--tight'>
            <h4 id='play-windows-title' className='agenda-heading agenda-heading--sub'>{text.title}</h4>
            <span className='agenda-caption agenda-secondary'>{text.note}</span>
            {rows.length === 0 && <p className='agenda-text agenda-text--small agenda-secondary'>{text.empty}</p>}
            {weekdays.map(weekday => (
                <div key={weekday} role='group' aria-label={weekdayName(weekday, locale)} className='agenda-inline'>
                    <span className='agenda-weekday'>{weekdayName(weekday, locale)}</span>
                    {rows.filter(row => row.weekday === weekday).map((row, index) => (
                        <div key={index} className='agenda-inline agenda-inline--tight'>
                            <div className='labeled-field'>
                                <label htmlFor={`${fieldId}-${weekday}-${index}`}>{text.start}</label>
                                <input id={`${fieldId}-${weekday}-${index}`} type='time' value={row.start} onChange={event => change(row, { start: event.target.value })}
                                    aria-invalid={inputToMinute(row.start) === undefined || undefined} />
                            </div>
                            <LabeledTextInput label={text.minutes} value={row.minutes} onChange={minutes => change(row, { minutes: minutes.trim() })}
                                inputMode='numeric' width='100px' />
                            <Button size='small' variant='ghost' disabled={runner.busy} onClick={() => setDraft(rows.filter(entry => entry !== row))}>{text.remove}</Button>
                        </div>
                    ))}
                    <Button size='small' variant='ghost' disabled={runner.busy} onClick={() => setDraft([...rows, { weekday, start: '19:00', minutes: '120' }])}>{text.add}</Button>
                </div>
            ))}
            {draft && problem && <div role='alert'><Message severity='warn' text={text.problems[problem]} live={false} /></div>}
            <div className='agenda-inline'>
                <Button variant='solid' size='small' disabled={runner.busy || !draft || !!problem} onClick={save}>{text.save}</Button>
                {draft && <Button size='small' variant='ghost' disabled={runner.busy} onClick={() => setDraft(undefined)}>{text.discard}</Button>}
                {draft && <span role='status' className='agenda-caption agenda-secondary'>{text.unsaved}</span>}
            </div>
            {runner.error && <div role='alert'><Message severity='error' text={runner.error} live={false} /></div>}
        </section>
    );
});
