// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { SetActivityDuration } from './Adjusting/Adjusting';
import { SetActivityBookmark } from './Bookmarking/Bookmarking';
import { DismissActivity } from './Dismissing/Dismissing';
import { SnoozeActivity } from './Snoozing/Snoozing';
import { CompleteActivity } from './Completing/Completing';
import { RestoreActivity } from './Restoring/Restoring';
import { useCommandRunner } from '../../Design/useCommandRunner';
import { todayText } from '../todayText';

export interface ActivityActionsProps {
    workspaceId: Guid;
    activityKey: string;
    occurrenceKey: string;
    isBookmarked: boolean;
    /** Called after an action was recorded, so the computed advice is asked for again. */
    onChanged: () => void;
}

/** Bookmark, snooze, dismiss and complete for one suggested activity. */
export const ActivityActions = ({ workspaceId, activityKey, occurrenceKey, isBookmarked, onChanged }: ActivityActionsProps) => {
    const { actions: text } = useTranslation(todayText);
    const [duration] = SetActivityDuration.use();
    const [minutes, setMinutes] = useState('');
    const [bookmark] = SetActivityBookmark.use();
    const [dismiss] = DismissActivity.use();
    const [snooze] = SnoozeActivity.use();
    const [complete] = CompleteActivity.use();
    const [outcomeGold, setOutcomeGold] = useState('');
    const runner = useCommandRunner(text.failure);

    const run = (execute: () => Promise<{ isSuccess: boolean }>) => runner.run(execute).then(ok => { if (ok) onChanged(); });
    const target = <T extends { workspaceId: Guid; activityKey: string }>(command: T): T => {
        command.workspaceId = workspaceId;
        command.activityKey = activityKey;
        return command;
    };
    const snoozeFor = (hours: number) => run(() => {
        target(snooze).until = new Date(Date.now() + hours * 3600000);
        return snooze.execute();
    });
    const gold = Number(outcomeGold);
    const outcomeIsValid = outcomeGold.trim() === '' || Number.isFinite(gold);

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center' }}>
                <Button size='small' variant={isBookmarked ? 'contained' : 'outlined'} disabled={runner.busy} onClick={() => run(() => { target(bookmark).isBookmarked = !isBookmarked; return bookmark.execute(); })}>
                    {isBookmarked ? text.removeBookmark : text.bookmark}
                </Button>
                <Button size='small' disabled={runner.busy} onClick={() => snoozeFor(1)}>{text.snoozeHour}</Button>
                <Button size='small' disabled={runner.busy} onClick={() => snoozeFor(24)}>{text.snoozeDay}</Button>
                <Button size='small' disabled={runner.busy} onClick={() => run(() => target(dismiss).execute())}>{text.dismiss}</Button>
            </Box>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center' }}>
                <TextField
                    size='small' label={text.outcomeLabel} value={outcomeGold} onChange={event => setOutcomeGold(event.target.value)}
                    error={!outcomeIsValid} helperText={outcomeIsValid ? text.outcomeHelp : text.enterNumber} sx={{ width: 240 }}
                />
                <Button
                    size='small' variant='outlined' disabled={runner.busy || !outcomeIsValid}
                    onClick={() => run(() => {
                        target(complete).occurrenceKey = occurrenceKey;
                        complete.enteredOutcomeCopper = outcomeGold.trim() === '' ? undefined as never : Math.round(gold * 10000);
                        return complete.execute();
                    })}
                >
                    {text.markDone}
                </Button>
            </Box>
            <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
                <TextField size='small' label={text.assumedMinutes} type='number' value={minutes} onChange={event => setMinutes(event.target.value)} />
                <Button size='small' disabled={runner.busy || (!!minutes && (!Number.isInteger(Number(minutes)) || Number(minutes) < 1 || Number(minutes) > 480))}
                    onClick={() => run(() => { target(duration).minutes = minutes ? Number(minutes) : undefined as never; return duration.execute(); })}>
                    {minutes ? text.changeAssumption : text.resetDuration}
                </Button>
            </Box>
            {runner.errors.map(error => <Typography key={error} variant='caption' color='error'>{error}</Typography>)}
        </Box>
    );
};

/** Brings one hidden activity back into the suggestions. */
export const RestoreButton = ({ workspaceId, activityKey, onChanged }: { workspaceId: Guid; activityKey: string; onChanged: () => void }) => {
    const { actions: text } = useTranslation(todayText);
    const [restore] = RestoreActivity.use();
    const runner = useCommandRunner(text.restoreFailure);
    return (
        <Button
            size='small' disabled={runner.busy}
            onClick={() => runner.run(() => { restore.workspaceId = workspaceId; restore.activityKey = activityKey; return restore.execute(); }).then(ok => { if (ok) onChanged(); })}
        >
            {text.restore}
        </Button>
    );
};
