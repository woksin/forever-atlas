// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { QueryState } from '../../../Design/QueryState';
import { farmingText } from '../../../Farming/farmingText';
import { CloseCollectionGoal } from '../Closing/Closing';
import { MarkCollectionProgress } from '../Marking/Marking';
import { useCollectionKindLabels } from '../collectionKindLabels';
import { collectionsText } from '../../collectionsText';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { CollectionGoalsInWorkspace } from './CollectionGoalRestored';
import { GoalProgressViewModel } from './GoalProgressViewModel';
import './GoalProgress.css';

export const GoalProgress = withViewModel<GoalProgressViewModel, { workspaceId: Guid }>(GoalProgressViewModel, ({ viewModel: runner, props: { workspaceId } }) => {
    const [result] = CollectionGoalsInWorkspace.use({ workspaceId });
    const [mark] = MarkCollectionProgress.use();
    const [close] = CloseCollectionGoal.use();
    const { progress } = useTranslation(collectionsText);
    const { common } = useTranslation(farmingText);
    const collectionKindLabels = useCollectionKindLabels();
    const targets = result.data[0]?.targets ?? [];
    return <section aria-labelledby='tracked-goals'>
        <h2 id='tracked-goals' className='collection-goal-progress-heading'>{progress.title}</h2>
        <QueryState {...result} hasData={result.hasData} isEmpty={!targets.length} emptyMessage={progress.empty}>
            <p className='collection-goal-progress-summary'>{fillTemplate(progress.summary, { acquired: targets.filter(target => target.manuallyAcquiredAt).length, total: targets.length })}</p>
            <ul role='list'>{targets.map(target => {
                const label = `${collectionKindLabels[target.kind]} #${target.collectibleId}`;
                return <li key={label}><strong>{label}</strong> · {target.manuallyAcquiredAt ? progress.manuallyAcquired : progress.notMarked} · {fillTemplate(progress.minutes, { minutes: target.blockMinutes })}{target.sharedRun != null && ` · ${fillTemplate(progress.run, { run: target.sharedRun })}`}
                    <div className='collection-goal-progress-actions'>
                        <Button type='button' variant='ghost' disabled={runner.busy} aria-label={fillTemplate(target.manuallyAcquiredAt ? progress.clearMarkFor : progress.markAcquiredFor, { label })} onClick={() => runner.run(() => {
                            mark.workspaceId = workspaceId; mark.collectibleId = target.collectibleId; mark.kind = target.kind;
                            mark.acquired = !target.manuallyAcquiredAt;
                            return mark;
                        }, common.saveFailed)}>{target.manuallyAcquiredAt ? progress.clearMark : progress.markAcquired}</Button>
                        <Button type='button' variant='ghost' disabled={runner.busy} aria-label={fillTemplate(progress.stopTrackingFor, { label })} onClick={() => runner.run(() => {
                            close.workspaceId = workspaceId; close.collectibleId = target.collectibleId; close.kind = target.kind;
                            return close;
                        }, common.saveFailed)}>{progress.stopTracking}</Button>
                    </div>
                </li>;
            })}</ul>
        </QueryState>
        {runner.error && <Message severity='error' text={runner.error} />}
    </section>;
});
