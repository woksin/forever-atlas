// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Radio } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { GoalPreset } from './GoalPreset';
import { GoalPresetChanges } from './GoalPresetChanges';
import { GoalPresetSteps } from './GoalPresetSteps';
import { GoalPresetPickerViewModel } from './GoalPresetPickerViewModel';
import { reviewPreset } from './goalPresetReview';
import { goalPresetText } from './goalPresetText';
import { PreferencesForWorkspace, SetPlanningPreferences } from '../../Today/Preferences/Setting/Setting';
import './GoalSetup.css';

interface GoalPresetPickerProps {
    workspaceId: Guid;
    workspaceName: string;
    applied?: GoalPreset;
    onApplied: (goal: GoalPreset) => void;
    onClose: () => void;
}

export const GoalPresetPicker = withViewModel<GoalPresetPickerViewModel, GoalPresetPickerProps>(GoalPresetPickerViewModel, ({ viewModel: picker, props: { workspaceId, workspaceName, applied, onApplied, onClose } }) => {
    const text = useTranslation(goalPresetText);
    const groupId = useId();
    const goal = picker.goalFor(applied);
    const { busy, errors } = picker;
    const [preferences] = PreferencesForWorkspace.use({ workspaceId });
    const [command] = SetPlanningPreferences.use();
    const unavailable = !preferences.isAuthorized || !preferences.isSuccess || !preferences.isValid;
    const review = !unavailable && preferences.isReady && goal !== undefined
        ? reviewPreset(goal, preferences.data[0])
        : undefined;

    const save = async () => {
        if (goal !== undefined && await picker.apply(command, workspaceId, review, text.failure)) onApplied(goal);
    };

    return (
        <div className='goal-setup'>
            <h2 className='goal-setup__title' id={groupId}>{text.question}</h2>
            <p className='goal-setup__secondary'>{text.intro}</p>
            <div className='goal-setup__choices' role='radiogroup' aria-labelledby={groupId}>
                {Object.values(GoalPreset).map(option => (
                    <Radio key={option} name={groupId} value={option} label={text.goal[option]} checked={goal === option} onChange={() => picker.choose(option)} disabled={busy} />
                ))}
            </div>
            {goal !== undefined && (review
                ? <GoalPresetChanges workspace={workspaceName} {...review} />
                : unavailable
                    ? <div role='alert'><Message className='goal-setup__notice' severity='warn' live={false} text={text.unavailable} /></div>
                    : <p className='goal-setup__pending' role='status'>{text.loading}</p>)}
            {goal !== undefined && <GoalPresetSteps goal={goal} preview />}
            {errors.length > 0 && <Message className='goal-setup__notice' severity='error' text={errors.join(' ')} />}
            <div className='goal-setup__actions'>
                <Button disabled={!review || busy} loading={busy} onClick={save}>{text.apply}</Button>
                <Button variant='ghost' disabled={busy} onClick={onClose}>{text.skip}</Button>
            </div>
        </div>
    );
});
