// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { asCommandFormField, type WrappedFieldProps } from '@cratis/arc.react/commands';
import { Button, IconButton, TextInput } from '@cratis/components/Common';
import { DropdownField, InputTextField } from '@cratis/components/CommandForm';
import { Dropdown } from '@cratis/components/Dropdown';
import { Guid } from '@cratis/fundamentals';
import { MdAdd, MdClose } from 'react-icons/md';
import { ProposeContentFact } from './Proposing';
import { FactCommandForm } from '../FactCommandForm';
import { FactUtcField } from '../FactUtcField';
import { ConfidenceClass } from '../../ConfidenceClass';
import { ContentFactKind } from '../../ContentFactKind';
import { ContentSubjectKind } from '../../ContentSubjectKind';
import { confidenceClassLabels, factKindLabels, subjectKindLabels } from '../../labels';
import { contentText, type ContentText } from '../../contentText';

export interface AnnouncementOption {
    id: string;
    label: string;
}

interface SubjectDraft {
    id: number;
    kind: ContentSubjectKind;
    key: string;
}

interface AnnouncementFieldProps extends WrappedFieldProps<Guid | undefined> {
    options: AnnouncementOption[];
    title?: string;
}

const AnnouncementField = asCommandFormField(({
    id, value, options, title, onChange, onBlur, invalid,
}: AnnouncementFieldProps) => (
    <Dropdown<string | null> id={id} aria-label={title} value={value?.toString() ?? null} options={options} optionValue='id' optionLabel='label'
        onChange={selected => onChange(selected ? Guid.parse(selected) : undefined)} onBlur={onBlur} invalid={invalid} />
), { defaultValue: undefined });

const enumOptions = <T extends number>(labels: Record<T, string>) =>
    (Object.entries(labels) as [string, string][]).map(([value, label]) => ({ value: Number(value) as T, label }));

const emptySubject = (id: number): SubjectDraft => ({ id, kind: ContentSubjectKind.item, key: '' });

interface SubjectRowProps {
    subject: SubjectDraft;
    kinds: ReturnType<typeof enumOptions<ContentSubjectKind>>;
    labels: ContentText['propose'];
    required: boolean;
    removable: boolean;
    onChange: (change: Partial<Pick<SubjectDraft, 'kind' | 'key'>>) => void;
    onRemove: () => void;
    focusNewInput: (input: HTMLInputElement | null) => void;
}

const SubjectRow = ({ subject, kinds, labels, required, removable, onChange, onRemove, focusNewInput }: SubjectRowProps) => {
    const id = useId();
    return (
        <li className='fact-subject-row'>
            <div className='fact-command-field fact-subject-kind'>
                <label id={`${id}-kind-label`} htmlFor={`${id}-kind`}>{labels.type}</label>
                <Dropdown<ContentSubjectKind | null> id={`${id}-kind`} aria-labelledby={`${id}-kind-label`}
                    value={subject.kind} options={kinds} optionValue='value' optionLabel='label'
                    onChange={kind => { if (kind !== null) onChange({ kind }); }} />
            </div>
            <div className='fact-command-field fact-subject-key'>
                <label htmlFor={`${id}-key`}>{labels.identifier}</label>
                <TextInput id={`${id}-key`} ref={focusNewInput} value={subject.key} required={required} className='fact-subject-input'
                    onChange={key => onChange({ key })} />
            </div>
            <IconButton type='button' variant='ghost' size='small' icon={<MdClose aria-hidden='true' />} aria-label={labels.removeSubject}
                disabled={!removable} onClick={onRemove} />
        </li>
    );
};

/** Proposes a structured fact citing a recorded source link. The fact stays tentative until someone verifies it. */
export const ProposeFactForm = ({ announcements }: { announcements: AnnouncementOption[] }) => {
    const { common, labels, propose } = useTranslation(contentText);
    const [subjects, setSubjects] = useState(() => [emptySubject(0)]);
    const nextSubjectId = useRef(1);
    const addedSubjectId = useRef<number | undefined>(undefined);
    const addButton = useRef<HTMLButtonElement>(null);

    const addSubject = () => {
        const id = nextSubjectId.current++;
        addedSubjectId.current = id;
        setSubjects(current => [...current, emptySubject(id)]);
    };
    const removeSubject = (id: number) => {
        addButton.current?.focus();
        setSubjects(current => current.filter(subject => subject.id !== id));
    };

    const hasSources = announcements.length > 0;
    const kinds = enumOptions(subjectKindLabels(labels.subjectKind));
    return <>
        {!hasSources && <p className='fact-command-intro'>{propose.needSource}</p>}
        <FactCommandForm<ProposeContentFact> command={ProposeContentFact} layout='proposal' hidden={!hasSources}
            initialValues={{ kind: ContentFactKind.hotfix, confidence: ConfidenceClass.medium, assertion: '' }}
            canSubmit={command => hasSources && !!command.announcementId}
            prepare={() => ({ subjects: subjects.map(({ kind, key }) => ({ kind, key: key.trim() })).filter(subject => subject.key) })}
            resetOnSuccess={{ assertion: '', subjects: [] }} onAccepted={() => setSubjects([emptySubject(0)])}
            caption={propose.submit} busyCaption={common.proposing} failure={propose.failed} saved={propose.saved} tone='accent'>
            <AnnouncementField<ProposeContentFact> value={command => command.announcementId} title={propose.source} options={announcements} />
            <div className='fact-command-options'>
                <DropdownField<ProposeContentFact> value={command => command.kind} title={propose.kind}
                    options={enumOptions(factKindLabels(labels.factKind))} optionValue='value' optionLabel='label' />
                <DropdownField<ProposeContentFact> value={command => command.confidence} title={propose.confidence}
                    options={enumOptions(confidenceClassLabels(labels.confidenceClass))} optionValue='value' optionLabel='label' />
            </div>
            <InputTextField<ProposeContentFact> value={command => command.assertion} title={propose.assertion}
                pt={{ root: { required: true, maxLength: 200 } }} />
            <FactUtcField<ProposeContentFact> value={command => command.proposedEffectiveAt} title={propose.effectiveAt} />
            <fieldset className='fact-subjects'>
                <legend>{propose.subjects}</legend>
                <ol className='fact-subject-list' role='list'>
                    {subjects.map((subject, index) => (
                        <SubjectRow key={subject.id} subject={subject} kinds={kinds} labels={propose}
                            required={index === 0} removable={subjects.length > 1}
                            onChange={change => setSubjects(current => current.map(row => row.id === subject.id ? { ...row, ...change } : row))}
                            onRemove={() => removeSubject(subject.id)}
                            focusNewInput={input => {
                                if (input && addedSubjectId.current === subject.id) {
                                    addedSubjectId.current = undefined;
                                    input.focus();
                                }
                            }} />
                    ))}
                </ol>
                <Button ref={addButton} type='button' variant='ghost' tone='accent' size='small' icon={<MdAdd aria-hidden='true' />} onClick={addSubject}>
                    {propose.addSubject}
                </Button>
            </fieldset>
        </FactCommandForm>
    </>;
};
