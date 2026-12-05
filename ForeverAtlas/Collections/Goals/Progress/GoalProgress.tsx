// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, Stack, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { CloseCollectionGoal } from '../Closing/Closing';
import { MarkCollectionProgress } from '../Marking/Marking';
import { useCollectionKindLabels } from '../collectionKindLabels';
import { collectionsText } from '../../collectionsText';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { CollectionGoalsInWorkspace } from './Progress';

export const GoalProgress = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = CollectionGoalsInWorkspace.use({ workspaceId });
    const [mark] = MarkCollectionProgress.use();
    const [close] = CloseCollectionGoal.use();
    const runner = useCommandRunner();
    const { progress } = useTranslation(collectionsText);
    const collectionKindLabels = useCollectionKindLabels();
    const targets = result.data[0]?.targets ?? [];
    return <section aria-labelledby='tracked-goals'>
        <Typography component='h2' variant='h2' id='tracked-goals'>{progress.title}</Typography>
        <QueryState {...result} isEmpty={!targets.length} emptyMessage={progress.empty}>
            <Typography>{fillTemplate(progress.summary, { acquired: targets.filter(target => target.manuallyAcquiredAt).length, total: targets.length })}</Typography>
            <ul>{targets.map(target => {
                const label = `${collectionKindLabels[target.kind]} #${target.collectibleId}`;
                return <li key={label}><strong>{label}</strong> · {target.manuallyAcquiredAt ? progress.manuallyAcquired : progress.notMarked} · {fillTemplate(progress.minutes, { minutes: target.blockMinutes })}{target.sharedRun != null && ` · ${fillTemplate(progress.run, { run: target.sharedRun })}`}
                    <Stack direction='row' flexWrap='wrap'>
                        <Button disabled={runner.busy} aria-label={fillTemplate(target.manuallyAcquiredAt ? progress.clearMarkFor : progress.markAcquiredFor, { label })} onClick={() => runner.run(() => {
                            mark.workspaceId = workspaceId; mark.collectibleId = target.collectibleId; mark.kind = target.kind;
                            mark.acquired = !target.manuallyAcquiredAt;
                            return mark.execute();
                        })}>{target.manuallyAcquiredAt ? progress.clearMark : progress.markAcquired}</Button>
                        <Button disabled={runner.busy} aria-label={fillTemplate(progress.stopTrackingFor, { label })} onClick={() => runner.run(() => {
                            close.workspaceId = workspaceId; close.collectibleId = target.collectibleId; close.kind = target.kind;
                            return close.execute();
                        })}>{progress.stopTracking}</Button>
                    </Stack>
                </li>;
            })}</ul>
        </QueryState>
        {runner.error && <Alert severity='error'>{runner.error}</Alert>}
    </section>;
};
