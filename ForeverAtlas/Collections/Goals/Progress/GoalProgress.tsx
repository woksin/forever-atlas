// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { Alert, Button, Stack, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { CloseCollectionGoal } from '../Closing/Closing';
import { MarkCollectionProgress } from '../Marking/Marking';
import { collectionKindLabels } from '../collectionKindLabels';
import { CollectionGoalsInWorkspace } from './Progress';

export const GoalProgress = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = CollectionGoalsInWorkspace.use({ workspaceId });
    const [mark] = MarkCollectionProgress.use();
    const [close] = CloseCollectionGoal.use();
    const runner = useCommandRunner();
    const targets = result.data[0]?.targets ?? [];
    return <section aria-labelledby='tracked-goals'>
        <Typography component='h2' variant='h2' id='tracked-goals'>Tracked goals</Typography>
        <QueryState {...result} isEmpty={!targets.length} emptyMessage='No collection goals tracked.'>
            <Typography>{targets.filter(target => target.manuallyAcquiredAt).length} of {targets.length} manually marked acquired. An unmarked goal is not a claim of non-ownership.</Typography>
            <ul>{targets.map(target => {
                const label = `${collectionKindLabels[target.kind]} #${target.collectibleId}`;
                return <li key={label}><strong>{label}</strong> · {target.manuallyAcquiredAt ? 'Manually acquired' : 'Not marked acquired'} · {target.blockMinutes} min{target.sharedRun != null && ` · run ${target.sharedRun}`}
                    <Stack direction='row' flexWrap='wrap'>
                        <Button disabled={runner.busy} aria-label={`${target.manuallyAcquiredAt ? 'Clear mark for' : 'Mark acquired:'} ${label}`} onClick={() => runner.run(() => {
                            mark.workspaceId = workspaceId; mark.collectibleId = target.collectibleId; mark.kind = target.kind;
                            mark.acquired = !target.manuallyAcquiredAt;
                            return mark.execute();
                        })}>{target.manuallyAcquiredAt ? 'Clear mark' : 'Mark acquired'}</Button>
                        <Button disabled={runner.busy} aria-label={`Stop tracking ${label}`} onClick={() => runner.run(() => {
                            close.workspaceId = workspaceId; close.collectibleId = target.collectibleId; close.kind = target.kind;
                            return close.execute();
                        })}>Stop tracking</Button>
                    </Stack>
                </li>;
            })}</ul>
        </QueryState>
        {runner.error && <Alert severity='error'>{runner.error}</Alert>}
    </section>;
};
