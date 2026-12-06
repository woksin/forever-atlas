// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Divider, Paper, Stack, Typography } from '@mui/material';
import { QueryState } from '../../Design/QueryState';
import { LevelingTargetSummary } from '../../Progression/Leveling/Targets/LevelingTargetSummary';
import { LevelingTargetsInWorkspace } from '../../Progression/Leveling/Targets/Targets';
import { levelingTargetText } from '../../Progression/Leveling/Targets/levelingTargetText';
import { DemoChip } from '../../Progression/progressionShared';
import { PlayWindowsInWorkspace } from '../PlayWindows/Setting/Setting';

interface Props {
    workspaceId: Guid;
    characterId?: string;
    now: Date;
    zone?: string;
}

export const WeekLevelingTargets = ({ workspaceId, characterId, now, zone }: Props) => {
    const text = useTranslation(levelingTargetText);
    const [result] = LevelingTargetsInWorkspace.use({ workspaceId });
    const [availability] = PlayWindowsInWorkspace.use({ workspaceId });
    const rows = result.data.filter(row => !characterId || row.target.characterId.toString() === characterId);
    const windows = availability.isSuccess && availability.isAuthorized && !availability.isPerforming
        ? availability.data.find(row => row.id.toString() === workspaceId.toString())?.windows ?? [] : undefined;
    if (!zone || (!result.isPerforming && result.isSuccess && rows.length === 0)) return null;

    const clock = { now, zone, windows };
    return <Paper component='section' aria-label={text.title} variant='outlined' sx={{ p: 2 }}>
        <Stack spacing={1}>
            <Typography variant='h6'>{text.title}</Typography>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                <Stack component='ul' spacing={1.5} divider={<Divider component='li' />} sx={{ p: 0, m: 0, listStyle: 'none' }}>
                    {rows.map(row => <li key={row.target.characterId.toString()}>
                        <Stack direction='row' spacing={1} alignItems='center'>
                            <Typography variant='subtitle1'>{String(row.character.name)}</Typography>
                            <DemoChip isDemo={row.character.isDemo} />
                        </Stack>
                        <LevelingTargetSummary target={row} clock={clock} />
                    </li>)}
                </Stack>
                {rows.length > 0 && <Typography variant='caption' color='text.secondary'>{text.capacityNote}</Typography>}
            </QueryState>
        </Stack>
    </Paper>;
};
