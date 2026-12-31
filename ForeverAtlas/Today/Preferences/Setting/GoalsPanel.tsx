// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Checkbox, NumberInput } from '@cratis/components/Common';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { Guid } from '@cratis/fundamentals';
import { SetPlanningPreferences } from './Setting';
import { GoalsPanelViewModel, type GoalValues } from './GoalsPanelViewModel';
import { FoldedPanel } from '../../../Design/Planning';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { labelOf, todayText } from '../../todayText';
import { DismissedSuggestions } from '../../Actions/Listing/DismissedSuggestions';
import './GoalsPanel.css';

/** A visible label above a Components number input; blank input reads as 0, like the field it replaces. */
const NumberField = ({ label, value, onChange, help, invalid }: {
    label: string; value: number; onChange: (value: number) => void; help?: string; invalid?: boolean;
}) => {
    const id = useId();
    return (
        <div className='goals-panel__number'>
            <label htmlFor={id}>{label}</label>
            <NumberInput id={id} value={value} onChange={next => onChange(next ?? 0)} invalid={invalid} maximumFractionDigits={20} description={help} />
        </div>
    );
};

export type { GoalValues };

export interface GoalsPanelProps {
    workspaceId: Guid;
    /** The goals the shown advice was computed with. */
    applied: GoalValues;
    isSaved: boolean;
    objectives: string[];
    kinds: string[];
    objectiveLabels: Record<string, string>;
    kindLabels: Record<string, string>;
    /** Called after the goals were saved, so the advice is computed again with them. */
    onSaved: () => void;
}

const riskLimits = [
    { value: 0.05, label: 'riskLow' },
    { value: 0.2, label: 'riskModerate' },
    { value: 1, label: 'riskAny' },
] as const;

const weightFields = ['goldWeight', 'progressWeight', 'riskWeight', 'preferenceWeight'] as const;

/** Goals and constraints of the advisor: objective, time, reserve, risk limit and playstyle filters. */
export const GoalsPanel = withViewModel<GoalsPanelViewModel, GoalsPanelProps>(GoalsPanelViewModel, ({ viewModel: goals, props }) => {
    const { workspaceId, applied, isSaved, objectives, kinds, objectiveLabels, kindLabels, onSaved } = props;
    const { goals: text } = useTranslation(todayText);
    const format = useMessageFormat();
    const [command] = SetPlanningPreferences.use();
    const { values } = goals;
    const chosenKinds = values.preferredKinds.length + values.avoidedKinds.length;
    const signature = JSON.stringify(applied);

    // Saved goals arrive with the advice; the form follows them unless the player is editing.
    useEffect(() => goals.follow(applied), [signature]);

    return (
        <FoldedPanel title={text.title}>
            <span className='goals-panel__caption'>{isSaved ? text.saved : text.defaults}</span>
            <div className='goals-panel__row'>
                <LabeledDropdown label={text.objective} value={values.objective} width='180px' onChange={objective => goals.set({ objective })}
                    options={objectives.map(objective => ({ value: objective, label: labelOf(objectiveLabels, objective) }))} />
                <NumberField label={text.timeAvailable} value={values.availableMinutes} onChange={availableMinutes => goals.set({ availableMinutes })}
                    invalid={!goals.timeIsValid} help={text.timeRange} />
                <LabeledTextInput label={text.reserve} value={goals.reserveGold} onChange={value => goals.setReserveGold(value)} width='210px' inputMode='decimal'
                    invalid={!goals.reserveIsValid} help={text.reserveHelp} />
                <LabeledDropdown label={text.riskLimit} value={values.maxRisk} width='200px' onChange={maxRisk => goals.set({ maxRisk })}
                    options={riskLimits.map(limit => ({ value: limit.value, label: text[limit.label] }))} />
            </div>
            {values.objective === 'custom' && (
                <div className='goals-panel__row goals-panel__row--spaced'>
                    {weightFields.map(field => (
                        <NumberField key={field} label={format.fill(text.weight, { field: text[field] })} value={values[field]}
                            onChange={weight => goals.set({ [field]: weight })} />
                    ))}
                </div>
            )}
            <details className='goals-panel__playstyle'>
            <summary className='goals-panel__heading'>{text.playstyle}{chosenKinds > 0 && ` (${format.number(chosenKinds)})`}</summary>
            <span className='goals-panel__caption'>{text.playstyleHelp}</span>
            <table className='goals-panel__kinds' aria-label={text.playstyleFilters}>
                <tbody>
                    {kinds.map(kind => (
                        <tr key={kind}>
                            <th scope='row'>{labelOf(kindLabels, kind)}</th>
                            <td><Checkbox label={text.prefer} checked={values.preferredKinds.includes(kind)} onChange={() => goals.toggle('preferredKinds', kind)} /></td>
                            <td><Checkbox label={text.exclude} checked={values.avoidedKinds.includes(kind)} onChange={() => goals.toggle('avoidedKinds', kind)} /></td>
                        </tr>
                    ))}
                </tbody>
            </table>
            </details>
            <h3 className='goals-panel__heading'>{text.contentChanges}</h3>
            <Checkbox label={text.demote} checked={values.demoteContentAffected} onChange={demoteContentAffected => goals.set({ demoteContentAffected })} />
            <span className='goals-panel__caption goals-panel__caption--block'>
                {text.demoteHelp}
            </span>
            <div className='goals-panel__footer'>
                <Button size='small' disabled={goals.busy || !goals.isValid} label={text.save} onClick={() => goals.save(command, workspaceId, text.failure, onSaved)} />
                {goals.saving.succeeded && <span role='status' className='goals-panel__caption'>{text.savedNotice}</span>}
                {goals.saving.errors.map(error => <span key={error} role='alert' className='goals-panel__error'>{error}</span>)}
            </div>
            <DismissedSuggestions key={workspaceId.toString()} workspaceId={workspaceId} onRestored={onSaved} />
        </FoldedPanel>
    );
});
