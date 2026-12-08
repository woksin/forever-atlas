// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useImperativeHandle, useRef, type PropsWithChildren, type ReactElement, type Ref } from 'react';
import { asCommandFormField, CommandForm, useCommandFormContext, type CommandFormHandle, type CommandFormProps, type WrappedFieldProps } from '@cratis/arc.react/commands';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, TextInput, type ButtonProps, type TextInputProps } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { TimelineCommandFormViewModel } from './TimelineCommandFormViewModel';
import './TimelineCommandForm.css';

interface TimelineCommandActionsProps<TCommand> {
    canSubmit?: (command: TCommand) => boolean;
    prepareValues: (draft: FormData) => Partial<TCommand> | undefined;
    resetValues: Partial<TCommand>;
    resetNativeFields?: (form: HTMLFormElement) => void;
    submitLabel: string;
    failure: string;
    recordingLabel?: string;
    savedLabel?: string;
    variant: ButtonProps['variant'];
    tone?: ButtonProps['tone'];
}

type TimelineCommandFormProps<TCommand extends object> =
    Pick<CommandFormProps<TCommand>, 'command' | 'children'> &
    TimelineCommandActionsProps<TCommand> & { layout: 'row' | 'stack' };

type Submit = (form: HTMLFormElement) => Promise<void>;

const TimelineCommandFieldContainer = ({ children }: PropsWithChildren) => <div className='timeline-command-field'>{children}</div>;

// These forms present the first refusal at submit level, not inline validation feedback.
export const TimelineCommandTextField = asCommandFormField<WrappedFieldProps<string> & Pick<TextInputProps, 'type' | 'maxLength'>>(
    ({ id, value, onChange, required, type, maxLength }) => <TextInput id={id} value={value} onChange={onChange}
        required={required} type={type} maxLength={maxLength} className='timeline-command-text-input' />,
    { defaultValue: '' },
);

function TimelineCommandActions<TCommand>({
    viewModel, formRef, submitRef, canSubmit, prepareValues, resetValues, resetNativeFields,
    submitLabel, failure, recordingLabel, savedLabel, variant, tone,
}: TimelineCommandActionsProps<TCommand> & { viewModel: TimelineCommandFormViewModel; formRef: { current: CommandFormHandle | null }; submitRef: Ref<Submit> }) {
    const { commandInstance, isExecuting, setCommandValues } = useCommandFormContext<TCommand>();
    const isReady = () => canSubmit?.(commandInstance) ?? true;

    useImperativeHandle(submitRef, () => async form => {
        const handle = formRef.current;
        if (!handle || handle.isExecuting || !isReady() || !form.reportValidity()) return;
        const values = prepareValues(new FormData(form));
        if (!values) return;
        // Arc's setter updates only provided command properties, despite its full-command type.
        setCommandValues(values as TCommand);
        if (await viewModel.submit(handle, failure)) {
            setCommandValues(resetValues as TCommand);
            resetNativeFields?.(form);
        }
    });

    return <>
        <div className='timeline-command-submit'>
            <Button type='submit' variant={variant} tone={tone} className='timeline-command-button' disabled={isExecuting || !isReady()}>
                {isExecuting && recordingLabel ? recordingLabel : submitLabel}
            </Button>
        </div>
        {viewModel.error && <Message className='timeline-command-message' severity='error' text={viewModel.error} />}
        {viewModel.saved && savedLabel && <Message className='timeline-command-message' severity='success' text={savedLabel} />}
    </>;
}

const TimelineCommandFormView = withViewModel<TimelineCommandFormViewModel, TimelineCommandFormProps<object>>(TimelineCommandFormViewModel, ({
    viewModel, props: { command, children, layout, ...actions },
}) => {
    const formRef = useRef<CommandFormHandle>(null);
    const submitRef = useRef<Submit>(null);

    // CommandForm uses noValidate and does not catch submit rejections. Route both keyboard and button
    // submits through its handle so native constraints and the slice's failure feedback still apply.
    return <div onSubmitCapture={event => {
        if (!(event.target instanceof HTMLFormElement)) return;
        event.preventDefault();
        event.stopPropagation();
        void submitRef.current?.(event.target);
    }}>
        <CommandForm<object> command={command} formRef={formRef} initialValues={actions.resetValues}
            showErrors={false} autoServerValidate={false} fieldContainerComponent={TimelineCommandFieldContainer}>
            <div className={`timeline-command-form timeline-command-form--${layout}`}>
                {children}
                <TimelineCommandActions {...actions} viewModel={viewModel} formRef={formRef} submitRef={submitRef} />
            </div>
        </CommandForm>
    </div>;
});

export const TimelineCommandForm = TimelineCommandFormView as <TCommand extends object>(props: TimelineCommandFormProps<TCommand>) => ReactElement;
