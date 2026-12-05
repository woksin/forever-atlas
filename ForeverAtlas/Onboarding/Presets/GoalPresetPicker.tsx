// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Radio } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { Alert, Stack, Typography } from '@mui/material';
import { GoalPreset } from './GoalPreset';
import { GoalPresetChanges } from './GoalPresetChanges';
import { GoalPresetSteps } from './GoalPresetSteps';
import { goalPresetText } from './goalPresetText';
import { useApplyGoalPreset } from './useApplyGoalPreset';

interface GoalPresetPickerProps {
    workspaceId: Guid;
    workspaceName: string;
    applied?: GoalPreset;
    onApplied: (goal: GoalPreset) => void;
    onClose: () => void;
}

export const GoalPresetPicker = ({ workspaceId, workspaceName, applied, onApplied, onClose }: GoalPresetPickerProps) => {
    const text = useTranslation(goalPresetText);
    const groupId = useId();
    const [goal, setGoal] = useState(applied);
    const { review, unavailable, busy, errors, apply } = useApplyGoalPreset(workspaceId, goal);

    const save = async () => {
        if (goal !== undefined && await apply()) onApplied(goal);
    };

    return (
        <Stack gap={1.5}>
            <Typography component='h2' variant='h3' id={groupId}>{text.question}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.intro}</Typography>
            <Stack role='radiogroup' aria-labelledby={groupId} gap={0.5}>
                {Object.values(GoalPreset).map(option => (
                    <Radio key={option} name={groupId} value={option} label={text.goal[option]} checked={goal === option} onChange={() => setGoal(option)} disabled={busy} />
                ))}
            </Stack>
            {goal !== undefined && (review
                ? <GoalPresetChanges workspace={workspaceName} {...review} />
                : unavailable ? <Alert severity='warning'>{text.unavailable}</Alert> : <Typography role='status'>{text.loading}</Typography>)}
            {goal !== undefined && <GoalPresetSteps goal={goal} preview />}
            {errors.length > 0 && <Alert severity='error'>{errors.join(' ')}</Alert>}
            <Stack direction='row' gap={1} flexWrap='wrap'>
                <Button disabled={!review || busy} loading={busy} onClick={save}>{text.apply}</Button>
                <Button variant='ghost' disabled={busy} onClick={onClose}>{text.skip}</Button>
            </Stack>
        </Stack>
    );
};
