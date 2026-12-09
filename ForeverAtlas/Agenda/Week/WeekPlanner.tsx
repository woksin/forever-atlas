// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import '../../Design/LabeledField.css';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { PlaceWeekBlock } from '../WeekPlan/Placing/Placing';
import { MoveWeekBlock } from '../WeekPlan/Moving/Moving';
import { RemoveWeekBlock } from '../WeekPlan/Removing/Removing';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { fillTemplate } from '../../Localization/fillTemplate';
import { agendaText } from '../agendaText';
import {
    blockKinds, clockTime, inputToMinute, isDay, maximumBlockMinutes, maximumBlockTitle, minimumBlockMinutes, minuteToInput,
    overlapsQuietHours, PlannedBlock, QuietHours, suggestPlacement,
} from './weekPlan';
import type { Candidate } from './useSavedCandidates';
import { PlannedBlockRowViewModel } from './PlannedBlockRowViewModel';
import { WeekPlannerViewModel } from './WeekPlannerViewModel';
import '../agenda.css';

type PlanText = ReturnType<typeof agendaText.forLocale>['week']['plan'];
type BlockKind = typeof blockKinds[number];

const sourceText = (source: string, text: PlanText): string =>
    source === 'today-plan' ? text.sources.todayPlan : source === 'workshop-plan' ? text.sources.workshopPlan
        : source.startsWith('agenda-') ? text.sources.agenda : source === 'goal-schedule' ? text.sources.goalSchedule : text.sources.manual;
const kindText = (kind: string, text: PlanText): string => text.kinds[(blockKinds as readonly string[]).includes(kind) ? kind as BlockKind : 'other'];
const minutesOf = (value: string): number | undefined => {
    const minutes = Number(value);
    return /^\d+$/.test(value) && minutes >= minimumBlockMinutes && minutes <= maximumBlockMinutes ? minutes : undefined;
};
const shortDay = (date: string, locale: string): string =>
    new Intl.DateTimeFormat(locale, { weekday: 'short', month: 'short', day: 'numeric', timeZone: 'UTC' }).format(new Date(`${date}T00:00:00Z`));

/** A planned block as one plain-text line, worded like the row on screen. */
export const plannedBlockLine = (block: PlannedBlock, ownerTitle: string, text: PlanText, locale: string): string =>
    `${block.title} · ${ownerTitle} · ${fillTemplate(text.row, {
        kind: kindText(block.kind, text),
        start: clockTime(block.startMinute, locale),
        end: clockTime(block.startMinute + block.minutes, locale),
        minutes: block.minutes,
        source: sourceText(block.source, text),
    })} · ${text.status}`;

