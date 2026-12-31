// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useState } from 'react';
import type { FormEvent } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button, NumberInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useCollectionKindLabels } from '../../../Collections/Goals/collectionKindLabels';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { goalsText } from '../../goalsText';

import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { QueryState } from '../../../Design/QueryState';
import { FoldedSection } from '../../../Design/FoldedSection';
import { isUnsavedDraft } from '../../../Design/fold';
import '../../Goals.css';
import { MultiDayPlanInWorkspace, type MultiDayPlanInWorkspaceParameters, type PlannedDay } from './MultiDayPlanning';

const dayNumbers = [1, 2, 3, 4, 5, 6, 7];
const utcLabel = (value: Date) => value.toISOString().slice(0, 16).replace('T', ' ');

const ScheduledDay = ({ day }: { day: PlannedDay }) => {
    const { plan, schedule: text } = useTranslation(goalsText);
    const format = useMessageFormat();
    const collectionKindLabels = useCollectionKindLabels();
    return <li>
    <h3 className='goals-subtitle1'>{format.fill(text.dayHeading, { date: day.date, used: day.blocks.reduce((total, block) => total + block.minutes, 0), budget: day.budgetMinutes })}</h3>
    <p className='goals-body2'>{format.fill(text.window, { start: utcLabel(day.startsAtUtc), end: utcLabel(day.endsAtUtc) })}</p>
    {day.blocks.length ? <ul>{day.blocks.map(block => <li key={`${block.claims[0].kind}:${block.claims[0].collectibleId}`}>
        {format.fill(plan.block, {
            kind: block.sharedRun == null ? plan.solo : format.fill(plan.shared, { run: block.sharedRun }),
            minutes: block.minutes,
            claims: block.claims.map(claim => format.fill(plan.claim, { kind: collectionKindLabels[claim.kind], id: claim.collectibleId })).join(', '),
        })}
    </li>)}</ul> : <p className='goals-body2'>{text.noBlocks}</p>}
</li>;
};

const ScheduleResult = ({ request, onProblem }: { request: MultiDayPlanInWorkspaceParameters; onProblem: (problem: boolean) => void }) => {
    const { schedule: text } = useTranslation(goalsText);
    const format = useMessageFormat();
    const [result] = MultiDayPlanInWorkspace.use(request);
    const plan = result.isReady && result.hasData ? result.data : undefined;
    const problem = !!plan?.inputError || !result.isAuthorized || (!result.isSuccess && !result.isPerforming);
    // Reported upwards so the closed section can show it.
    useEffect(() => {
        onProblem(problem);
        return () => onProblem(false);
    }, [problem, onProblem]);
    return <QueryState {...result} hasData={result.hasData} isEmpty={!plan?.days?.length && !plan?.inputError} emptyMessage={text.empty}>
        {plan?.inputError ? <div role='alert'><Message severity='warn' text={plan.inputError} live={false} /></div> : plan?.days && <>
            <p className='goals-body2' role='status'>{format.fill(text.summary, { zone: request.timeZoneId ?? '', count: plan.unscheduledClaims })}</p>
            <ol>{plan.days.map(day => <ScheduledDay key={day.date} day={day} />)}</ol>
        </>}
    </QueryState>;
};

/** A day's minutes: a whole number from 0 to 480, the range the native field refused outside of. */
const isDayBudget = (value: number | null) => value !== null && Number.isInteger(value) && value >= 0 && value <= 480;

const DayBudget = ({ label, value, onChange }: { label: string; value: number | null; onChange: (value: number | null) => void }) => {
    const id = useId();
    return <div className='goals-schedule-field goals-schedule-field--day'>
        <label htmlFor={id}>{label}<span aria-hidden='true'> *</span></label>
        <NumberInput id={id} required value={value} onChange={onChange} maximumFractionDigits={20} useGrouping={false} invalid={value !== null && !isDayBudget(value)} />
    </div>;
};

const initialDraft = { startDate: '', timeZoneId: 'UTC', budgets: dayNumbers.map((): number | null => 0) };

export const MultiDaySchedule = ({ workspaceId }: { workspaceId: Guid }) => {
    const { schedule: text } = useTranslation(goalsText);
    const format = useMessageFormat();
    const startDateId = useId();
    const [request, setRequest] = useState<MultiDayPlanInWorkspaceParameters>();
    const [startDate, setStartDate] = useState(initialDraft.startDate);
    const [timeZoneId, setTimeZoneId] = useState(initialDraft.timeZoneId);
    const [budgets, setBudgets] = useState(initialDraft.budgets);
    const [choice, onChoose] = useState<boolean>();
    const [problem, setProblem] = useState(false);
    const sign = problem ? 'problem' : !request && isUnsavedDraft({ startDate, timeZoneId, budgets }, [initialDraft]) ? 'unsaved' : undefined;
    const ready = budgets.every(isDayBudget);
    const submit = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (!ready) return;
        const fields = new FormData(event.currentTarget);
        setRequest({
            workspaceId,
            startDate,
            timeZoneId: String(fields.get('timeZoneId')).trim(),
            dailyBudgets: budgets as number[],
        });
    };

    return <section aria-labelledby='multi-day-plan'>
        <FoldedSection title={text.title} titleId='multi-day-plan' level='h2' choice={choice} onChoose={onChoose} sign={sign}>
            <p className='goals-body2'>{text.intro}</p>
            <p className='goals-body2'>{text.rules}</p>
            <form className='goals-schedule-form' onSubmit={submit} onChange={() => setRequest(undefined)}>
                <div className='goals-schedule-field'>
                    <label htmlFor={startDateId}>{text.startDate}<span aria-hidden='true'> *</span></label>
                    <input id={startDateId} type='date' required value={startDate} onChange={event => { setStartDate(event.target.value); setRequest(undefined); }} />
                </div>
                <LabeledTextInput name='timeZoneId' label={text.timeZone} required value={timeZoneId} onChange={setTimeZoneId} help={text.timeZoneHelp} />
                <div className='goals-schedule-days'>
                    {dayNumbers.map((day, index) => <DayBudget key={day} label={format.fill(text.dayMinutes, { day })} value={budgets[index]}
                        onChange={next => { setBudgets(current => current.map((budget, at) => at === index ? next : budget)); setRequest(undefined); }} />)}
                </div>
                <Button type='submit' variant='outline' disabled={!ready}>{text.planWeek}</Button>
            </form>
            {request && <ScheduleResult request={request} onProblem={setProblem} />}
        </FoldedSection>
    </section>;
};
