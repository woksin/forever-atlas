// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useRef, type FormEvent } from 'react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { useTranslation } from '@cratis/arc.react';
import { asCommandFormField, CommandForm, type CommandFormHandle, type WrappedFieldProps } from '@cratis/arc.react/commands';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { notificationsText } from '../../notificationsText';
import { SetGoalDeadlineLead } from './GoalDeadline';
import { GoalDeadlineLeadViewModel, parseLeadDays } from './GoalDeadlineLeadViewModel';
import { useGoalDeadlineLead } from './useGoalDeadlineLead';
import '../../../Agenda/agenda.css';

interface LeadDaysInputProps extends WrappedFieldProps<number | undefined> {
    draft: string;
    hint: string;
    disabled: boolean;
    onDraftChange: (draft: string) => void;
}

const LeadDaysField = asCommandFormField<LeadDaysInputProps>(function LeadDaysInput({
    id, draft, hint, disabled, required, onChange, onBlur, onDraftChange,
}) {
    const hintId = useId();
    return <>
        <div>
            <input id={id} type='number' min={1} max={365} step={1} value={draft}
                required={required} disabled={disabled} aria-describedby={hintId} onBlur={onBlur}
                onChange={event => {
                    const next = event.currentTarget.value;
                    onDraftChange(next);
                    onChange(parseLeadDays(next));
                }} />
        </div>
        <small id={hintId}>{hint}</small>
    </>;
}, { defaultValue: undefined });

const DeadlineLeadForm = withViewModel<GoalDeadlineLeadViewModel, { workspaceId: Guid; leadDays: number }>(
    GoalDeadlineLeadViewModel, ({ viewModel, props: { workspaceId, leadDays } }) => {
    const { goalDeadlines: text } = useTranslation(notificationsText);
    const formRef = useRef<CommandFormHandle>(null);
    const { edit, status, saving } = viewModel;
    const draft = viewModel.draft(leadDays);
    const canSave = viewModel.canSave(leadDays);

    const save = (event: FormEvent<HTMLDivElement>) => {
        if (!(event.target instanceof HTMLFormElement)) return;
        // Arc's native submit uses noValidate and does not catch a rejected execution.
        event.preventDefault();
        event.stopPropagation();
        if (!event.target.reportValidity()) return;
        void viewModel.save(formRef.current, leadDays);
    };

    return (
        <div onSubmitCapture={save}>
            <CommandForm<SetGoalDeadlineLead> command={SetGoalDeadlineLead} formRef={formRef} showErrors={false}
                currentValues={edit === undefined ? { workspaceId, leadDays } : { workspaceId }}>
                <h3 className='agenda-heading agenda-heading--sub'>{text.title}</h3>
                <LeadDaysField<SetGoalDeadlineLead> value={command => command.leadDays} title={text.leadDays} required
                    draft={draft} hint={text.hint} disabled={saving}
                    onDraftChange={next => viewModel.change(next)} />
                <div><Button type='submit' variant='outline' disabled={!canSave}>{text.save}</Button></div>
                {status === 'saved' && <div role='alert'><Message severity='success' text={text.saved} live={false} /></div>}
                {status === 'failed' && <Message severity='error' text={text.failed} />}
            </CommandForm>
        </div>
    );
});

export const GoalDeadlineSettings = ({ workspaceId }: { workspaceId: Guid }) => {
    const { query, leadDays } = useGoalDeadlineLead(workspaceId);
    return (
        <QueryState {...query} hasData={query.hasData}>
            {leadDays !== undefined && <DeadlineLeadForm workspaceId={workspaceId} leadDays={leadDays} />}
        </QueryState>
    );
};
