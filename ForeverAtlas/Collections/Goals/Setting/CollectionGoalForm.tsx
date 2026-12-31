// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, NumberInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { FoldedSection } from '../../../Design/FoldedSection';
import { isUnsavedDraft } from '../../../Design/fold';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { farmingText } from '../../../Farming/farmingText';
import { CollectionGoalFormViewModel } from './CollectionGoalFormViewModel';
import { SetCollectionGoal } from './Setting';
import { CollectionKind } from '../CollectionKind';
import { isReadyDraft, isWholeUpTo, largestId, longestBlockMinutes, type CollectionGoalDraft } from './collectionGoalDraft';
import { useCollectionKindLabels } from '../collectionKindLabels';
import { collectionsText } from '../../collectionsText';
import './CollectionGoalForm.css';

const blankDraft: CollectionGoalDraft = { kind: CollectionKind.mount, collectibleId: null, minutes: 30, sharedRun: null };

interface NumberFieldProps {
    label: string;
    value: number | null;
    maximum: number;
    required?: boolean;
    describedBy?: string;
    onChange: (value: number | null) => void;
}

const NumberField = ({ label, value, maximum, required, describedBy, onChange }: NumberFieldProps) => {
    const id = useId();
    return <div className='collection-goal-form__field'>
        <label htmlFor={id}>{label}</label>
        <NumberInput id={id} value={value} onChange={onChange} required={required} maximumFractionDigits={20} useGrouping={false}
            invalid={value !== null && !isWholeUpTo(value, maximum)} aria-describedby={describedBy} />
    </div>;
};

export const CollectionGoalForm = withViewModel<CollectionGoalFormViewModel, { workspaceId: Guid }>(CollectionGoalFormViewModel, ({ viewModel: runner, props: { workspaceId } }) => {
    const [command] = SetCollectionGoal.use();
    const { form } = useTranslation(collectionsText);
    const { common } = useTranslation(farmingText);
    const collectionKindLabels = useCollectionKindLabels();
    const sharedRunHintId = useId();
    const [draft, setDraft] = useState(blankDraft);
    const [saved, setSaved] = useState(blankDraft);
    const [choice, onChoose] = useState<boolean>();
    const change = (patch: Partial<CollectionGoalDraft>) => setDraft(current => ({ ...current, ...patch }));
    const ready = isReadyDraft(draft);
    const sign = runner.error ? 'problem' : isUnsavedDraft(draft, [blankDraft, saved]) ? 'unsaved' : undefined;
    const submit = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (!ready) return;
        command.workspaceId = workspaceId;
        command.kind = draft.kind;
        command.collectibleId = Number(draft.collectibleId);
        command.blockMinutes = Number(draft.minutes);
        command.sharedRun = draft.sharedRun ?? undefined;
        if (!await runner.run(() => command, common.saveFailed)) return;
        const next = { ...draft, collectibleId: null };
        setDraft(next);
        setSaved(next);
    };
    return (
        <FoldedSection title={form.title} level='h2' choice={choice} onChoose={onChoose} sign={sign}>
            <form className='collection-goal-form' onSubmit={submit}>
                <LabeledDropdown label={form.collection} width='14rem' value={String(draft.kind)} onChange={next => change({ kind: Number(next) })}
                    options={Object.entries(collectionKindLabels).map(([value, label]) => ({ value, label }))} />
                <NumberField label={form.collectibleId} required maximum={largestId} value={draft.collectibleId} onChange={collectibleId => change({ collectibleId })} />
                <NumberField label={form.minutes} required maximum={longestBlockMinutes} value={draft.minutes} onChange={minutes => change({ minutes })} />
                <NumberField label={form.sharedRun} maximum={largestId} describedBy={sharedRunHintId} value={draft.sharedRun} onChange={sharedRun => change({ sharedRun })} />
                <p id={sharedRunHintId} className='collection-goal-form__hint'>{form.sharedRunHint}</p>
                <Button type='submit' disabled={runner.busy || !ready}>{form.submit}</Button>
                {runner.error && <Message severity='error' text={runner.error} />}
            </form>
        </FoldedSection>
    );
});
