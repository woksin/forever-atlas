// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Stack, Typography } from '@mui/material';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { labelOf, todayText } from '../../Today/todayText';
import { goalPresetText } from './goalPresetText';

interface GoalPresetChangesProps {
    workspace: string;
    current: { objective: string; preferredKinds: readonly string[] };
    proposed: { objective: string; preferredKinds: readonly string[] };
}

export const GoalPresetChanges = ({ workspace, current, proposed }: GoalPresetChangesProps) => {
    const text = useTranslation(goalPresetText);
    const labels = useTranslation(todayText);
    const format = useMessageFormat();
    const objective = (token: string) => labelOf(labels.objective, token);
    const preferred = (kinds: readonly string[]) => kinds.length
        ? [...kinds].sort().map(kind => labelOf(labels.kind, kind)).join(', ')
        : text.none;
    const line = (setting: string, before: string, after: string) => before === after
        ? format.fill(text.unchangedLine, { setting, value: before })
        : format.fill(text.changeLine, { setting, before, after });

    return (
        <Stack gap={0.5} aria-live='polite'>
            <Typography component='h3' variant='subtitle2'>{format.fill(text.workspace, { workspace })}</Typography>
            <Typography variant='body2'>{line(text.objective, objective(current.objective), objective(proposed.objective))}</Typography>
            <Typography variant='body2'>{line(text.preferred, preferred(current.preferredKinds), preferred(proposed.preferredKinds))}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.kept}</Typography>
        </Stack>
    );
};
