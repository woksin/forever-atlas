// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useImperativeHandle, useLayoutEffect, useRef, type FormEvent, type Ref } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { CommandForm, useCommandFormContext } from '@cratis/arc.react/commands';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { InputTextField } from '@cratis/components/CommandForm';
import { Button, IconButton, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { MdAdd, MdClose } from 'react-icons/md';
import { ProposeKnowledgeCorrection } from './KnowledgeCorrections';
import { ProposeCorrectionViewModel } from './ProposeCorrectionViewModel';
import { CorrectionEvidenceKind } from '../CorrectionEvidenceKind';
import { evidenceKindLabels } from '../labels';
import { ContentSubjectKind } from '../../ContentSubjectKind';
import { subjectKindLabels } from '../../labels';
import { contentText } from '../../contentText';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import './ProposeCorrectionForm.css';

type SubmitCorrection = (form: HTMLFormElement) => Promise<void>;

interface CorrectionFieldsProps {
    submitRef: Ref<SubmitCorrection>;
}

const enumOptions = (labels: Record<number, string>) =>
    Object.entries(labels).map(([value, label]) => ({ value: Number(value), label }));

const CorrectionFields = withViewModel<ProposeCorrectionViewModel, CorrectionFieldsProps>(ProposeCorrectionViewModel, ({ viewModel, props }) => {
    const { common, labels, corrections: text } = useTranslation(contentText);
    const { selected } = useSelectedWorkspace();
    // Arc's setter patches just the supplied command properties.
    const { setCommandValues, onExecute } = useCommandFormContext<Partial<ProposeKnowledgeCorrection>>();
    const id = useId();
    const addEvidenceButton = useRef<HTMLButtonElement>(null);
    const focusAddAfterRemoval = useRef(false);
    const evidenceCount = viewModel.evidence.length;
    useLayoutEffect(() => {
        if (focusAddAfterRemoval.current) {
            focusAddAfterRemoval.current = false;
            addEvidenceButton.current?.focus();
        }
    }, [evidenceCount]);

    useImperativeHandle(props.submitRef, () => async (form: HTMLFormElement) => {
        if (!selected || !onExecute || viewModel.isSubmitting || !form.reportValidity()) return;

        setCommandValues(viewModel.prepareSubmission(selected.id));
        if (await viewModel.submit(onExecute, text.proposeFailed)) setCommandValues({ proposedValue: '' });
    });

    return (
        <div className='correction-proposal'>
            <h2>{text.proposeTitle}</h2>
            <div className='correction-proposal__pair'>
                <div className='correction-proposal__field'>
                    <label htmlFor={`${id}-row-type`}>{text.rowType}</label>
                    <Dropdown<ContentSubjectKind> id={`${id}-row-type`} value={viewModel.target.kind}
                        options={enumOptions(subjectKindLabels(labels.subjectKind))} optionValue='value' optionLabel='label'
                        onChange={kind => viewModel.updateTarget({ kind })} />
                </div>
                <div className='correction-proposal__field'>
                    <label htmlFor={`${id}-row-key`}>{text.rowKey}</label>
                    <TextInput id={`${id}-row-key`} aria-describedby={`${id}-row-key-help`} required value={viewModel.target.key}
                        onChange={key => viewModel.updateTarget({ key })} />
                    <small id={`${id}-row-key-help`}>{text.rowKeyHelp}</small>
                </div>
            </div>
            <div className='correction-proposal__pair'>
                <InputTextField<ProposeKnowledgeCorrection> value={command => command.fieldKey} title={text.field}
                    pt={{ root: { required: true, maxLength: 40 } }} />
                <InputTextField<ProposeKnowledgeCorrection> value={command => command.proposedValue} title={text.proposedValue}
                    pt={{ root: { required: true, maxLength: 200 } }} />
            </div>
            <fieldset className='correction-proposal__evidence'>
                <legend><h3>{text.evidenceTitle}</h3></legend>
                {viewModel.evidence.map((row, index) => (
                    <div key={row.id} className='correction-proposal__evidence-row'>
                        <div className='correction-proposal__field'>
                            <label htmlFor={`${id}-type-${row.id}`}>{text.type}</label>
                            <Dropdown<CorrectionEvidenceKind> id={`${id}-type-${row.id}`} value={row.kind}
                                options={enumOptions(evidenceKindLabels(labels.evidenceKind))} optionValue='value' optionLabel='label'
                                onChange={kind => viewModel.updateEvidence(row.id, { kind })} />
                        </div>
                        <div className='correction-proposal__field'>
                            <label htmlFor={`${id}-evidence-${row.id}`}>
                                {row.kind === CorrectionEvidenceKind.link ? text.linkLabel : text.observationLabel}
                            </label>
                            <TextInput id={`${id}-evidence-${row.id}`} required={index === 0} value={row.value}
                                maxLength={row.kind === CorrectionEvidenceKind.link ? 500 : 300}
                                onChange={value => viewModel.updateEvidence(row.id, { value })} />
                        </div>
                        <IconButton type='button' variant='ghost' size='small' icon={<MdClose aria-hidden='true' />}
                            aria-label={text.removeEvidence} disabled={!viewModel.canRemoveEvidence} onClick={() => {
                                focusAddAfterRemoval.current = true;
                                viewModel.removeEvidence(row.id);
                            }} />
                    </div>
                ))}
                <Button ref={addEvidenceButton} type='button' className='correction-proposal__action' variant='ghost' tone='accent' size='small'
                    icon={<MdAdd aria-hidden='true' />} disabled={!viewModel.canAddEvidence} onClick={() => viewModel.addEvidence()}>
                    {text.addEvidence}
                </Button>
            </fieldset>
            <Button type='submit' className='correction-proposal__action' tone='accent' disabled={viewModel.isSubmitting || !selected}>
                {viewModel.isSubmitting ? common.proposing : text.submit}
            </Button>
            {viewModel.error && <Message severity='error' text={viewModel.error} />}
            {viewModel.saved && <Message severity='success' text={text.saved} />}
        </div>
    );
});

/** Proposes a corrected value for one field of a catalog row. It stays proposed until a reviewer decides. */
export const ProposeCorrectionForm = () => {
    const submitRef = useRef<SubmitCorrection>(null);
    const submit = (event: FormEvent<HTMLDivElement>) => {
        if (!(event.target instanceof HTMLFormElement)) return;
        // Keep native required-field feedback and catch refused/failed execution on one submit path.
        event.preventDefault();
        event.stopPropagation();
        void submitRef.current?.(event.target);
    };

    return (
        <div onSubmitCapture={submit}>
            {/* Keep refusal feedback in the existing single alert, not on the bound fields. */}
            <CommandForm<ProposeKnowledgeCorrection> command={ProposeKnowledgeCorrection} showErrors={false}
                formatValidationResult={() => ''} autoServerValidate={false} initialValues={{ fieldKey: 'name', proposedValue: '' }}>
                <CorrectionFields submitRef={submitRef} />
            </CommandForm>
        </div>
    );
};