/** One planned block on its day, with the player's own move and remove actions. It never reads as done or confirmed. */
export const PlannedBlockRow = withViewModel<PlannedBlockRowViewModel, { block: PlannedBlock; quiet?: QuietHours; ownerTitle: string }>(PlannedBlockRowViewModel, ({ viewModel: runner, props: { block, quiet, ownerTitle } }) => {
    const { week: { plan: text } } = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [move] = MoveWeekBlock.use();
    const [remove] = RemoveWeekBlock.use();
    const fieldId = useId();
    const [editing, setEditing] = useState(false);
    const [day, setDay] = useState(block.day);
    const [start, setStart] = useState(minuteToInput(block.startMinute));
    const [length, setLength] = useState(String(block.minutes));
    const startMinute = inputToMinute(start);
    const minutes = minutesOf(length);
    const valid = isDay(day) && startMinute !== undefined && minutes !== undefined;

    const edit = () => {
        setDay(block.day);
        setStart(minuteToInput(block.startMinute));
        setLength(String(block.minutes));
        setEditing(true);
    };
    const save = async () => {
        if (!valid) return;
        const done = await runner.move(move, block.id, day, startMinute!, minutes!, text.saveFailed);
        if (done) setEditing(false);
    };
    const drop = () => runner.remove(remove, block.id, text.saveFailed);

    return (
        <div className='agenda-inline agenda-block-row'>
            <Tag severity='info' value={text.status} />
            <div className='agenda-row-body'>
                <p className='agenda-text'>{block.title}</p>
                <div className='agenda-caption agenda-secondary'>
                    {ownerTitle} · {fillTemplate(text.row, {
                        kind: kindText(block.kind, text),
                        start: clockTime(block.startMinute, locale),
                        end: clockTime(block.startMinute + block.minutes, locale),
                        minutes: block.minutes,
                        source: sourceText(block.source, text),
                    })}
                </div>
            </div>
            {overlapsQuietHours(quiet, block.day, block.startMinute, block.minutes) &&
                <Tag severity='warn' value={text.quietOverlap} />}
            {!editing && <Button size='small' variant='ghost' disabled={runner.busy} onClick={edit}>{text.move}</Button>}
            {!editing && <Button size='small' variant='ghost' disabled={runner.busy} onClick={drop}>{text.remove}</Button>}
            {editing && (
                <div className='agenda-fields agenda-fields--full'>
                    <div className='labeled-field'>
                        <label htmlFor={`${fieldId}-day`}>{text.form.day}</label>
                        <input id={`${fieldId}-day`} type='date' value={day} onChange={event => setDay(event.target.value)} aria-invalid={!isDay(day) || undefined} />
                    </div>
                    <div className='labeled-field'>
                        <label htmlFor={`${fieldId}-start`}>{text.form.start}</label>
                        <input id={`${fieldId}-start`} type='time' value={start} onChange={event => setStart(event.target.value)} aria-invalid={startMinute === undefined || undefined} />
                    </div>
                    <LabeledTextInput label={text.form.minutes} value={length} onChange={next => setLength(next.trim())} inputMode='numeric'
                        error={minutes === undefined ? text.form.minutesInvalid : undefined} width='110px' />
                    <Button size='small' disabled={runner.busy || !valid} onClick={save}>{text.save}</Button>
                    <Button size='small' variant='ghost' disabled={runner.busy} onClick={() => setEditing(false)}>{text.cancel}</Button>
                </div>
            )}
            {runner.error && <div role='alert' className='agenda-full'><Message severity='error' text={runner.error} live={false} /></div>}
        </div>
    );
});

export interface WeekBlockDraft {
    kind: BlockKind;
    title: string;
    characterId: string;
    day: string;
    start: string;
    minutes: string;
    source: string;
    sourceId?: string;
    reason?: string;
}

interface WeekPlannerProps {
    initialDraft?: WeekBlockDraft;
    saved: Candidate[];
    sourcesFailed: boolean;
    workspaceId: Guid;
    /** The seven shown dates. */
    dates: string[];
    /** Today's date in the zone the week is shown in. */
    today: string;
    /** Every planned block of the workspace, not only the filtered ones, so suggestions see the whole plan. */
    blocks: PlannedBlock[];
    quiet?: QuietHours;
    characters: CharacterNames;
}

/**
 * Lets the player put blocks on the shown days (ADR 0158). Saved Today and Workshop plans are offered as things to
 * place, each with the reason it is offered and a suggested slot; nothing is placed until the player does it.
 */
