// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { Guid } from '@cratis/fundamentals';
import { SetActivityDuration } from './Adjusting/Adjusting';
import { SetActivityBookmark } from './Bookmarking/Bookmarking';
import { DismissActivity } from './Dismissing/Dismissing';
import type { ActivityDismissalReason } from './Dismissing/ActivityDismissalReason';
import { dismissalReasonOptions } from './Dismissing/dismissalReasonOptions';
import { SnoozeActivity } from './Snoozing/Snoozing';
import { CompleteActivity } from './Completing/Completing';
import { RestoreActivity } from './Restoring/Restoring';
import { ActivityActionsViewModel } from './ActivityActionsViewModel';
import { RestoreButtonViewModel } from './RestoreButtonViewModel';
import { todayText } from '../todayText';
import './ActivityActions.css';

export interface ActivityActionsProps {
    workspaceId: Guid;
    activityKey: string;
    suggestionTitle: string;
    occurrenceKey: string;
    isBookmarked: boolean;
    /** Called after an action was recorded, so the computed advice is asked for again. */
    onChanged: () => void;
}

/** Bookmark, snooze, dismiss and complete for one suggested activity. */
export const ActivityActions = withViewModel<ActivityActionsViewModel, ActivityActionsProps>(ActivityActionsViewModel, ({ viewModel: actions, props }) => {
    const { workspaceId, activityKey, suggestionTitle, occurrenceKey, isBookmarked, onChanged } = props;
    const { actions: text } = useTranslation(todayText);
    const [duration] = SetActivityDuration.use();
    const [bookmark] = SetActivityBookmark.use();
    const [dismiss] = DismissActivity.use();
    const [snooze] = SnoozeActivity.use();
    const [complete] = CompleteActivity.use();
    const target = { workspaceId, activityKey, failure: text.failure, onChanged };

    return (
        <div className='activity-actions'>
            <div className='activity-actions__row'>
                <Button size='small' variant={isBookmarked ? 'solid' : 'outline'} disabled={actions.busy} label={isBookmarked ? text.removeBookmark : text.bookmark}
                    onClick={() => actions.toggleBookmark(bookmark, target, isBookmarked)} />
                <Button size='small' variant='ghost' disabled={actions.busy} label={text.snoozeHour} onClick={() => actions.snooze(snooze, target, 1)} />
                <Button size='small' variant='ghost' disabled={actions.busy} label={text.snoozeDay} onClick={() => actions.snooze(snooze, target, 24)} />
                <Dropdown<ActivityDismissalReason | null> aria-label={text.notForMe} placeholder={text.notForMe} disabled={actions.busy} value={null}
                    options={dismissalReasonOptions(text.dismissalReasons)}
                    onChange={reason => { if (reason != null) actions.dismiss(dismiss, target, reason, suggestionTitle); }} />
            </div>
            <div className='activity-actions__row'>
                <LabeledTextInput label={text.outcomeLabel} value={actions.outcomeGold} onChange={value => actions.setOutcomeGold(value)} width='240px'
                    error={actions.outcomeIsValid ? undefined : text.enterNumber} help={actions.outcomeIsValid ? text.outcomeHelp : undefined} />
                <Button
                    size='small' variant='outline' disabled={actions.busy || !actions.outcomeIsValid} label={text.markDone}
                    onClick={() => actions.complete(complete, target, occurrenceKey)}
                />
            </div>
            <div className='activity-actions__row'>
                <LabeledTextInput label={text.assumedMinutes} inputMode='numeric' value={actions.minutes} onChange={value => actions.setMinutes(value)} />
                <Button size='small' variant='ghost' disabled={actions.busy || actions.durationIsInvalid}
                    label={actions.minutes ? text.changeAssumption : text.resetDuration}
                    onClick={() => actions.adjustDuration(duration, target)} />
            </div>
            {actions.feedback.errors.map(error => <span key={error} role='alert' className='activity-actions__error'>{error}</span>)}
        </div>
    );
});

/** Brings one hidden activity back into the suggestions. */
export const RestoreButton = withViewModel<RestoreButtonViewModel, { workspaceId: Guid; activityKey: string; onChanged: () => void }>(RestoreButtonViewModel, ({ viewModel: restoring, props }) => {
    const { workspaceId, activityKey, onChanged } = props;
    const { actions: text } = useTranslation(todayText);
    const [restore] = RestoreActivity.use();
    return (
        <Button
            size='small' variant='ghost' disabled={restoring.busy} label={text.restore}
            onClick={() => restoring.restore(restore, workspaceId, activityKey, text.restoreFailure, onChanged)}
        />
    );
});
