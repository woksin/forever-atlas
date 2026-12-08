// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useImperativeHandle, useRef, type FormEvent, type ReactElement, type Ref, type RefObject } from 'react';
import { CommandForm, useCommandFormContext, type CommandFormHandle, type CommandFormProps, type FieldContainerProps } from '@cratis/arc.react/commands';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, type ButtonProps } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { FactCommandFormViewModel } from './FactCommandFormViewModel';
import './FactCommandForm.css';

interface FactCommandFormProps<TCommand extends object> extends Pick<CommandFormProps<TCommand>, 'command' | 'initialValues' | 'children'> {
    layout: 'proposal' | 'review';
    hidden?: boolean;
    canSubmit: (command: TCommand) => boolean;
    prepare?: () => Partial<TCommand>;
    resetOnSuccess?: Partial<TCommand>;
    onAccepted?: () => void;
    caption: string;
    busyCaption?: string;
    failure: string;
    saved?: string;
    tone?: ButtonProps['tone'];
    variant?: ButtonProps['variant'];
}

type SubmitFact = (form: HTMLFormElement) => Promise<void>;

const FactFieldContainer = ({ children }: FieldContainerProps) => <div className='fact-command-field'>{children}</div>;

function FactSubmit<TCommand extends object>({
    viewModel, formRef, submitRef, canSubmit, resetOnSuccess, onAccepted, caption, busyCaption, failure, saved, tone, variant,
}: Omit<FactCommandFormProps<TCommand>, 'command' | 'initialValues' | 'children' | 'layout' | 'hidden' | 'prepare'> & {
    viewModel: FactCommandFormViewModel;
    formRef: RefObject<CommandFormHandle | null>;
    submitRef: Ref<SubmitFact>;
}) {
    const { commandInstance, isExecuting, setCommandValues } = useCommandFormContext<TCommand>();

    useImperativeHandle(submitRef, () => async (form: HTMLFormElement) => {
        const handle = formRef.current;
        if (!handle || handle.isExecuting || !canSubmit(commandInstance) || !form.reportValidity()) return;
        if (!await viewModel.submit(handle, failure)) return;

        // Arc's setter accepts a full command in its type but only updates supplied own properties.
        if (resetOnSuccess) setCommandValues(resetOnSuccess as TCommand);
        onAccepted?.();
    });

    return <>
        <div className='fact-command-submit'>
            <Button type='submit' className='fact-command-button' variant={variant} tone={tone} disabled={isExecuting || !canSubmit(commandInstance)}>
                {isExecuting && busyCaption ? busyCaption : caption}
            </Button>
        </div>
        {viewModel.error && <Message severity='error' text={viewModel.error} className='fact-command-feedback' />}
        {viewModel.accepted && saved && <Message severity='success' text={saved} className='fact-command-feedback' />}
    </>;
}

const FactCommandFormView = withViewModel<FactCommandFormViewModel, FactCommandFormProps<object>>(FactCommandFormViewModel, ({
    viewModel, props: { command, initialValues, children, layout, hidden, prepare, ...submitProps },
}) => {
    const formRef = useRef<CommandFormHandle>(null);
    const submitRef = useRef<SubmitFact>(null);

    const submit = (event: FormEvent<HTMLDivElement>) => {
        if (!(event.target instanceof HTMLFormElement)) return;
        // The native CommandForm path skips HTML constraints and does not catch a rejected execution.
        // Retain both the browser's required-field feedback and the slice's refusal/failure message.
        event.preventDefault();
        event.stopPropagation();
        void submitRef.current?.(event.target);
    };

    return <div hidden={hidden} onSubmitCapture={submit}>
        <CommandForm<object> command={command} initialValues={initialValues} formRef={formRef}
            onBeforeExecute={prepare && (instance => Object.assign(instance, prepare()))}
            showErrors={false} autoServerValidate={false} fieldContainerComponent={FactFieldContainer}>
            <div className={`fact-command-form fact-command-form--${layout}`}>
                {children}
                <FactSubmit<object> {...submitProps} viewModel={viewModel} formRef={formRef} submitRef={submitRef} />
            </div>
        </CommandForm>
    </div>;
});

export const FactCommandForm = FactCommandFormView as <TCommand extends object>(props: FactCommandFormProps<TCommand>) => ReactElement;