export const WeekPlanner = withViewModel<WeekPlannerViewModel, WeekPlannerProps>(WeekPlannerViewModel, ({ viewModel: runner, props: { workspaceId, dates, today, blocks, quiet, characters, saved, sourcesFailed, initialDraft } }) => {
    const { week: { plan: text } } = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [place] = PlaceWeekBlock.use();
    const plannerId = useId();
    const emptyDraft = (): WeekBlockDraft => ({ kind: 'farm', title: '', characterId: '', day: dates.includes(today) ? today : dates[0], start: '19:00', minutes: '60', source: 'manual' });
    const [draft, setDraft] = useState<WeekBlockDraft>(() => initialDraft ?? emptyDraft());
    const set = (change: Partial<WeekBlockDraft>) => setDraft(current => ({ ...current, ...change }));

    const fill = (candidate: Candidate) => {
        const minutes = Math.min(maximumBlockMinutes, candidate.minutes);
        const suggestion = suggestPlacement(dates, today, blocks, minutes, quiet);
        setDraft({
            kind: candidate.kind,
            title: candidate.title,
            characterId: candidate.characterId && characters.options.some(option => option.id === candidate.characterId) ? candidate.characterId : '',
            day: suggestion.day,
            start: minuteToInput(suggestion.startMinute),
            minutes: String(minutes),
            source: candidate.source,
            sourceId: candidate.sourceId,
            reason: `${candidate.reason} ${fillTemplate(suggestion.noFreeStart ? text.suggestionNoFree : text.suggestion,
                { day: shortDay(suggestion.day, locale), time: clockTime(suggestion.startMinute, locale) })}`,
        });
    };

    const startMinute = inputToMinute(draft.start);
    const minutes = minutesOf(draft.minutes);
    const valid = !!draft.title.trim() && dates.includes(draft.day) && startMinute !== undefined && minutes !== undefined;
    const add = async () => {
        if (!valid) return;
        const done = await runner.place(place, workspaceId, draft, startMinute!, minutes!, text.saveFailed);
        if (done) setDraft(emptyDraft());
    };

    const candidates = saved.filter(candidate => !blocks.some(block => block.source === candidate.source && block.sourceId === candidate.sourceId));
    return (
        <section id='week-block-editor' aria-labelledby='week-plan-title' className='agenda-stack agenda-stack--tight agenda-editor'>
            <h3 id='week-plan-title' className='agenda-heading agenda-heading--sub'>{text.title}</h3>
            <p className='agenda-text agenda-text--small agenda-secondary'>{text.note}</p>
            <span className='agenda-caption agenda-secondary'>
                {quiet?.quietEnabled
                    ? fillTemplate(text.quietSet, { start: clockTime(quiet.startMinute, locale), end: clockTime(quiet.endMinute, locale) })
                    : text.quietNotSet}
            </span>
            <h4 className='agenda-heading agenda-heading--minor'>{text.candidatesTitle}</h4>
            <span className='agenda-caption agenda-secondary'>{text.candidatesNote}</span>
            {sourcesFailed && <div role='alert'><Message severity='warn' text={text.candidatesFailed} live={false} /></div>}
            {!sourcesFailed && candidates.length === 0 && <p className='agenda-text agenda-text--small agenda-secondary'>{text.noCandidates}</p>}
            {candidates.map(candidate => (
                <div key={candidate.key} className='agenda-inline'>
                    <div className='agenda-row-body'>
                        <p className='agenda-text'>{candidate.title}</p>
                        <div className='agenda-caption agenda-secondary'>
                            {characters.nameOf(candidate.characterId)} · {candidate.reason}
                        </div>
                    </div>
                    <Button size='small' variant='outline' onClick={() => fill(candidate)}>{text.use}</Button>
                </div>
            ))}
            {draft.reason && <div role='alert'><Message severity='info' text={draft.reason} live={false} /></div>}
            <div className='agenda-fields'>
                <LabeledDropdown<BlockKind> label={text.form.kind} value={draft.kind} onChange={kind => set({ kind })} width='150px'
                    options={blockKinds.map(kind => ({ value: kind, label: text.kinds[kind] }))} />
                <LabeledTextInput className='agenda-grow' label={text.form.title} value={draft.title} onChange={title => set({ title })} maxLength={maximumBlockTitle} />
                <LabeledDropdown label={text.form.character} value={draft.characterId} onChange={characterId => set({ characterId })} width='170px'
                    options={[{ value: '', label: text.form.account }, ...characters.options.map(option => ({ value: option.id, label: option.name }))]} />
                <LabeledDropdown label={text.form.day} value={dates.includes(draft.day) ? draft.day : ''} onChange={day => set({ day })} width='150px'
                    options={dates.map(date => ({ value: date, label: shortDay(date, locale) }))} />
                <div className='labeled-field'>
                    <label htmlFor={`${plannerId}-start`}>{text.form.start}</label>
                    <input id={`${plannerId}-start`} type='time' value={draft.start} onChange={event => set({ start: event.target.value })} aria-invalid={startMinute === undefined || undefined} />
                </div>
                <LabeledTextInput label={text.form.minutes} value={draft.minutes} onChange={next => set({ minutes: next.trim() })} inputMode='numeric'
                    error={minutes === undefined ? text.form.minutesInvalid : undefined} width='110px' />
                <Button disabled={runner.busy || !valid} onClick={add}>{text.form.place}</Button>
                <Button variant='ghost' disabled={runner.busy} onClick={() => setDraft(emptyDraft())}>{text.form.clear}</Button>
            </div>
            {valid && startMinute !== undefined && minutes !== undefined && overlapsQuietHours(quiet, draft.day, startMinute, minutes) && <div role='alert'><Message severity='warn' text={text.quietOverlap} live={false} /></div>}
            {runner.error && <div role='alert'><Message severity='error' text={runner.error} live={false} /></div>}
        </section>
    );
});
